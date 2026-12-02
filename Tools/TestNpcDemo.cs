using System;
using System.IO;
using System.Linq;
using PortalFlow.Xerox.Story;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using VRC.Editor;
using VRC.SDK3.Editor;
using VRC.SDKBase.Editor;
using VRC.Udon;
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using Button = UnityEngine.UI.Button;
using Slider = UnityEngine.UI.Slider;
using Toggle = UnityEngine.UI.Toggle;

public static class TestNpcDemo
{
    private const string Fixture = "Assets/XeroxNpcDemoProof";
    private const string Probe = "Assets/XeroxNpcDemoProbe.cs";
    private const string WaitingKey = "XeroxNpcDemo.WaitingForLocalSdk";
    private static string output;
    private static DateTime deadline;

    public static void Reopen() => VerifyReopen(false);
    public static void ReopenAndLocalTest() => VerifyReopen(true);

    private static void VerifyReopen(bool thenLocal)
    {
        try
        {
            CheckEnvironment();
            SeparationCheck.Record(output);
            EditorSceneManager.OpenScene(BuildNpcDemo.ScenePath, OpenSceneMode.Single);
            BuildNpcDemo.ValidateScene();

            var tero = GameObject.Find("Tero");
            var bex = GameObject.Find("Bex");
            var lockStation = GameObject.Find("Lock");
            var teroPlayer = tero.GetComponentInChildren<StoryPlayer>(true);
            var lockPlayer = lockStation.GetComponentInChildren<StoryPlayer>(true);
            var bexGraph = bex.GetComponent<UdonBehaviour>();
            var lockGraph = lockStation.GetComponent<UdonBehaviour>();
            CheckButton(tero.transform, "Talk controls/Talk", Backing(teroPlayer), "Restart");
            CheckButton(bex.transform, "Talk controls/Talk", bexGraph, "OpenDialogue");
            CheckButton(bex.transform, "Bex dialogue/Topics/Notes for friends", bexGraph, "AskFriends");
            CheckButton(bex.transform, "Bex dialogue/Topics/Kinds of notes", bexGraph, "AskKinds");
            CheckButton(bex.transform, "Bex dialogue/Close", bexGraph, "CloseDialogue");
            CheckButton(bex.transform, "Bex dialogue/Continue", bexGraph, "ContinueDialogue");
            CheckButton(lockStation.transform, "Talk controls/Talk", lockGraph, "OpenDialogue");
            var lockCanvas = lockPlayer.GetComponentInChildren<Canvas>(true).transform;
            for (int i = 0; i < 6; i++) CheckButton(lockCanvas, "Choice " + (i + 1), Backing(lockPlayer), "Choice" + i);

            var bexNodes = ReopenGraph(BuildNpcDemo.BexGraph, "Branch", "Event_Interact", "Set_Variable");
            var lockNodes = ReopenGraph(BuildNpcDemo.LockGraph, "Event_Interact",
                "VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomEvent__SystemString__SystemVoid");
            var effects = GameObject.Find(BuildNpcDemo.EffectsRoot).transform;
            var particleGraph = effects.Find("Particles").GetComponent<UdonBehaviour>();
            var beaconGraph = effects.Find("Beacon light").GetComponent<UdonBehaviour>();
            var roomGraph = effects.Find("Room light").GetComponent<UdonBehaviour>();
            CheckButton(effects, "Panel/Particles/Play burst", particleGraph, "PlayBurst");
            CheckSlider(effects, "Particles/Particles per burst", null, null);
            CheckSlider(effects, "Particles/Burst height", particleGraph, "SetBurstHeight");
            CheckSlider(effects, "Beacon light/Beacon brightness", beaconGraph, "SetBrightness");
            CheckSlider(effects, "Beacon light/Beacon reach", beaconGraph, "SetReach");
            CheckSlider(effects, "Whole room/Room brightness", roomGraph, "SetBrightness");
            CheckSlider(effects, "Whole room/Room warmth", roomGraph, "SetWarmth");
            int particleNodes = ReopenGraph(BuildNpcDemo.ParticleGraph,
                "UnityEngineParticleSystem.__Emit__SystemInt32__SystemVoid", "UnityEngineTransform.__set_localPosition__UnityEngineVector3__SystemVoid");
            int beaconNodes = ReopenGraph(BuildNpcDemo.BeaconLightGraph,
                "UnityEngineLight.__set_intensity__SystemSingle__SystemVoid", "UnityEngineLight.__set_range__SystemSingle__SystemVoid", "Branch");
            int roomNodes = ReopenGraph(BuildNpcDemo.RoomLightGraph,
                "UnityEngineLight.__set_intensity__SystemSingle__SystemVoid", "UnityEngineLight.__set_color__UnityEngineColor__SystemVoid", "Branch");
            var glow = effects.Find("Panel/Shader glow/Glow toggle").GetComponent<Toggle>();
            var shaderGraph = effects.Find("Shader glow").GetComponent<UdonBehaviour>();
            var glowCall = new SerializedObject(glow)
                .FindProperty("onValueChanged.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_StringArgument");
            Require(glow.onValueChanged.GetPersistentEventCount() == 1 &&
                glow.onValueChanged.GetPersistentTarget(0) == shaderGraph &&
                glow.onValueChanged.GetPersistentMethodName(0) == "SendCustomEvent" &&
                glowCall?.stringValue == "SetGlow", "Shader toggle lost its saved Udon callback.");
            int shaderNodes = ReopenGraph(BuildNpcDemo.ShaderGlowGraph, "Branch",
                "UnityEngineMaterial.__SetColor__SystemString_UnityEngineColor__SystemVoid");
            int reactionNodes = ReopenGraph(BuildNpcDemo.ReactionGraph, "Event_Custom",
                "UnityEngineUIText.__set_text__SystemString__SystemVoid");
            File.WriteAllText(Path.Combine(output, "REOPEN-PASS.txt"),
                "Scene reopened. Topic buttons, six Lock choice buttons, five active slider callbacks and the shader toggle retained their targets. The burst count is read on demand. " +
                $"Visible nodes reopened in official Udon Graph: Bex {bexNodes}, Lock {lockNodes}, particles {particleNodes}, " +
                $"beacon light {beaconNodes}, room lighting {roomNodes}, shader glow {shaderNodes}, room reactions {reactionNodes}.");
            if (thenLocal) LocalTest();
            else EditorApplication.Exit(0);
        }
        catch (Exception error) { Fail("REOPEN-ERROR.txt", error); }
    }

    private static void CheckButton(Transform root, string path, UdonBehaviour receiver, string eventName)
    {
        var button = root.Find(path).GetComponent<Button>();
        var arguments = new SerializedObject(button)
            .FindProperty("m_OnClick.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_StringArgument");
        Require(button.onClick.GetPersistentTarget(0) == receiver && button.onClick.GetPersistentMethodName(0) == "SendCustomEvent" &&
            arguments != null && arguments.stringValue == eventName, "Incorrect saved button callback: " + root.name + "/" + path);
    }

    private static void CheckSlider(Transform root, string path, UdonBehaviour receiver, string eventName)
    {
        var slider = FindSlider(root, path);
        if (receiver == null)
        {
            Require(slider.wholeNumbers && slider.minValue == 4 && slider.maxValue == 48 &&
                slider.onValueChanged.GetPersistentEventCount() == 0, "The burst count must be read only when the button is pressed.");
            return;
        }
        var arguments = new SerializedObject(slider)
            .FindProperty("m_OnValueChanged.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_StringArgument");
        Require(slider.onValueChanged.GetPersistentEventCount() == 1 && slider.onValueChanged.GetPersistentTarget(0) == receiver &&
            slider.onValueChanged.GetPersistentMethodName(0) == "SendCustomEvent" && arguments?.stringValue == eventName,
            "Incorrect saved slider callback: " + path);
    }

    private static Slider FindSlider(Transform effects, string path) => effects.Find("Panel/" + path).GetComponent<Slider>();

    private static int ReopenGraph(string assetPath, params string[] expected)
    {
        var asset = AssetDatabase.LoadAssetAtPath<UdonGraphProgramAsset>(assetPath);
        var window = EditorWindow.CreateWindow<UdonGraphWindow>();
        try
        {
            window.Show();
            window.LoadGraphFromAsset(asset);
            var view = window.rootVisualElement.Query<UdonGraph>().ToList().Single(item => item.graphProgramAsset == asset);
            view.Reload();
            var nodes = view.Query<UdonNode>().ToList().Select(node => node.data.fullName).ToArray();
            Require(expected.All(nodes.Contains) && asset.graphData.nodes.Any(node => node.flowUIDs.Any(wire => !string.IsNullOrEmpty(wire))),
                "Lost saved stock nodes or flow in " + assetPath);
            return nodes.Length;
        }
        finally { window.Close(); }
    }

    public static void LocalTest()
    {
        try
        {
            CheckEnvironment();
            Require(UpdateLayers.AreLayersSetup() && UpdateLayers.IsCollisionLayerMatrixSetup(), "The SDK layers are not configured.");
            var scene = EditorSceneManager.OpenScene(BuildNpcDemo.ScenePath, OpenSceneMode.Single);
            BuildNpcDemo.ValidateScene();
            if (!AssetDatabase.IsValidFolder(Fixture)) AssetDatabase.CreateFolder("Assets", "XeroxNpcDemoProof");
            AddWitness();
            Require(EditorSceneManager.SaveScene(scene, Fixture + "/RuntimeProof.unity"), "Could not save the separate proof scene.");
            File.WriteAllText(Path.Combine(output, "LOCAL-SCENE-READY.txt"), Fixture + "/RuntimeProof.unity");
            deadline = DateTime.UtcNow.AddMinutes(3);
            SessionState.SetBool(WaitingKey, true);
            EditorWindow.GetWindow<VRCSdkControlPanel>();
            EditorApplication.update -= WaitForBuilder;
            EditorApplication.update += WaitForBuilder;
        }
        catch (Exception error) { Fail("LOCAL-ERROR.txt", error); }
    }

    [InitializeOnLoadMethod]
    private static void Resume()
    {
        if (SessionState.GetBool(WaitingKey, false))
            EditorApplication.delayCall += LocalTest;
    }

    private static void AddWitness()
    {
        string path = Fixture + "/ProbeProgram.asset";
        var program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path);
        if (program == null)
        {
            program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = AssetDatabase.LoadAssetAtPath<MonoScript>(Probe);
            Require(program.sourceCsScript != null, "Missing imported local witness.");
            program.ScriptVersion = UdonSharpProgramVersion.CurrentVersion;
            AssetDatabase.CreateAsset(program, path);
        }
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
        Require(program.GetRealProgram() != null && !UdonSharpProgramAsset.AnyUdonSharpScriptHasError(), "Local witness did not compile.");
        var tero = GameObject.Find("Tero");
        var bex = GameObject.Find("Bex");
        var lockStation = GameObject.Find("Lock");
        var teroStory = tero.GetComponentInChildren<StoryPlayer>(true);
        var lockStory = lockStation.GetComponentInChildren<StoryPlayer>(true);
        UdonSharpEditorUtility.CopyUdonToProxy(teroStory);
        UdonSharpEditorUtility.CopyUdonToProxy(lockStory);
        var witness = new GameObject("Private runtime witness").AddUdonSharpComponent<XeroxNpcDemoProbe>();
        witness.Tero = Backing(teroStory);
        witness.TeroText = teroStory.DialogueText;
        witness.TeroChoices = teroStory.ChoiceTexts;
        witness.Bex = bex.GetComponent<UdonBehaviour>();
        witness.BexBox = bex.transform.Find("Bex dialogue").gameObject;
        witness.BexText = witness.BexBox.transform.Find("Dialogue").GetComponent<Text>();
        witness.BexContinue = witness.BexBox.transform.Find("Continue").gameObject;
        witness.BexTopics = witness.BexBox.transform.Find("Topics").gameObject;
        witness.Lock = lockStation.GetComponent<UdonBehaviour>();
        witness.LockStory = Backing(lockStory);
        witness.LockText = lockStory.DialogueText;
        witness.LockChoices = lockStory.ChoiceTexts;
        witness.Sun = lockStation.transform.Find("Sun beacon").gameObject;
        witness.Moon = lockStation.transform.Find("Moon beacon").gameObject;
        var effects = GameObject.Find(BuildNpcDemo.EffectsRoot).transform;
        witness.ParticleGraph = effects.Find("Particles").GetComponent<UdonBehaviour>();
        witness.Emitter = lockStation.transform.Find("Beacon burst").GetComponent<ParticleSystem>();
        witness.Beacon = lockStation.transform.Find("Beacon point light").GetComponent<Light>();
        witness.Room = GameObject.Find("Soft overhead light").GetComponent<Light>();
        witness.Count = FindSlider(effects, "Particles/Particles per burst");
        witness.Height = FindSlider(effects, "Particles/Burst height");
        witness.BeaconBrightness = FindSlider(effects, "Beacon light/Beacon brightness");
        witness.Reach = FindSlider(effects, "Beacon light/Beacon reach");
        witness.RoomBrightness = FindSlider(effects, "Whole room/Room brightness");
        witness.Warmth = FindSlider(effects, "Whole room/Room warmth");
        witness.Glow = effects.Find("Panel/Shader glow/Glow toggle").GetComponent<Toggle>();
        witness.LockCaption = lockStation.transform.Find("Room reaction/Card/Caption").GetComponent<Text>();
        witness.TeroTrim = tero.transform.Find("Platform stripe").GetComponent<Renderer>().sharedMaterial;
        witness.BexTrim = bex.transform.Find("Platform stripe").GetComponent<Renderer>().sharedMaterial;
        witness.LockTrim = lockStation.transform.Find("Platform stripe").GetComponent<Renderer>().sharedMaterial;
        UdonSharpEditorUtility.CopyProxyToUdon(witness);
    }

    private static UdonBehaviour Backing(StoryPlayer player) => UdonSharpEditorUtility.GetBackingUdonBehaviour(player);

    private static void WaitForBuilder()
    {
        try
        {
            Require(DateTime.UtcNow < deadline, "The official Worlds SDK builder did not become ready.");
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || VRCSdkControlPanel.window == null) return;
            if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkWorldBuilderApi>(out var builder)) return;
            EditorApplication.update -= WaitForBuilder;
            var world = (VRCSdkControlPanelWorldBuilder)builder;
            Require(world.IsValidBuilder(out string reason), reason);
            SessionState.EraseBool(WaitingKey);
            Launch(builder);
        }
        catch (Exception error) { Fail("LOCAL-ERROR.txt", error); }
    }

    private static async void Launch(IVRCSdkWorldBuilderApi builder)
    {
        var oldType = VRC_SdkBuilder.ActiveBuildType;
        int oldCount = VRCSettings.NumClients;
        bool oldVR = VRCSettings.ForceNoVR;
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
            Require(!string.IsNullOrWhiteSpace(bundle), "The SDK did not report a world bundle.");
            string physical = Path.Combine(Environment.GetEnvironmentVariable("XEROX_STORY_CLIENT_PHYSICAL"), "Worlds", Path.GetFileName(bundle));
            Require(Path.GetPathRoot(physical) == @"G:\" && Path.GetExtension(physical) == ".vrcw" && File.Exists(physical),
                "No SDK world bundle was found on G.");
            File.WriteAllText(Path.Combine(output, "LOCAL-SDK-BUNDLE.txt"), physical);
            status = 0;
        }
        catch (Exception error) { RecordError("LOCAL-ERROR.txt", error); }
        finally
        {
            VRC_SdkBuilder.ActiveBuildType = oldType;
            VRCSettings.NumClients = oldCount;
            VRCSettings.ForceNoVR = oldVR;
            EditorApplication.UnlockReloadAssemblies();
            EditorApplication.Exit(status);
        }
    }

    private static void CheckEnvironment()
    {
        output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\" &&
            EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64, "Expected a G-only Windows test.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void RecordError(string file, Exception error)
    {
        if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, file), error.ToString());
        Debug.LogException(error);
    }

    private static void Fail(string file, Exception error)
    {
        SessionState.EraseBool(WaitingKey);
        EditorApplication.update -= WaitForBuilder;
        RecordError(file, error);
        EditorApplication.Exit(1);
    }

    // The G-only runner extracts this source into the disposable host's runtime assembly.
    public const string WitnessSource = @"using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class XeroxNpcDemoProbe : UdonSharpBehaviour
{
    public UdonBehaviour Tero, Bex, Lock, LockStory, ParticleGraph;
    public GameObject BexBox, BexContinue, BexTopics, Sun, Moon;
    public Text TeroText, BexText, LockText, LockCaption;
    public Text[] TeroChoices, LockChoices;
    public ParticleSystem Emitter;
    public Light Beacon, Room;
    public Slider Count, Height, BeaconBrightness, Reach, RoomBrightness, Warmth;
    public Toggle Glow;
    public Material TeroTrim, BexTrim, LockTrim;

    private int teroStep, lockStep, action;
    private bool blue;
    private int[] categories = {0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 4, 4};
    private int[] submenus = {0, 0, 1, 1, -1, 0, 0, 1, 1, 0, 0, 1, 1, -1, -1, -1, -1};
    private int[] options = {0, 1, 0, 1, 2, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1};
    private string[] replies = {""Eight sparks"", ""Forty sparks"", ""I'll keep the sparks down"", ""I'll send the sparks above"", ""There go the sparks"",
        ""Beacon down"", ""Beacon up"", ""That light only needs"", ""Now the light reaches"", ""Lights down"", ""Lights up"",
        ""My blue pen"", ""This borrowed pen"", ""The trim's glowing"", ""The glow's off"", ""Sun's on"", ""Moon's on""};
    private string[] birthday = {""My sister stuck it"", ""The next year"", ""I bought a candle"", ""Now the little candle""};
    private string[] blueCandle = {""It smells like cedar"", ""I bought it on the walk"", ""There was a spot"", ""I've been looking""};
    private string[] friendNotes = {""For a friend on a rough day"", ""I found one in my own pocket"", ""Sometimes I write a joke"", ""If they write back""};
    private string[] noteKinds = {""Yellow squares are for little reminders."", ""I use skinny blue tabs for recipes."",
        ""The pink ones are for surprises."", ""I keep a few clear notes for maps.""};

    private void Start() { SendCustomEventDelayedSeconds(nameof(Begin), 2f); }

    public void Begin()
    {
        Bex.SendCustomEvent(""OpenDialogue"");
        if (!Check(BexBox.activeSelf && BexTopics.activeSelf && !BexContinue.activeSelf &&
            BexText.text.StartsWith(""I leave sticky notes""), ""Bex opens on topics"")) return;
        if (!CheckBexBranch(""AskFriends"", friendNotes)) return;
        Bex.SendCustomEvent(""OpenDialogue"");
        if (!Check(BexTopics.activeSelf, ""Bex returned to topics"")) return;
        if (!CheckBexBranch(""AskKinds"", noteKinds)) return;
        Bex.SendCustomEvent(""CloseDialogue"");
        if (!Check(!BexBox.activeSelf, ""Bex Close"")) return;
        Bex.SendCustomEvent(""OpenDialogue"");
        Debug.Log(""XEROX_NPC_DEMO BEX_TWO_STOCK_BRANCHES_PASS"");
        Tero.SendCustomEvent(""Restart"");
        SendCustomEventDelayedSeconds(nameof(TeroTick), .4f);
    }

    private bool CheckBexBranch(string topic, string[] pages)
    {
        Bex.SendCustomEvent(topic);
        for (int i = 0; i < pages.Length; i++)
        {
            if (!Check(!BexTopics.activeSelf && BexText.text.StartsWith(pages[i]) &&
                BexContinue.activeSelf == (i < pages.Length - 1), topic + "" page "" + i)) return false;
            if (i < pages.Length - 1) Bex.SendCustomEvent(""ContinueDialogue"");
        }
        return true;
    }

    public void TeroTick()
    {
        if (teroStep == 0)
        {
            if (!Check(TeroText.text.StartsWith(""I collect candles""), ""Tero intro"")) return;
            Tero.SendCustomEvent(""Advance"");
        }
        else if (teroStep == 1) Tero.SendCustomEvent(""Advance"");
        else if (teroStep == 2)
        {
            if (!Check(TeroChoices[0].text == ""The birthday candle"" && TeroChoices[1].text == ""The blue candle"", ""Tero topics"")) return;
            Tero.SendCustomEvent(blue ? ""Choice1"" : ""Choice0"");
        }
        else if (teroStep <= 6)
        {
            string expected = blue ? blueCandle[teroStep - 3] : birthday[teroStep - 3];
            if (!Check(TeroText.text.StartsWith(expected), ""Tero candle page "" + teroStep)) return;
            Tero.SendCustomEvent(""Advance"");
        }
        else if (teroStep == 7)
        {
            if (!Check(TeroChoices[0].text == ""Where do you keep it?"", ""Tero shared follow-up"")) return;
            Tero.SendCustomEvent(""Choice0"");
        }
        else if (teroStep == 8)
        {
            if (!Check(TeroText.text.StartsWith(blue ? ""The blue one sits"" : ""The birthday candle stays""),
                ""Tero remembered current candle"")) return;
            Tero.SendCustomEvent(""Advance"");
        }
        else
        {
            Tero.SendCustomEvent(blue ? ""Choice2"" : ""Choice1"");
            if (blue)
            {
                Debug.Log(""XEROX_NPC_DEMO TERO_CONDITIONAL_FOLLOWUP_PASS"");
                if (!CheckDirectPanel()) return;
                Lock.SendCustomEvent(""OpenDialogue"");
                SendCustomEventDelayedSeconds(nameof(LockIntro), .4f);
                return;
            }
            blue = true;
            teroStep = 2;
            SendCustomEventDelayedSeconds(nameof(TeroTick), .4f);
            return;
        }
        teroStep++;
        SendCustomEventDelayedSeconds(nameof(TeroTick), .4f);
    }

    public void LockIntro()
    {
        if (lockStep == 0 && !Check(LockText.text.StartsWith(""I steal pens""), ""Lock intro"")) return;
        LockStory.SendCustomEvent(""Advance"");
        lockStep++;
        SendCustomEventDelayedSeconds(lockStep < 2 ? nameof(LockIntro) : nameof(LockMenuTick), .4f);
        if (lockStep == 2) lockStep = 0;
    }

    public void LockMenuTick()
    {
        if (lockStep == 0)
        {
            if (!Check(LockChoices[0].gameObject.activeInHierarchy && LockChoices[0].text == ""Particles"" &&
                LockChoices[5].gameObject.activeInHierarchy && LockChoices[5].text == ""Finish"", ""Lock main menu"")) return;
            if (action == replies.Length)
            {
                LockStory.SendCustomEvent(""Choice5"");
                if (!Check(!LockChoices[5].gameObject.activeInHierarchy && BexText.text.StartsWith(""I leave sticky notes"") &&
                    BexBox.activeSelf && BexTopics.activeSelf, ""Lock finishes without interrupting Bex"")) return;
                Debug.Log(""XEROX_NPC_DEMO LOCK_ALL_17_ACTIONS_PASS"");
                return;
            }
            LockStory.SendCustomEvent(""Choice"" + categories[action]);
            lockStep = submenus[action] < 0 ? 2 : 1;
        }
        else if (lockStep == 1)
        {
            LockStory.SendCustomEvent(""Choice"" + submenus[action]);
            lockStep = 2;
        }
        else
        {
            int before = Emitter.particleCount;
            LockStory.SendCustomEvent(""Choice"" + options[action]);
            if (!Check(LockText.text.StartsWith(replies[action]), ""Lock action reply "" + action) ||
                !Check(CheckLockEffect(before), ""Lock world effect "" + action)) return;
            Debug.Log(""XEROX_NPC_DEMO LOCK_ACTION_PASS "" + action);
            action++;
            lockStep = 0;
            SendCustomEventDelayedSeconds(nameof(ReturnToLockMenu), .4f);
            return;
        }
        SendCustomEventDelayedSeconds(nameof(LockMenuTick), .4f);
    }

    public void ReturnToLockMenu()
    {
        LockStory.SendCustomEvent(""Advance"");
        SendCustomEventDelayedSeconds(nameof(LockMenuTick), .4f);
    }

    private bool CheckLockEffect(int particlesBefore)
    {
        switch (action)
        {
            case 0: return Approx(Count.value, 8);
            case 1: return Approx(Count.value, 40);
            case 2: return Approx(Height.value, .55f) && Approx(Emitter.transform.localPosition.y, .55f);
            case 3: return Approx(Height.value, 1.45f) && Approx(Emitter.transform.localPosition.y, 1.45f);
            case 4: return Emitter.particleCount == particlesBefore + 40 && Caption(""There go the sparks"");
            case 5: return Approx(BeaconBrightness.value, .65f) && Approx(Beacon.intensity, .65f) && Caption(""Beacon's dim."");
            case 6: return Approx(BeaconBrightness.value, 3.5f) && Approx(Beacon.intensity, 3.5f) && Caption(""Beacon's bright."");
            case 7: return Approx(Reach.value, 1.5f) && Approx(Beacon.range, 1.5f) && Caption(""The beacon only lights this corner."");
            case 8: return Approx(Reach.value, 4.5f) && Approx(Beacon.range, 4.5f) && Caption(""That light reaches across the floor."");
            case 9: return Approx(RoomBrightness.value, .35f) && Approx(Room.intensity, .35f) && Caption(""Lights down."");
            case 10: return Approx(RoomBrightness.value, 1.3f) && Approx(Room.intensity, 1.3f) && Caption(""Lights up."");
            case 11: return Approx(Warmth.value, .15f) && Room.color.b > .90f && Caption(""Cool light."");
            case 12: return Approx(Warmth.value, .85f) && Room.color.b < .72f && Caption(""Warm light."");
            case 13: return Glow.isOn && GlowState(true) && Caption(""The trim's glowing."");
            case 14: return !Glow.isOn && GlowState(false) && Caption(""The glow's off."");
            case 15: return Sun.activeSelf && !Moon.activeSelf;
            case 16: return !Sun.activeSelf && Moon.activeSelf;
        }
        return false;
    }

    private bool CheckDirectPanel()
    {
        Height.value = 1.2f;
        Count.value = 12f;
        ParticleGraph.SendCustomEvent(""PlayBurst"");
        if (!Check(Approx(Emitter.transform.localPosition.y, 1.2f) && Emitter.particleCount == 12 &&
            Caption(""There go the sparks""), ""direct particle panel"")) return false;
        BeaconBrightness.value = 2.7f;
        Reach.value = 3.9f;
        if (!Check(Approx(Beacon.intensity, 2.7f) && Approx(Beacon.range, 3.9f) && Caption(""That light reaches""), ""direct beacon panel"")) return false;
        RoomBrightness.value = .9f;
        Warmth.value = .55f;
        if (!Check(Approx(Room.intensity, .9f) && Caption(""Warm light.""), ""direct room panel"")) return false;
        Glow.isOn = true;
        if (!Check(GlowState(true) && Caption(""The trim's glowing.""), ""direct Glow on"")) return false;
        Glow.isOn = false;
        if (!Check(GlowState(false) && Caption(""The glow's off.""), ""direct Glow off"")) return false;
        Debug.Log(""XEROX_NPC_DEMO DIRECT_PANEL_LOCK_ONLY_PASS"");
        return true;
    }

    private bool GlowState(bool on)
    {
        float b = TeroTrim.GetColor(""_EmissionColor"").b;
        float g = BexTrim.GetColor(""_EmissionColor"").g;
        float r = LockTrim.GetColor(""_EmissionColor"").r;
        return on ? b > 1 && g > 1 && r > 1 : b == 0 && g == 0 && r == 0;
    }

    private bool Caption(string expected) => LockCaption.gameObject.activeInHierarchy && LockCaption.text.StartsWith(expected);
    private bool Approx(float actual, float expected) => Mathf.Abs(actual - expected) < .025f;
    private bool Check(bool ok, string context)
    {
        if (!ok) Debug.LogError(""XEROX_NPC_DEMO FAIL "" + context);
        return ok;
    }
}

";
}
