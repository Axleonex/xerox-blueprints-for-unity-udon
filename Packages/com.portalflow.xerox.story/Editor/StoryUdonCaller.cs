using System;
using System.Linq;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Udon;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;

namespace PortalFlow.Xerox.Story.Editor
{
    public static class StoryUdonCaller
    {
        public const string Receiver = "storyReceiver";
        public const string EntryEvent = "StartStory";
        public const string SendNode = "VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomEvent__SystemString__SystemVoid";
        private const string Interact = "Event_Interact";
        private const string ReceiverVariable = "Variable_VRCUdonCommonInterfacesIUdonEventReceiver";

        [MenuItem("GameObject/Xerox/Create Story Interact Caller", true)]
        private static bool CanCreate() =>
            !EditorApplication.isPlayingOrWillChangePlaymode && SelectedPlayer() != null &&
            !EditorUtility.IsPersistent(SelectedPlayer());

        [MenuItem("GameObject/Xerox/Create Story Interact Caller", false, 25)]
        private static void CreateForSelection()
        {
            var player = SelectedPlayer();
            if (player == null || EditorUtility.IsPersistent(player)) return;
            string path = EditorUtility.SaveFilePanelInProject("Save Story Caller Graph", "StoryCaller", "asset",
                "Choose a new asset for this editable Udon Graph.");
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                var graph = CreateGraph(path);
                var target = UdonSharpEditorUtility.GetBackingUdonBehaviour(player);
                GameObject callerObject = null;
                try
                {
                    callerObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    callerObject.name = "Start " + player.gameObject.name;
                    EditorSceneManager.MoveGameObjectToScene(callerObject, player.gameObject.scene);
                    callerObject.transform.position = player.transform.position + player.transform.right * 1.4f;
                    callerObject.transform.localScale = Vector3.one * .35f;
                    var caller = callerObject.AddComponent<UdonBehaviour>();
                    caller.interactText = "Start story";
                    caller.proximity = 3f;
                    Bind(caller, graph, target);
                }
                catch
                {
                    if (callerObject != null) UnityEngine.Object.DestroyImmediate(callerObject);
                    throw;
                }
                Undo.RegisterCreatedObjectUndo(callerObject, "Create Xerox story caller");
                Selection.activeGameObject = callerObject;
                ShowGraph(graph);
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                EditorUtility.DisplayDialog("Xerox Story Caller", error.Message, "Close");
            }
        }

        public static UdonGraphProgramAsset CreateGraph(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) ||
                !path.EndsWith(".asset", StringComparison.Ordinal) ||
                path.Split('/').Any(part => part.Length == 0 || part == ".." || part == ".") ||
                path.Contains("\\") || AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("Choose a new graph asset path inside Assets.");

            var data = new UdonGraphData();
            var variable = Add(data, ReceiverVariable, new Vector2(30, 270), new string[5], Array.Empty<string>(),
                new[] { Value<UdonBehaviour>(null), Value(Receiver), Value(true), Value(false), Value("none") });
            var get = Add(data, "Get_Variable", new Vector2(330, 210), new[] { "" }, Array.Empty<string>(),
                new[] { Value(variable.uid) });
            var send = Add(data, SendNode, new Vector2(610, 70), new[] { get.uid + "|0", "" }, new[] { "" },
                new[] { Value<UdonBehaviour>(null), Value(EntryEvent) });
            Add(data, Interact, new Vector2(45, 70), Array.Empty<string>(), new[] { send.uid },
                Array.Empty<SerializableObjectContainer>());

            var graph = ScriptableObject.CreateInstance<UdonGraphProgramAsset>();
            graph.graphData = data;
            AssetDatabase.CreateAsset(graph, path);
            graph.RefreshProgram();
            RequireCompiled(graph);
            AssetDatabase.SaveAssetIfDirty(graph.SerializedProgramAsset);
            AssetDatabase.SaveAssetIfDirty(graph);
            return graph;
        }

        public static void Bind(UdonBehaviour caller, UdonGraphProgramAsset graph, UdonBehaviour target)
        {
            if (caller == null || target == null || caller == target || !caller.gameObject.scene.IsValid() ||
                caller.gameObject.scene != target.gameObject.scene || EditorUtility.IsPersistent(caller) ||
                EditorUtility.IsPersistent(target))
                throw new InvalidOperationException("Choose a story and a separate caller in the same scene.");
            var program = RequireCompiled(graph);
            var type = program.SymbolTable.GetSymbolType(Receiver);
            caller.programSource = graph;
            bool exists = caller.publicVariables.VariableSymbols.Contains(Receiver);
            bool bound;
            if (type == typeof(UdonBehaviour))
                bound = exists ? caller.publicVariables.TrySetVariableValue<UdonBehaviour>(Receiver, target)
                    : caller.publicVariables.TryAddVariable(new UdonVariable<UdonBehaviour>(Receiver, target));
            else if (type == typeof(IUdonEventReceiver))
                bound = exists ? caller.publicVariables.TrySetVariableValue<IUdonEventReceiver>(Receiver, target)
                    : caller.publicVariables.TryAddVariable(new UdonVariable<IUdonEventReceiver>(Receiver, target));
            else
                throw new InvalidOperationException("Unexpected receiver type in the compiled Udon Graph.");
            if (!bound) throw new InvalidOperationException("Could not bind the exported story receiver.");

            caller.AssignProgramAndVariables(graph.SerializedProgramAsset, caller.publicVariables);
            EditorUtility.SetDirty(caller);
            EditorSceneManager.MarkSceneDirty(caller.gameObject.scene);
        }

        public static void ShowGraph(UdonGraphProgramAsset graph)
        {
            var window = EditorWindow.GetWindow<UdonGraphWindow>();
            window.Show();
            window.LoadGraphFromAsset(graph);
        }

        private static StoryPlayer SelectedPlayer() =>
            Selection.activeGameObject == null ? null : Selection.activeGameObject.GetComponentInParent<StoryPlayer>();

        private static IUdonProgram RequireCompiled(UdonGraphProgramAsset graph)
        {
            if (graph == null) throw new ArgumentNullException(nameof(graph));
            var program = graph.SerializedProgramAsset?.RetrieveProgram();
            if (!HasCallerExports(program) && string.IsNullOrEmpty(graph.AssemblyError))
            {
                // A scene change can unload the separately serialized Udon program before its first save.
                graph.RefreshProgram();
                program = graph.SerializedProgramAsset?.RetrieveProgram();
            }
            if (!HasCallerExports(program) || !string.IsNullOrEmpty(graph.AssemblyError))
                throw new InvalidOperationException("The story caller did not compile as a stock Udon Graph with Interact and storyReceiver. " + graph.AssemblyError);
            return program;
        }

        private static bool HasCallerExports(IUdonProgram program) => program != null &&
            program.SymbolTable.HasExportedSymbol(Receiver) && program.EntryPoints.HasExportedSymbol("_interact");

        internal static UdonNodeData Add(UdonGraphData graph, string name, Vector2 position, string[] dataWires,
            string[] flowWires, SerializableObjectContainer[] values)
        {
            var node = new UdonNodeData(graph, name)
            {
                fullName = name,
                uid = Guid.NewGuid().ToString(),
                position = position,
                nodeUIDs = dataWires.Select(wire => wire ?? "").ToArray(),
                flowUIDs = flowWires,
                nodeValues = values
            };
            node.SetGraph(graph);
            graph.nodes.Add(node);
            return node;
        }

        internal static SerializableObjectContainer Value<T>(T value) => SerializableObjectContainer.Serialize(value, typeof(T));
    }
}
