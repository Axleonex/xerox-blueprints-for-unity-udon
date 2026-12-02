using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEngine;
using VRC.Udon.Editor;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;

namespace PortalFlow.Xerox.VRChat.Editor
{
    public static class XeroxStockNodePlacement
    {
        public static bool SupportsEditing =>
            Application.unityVersion == "2022.3.22f1" &&
            UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.vrchat.worlds/package.json")?.version == "3.10.6";

        public static bool IsEditable(UdonGraph graph, UdonGraphProgramAsset expected)
        {
            if (graph?.panel == null || expected == null || expected != graph.graphProgramAsset ||
                expected.GetType() != typeof(UdonGraphProgramAsset) || EditorApplication.isPlayingOrWillChangePlaymode)
                return false;

            string path = AssetDatabase.GetAssetPath(expected);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal))
                return false;

            var file = new FileInfo(path);
            return file.Exists && !file.IsReadOnly && AssetDatabase.IsOpenForEdit(expected);
        }

        private static readonly string[] ManagedReceiverMethods =
        {
            "__Equals__SystemObject__SystemBoolean", "__GetHashCode__SystemInt32",
            "__GetType__SystemType", "__ToString__SystemString",
        };

        public static bool CanPlaceWithManagedReceiver(string id) => ManagedReceiverType(id) != null;

        public static string PlaceWithManagedReceiver(UdonGraph graph, UdonGraphProgramAsset expected,
            string id, Vector2 position)
        {
            if (!SupportsEditing || !IsEditable(graph, expected))
                throw new InvalidOperationException(XeroxStrings.Get("finder.uneditable"));

            var type = ManagedReceiverType(id);
            var definition = UdonEditorManager.Instance.GetNodeDefinition(id);
            var entry = XeroxUdonNodeCatalog.Current.Exact(id);
            if (type == null || entry?.CanPlace != true || definition?.Inputs.Any() != true || definition.Inputs.First().type != type)
                throw new InvalidOperationException(XeroxStrings.Get("finder.unavailable"));

            var before = expected.graphData;
            var converted = new UdonGraphData(before) { updateOrder = before.updateOrder };
            string variableName = ReceiverVariableName(before, type.Name + "Receiver");
            var initialValue = SerializableObjectContainer.Serialize(Activator.CreateInstance(type), type);
            if (initialValue.Deserialize()?.GetType() != type)
                throw new InvalidOperationException(XeroxStrings.Get("finder.receiverUnavailable"));

            var variable = AddReceiverNode(converted, "Variable_UnityEngine" + type.Name,
                position - new Vector2(520f, 0), new string[5], initialValue, ReceiverValue(variableName),
                ReceiverValue(true), ReceiverValue(false), ReceiverValue("none"));
            var getter = AddReceiverNode(converted, "Get_Variable", position - new Vector2(260f, 0),
                new[] { string.Empty }, ReceiverValue(variable.uid));
            var wires = definition.Inputs.Select(_ => string.Empty).ToArray();
            wires[0] = getter.uid + "|0";
            var defaults = definition.Inputs.Select(input => SerializableObjectContainer.Serialize(null, input.type)).ToArray();
            AddReceiverNode(converted, id, position, wires, defaults);

            var label = XeroxStrings.Get("finder.placeWithReceiver");
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            Undo.RegisterCompleteObjectUndo(expected, label);
            try
            {
                expected.graphData = converted;
                expected.RefreshProgram();
                var program = expected.SerializedProgramAsset?.RetrieveProgram();
                if (!string.IsNullOrEmpty(expected.AssemblyError) || program == null ||
                    !program.SymbolTable.HasAddressForSymbol(variableName) ||
                    program.Heap.GetHeapVariable(program.SymbolTable.GetAddressFromSymbol(variableName))?.GetType() != type)
                    throw new InvalidOperationException(XeroxStrings.Get("finder.receiverUnavailable"));

                EditorUtility.SetDirty(expected);
                graph.Reload();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return variableName;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                expected.graphData = before;
                expected.RefreshProgram();
                graph.Reload();
                throw;
            }
        }

        private static Type ManagedReceiverType(string id)
        {
            if (ManagedReceiverMethods.Any(suffix => id == "UnityEngineTime." + suffix))
                return typeof(Time);
            if (ManagedReceiverMethods.Any(suffix => id == "UnityEngineGizmos." + suffix))
                return typeof(Gizmos);
            return null;
        }

        private static string ReceiverVariableName(UdonGraphData data, string prefix)
        {
            var names = new HashSet<string>(data.nodes.Where(node => node.fullName.StartsWith("Variable_", StringComparison.Ordinal))
                .Select(node => node.nodeValues.ElementAtOrDefault(1)?.Deserialize() as string), StringComparer.Ordinal);
            var name = prefix;
            for (int number = 2; names.Contains(name); number++)
                name = prefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return name;
        }

        private static UdonNodeData AddReceiverNode(UdonGraphData data, string id, Vector2 position,
            string[] inputs, params SerializableObjectContainer[] values)
        {
            var node = new UdonNodeData(data, id)
            {
                uid = Guid.NewGuid().ToString(),
                fullName = id,
                position = position,
                nodeUIDs = inputs.Select(value => value ?? string.Empty).ToArray(),
                flowUIDs = Array.Empty<string>(),
                nodeValues = values,
            };
            node.SetGraph(data);
            data.nodes.Add(node);
            return node;
        }

        private static SerializableObjectContainer ReceiverValue<T>(T value) =>
            SerializableObjectContainer.Serialize(value, typeof(T));

        public static UdonNode Place(UdonGraph graph, UdonGraphProgramAsset expected, string id,
            Vector2 position, XeroxNodePin source = null)
        {
            if (!SupportsEditing || !IsEditable(graph, expected))
                throw new InvalidOperationException(XeroxStrings.Get("finder.uneditable"));

            var entry = XeroxUdonNodeCatalog.Current.Exact(id);
            if (entry == null || !entry.CanPlace || graph.IsDuplicateEventNode(id))
                throw new InvalidOperationException(XeroxStrings.Get("finder.unavailable"));

            if (source != null && !System.Linq.Enumerable.Any(entry.Pins, pin => pin.Matches(source)))
                throw new InvalidOperationException(XeroxStrings.Get("finder.incompatible"));

            var definition = UdonEditorManager.Instance.GetNodeDefinition(id);

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            string label = XeroxStrings.Get("finder.place");
            Undo.SetCurrentGroupName(label);
            Undo.RegisterCompleteObjectUndo(expected, label);
            try
            {
                var node = graph.AddNodeFromSearch(definition, position);
                if (node == null)
                    throw new InvalidOperationException(XeroxStrings.Get("finder.unavailable"));

                graph.SaveGraphToDisk();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return node;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                graph.Reload();
                throw;
            }
        }
    }
}

