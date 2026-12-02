using System;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Udon;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;

namespace PortalFlow.Xerox.VRChat.Editor
{
    public sealed class XeroxDoorConversion : EditorWindow
    {
        private const string Interact = "Event_Interact";
        private const string TargetVariable = "Variable_VRCUdonCommonInterfacesIUdonEventReceiver";
        private const string Send = "VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomEvent__SystemString__SystemVoid";
        private const string BindingPrefix = "xeroxDoorTarget_";

        private UdonBehaviour caller;
        private UdonBehaviour target;
        private bool open = true;
        private string status;
        private UdonGraphProgramAsset reviewedGraph;
        private string reviewedEntry;

        [MenuItem("Window/PortalFlow/Xerox Door Call")]
        private static void ShowWindow()
        {
            var window = GetWindow<XeroxDoorConversion>(XeroxStrings.Get("door.title"));
            var graph = OpenGraphs().FirstOrDefault(view => view.selection.OfType<UdonNode>()
                .Any(node => node.data.fullName == Interact));
            if (graph != null) window.caller = graph.udonBehaviour;
        }

        public static void OpenFor(UdonGraph graph)
        {
            if (graph?.udonBehaviour == null ||
                graph.selection.OfType<UdonNode>().Count(node => node.data.fullName == Interact) != 1)
                throw new InvalidOperationException(XeroxStrings.Get("finder.doorContext"));

            var window = GetWindow<XeroxDoorConversion>(XeroxStrings.Get("door.title"));
            window.caller = graph.udonBehaviour;
            window.reviewedGraph = null;
            window.reviewedEntry = null;
            window.status = null;
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(XeroxStrings.Get("door.instructions"), MessageType.Info);
            EditorGUI.BeginChangeCheck();
            caller = EditorGUILayout.ObjectField(XeroxStrings.Get("door.caller"), caller, typeof(UdonBehaviour), true) as UdonBehaviour;
            target = EditorGUILayout.ObjectField(XeroxStrings.Get("door.target"), target, typeof(UdonBehaviour), true) as UdonBehaviour;
            open = EditorGUILayout.Toggle(XeroxStrings.Get("door.open"), open);
            if (EditorGUI.EndChangeCheck())
            {
                reviewedEntry = null;
                status = null;
            }

            var graph = OpenGraphs().FirstOrDefault(view => caller != null && view.graphProgramAsset == caller.programSource);
            var selected = graph?.selection.OfType<UdonNode>().Where(node => node.data.fullName == Interact).ToArray();
            var uid = selected?.Length == 1 ? selected[0].data.uid : null;
            if (GUILayout.Button(XeroxStrings.Get("door.review")))
            {
                status = Validate(graph?.graphProgramAsset, uid, caller, target, open);
                reviewedGraph = graph?.graphProgramAsset;
                reviewedEntry = status == null ? uid : null;
            }

            bool reviewed = reviewedEntry != null && reviewedEntry == uid && reviewedGraph == graph?.graphProgramAsset;
            if (reviewed)
                EditorGUILayout.HelpBox(Describe(caller, target, open), MessageType.Info);

            using (new EditorGUI.DisabledScope(!reviewed))
            {
                if (GUILayout.Button(XeroxStrings.Get("door.convert")))
                {
                    try
                    {
                        Convert(graph.graphProgramAsset, uid, caller, target, open);
                        reviewedEntry = null;
                        graph.Reload();
                        status = XeroxStrings.Get("door.done");
                    }
                    catch (Exception exception) { status = exception.Message; }
                }
            }

            if (!string.IsNullOrEmpty(status)) EditorGUILayout.LabelField(status, EditorStyles.wordWrappedLabel);
        }

        private static System.Collections.Generic.IEnumerable<UdonGraph> OpenGraphs() =>
            Resources.FindObjectsOfTypeAll<UdonGraphWindow>()
                .SelectMany(window => window.rootVisualElement.Query<UdonGraph>().ToList());

        public static string Describe(UdonBehaviour caller, UdonBehaviour target, bool open) =>
            XeroxStrings.Get("door.preview", caller.name, ObjectPath(target.transform), EventName(open));

        private static string ObjectPath(Transform transform) =>
            transform.parent == null ? transform.name : ObjectPath(transform.parent) + "/" + transform.name;

        public static string Validate(UdonGraphProgramAsset graph, string uid, UdonBehaviour caller, UdonBehaviour target, bool open)
        {
            var sdk = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.vrchat.worlds/package.json");
            if (sdk?.version != "3.10.6" || Application.unityVersion != "2022.3.22f1")
                return XeroxStrings.Get("door.sdk");
            if (EditorApplication.isPlayingOrWillChangePlaymode || caller == null || target == null ||
                EditorUtility.IsPersistent(caller) || EditorUtility.IsPersistent(target) || !caller.gameObject.scene.IsValid() ||
                caller.gameObject.scene != target.gameObject.scene || caller == target)
                return XeroxStrings.Get("door.scene");
            if (graph == null || graph.GetType() != typeof(UdonGraphProgramAsset) || graph != caller.programSource ||
                string.IsNullOrEmpty(uid) || !AssetDatabase.GetAssetPath(graph).StartsWith("Assets/", StringComparison.Ordinal))
                return XeroxStrings.Get("door.selection");
            var entry = graph.graphData.nodes.SingleOrDefault(node => node.uid == uid && node.fullName == Interact);
            if (entry == null || entry.flowUIDs.Any(wire => !string.IsNullOrEmpty(wire)))
                return XeroxStrings.Get("door.connected");

            if (!(target.programSource is UdonGraphProgramAsset receiver) ||
                !receiver.graphData.nodes.Any(node => node.fullName == "Event_Custom" &&
                    node.nodeValues.Length > 0 && node.nodeValues[0]?.Deserialize() as string == EventName(open)))
                return XeroxStrings.Get("door.event", EventName(open));

            foreach (var behaviour in caller.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<UdonBehaviour>(true)))
            {
                if (behaviour != caller && behaviour.programSource == graph)
                    return XeroxStrings.Get("door.sharedGraph");
                if (behaviour == caller) continue;
                foreach (var symbol in behaviour.publicVariables.VariableSymbols)
                {
                    if (symbol.StartsWith(BindingPrefix, StringComparison.Ordinal) &&
                        behaviour.publicVariables.TryGetVariableValue(symbol, out object bound) &&
                        bound is UdonBehaviour otherTarget && otherTarget == target)
                        return XeroxStrings.Get("door.duplicate", behaviour.name);
                }
            }

            return null;
        }

        public static string Convert(UdonGraphProgramAsset graph, string uid, UdonBehaviour caller, UdonBehaviour target, bool open)
        {
            var error = Validate(graph, uid, caller, target, open);
            if (error != null) throw new InvalidOperationException(error);

            var source = graph.graphData;
            var entry = source.nodes.Single(node => node.uid == uid);
            var converted = new UdonGraphData(source) { updateOrder = source.updateOrder };
            string symbol = BindingPrefix + Guid.NewGuid().ToString("N");
            var variable = Add(converted, TargetVariable, entry.position, new string[5], Array.Empty<string>(),
                new SerializableObjectContainer[]
                {
                    SerializableObjectContainer.Serialize(null, typeof(UdonBehaviour)), Value(symbol), Value(true), Value(false), Value("none")
                });
            var getter = Add(converted, "Get_Variable", entry.position + new Vector2(150, 160),
                new[] { string.Empty }, Array.Empty<string>(), new[] { Value(variable.uid) });
            var send = Add(converted, Send, entry.position + new Vector2(390, 0),
                new[] { getter.uid + "|0", string.Empty }, new[] { string.Empty },
                new[] { SerializableObjectContainer.Serialize(null, typeof(UdonBehaviour)), Value(EventName(open)) });
            var wiredEntry = new UdonNodeData(converted, entry.fullName)
            {
                fullName = entry.fullName, uid = entry.uid, position = entry.position,
                nodeUIDs = entry.nodeUIDs, nodeValues = entry.nodeValues, flowUIDs = new[] { send.uid }
            };
            wiredEntry.SetGraph(converted);
            converted.nodes[converted.nodes.FindIndex(node => node.uid == entry.uid)] = wiredEntry;

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(XeroxStrings.Get("door.convert"));
            Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[] { graph, caller }, XeroxStrings.Get("door.convert"));
            try
            {
                graph.graphData = converted;
                graph.RefreshProgram();
                var program = graph.SerializedProgramAsset?.RetrieveProgram();
                if (!string.IsNullOrEmpty(graph.AssemblyError) || program == null ||
                    !program.SymbolTable.HasExportedSymbol(symbol) || !program.EntryPoints.HasExportedSymbol("_interact"))
                    throw new InvalidOperationException(XeroxStrings.Get("door.compile"));
                var type = program.SymbolTable.GetSymbolType(symbol);
                bool bound = type == typeof(UdonBehaviour)
                    ? caller.publicVariables.TryAddVariable(new UdonVariable<UdonBehaviour>(symbol, target))
                    : type == typeof(IUdonEventReceiver) &&
                        caller.publicVariables.TryAddVariable(new UdonVariable<IUdonEventReceiver>(symbol, target));
                if (!bound) throw new InvalidOperationException(XeroxStrings.Get("door.bind"));
                caller.AssignProgramAndVariables(graph.SerializedProgramAsset, caller.publicVariables);
                EditorUtility.SetDirty(graph);
                EditorUtility.SetDirty(caller);
                EditorSceneManager.MarkSceneDirty(caller.gameObject.scene);
                Undo.CollapseUndoOperations(group);
                return symbol;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                graph.graphData = source;
                graph.RefreshProgram();
                throw;
            }
        }

        private static UdonNodeData Add(UdonGraphData graph, string name, Vector2 position, string[] dataWires,
            string[] flowWires, SerializableObjectContainer[] values)
        {
            var node = new UdonNodeData(graph, name)
            {
                fullName = name, uid = Guid.NewGuid().ToString(), position = position,
                nodeUIDs = dataWires.Select(wire => wire ?? string.Empty).ToArray(), flowUIDs = flowWires, nodeValues = values
            };
            node.SetGraph(graph);
            graph.nodes.Add(node);
            return node;
        }

        private static SerializableObjectContainer Value<T>(T value) => SerializableObjectContainer.Serialize(value, typeof(T));
        private static string EventName(bool open) => open ? "RequestOpen" : "RequestClose";
    }
}
