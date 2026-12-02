using System;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEngine;
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;

namespace PortalFlow.Xerox.VRChat.Editor
{
    public static class XeroxStockRecipeInsertion
    {
        private const string Variable = "Variable_SystemBoolean";
        private const string Event = "Event_Custom";
        private const string Delay = "VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomEventDelayedSeconds__SystemString_SystemSingle_VRCUdonCommonEnumsEventTiming__SystemVoid";

        public static string Preview(UdonGraphProgramAsset target)
        {
            var names = Names(target.graphData);
            return XeroxStrings.Get("finder.recipePreview", names.busy, names.start, names.reset);
        }

        public static string Insert(UdonGraph view, UdonGraphProgramAsset target,
            UdonGraphProgramAsset donor, float seconds, Vector2 position)
        {
            if (!XeroxStockNodePlacement.SupportsEditing || !XeroxStockNodePlacement.IsEditable(view, target) ||
                donor == null || donor == target || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0)
                throw new InvalidOperationException(XeroxStrings.Get("finder.recipeInvalid"));

            var source = target.graphData;
            var converted = new UdonGraphData(source) { updateOrder = source.updateOrder };
            var donorNodes = donor.graphData.nodes.ToArray();
            var variable = donorNodes.Single(node => node.fullName == Variable);
            var reset = donorNodes.Single(node => node.fullName == Event);
            var branch = donorNodes.Single(node => node.fullName == "Branch");
            if (donorNodes.Count(node => node.fullName == Delay) != 1 ||
                donorNodes.Any(node => UdonEditorManager.Instance.GetNodeDefinition(node.fullName) == null))
                throw new InvalidOperationException(XeroxStrings.Get("finder.recipeInvalid"));

            var mapping = donorNodes.ToDictionary(node => node.uid, node => Guid.NewGuid().ToString());
            var names = Names(source);
            string Link(string wire)
            {
                if (string.IsNullOrEmpty(wire)) return string.Empty;
                int separator = wire.IndexOf('|');
                string id = separator < 0 ? wire : wire.Substring(0, separator);
                if (!mapping.TryGetValue(id, out string fresh))
                    throw new InvalidOperationException(XeroxStrings.Get("finder.recipeInvalid"));
                return separator < 0 ? fresh : fresh + wire.Substring(separator);
            }

            foreach (var original in donorNodes)
            {
                var values = original.nodeValues.ToArray();
                if (original == variable)
                    values[1] = Value(names.busy);
                else if (original == reset)
                    values[0] = Value(names.reset);
                else if (original.fullName == "Get_Variable" || original.fullName == "Set_Variable")
                {
                    if (values[0]?.Deserialize() as string != variable.uid)
                        throw new InvalidOperationException(XeroxStrings.Get("finder.recipeInvalid"));
                    values[0] = Value(mapping[variable.uid]);
                }
                else if (original.fullName == Delay)
                {
                    values[1] = Value(names.reset);
                    values[2] = Value(seconds);
                }
                else if (original.fullName == "Const_SystemString" && values[0]?.Deserialize() is string message)
                {
                    values[0] = Value(message + " [" + names.start + "]");
                }

                Add(converted, original.fullName, mapping[original.uid], position + original.position,
                    original.nodeUIDs.Select(Link).ToArray(), original.flowUIDs.Select(Link).ToArray(), values);
            }

            var entryValues = reset.nodeValues.ToArray();
            entryValues[0] = Value(names.start);
            Add(converted, Event, Guid.NewGuid().ToString(), position + branch.position + new Vector2(-320, -35),
                reset.nodeUIDs.Select(Link).ToArray(), new[] { mapping[branch.uid] }, entryValues);

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            string label = XeroxStrings.Get("finder.insertRecipe");
            Undo.SetCurrentGroupName(label);
            Undo.RegisterCompleteObjectUndo(target, label);
            try
            {
                target.graphData = converted;
                target.RefreshProgram();
                var program = target.SerializedProgramAsset?.RetrieveProgram();
                if (!string.IsNullOrEmpty(target.AssemblyError) || program == null ||
                    !program.EntryPoints.HasExportedSymbol(names.start) ||
                    !program.EntryPoints.HasExportedSymbol(names.reset))
                    throw new InvalidOperationException(XeroxStrings.Get("finder.recipeCompile", target.AssemblyError ?? ""));

                EditorUtility.SetDirty(target);
                view.Reload();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return names.start;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                target.graphData = source;
                target.RefreshProgram();
                view.Reload();
                throw;
            }
        }

        private static (string busy, string start, string reset) Names(UdonGraphData source)
        {
            var variables = source.nodes.Where(node => node.fullName.StartsWith("Variable_", StringComparison.Ordinal))
                .Select(node => node.nodeValues.Length > 1 ? node.nodeValues[1]?.Deserialize() as string : null).ToHashSet();
            var events = source.nodes.Where(node => node.fullName == Event)
                .Select(node => node.nodeValues.Length > 0 ? node.nodeValues[0]?.Deserialize() as string : null).ToHashSet();

            for (int suffix = 1; ; suffix++)
            {
                string ending = suffix == 1 ? "" : "_" + suffix;
                var names = (busy: "xeroxCooldownBusy" + ending, start: "XeroxCooldownStart" + ending,
                    reset: "XeroxCooldownReset" + ending);
                if (!variables.Contains(names.busy) && !events.Contains(names.start) && !events.Contains(names.reset))
                    return names;
            }
        }

        private static void Add(UdonGraphData graph, string id, string uid, Vector2 position, string[] inputs,
            string[] flows, SerializableObjectContainer[] values)
        {
            var node = new UdonNodeData(graph, id)
            {
                fullName = id, uid = uid, position = position, nodeUIDs = inputs, flowUIDs = flows, nodeValues = values
            };
            node.SetGraph(graph);
            graph.nodes.Add(node);
        }

        private static SerializableObjectContainer Value<T>(T value) => SerializableObjectContainer.Serialize(value, typeof(T));
    }
}

