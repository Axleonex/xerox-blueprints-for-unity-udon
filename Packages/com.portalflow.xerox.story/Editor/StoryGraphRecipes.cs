using System;
using System.Linq;
using PortalFlow.Xerox.Editor;
using PortalFlow.Xerox.VRChat.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;
using static PortalFlow.Xerox.Story.Editor.StoryUdonCaller;

namespace PortalFlow.Xerox.Story.Editor
{
    public static class StoryGraphRecipes
    {
        public const string IdPrefix = "xerox.story.";
        private const string SetProgramVariable =
            "VRCUdonCommonInterfacesIUdonEventReceiver.__SetProgramVariable__SystemString_SystemObject__SystemVoid";
        private const string ReceiverVariable = "Variable_VRCUdonCommonInterfacesIUdonEventReceiver";
        private static StoryAsset story;
        private static UdonGraphProgramAsset activeGraph;
        private static string selectedId;
        private static string insertedReceiver;
        private static string error;

        [InitializeOnLoadMethod]
        private static void Register()
        {
            foreach (StoryOp op in Enum.GetValues(typeof(StoryOp)))
            {
                string title = "Story Pack " + ObjectNames.NicifyVariableName(op.ToString());
                string id = IdPrefix + op;
                var help = new XeroxNodeHelp
                {
                    id = id,
                    title = title,
                    aliases = "story narrative renpy npc",
                    summary = op switch
                    {
                        StoryOp.Dialogue => "Show an authored dialogue line on a Story Player.",
                        StoryOp.Choice => "Show a player's choices and continue along the selected story path.",
                        StoryOp.Branch => "Evaluate a story condition and follow the matching story path.",
                        _ => "Enter an authored Story Pack node from this Udon Graph."
                    },
                    example = "Choose a story node, insert it, then wire your event into the new Is Valid node.",
                    sync = "The target Story Player runs this entry locally."
                };
                var entry = new XeroxNodeEntry(id, title, "Story Pack", Array.Empty<XeroxNodePin>(), help, false);
                XeroxNodeFinderWindow.RegisterPackageWorkflow(entry, (view, asset) => Draw(view, asset, op));
            }
        }

        private static void Draw(UdonGraph view, UdonGraphProgramAsset asset, StoryOp op)
        {
            var nextStory = (StoryAsset)EditorGUILayout.ObjectField("Story asset", story, typeof(StoryAsset), false);
            if (story != nextStory || activeGraph != asset)
            {
                story = nextStory;
                activeGraph = asset;
                selectedId = null;
                insertedReceiver = error = null;
            }
            if (story == null) return;
            var nodes = story.Nodes.Where(node => node != null && node.Op == op).ToArray();
            if (nodes.Length == 0)
            {
                EditorGUILayout.HelpBox("This story has no " + ObjectNames.NicifyVariableName(op.ToString()) + " node.",
                    MessageType.Info);
                return;
            }

            int index = Mathf.Max(0, Array.FindIndex(nodes, node => node.Id == selectedId));
            int nextIndex = EditorGUILayout.Popup("Story node", index, nodes.Select(NodeLabel).ToArray());
            var selected = nodes[nextIndex];
            if (selected.Id != selectedId) insertedReceiver = error = null;
            selectedId = selected.Id;
            if (op == StoryOp.Dialogue || op == StoryOp.Choice)
                EditorGUILayout.LabelField(selected.Text, EditorStyles.wordWrappedLabel);
            if (op == StoryOp.Branch)
                EditorGUILayout.LabelField(selected.Condition, EditorStyles.wordWrappedLabel);

            bool editable = XeroxStockNodePlacement.SupportsEditing && XeroxStockNodePlacement.IsEditable(view, asset);
            using (new EditorGUI.DisabledScope(!editable))
            {
                if (GUILayout.Button("Insert Story Node"))
                {
                    try
                    {
                        var position = view.contentViewContainer.WorldToLocal(view.worldBound.center);
                        insertedReceiver = Insert(view, asset, story, selected.Id, position);
                        error = null;
                        view.Focus();
                    }
                    catch (InvalidOperationException failure)
                    {
                        error = failure.Message;
                        insertedReceiver = null;
                    }
                }
            }
            if (!editable)
                EditorGUILayout.HelpBox("Open an editable Udon Graph asset in the supported Worlds SDK to insert this recipe.",
                    MessageType.Info);
            if (!string.IsNullOrEmpty(error))
                EditorGUILayout.HelpBox(error, MessageType.Error);
            if (!string.IsNullOrEmpty(insertedReceiver))
                EditorGUILayout.HelpBox("Connect your event to Is Valid. In the caller's Inspector, assign the baked Story Player's Udon Behaviour to " +
                    insertedReceiver + ".", MessageType.Info);
        }

        private static string NodeLabel(StoryNode node)
        {
            string detail = node.Op == StoryOp.Branch ? node.Condition : node.Text;
            detail = (detail ?? "").Trim().Replace('\n', ' ').Replace('\r', ' ');
            if (detail.Length > 65) detail = detail.Substring(0, 62) + "...";
            return node.Scene + " / " + (string.IsNullOrEmpty(detail) ? node.Id : detail + " (" + node.Id + ")");
        }

        public static string Insert(UdonGraph view, UdonGraphProgramAsset asset, StoryAsset story, string nodeId, Vector2 position)
        {
            if (!XeroxStockNodePlacement.SupportsEditing || !XeroxStockNodePlacement.IsEditable(view, asset))
                throw new InvalidOperationException("Open an editable Udon Graph asset to insert a story recipe.");

            var before = asset.graphData;
            var recipe = Build(before, story, nodeId, position, out string receiver, out _);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            const string action = "Insert Xerox Story Node";
            Undo.SetCurrentGroupName(action);
            Undo.RegisterCompleteObjectUndo(asset, action);
            try
            {
                asset.graphData = recipe;
                asset.RefreshProgram();
                var compiled = asset.SerializedProgramAsset?.RetrieveProgram();
                if (compiled == null || !string.IsNullOrEmpty(asset.AssemblyError) ||
                    !compiled.SymbolTable.HasExportedSymbol(receiver))
                    throw new InvalidOperationException("The Udon Graph did not compile the story recipe. " + asset.AssemblyError);
                EditorUtility.SetDirty(asset);
                view.Reload();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return receiver;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                asset.graphData = before;
                asset.RefreshProgram();
                view.Reload();
                throw;
            }
        }

        public static UdonGraphData Build(UdonGraphData source, StoryAsset story, string nodeId, Vector2 position,
            out string receiver, out string entry)
        {
            var compiledStory = StoryCompiler.Compile(story);
            int index = Array.IndexOf(compiledStory.Ids, nodeId);
            if (index < 0) throw new InvalidOperationException("Choose a node in the saved story.");

            var graph = new UdonGraphData(source) { updateOrder = source.updateOrder };
            string prefix = "XeroxStory" + (StoryOp)compiledStory.Ops[index];
            var names = graph.nodes.Where(node => node.fullName.StartsWith("Variable_", StringComparison.Ordinal))
                .Select(node => node.nodeValues.ElementAtOrDefault(1)?.Deserialize() as string).ToArray();
            int suffix = 1;
            do receiver = prefix + suffix++ + "Player";
            while (names.Contains(receiver, StringComparer.OrdinalIgnoreCase));

            var none = Array.Empty<string>();
            var variable = Add(graph, ReceiverVariable, position + new Vector2(0, 310), new string[5], none,
                new[] { Value<IUdonEventReceiver>(null), Value(receiver), Value(true), Value(false), Value("none") });
            var get = Add(graph, "Get_Variable", position + new Vector2(0, 200), new[] { "" }, none,
                new[] { Value(variable.uid) });
            string target = get.uid + "|0";
            var address = Add(graph, "Const_SystemString", position + new Vector2(220, 220), new[] { "" }, none,
                new[] { Value(compiledStory.StoryId + "/" + nodeId) });
            var symbol = Add(graph, "Const_SystemString", position + new Vector2(220, 125), new[] { "" }, none,
                new[] { Value(nameof(StoryPlayer.GraphEntry)) });
            var send = Add(graph, SendNode, position + new Vector2(500, 0), new[] { target, "" }, new[] { "" },
                new[] { Value<IUdonEventReceiver>(null), Value(nameof(StoryPlayer.EnterGraphNode)) });
            var set = Add(graph, SetProgramVariable, position + new Vector2(245, 0),
                new[] { target, symbol.uid + "|0", address.uid + "|0" }, new[] { send.uid },
                new[] { Value<IUdonEventReceiver>(null), Value(""), Value<object>(null) });
            entry = Add(graph, "Is_Valid", position, new[] { target }, new[] { set.uid, "" },
                new[] { Value<object>(null) }).uid;
            return graph;
        }
    }
}
