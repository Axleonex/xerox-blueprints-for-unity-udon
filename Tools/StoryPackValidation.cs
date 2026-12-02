using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using PortalFlow.Xerox.Story;
using PortalFlow.Xerox.Story.Editor;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VRC.Core;
using VRC.Editor;
using VRC.SDK3.Components;
using VRC.SDK3.Editor;
using VRC.SDKBase.Editor;
using VRC.Udon;
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;

public static class StoryPackValidation
{
    private const string Fixture = "Assets/StoryPackProof";
    private const string ScenePath = Fixture + "/LocalStoryProof.unity";
    private const string WaitingForSdkKey = "Xerox.StoryPackValidation.WaitingForSdk";
    private const string SimulatingKey = "Xerox.StoryPackValidation.Simulating";
    private const string SimDeadlineKey = "Xerox.StoryPackValidation.SimDeadline";
    private static readonly string[] ExpectedSignalMarkers =
    {
        "two stock callers isolated", "StockSignalA", "StockSignalB", "StockEndedA", "StockEndedB", "two local stories completed"
    };
    private static readonly HashSet<string> SimulationMarkers = new HashSet<string>(StringComparer.Ordinal);
    private static string output;
    private static DateTime builderDeadline;

    public static void Prepare() => RunEditor("prepare", () =>
    {
        VerifyPackages();
        Need(!AssetDatabase.IsValidFolder(Fixture), "The fixture already exists.");
        AssetDatabase.CreateFolder("Assets", "StoryPackProof");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var example = StoryWindow.CreateExample();
        example.Nodes.Single(n => n.Op == StoryOp.Choice).Choices[0].Condition = "score >= 2 && !refused";
        example.Variables.Add(new StoryVariable { Name = "score", Type = StoryValueType.Int, Default = "2" });
        example.Variables.Add(new StoryVariable { Name = "refused", Type = StoryValueType.Bool, Default = "false" });
        var lowered = StoryCompiler.Compile(example);
        Need(lowered.OptionLabels.Length == 2 && lowered.ConditionOps.Contains(20), "Example choice or condition missing.");
        var invalid = example.Nodes.Single(n => n.Id == example.Entry);
        string previous = invalid.Next;
        invalid.Next = "missing-target";
        try { StoryCompiler.Compile(example); throw new Exception("Dangling graph unexpectedly compiled."); }
        catch (InvalidOperationException) { }
        invalid.Next = previous;
        AddSignal(example, 0, "StockSignalA");
        AddSignal(example, 1, "StockSignalWrongA");
        AssetDatabase.CreateAsset(example, Fixture + "/StoryA.asset");
        Need(AssetDatabase.CopyAsset(Fixture + "/StoryA.asset", Fixture + "/StoryAFork.asset"), "Cannot duplicate story fixture.");
        var fork = AssetDatabase.LoadAssetAtPath<StoryAsset>(Fixture + "/StoryAFork.asset");
        Need(fork.StoryId == example.StoryId && StoryCompiler.Compile(fork).StoryId != StoryCompiler.Compile(example).StoryId,
            "Duplicated story assets must get distinct checkpoint identities.");
        var second = StoryWindow.CreateExample();
        AddSignal(second, 0, "StockSignalWrongB");
        AddSignal(second, 1, "StockSignalB");
        AssetDatabase.CreateAsset(second, Fixture + "/StoryB.asset");

        VerifyLegacy();
        var a = StoryPrefabBaker.Bake(example, Fixture + "/StoryA.prefab");
        var b = StoryPrefabBaker.Bake(second, Fixture + "/StoryB.prefab");
        Need(a != null && b != null, "Both story prefabs must bake.");
        var graph = StoryUdonCaller.CreateGraph(Fixture + "/CallStory.asset");
        Need(graph.graphData.nodes.Count == 4, "Caller should contain four native nodes.");

        var root = new GameObject("Validation World");
        var descriptor = root.AddComponent<VRCSceneDescriptor>();
        var pipeline = root.GetComponent<PipelineManager>() ?? root.AddComponent<PipelineManager>();
        Need(string.IsNullOrEmpty(pipeline.blueprintId), "Local Test must use a blank world ID.");
        var spawn = new GameObject("Spawn").transform;
        spawn.position = new Vector3(0, .25f, -2f);
        descriptor.spawns = new[] { spawn };
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.position = new Vector3(0, -.5f, 0);
        floor.transform.localScale = new Vector3(12, 1, 12);
        new GameObject("Sun").AddComponent<Light>().type = LightType.Directional;

        var receiver = MakeSignalReceiver();
        var first = PlaceStory(a, "A", -1.6f, graph, receiver);
        var secondPlaced = PlaceStory(b, "B", 1.6f, graph, receiver);
        MakeDriver(first.Caller, first.Target, secondPlaced.Caller, secondPlaced.Target);
        Need(EditorSceneManager.SaveScene(scene, ScenePath), "Could not save the local proof scene.");
        AssetDatabase.SaveAssets();

        CheckStockGraph(graph);
        VerifyScene();
        File.WriteAllText(Path.Combine(output, "COMPILER-AND-BAKE-PASS.txt"),
            "Independent install, typed branch and negative flow, migrated sources, two bakes and native caller passed.\n");
    });

    public static void Reopen() => RunEditor("reopen", () =>
    {
        VerifyPackages();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        VerifyScene();
        var story = AssetDatabase.LoadAssetAtPath<StoryAsset>(Fixture + "/StoryA.asset");
        Need(story != null && StoryCompiler.Compile(story).OptionLabels.Length == 2, "Saved story did not reopen.");
        Need(AssetDatabase.OpenAsset(story), "Unity did not open the story editor.");
        var editor = EditorWindow.GetWindow<StoryWindow>();
        try
        {
            editor.CreateGUI();
            var view = editor.rootVisualElement.Q<GraphView>();
            Need(view != null && view.nodes.ToList().Count == story.Nodes.Count &&
                view.edges.ToList().Count >= story.Nodes.Count - 1, "Visual story canvas missed saved nodes or links.");
        }
        finally { editor.Close(); }

        CheckStockGraph(AssetDatabase.LoadAssetAtPath<UdonGraphProgramAsset>(Fixture + "/CallStory.asset"));
        File.WriteAllText(Path.Combine(output, "REOPEN-PASS.txt"),
            "Fresh Unity reopened the Story graph and official stock caller, with two saved receiver overrides.\n");
    });

    private static void AddSignal(StoryAsset story, int choiceIndex, string eventName)
    {
        var option = story.Nodes.Single(node => node.Op == StoryOp.Choice).Choices[choiceIndex];
        var target = story.Nodes.Single(node => node.Id == option.Target);
        var signal = new StoryNode { Op = StoryOp.Signal, Text = eventName, Next = target.Id, Position = target.Position + new Vector2(-190, 35) };
        option.Target = signal.Id;
        story.Nodes.Add(signal);
    }

    private static void VerifyPackages()
    {
        Need(Application.unityVersion == "2022.3.22f1", "Unity version differs.");
        var items = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
        Need(items.Any(p => p.name == "com.vrchat.worlds" && p.version == "3.10.6") &&
            items.Any(p => p.name == "com.portalflow.xerox.story" && p.version == Environment.GetEnvironmentVariable("XEROX_STORY_VERSION")) &&
            items.Any(p => p.name == "com.portalflow.xerox" && p.version == Environment.GetEnvironmentVariable("XEROX_BASE_VERSION")),
            "The package versions differ from the planned proof.");
        Need(items.Where(p => p.name.StartsWith("com.portalflow.", StringComparison.Ordinal))
            .All(p => p.name == "com.portalflow.xerox" || p.name == "com.portalflow.xerox.story"),
            "A previous PortalFlow package is present.");
    }

    private static void VerifyLegacy()
    {
        string path = Path.Combine(output, "OperatedSample.graph.asset");
        var old = LegacyStoryImport.Convert(new Dictionary<string,string> { ["legacy"] = LegacyStoryImport.ReadGraphFile(path) }, "legacy");
        Need(old.Entry == "10000000-0000-0000-0000-000000000001" &&
            old.Nodes.Count == 3 && old.Nodes.Any(n => n.Op == StoryOp.Dialogue && n.Text.StartsWith("Welcome!", StringComparison.Ordinal)),
            "Migration did not preserve the real legacy graph.");
        AssetDatabase.CreateAsset(old, Fixture + "/Migrated.asset");

        var nodes = new JObject
        {
            ["old-start"] = LegacyNode("vn.start"),
            ["old-choice"] = LegacyNode("vn.choice", "promptKey", "Choose a path"),
            ["option-a"] = LegacyNode("vn.choice_option", "labelKey", "A"),
            ["option-b"] = LegacyNode("vn.choice_option", "labelKey", "B"),
            ["old-finish-a"] = LegacyNode("vn.end"),
            ["old-finish-b"] = LegacyNode("vn.end")
        };
        var wires = new JObject
        {
            ["1"] = LegacyWire("old-start", "out", "old-choice"),
            ["2"] = LegacyWire("old-choice", "option0", "option-a"),
            ["3"] = LegacyWire("old-choice", "option1", "option-b"),
            ["4"] = LegacyWire("option-a", "out", "old-finish-a"),
            ["5"] = LegacyWire("option-b", "out", "old-finish-b")
        };
        var branch = new JObject { ["formatVersion"] = 1, ["resolvedNodes"] = nodes, ["wires"] = wires,
            ["metadata"] = new JObject { ["kind"] = "vn-scene-v1" } };
        var migrated = LegacyStoryImport.Convert(new Dictionary<string,string> { ["branch"] = branch.ToString() }, "branch");
        try
        {
            var choice = migrated.Nodes.Single(n => n.Id == "old-choice");
            Need(choice.Choices.Count == 2 && choice.Choices[0].Target == "old-finish-a" &&
                choice.Choices[1].Target == "old-finish-b", "Legacy migration altered the choice branches.");
        }
        finally { UnityEngine.Object.DestroyImmediate(migrated); }
    }

    private static JObject LegacyNode(string kind, string property = null, string value = null)
    {
        var node = new JObject { ["nodeTypeId"] = kind };
        if (property != null)
            node["propertyBag"] = new JObject { [property] = new JObject { ["variant"] = "primitive", ["type"] = "String", ["value"] = value } };
        return node;
    }

    private static JObject LegacyWire(string from, string port, string to) =>
        new JObject { ["sourceNodeInstanceId"] = from, ["sourcePortId"] = port, ["targetNodeInstanceId"] = to };


    private static (UdonBehaviour Caller, UdonBehaviour Target) PlaceStory(
        GameObject prefab, string id, float x, UdonGraphProgramAsset graph, UdonBehaviour receiver)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.name = "Story " + id;
        obj.transform.position = new Vector3(x, 1.6f, 1f);
        var player = obj.GetComponent<StoryPlayer>();
        var target = UdonSharpEditorUtility.GetBackingUdonBehaviour(player);
        UdonSharpEditorUtility.CopyUdonToProxy(player);
        player.SignalTarget = receiver;
        player.CompletionEvent = "StockEnded" + id;
        UdonSharpEditorUtility.CopyProxyToUdon(player);
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
        button.name = "Caller " + id;
        button.transform.position = new Vector3(x, 1f, -1f);
        button.transform.localScale = Vector3.one * .35f;
        var caller = button.AddComponent<UdonBehaviour>();
        caller.interactText = "Start story " + id;
        StoryUdonCaller.Bind(caller, graph, target);
        return (caller, target);
    }

    private static UdonBehaviour MakeSignalReceiver()
    {
        var graph = ScriptableObject.CreateInstance<UdonGraphProgramAsset>();
        var data = new UdonGraphData();
        graph.graphData = data;
        string[] events = { "StockSignalA", "StockSignalB", "StockSignalWrongA", "StockSignalWrongB", "StockEndedA", "StockEndedB" };
        foreach (var eventName in events)
        {
            var log = MakeNode(data, "UnityEngineDebug.__Log__SystemObject__SystemVoid",
                new[] { "" }, new[] { "" }, new[] { Value("XEROX_STORY_PROOF " + eventName) });
            MakeNode(data, "Event_Custom", new[] { "" }, new[] { log.uid }, new[] { Value(eventName) });
        }

        string path = Fixture + "/Signals.asset";
        AssetDatabase.CreateAsset(graph, path);
        graph.RefreshProgram();
        var program = graph.SerializedProgramAsset?.RetrieveProgram();
        Need(program != null && string.IsNullOrEmpty(graph.AssemblyError), "Stock signals did not compile: " + graph.AssemblyError);
        foreach (var eventName in events)
            Need(program.EntryPoints.HasExportedSymbol(eventName), "Missing stock world event: " + eventName);
        var receiver = new GameObject("Stock Signal Receiver").AddComponent<UdonBehaviour>();
        receiver.programSource = graph;
        receiver.AssignProgramAndVariables(graph.SerializedProgramAsset, receiver.publicVariables);
        return receiver;
    }

    private static UdonNodeData MakeNode(UdonGraphData graph, string id, string[] wires, string[] flows,
        SerializableObjectContainer[] values)
    {
        var node = new UdonNodeData(graph, id)
        {
            fullName = id, uid = Guid.NewGuid().ToString(), nodeUIDs = wires, flowUIDs = flows, nodeValues = values
        };
        node.SetGraph(graph);
        graph.nodes.Add(node);
        return node;
    }

    private static SerializableObjectContainer Value<T>(T value) => SerializableObjectContainer.Serialize(value, typeof(T));

    private static void MakeDriver(UdonBehaviour callerA, UdonBehaviour storyA, UdonBehaviour callerB, UdonBehaviour storyB)
    {
        var program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
        program.sourceCsScript = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/StoryProofDriver.cs");
        Need(program.sourceCsScript != null, "Disposable runtime witness is missing.");
        program.ScriptVersion = UdonSharpProgramVersion.CurrentVersion;
        AssetDatabase.CreateAsset(program, Fixture + "/StoryProofDriver.asset");
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
        Need(program.GetRealProgram() != null && !UdonSharpProgramAsset.AnyUdonSharpScriptHasError(),
            "The disposable witness did not compile.");
        var driver = new GameObject("Test driver").AddUdonSharpComponent<StoryProofDriver>();
        driver.CallerA = callerA;
        driver.CallerB = callerB;
        driver.StoryA = storyA;
        driver.StoryB = storyB;
        UdonSharpEditorUtility.CopyProxyToUdon(driver);
    }

    private static void VerifyScene()
    {
        var left = GameObject.Find("Caller A").GetComponent<UdonBehaviour>();
        var right = GameObject.Find("Caller B").GetComponent<UdonBehaviour>();
        var storyA = GameObject.Find("Story A").GetComponent<StoryPlayer>();
        var storyB = GameObject.Find("Story B").GetComponent<StoryPlayer>();
        UdonSharpEditorUtility.CopyUdonToProxy(storyA);
        UdonSharpEditorUtility.CopyUdonToProxy(storyB);
        Need(storyA.StoryId != storyB.StoryId && storyA.SignalTarget != null && storyA.SignalTarget == storyB.SignalTarget &&
            storyA.CompletionEvent == "StockEndedA" && storyB.CompletionEvent == "StockEndedB",
            "Saved story identity or stock callback target differs.");
        Need(left.publicVariables.TryGetVariableValue(StoryUdonCaller.Receiver, out object targetA) &&
            right.publicVariables.TryGetVariableValue(StoryUdonCaller.Receiver, out object targetB) &&
            (targetA as UdonBehaviour) == UdonSharpEditorUtility.GetBackingUdonBehaviour(storyA) &&
            (targetB as UdonBehaviour) == UdonSharpEditorUtility.GetBackingUdonBehaviour(storyB),
            "Two stock receivers must remain bound to their own stories.");
    }

    private static void CheckStockGraph(UdonGraphProgramAsset graph)
    {
        var window = EditorWindow.CreateWindow<UdonGraphWindow>();
        try
        {
            window.Show();
            window.LoadGraphFromAsset(graph);
            var view = window.rootVisualElement.Query<UdonGraph>().ToList().Single(g => g.graphProgramAsset == graph);
            view.Reload();
            var ids = view.Query<UdonNode>().ToList().Select(node => node.data.fullName).ToArray();
            var data = graph.graphData.nodes;
            var entry = data.Single(n => n.fullName == "Event_Interact");
            var send = data.Single(n => n.fullName == StoryUdonCaller.SendNode);
            var getter = data.Single(n => n.fullName == "Get_Variable");
            var variable = data.Single(n => n.fullName.StartsWith("Variable_", StringComparison.Ordinal));
            int edges = view.edges.ToList().Count;
            File.WriteAllText(Path.Combine(output, "STOCK-GRAPH-VIEW.txt"),
                $"visible={string.Join(",", ids)}; edges={edges}; serialized={string.Join(",", data.Select(n => n.fullName))}\n");
            Need(ids.Contains("Event_Interact") && ids.Contains(StoryUdonCaller.SendNode) && ids.Contains("Get_Variable") &&
                entry.flowUIDs.Contains(send.uid) && send.nodeUIDs[0] == getter.uid + "|0" &&
                getter.nodeValues[0].Deserialize() as string == variable.uid &&
                send.nodeValues[1].Deserialize() as string == StoryUdonCaller.EntryEvent,
                "Official Udon Graph lost native caller nodes, the sidebar variable, or wiring. See STOCK-GRAPH-VIEW.txt.");
            var program = graph.SerializedProgramAsset?.RetrieveProgram();
            Need(program != null && program.EntryPoints.HasExportedSymbol("_interact") &&
                string.Join("\n", UdonEditorManager.Instance.DisassembleProgram(program)).Contains(StoryUdonCaller.SendNode),
                "Official caller Udon program lost its stock call.");
        }
        finally { window.Close(); }
    }

    private static void RunEditor(string phase, Action action)
    {
        output = Environment.GetEnvironmentVariable("XEROX_STORY_VALIDATION_OUTPUT");
        int status = 1;
        try
        {
            Need(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Test output must be on G.");
            action();
            status = 0;
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, phase + "-ERROR.txt"), error.ToString());
            Debug.LogException(error);
        }
        EditorApplication.Exit(status);
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }


    public static void LocalTest()
    {
        output = Environment.GetEnvironmentVariable("XEROX_STORY_VALIDATION_OUTPUT");
        try
        {
            VerifyPackages();
            Need(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\" &&
                EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64, "Expected Windows local testing and G.");
            Need(Path.GetFullPath(Environment.GetEnvironmentVariable("XEROX_STORY_VALIDATION_HOST")).Equals(Path.GetFullPath(Path.Combine(Application.dataPath, "..")),
                StringComparison.OrdinalIgnoreCase), "Only the dedicated story validation project is authorized.");
            if (!UpdateLayers.AreLayersSetup()) UpdateLayers.SetupEditorLayers();
            if (!UpdateLayers.IsCollisionLayerMatrixSetup()) UpdateLayers.SetupCollisionLayerMatrix();
            Need(UpdateLayers.AreLayersSetup() && UpdateLayers.IsCollisionLayerMatrixSetup(),
                "The SDK did not apply the required layers and collision matrix.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            VerifyScene();
            var pipeline = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PipelineManager>(true)).Single();
            Need(string.IsNullOrEmpty(pipeline.blueprintId), "Only an unlinked local test scene is authorized.");
            builderDeadline = DateTime.UtcNow.AddMinutes(3);
            File.WriteAllText(Path.Combine(output, "LOCAL-SCENE-READY.txt"), ScenePath);
            SessionState.SetBool(WaitingForSdkKey, true);
            EditorWindow.GetWindow<VRCSdkControlPanel>();
            EditorApplication.update -= WaitForBuilder;
            EditorApplication.update += WaitForBuilder;
        }
        catch (Exception error) { LocalError(error); }
    }

    [InitializeOnLoadMethod]
    private static void ResumeAfterSdkInitialization()
    {
        if (SessionState.GetBool(WaitingForSdkKey, false)) EditorApplication.delayCall += LocalTest;
        if (SessionState.GetBool(SimulatingKey, false)) AttachSimulator();
    }

    public static void Simulate()
    {
        output = Environment.GetEnvironmentVariable("XEROX_STORY_VALIDATION_OUTPUT");
        try
        {
            VerifyPackages();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            VerifyScene();
            SessionState.SetBool(SimulatingKey, true);
            SessionState.SetString(SimDeadlineKey, DateTime.UtcNow.AddSeconds(90).Ticks.ToString());
            AttachSimulator();
            EditorApplication.isPlaying = true;
        }
        catch (Exception error) { FinishSimulation(1, error.ToString()); }
    }

    private static void AttachSimulator()
    {
        output = Environment.GetEnvironmentVariable("XEROX_STORY_VALIDATION_OUTPUT");
        Application.logMessageReceived -= OnSimulationLog;
        Application.logMessageReceived += OnSimulationLog;
        EditorApplication.update -= WaitForSimulation;
        EditorApplication.update += WaitForSimulation;
    }

    private static void OnSimulationLog(string message, string stack, LogType type)
    {
        const string prefix = "XEROX_STORY_PROOF ";
        int position = message.IndexOf(prefix, StringComparison.Ordinal);
        if (position < 0) return;
        string marker = message.Substring(position + prefix.Length).Trim();
        if (type == LogType.Error || !ExpectedSignalMarkers.Contains(marker))
        {
            FinishSimulation(1, message);
            return;
        }
        SimulationMarkers.Add(marker);
        if (SimulationMarkers.Count == ExpectedSignalMarkers.Length)
            FinishSimulation(0, string.Join("\n", ExpectedSignalMarkers));
    }

    private static void WaitForSimulation()
    {
        if (long.TryParse(SessionState.GetString(SimDeadlineKey, ""), out long deadline) && DateTime.UtcNow.Ticks < deadline) return;
        FinishSimulation(1, "ClientSim did not produce all runtime markers. Observed: " + string.Join(", ", SimulationMarkers));
    }

    private static void FinishSimulation(int status, string identity)
    {
        SessionState.EraseBool(SimulatingKey);
        Application.logMessageReceived -= OnSimulationLog;
        EditorApplication.update -= WaitForSimulation;
        if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, status == 0 ? "CLIENTSIM-PASS.txt" : "CLIENTSIM-ERROR.txt"), identity);
        EditorApplication.delayCall += () => { EditorApplication.isPlaying = false; EditorApplication.Exit(status); };
    }

    private static void WaitForBuilder()
    {
        try
        {
            Need(DateTime.UtcNow < builderDeadline, "The official Worlds SDK builder did not become ready.");
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || VRCSdkControlPanel.window == null) return;
            if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder)) return;
            EditorApplication.update -= WaitForBuilder;
            if (!(builder is VRCSdkControlPanelWorldBuilder world))
                throw new InvalidOperationException("Expected the Worlds SDK builder.");
            Need(world.IsValidBuilder(out string reason), reason);
            SessionState.EraseBool(WaitingForSdkKey);
            File.WriteAllText(Path.Combine(output, "LOCAL-SDK-ADMITTED.txt"), "Official BuildAndTest, one Windows desktop client.");
            Launch(builder);
        }
        catch (Exception error) { LocalError(error); }
    }

    private static async void Launch(IVRCSdkWorldBuilderApi builder)
    {
        var previousType = VRC_SdkBuilder.ActiveBuildType;
        int previousClients = VRCSettings.NumClients;
        bool previousVR = VRCSettings.ForceNoVR;
        int status = 1;
        EditorApplication.LockReloadAssemblies();
        try
        {
            VRC_SdkBuilder.ActiveBuildType = VRC_SdkBuilder.BuildType.Test;
            VRCSettings.NumClients = 1;
            VRCSettings.ForceNoVR = true;
            string bundle = null;
            void Capture(object _, string path) => bundle = path;
            builder.OnSdkBuildSuccess += Capture;
            try { await builder.BuildAndTest(); }
            finally { builder.OnSdkBuildSuccess -= Capture; }
            File.WriteAllText(Path.Combine(output, "LOCAL-SDK-BUNDLE.txt"), PhysicalBundle(bundle));
            status = 0;
        }
        catch (Exception error) { RecordLocalError(error); }
        finally
        {
            VRC_SdkBuilder.ActiveBuildType = previousType;
            VRCSettings.NumClients = previousClients;
            VRCSettings.ForceNoVR = previousVR;
            try
            {
                bool restored = VRC_SdkBuilder.ActiveBuildType == previousType && VRCSettings.NumClients == previousClients &&
                    VRCSettings.ForceNoVR == previousVR;
                File.WriteAllText(Path.Combine(output, "SDK-SETTINGS-RESTORED.txt"), restored.ToString());
                if (!restored) status = 1;
            }
            finally { EditorApplication.UnlockReloadAssemblies(); }
            EditorApplication.Exit(status);
        }
    }

    private static void RecordLocalError(Exception error)
    {
        if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "local-ERROR.txt"), error.ToString());
        Debug.LogException(error);
    }

    private static string PhysicalBundle(string bundle)
    {
        Need(!string.IsNullOrWhiteSpace(bundle), "The official SDK did not report a bundle path.");
        string path = Path.GetFullPath(bundle);
        if (Path.GetPathRoot(path) == @"G:\" && File.Exists(path)) return path;

        string logical = Environment.GetEnvironmentVariable("XEROX_STORY_CLIENT_LOGICAL");
        string physical = Environment.GetEnvironmentVariable("XEROX_STORY_CLIENT_PHYSICAL");
        Need(!string.IsNullOrEmpty(logical) && !string.IsNullOrEmpty(physical) && Path.GetPathRoot(physical) == @"G:\",
            "The runner did not verify the G redirect for VRChat client data.");
        string prefix = Path.GetFullPath(logical).TrimEnd('\\') + "\\";
        if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            string mapped = Path.GetFullPath(Path.Combine(physical, path.Substring(prefix.Length)));
            if (File.Exists(mapped)) return mapped;
        }

        string localCopy = Path.Combine(physical, "Worlds", Path.GetFileName(path));
        Need(Path.GetExtension(localCopy).Equals(".vrcw", StringComparison.OrdinalIgnoreCase) && File.Exists(localCopy),
            "The official SDK did not retain its local bundle on G.");
        return localCopy;
    }

    private static void LocalError(Exception error)
    {
        SessionState.EraseBool(WaitingForSdkKey);
        EditorApplication.update -= WaitForBuilder;
        RecordLocalError(error);
        EditorApplication.Exit(1);
    }
}

