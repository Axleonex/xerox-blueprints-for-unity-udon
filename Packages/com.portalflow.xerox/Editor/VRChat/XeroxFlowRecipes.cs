using System;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;

namespace PortalFlow.Xerox.VRChat.Editor
{
    public static class XeroxFlowRecipes
    {
        public const string IdPrefix = "xerox.flow.";
        public enum Kind
        {
            DoOnce, DoN, FlipFlop, Gate, OrderedMultiGate, IntegerSwitch,
            LoopingMultiGate, RandomMultiGate, LoopingRandomMultiGate, StringSwitch,
            TokenTypeSwitch, InclusiveFor, ForEachInteger
        }

        public static Kind[] Kinds => (Kind[])Enum.GetValues(typeof(Kind));

        public static bool HasCount(Kind kind) => kind is Kind.DoN or Kind.OrderedMultiGate or Kind.LoopingMultiGate
            or Kind.RandomMultiGate or Kind.LoopingRandomMultiGate or Kind.IntegerSwitch or Kind.StringSwitch
            or Kind.TokenTypeSwitch;

        public static bool ValidCount(Kind kind, int count) =>
            kind == Kind.DoN ? count >= 0 : !HasCount(kind) || count >= 2 && count <= 8;

        public static string Preview(UdonGraphData graph, Kind kind)
        {
            string prefix = AllocatePrefix(graph, kind);
            var inputs = kind switch
            {
                Kind.Gate => "Enter, Open, Close, Toggle, Reset",
                Kind.IntegerSwitch or Kind.StringSwitch or Kind.TokenTypeSwitch => "Enter, Reset (set Input before Enter)",
                Kind.InclusiveFor => "Enter, Break, Reset (set First and Last before Enter)",
                Kind.ForEachInteger => "Enter, Break, Reset (set Items before Enter)",
                _ => "Enter, Reset"
            };
            return XeroxStrings.Get("finder.flowPreview", prefix, inputs);
        }

        public static string Insert(UdonGraph view, UdonGraphProgramAsset target, Kind kind, int count, Vector2 position)
        {
            if (!XeroxStockNodePlacement.SupportsEditing || !XeroxStockNodePlacement.IsEditable(view, target))
                throw new InvalidOperationException(XeroxStrings.Get("finder.uneditable"));

            var original = target.graphData;
            var staged = Build(original, kind, count, position, out string prefix);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            string label = XeroxStrings.Get("finder.insertRecipe");
            Undo.SetCurrentGroupName(label);
            Undo.RegisterCompleteObjectUndo(target, label);
            try
            {
                target.graphData = staged;
                target.RefreshProgram();
                var program = target.SerializedProgramAsset?.RetrieveProgram();
                if (!string.IsNullOrEmpty(target.AssemblyError) || program == null ||
                    !program.EntryPoints.HasExportedSymbol(prefix + "Enter"))
                    throw new InvalidOperationException(XeroxStrings.Get("finder.recipeCompile", target.AssemblyError ?? ""));

                EditorUtility.SetDirty(target);
                view.Reload();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return prefix;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                target.graphData = original;
                target.RefreshProgram();
                view.Reload();
                throw;
            }
        }

        public static UdonGraphData Build(UdonGraphData source, Kind kind, int count, Vector2 position, out string prefix)
        {
            if (!Enum.IsDefined(typeof(Kind), kind) || !ValidCount(kind, count))
                throw new ArgumentOutOfRangeException(nameof(count));
            var graph = new UdonGraphData(source) { updateOrder = source.updateOrder };
            prefix = AllocatePrefix(source, kind);
            new Builder(graph, prefix, position).Build(kind, count);
            return graph;
        }

        private static string AllocatePrefix(UdonGraphData graph, Kind kind)
        {
            var used = graph.nodes.Select(node =>
                node.fullName.StartsWith("Variable_", StringComparison.Ordinal)
                    ? node.nodeValues.ElementAtOrDefault(1)?.Deserialize() as string
                    : node.fullName == "Event_Custom" ? node.nodeValues.ElementAtOrDefault(0)?.Deserialize() as string : null)
                .Where(name => name != null).ToArray();
            for (int number = 1; ; number++)
            {
                string prefix = "Xerox" + kind + number + "_";
                if (!used.Any(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                    return prefix;
            }
        }

        private sealed class Builder
        {
            private const string Equal = "SystemInt32.__op_Equality__SystemInt32_SystemInt32__SystemBoolean";
            private const string Less = "SystemInt32.__op_LessThan__SystemInt32_SystemInt32__SystemBoolean";
            private const string Plus = "SystemInt32.__op_Addition__SystemInt32_SystemInt32__SystemInt32";
            private const string Subtract = "SystemInt32.__op_Subtraction__SystemInt32_SystemInt32__SystemInt32";
            private const string LessOrEqual = "SystemInt32.__op_LessThanOrEqual__SystemInt32_SystemInt32__SystemBoolean";
            private const string StringEqual = "SystemString.__op_Equality__SystemString_SystemString__SystemBoolean";
            private const string ObjectEqual = "SystemObject.__Equals__SystemObject_SystemObject__SystemBoolean";
            private const string RandomRange = "UnityEngineRandom.__Range__SystemInt32_SystemInt32__SystemInt32";
            private readonly UdonGraphData graph;
            private readonly string prefix;
            private readonly Vector2 position;
            private int offset;
            private UdonNodeData state, result;

            public Builder(UdonGraphData graph, string prefix, Vector2 position)
            {
                this.graph = graph;
                this.prefix = prefix;
                this.position = position;
            }

            public void Build(Kind kind, int count)
            {
                state = Variable("State", 0, false);
                result = Variable("LastOutput", -1, true);
                var reset = Set(state, Constant(0), Set(result, Constant(-1), null));

                UdonNodeData enter;
                switch (kind)
                {
                    case Kind.DoOnce:
                    case Kind.DoN:
                        var limit = Constant(kind == Kind.DoOnce ? 1 : count);
                        enter = Branch(Op(Less, Get(state), limit),
                            Set(state, Op(Plus, Get(state), Constant(1)), Output(0)), null);
                        break;
                    case Kind.FlipFlop:
                        enter = Branch(Op(Equal, Get(state), Constant(0)),
                            Set(state, Constant(1), Output(0)), Set(state, Constant(0), Output(1)));
                        break;
                    case Kind.Gate:
                        Entry("Open", Set(state, Constant(1), null));
                        Entry("Close", Set(state, Constant(0), null));
                        Entry("Toggle", Branch(Op(Equal, Get(state), Constant(0)),
                            Set(state, Constant(1), null), Set(state, Constant(0), null)));
                        enter = Branch(Op(Equal, Get(state), Constant(1)), Output(0), null);
                        break;
                    case Kind.OrderedMultiGate:
                    case Kind.LoopingMultiGate:
                        enter = null;
                        for (int i = count - 1; i >= 0; i--)
                        {
                            int next = kind == Kind.LoopingMultiGate ? (i + 1) % count : i + 1;
                            enter = Branch(Op(Equal, Get(state), Constant(i)),
                                Set(state, Constant(next), Output(i)), enter);
                        }
                        break;
                    case Kind.RandomMultiGate:
                    case Kind.LoopingRandomMultiGate:
                        enter = RandomGate(count, kind == Kind.LoopingRandomMultiGate, ref reset);
                        break;
                    case Kind.IntegerSwitch:
                        var input = Variable("Input", 0, true);
                        enter = Output(count);
                        for (int i = count - 1; i >= 0; i--)
                            enter = Branch(Op(Equal, Get(input), Constant(i)), Output(i), enter);
                        break;
                    case Kind.StringSwitch:
                        enter = Switch(count, "SystemString", "", i => "Case " + i, StringEqual);
                        break;
                    case Kind.TokenTypeSwitch:
                        enter = Switch(count, "VRCSDK3DataTokenType", TokenType.Null,
                            i => (TokenType)i, ObjectEqual);
                        break;
                    case Kind.InclusiveFor:
                    case Kind.ForEachInteger:
                        enter = Loop(kind == Kind.ForEachInteger);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(kind));
                }
                Entry("Reset", reset);
                Entry("Enter", Set(result, Constant(-1), enter));
            }

            private UdonNodeData RandomGate(int count, bool loop, ref UdonNodeData reset)
            {
                var rank = Variable("Rank", 0, false);
                var scan = new UdonNodeData[count];
                var used = new UdonNodeData[count];
                for (int i = 0; i < count; i++)
                {
                    used[i] = Variable("Used" + i, 0, false);
                    var select = Set(rank, Constant(-1),
                        Set(used[i], Constant(1), Set(state, Op(Plus, Get(state), Constant(1)), Output(i))));
                    scan[i] = Branch(Op(Less, Constant(-1), Get(rank)),
                        Branch(Op(Equal, Get(used[i]), Constant(0)),
                            Branch(Op(Equal, Get(rank), Constant(0)), select,
                                Set(rank, Op(Subtract, Get(rank), Constant(1)), null)), null), null);
                }
                UdonNodeData ClearUsed() => Block(used.Select(slot => Set(slot, Constant(0), null)).ToArray());
                reset = Block(ClearUsed(), reset);
                var draw = Set(rank, Op(RandomRange, Constant(0), Op(Subtract, Constant(count), Get(state))), Block(scan));
                return loop
                    ? Block(Branch(Op(Equal, Get(state), Constant(count)),
                        Set(state, Constant(0), ClearUsed()), null), draw)
                    : Branch(Op(Less, Get(state), Constant(count)), draw, null);
            }

            private UdonNodeData Switch<T>(int count, string type, T initial, Func<int, T> caseValue, string comparison)
            {
                var input = Variable("Input", type, initial, true);
                var next = Output(count);
                for (int i = count - 1; i >= 0; i--)
                {
                    var match = Variable("Case" + i, type, caseValue(i), true);
                    next = Branch(Op(comparison, Get(input), Get(match), initial, initial), Output(i), next);
                }
                return next;
            }

            private UdonNodeData Loop(bool each)
            {
                var index = Variable("Index", 0, true);
                var running = Variable("Running", "SystemBoolean", false, false);
                var active = Get(running);
                var start = Add("Const_SystemBoolean", new string[1], Array.Empty<string>(), Value(true));
                var stop = Add("Const_SystemBoolean", new string[1], Array.Empty<string>(), Value(false));
                var completed = Output(1);
                var body = Output(0);
                Entry("Break", Set(running, stop, null));
                if (each)
                {
                    // The body can write to the exported Index. Keep traversal independent of it.
                    var cursor = Variable("Cursor", 0, false);
                    var items = Variable("Items", "SystemInt32Array", Array.Empty<int>(), true);
                    var snapshot = Variable("CurrentItems", "SystemInt32Array", Array.Empty<int>(), false);
                    var item = Variable("Item", 0, true);
                    var value = Op("SystemInt32Array.__Get__SystemInt32__SystemInt32", Get(snapshot), Get(cursor), Array.Empty<int>(), 0);
                    var length = Add("SystemInt32Array.__get_Length__SystemInt32", new[] { Wire(Get(snapshot)) },
                        Array.Empty<string>(), Value(Array.Empty<int>()));
                    var limit = Variable("Length", 0, false);
                    var advanceItem = Set(cursor, Op(Plus, Get(cursor), Constant(1)),
                        Branch(Op(Equal, Get(cursor), Get(limit)), Set(running, stop, null), null));
                    var iteration = Block(Set(index, Get(cursor), Set(item, value, body)), Branch(active, advanceItem, null));
                    var run = Branch(Op(Less, Constant(0), Get(limit)), While(active, iteration, null), null);
                    var isNull = Op(ObjectEqual, Get(snapshot), ConstantNull(), default(object), default(object));
                    return Set(running, start,
                        Set(cursor, Constant(0), Set(snapshot, Get(items),
                            Block(Branch(isNull, null, Set(limit, length, run)), Set(index, Get(cursor), completed)))));
                }

                var next = Set(index, Op(Plus, Get(index), Constant(1)), null);
                var first = Variable("First", 0, true);
                var last = Variable("Last", 0, true);
                var upper = Variable("UpperBound", 0, false);
                var advance = Branch(Op(Equal, Get(index), Get(upper)), Set(running, stop, null), next);
                var step = Block(body, Branch(active, advance, null));
                var bounded = Branch(Op(LessOrEqual, Get(index), Get(upper)), While(active, step, null), null);
                return Set(running, start, Set(index, Get(first), Set(upper, Get(last), Block(bounded, completed))));
            }

            private UdonNodeData Variable(string name, int initial, bool exported) =>
                Variable(name, "SystemInt32", initial, exported);
            private UdonNodeData Variable<T>(string name, string type, T initial, bool exported) =>
                Add("Variable_" + type, new string[5], Array.Empty<string>(),
                    Value(initial), Value(prefix + name), Value(exported), Value(false), Value("none"));
            private UdonNodeData Constant(int value) =>
                Add("Const_SystemInt32", new string[1], Array.Empty<string>(), Value(value));
            private UdonNodeData Get(UdonNodeData variable) =>
                Add("Get_Variable", new string[1], Array.Empty<string>(), Value(variable.uid));
            private UdonNodeData Set(UdonNodeData variable, UdonNodeData value, UdonNodeData next) =>
                Add("Set_Variable", new[] { "", Wire(value), "" }, new[] { Flow(next) },
                    Value(variable.uid), Value(0), Value(false));
            private UdonNodeData Op(string id, UdonNodeData first, UdonNodeData second) =>
                Op(id, first, second, 0, 0);
            private UdonNodeData Op<T1, T2>(string id, UdonNodeData first, UdonNodeData second, T1 firstDefault, T2 secondDefault) =>
                Add(id, new[] { Wire(first), Wire(second) }, Array.Empty<string>(), Value(firstDefault), Value(secondDefault));
            private UdonNodeData ConstantNull() => Add("Const_Null", Array.Empty<string>(), Array.Empty<string>());
            private UdonNodeData Block(params UdonNodeData[] steps) =>
                Add("Block", Array.Empty<string>(), steps.Select(Flow).ToArray());
            private UdonNodeData While(UdonNodeData condition, UdonNodeData body, UdonNodeData exit) =>
                Add("While", new[] { Wire(condition) }, new[] { Flow(body), Flow(exit) }, Value(false));
            private UdonNodeData Branch(UdonNodeData condition, UdonNodeData yes, UdonNodeData no) =>
                Add("Branch", new[] { Wire(condition) }, new[] { Flow(yes), Flow(no) }, Value(false));
            private UdonNodeData Output(int index) =>
                Set(result, Constant(index), Add("Block", Array.Empty<string>(), Array.Empty<string>()));
            private void Entry(string name, UdonNodeData first) =>
                Add("Event_Custom", new string[2], new[] { Flow(first) }, Value(prefix + name), Value(0));

            private UdonNodeData Add(string id, string[] inputs, string[] flows, params SerializableObjectContainer[] values)
            {
                UdonEditorManager.Instance.GetNodeDefinition(id);
                var node = new UdonNodeData(graph, id)
                {
                    fullName = id,
                    uid = Guid.NewGuid().ToString(),
                    position = position + new Vector2((offset % 5) * 280, (offset++ / 5) * 155),
                    nodeUIDs = inputs.Select(wire => wire ?? "").ToArray(),
                    flowUIDs = flows,
                    nodeValues = values
                };
                node.SetGraph(graph);
                graph.nodes.Add(node);
                return node;
            }

            private static string Wire(UdonNodeData node) => node.uid + "|0";
            private static string Flow(UdonNodeData node) => node?.uid ?? "";
            private static SerializableObjectContainer Value<T>(T value) => SerializableObjectContainer.Serialize(value, typeof(T));
        }
    }
}
