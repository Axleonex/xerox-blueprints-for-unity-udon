using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PortalFlow.Xerox.Story.Editor
{
    [Serializable]
    public sealed class StoryProgram
    {
        public const int Schema = 1;
        public string StoryId, ContentHash;
        public int Start;
        public string[] Ids, Scenes, Text, Speakers, Assets;
        public int[] Ops, Next, A, B, C;
        public float[] Numbers;
        public string[] VariableNames, VariableScenes, VariableDefaults;
        public int[] VariableTypes;
        public int[] ConditionOps, ConditionArgs;
        public string[] ConditionStrings;
        public int[] OptionTargets, OptionConditions;
        public string[] OptionLabels;
        public string[] SpriteKeys, AudioKeys;
        public Sprite[] Sprites;
        public AudioClip[] AudioClips;
    }

    public static class StoryCompiler
    {
        public static StoryProgram Compile(StoryAsset story)
        {
            if (story == null) throw new ArgumentNullException(nameof(story));
            return new Compilation(story).Build();
        }

        private sealed class Compilation
        {
            private readonly StoryAsset story;
            private readonly StoryNode[] nodes;
            private readonly StoryVariable[] variables;
            private readonly Dictionary<string, int> addresses = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly Dictionary<(string Scene, string Name), int> variableSlots =
                new Dictionary<(string Scene, string Name), int>();
            private readonly List<int> conditionOps = new List<int>();
            private readonly List<int> conditionArgs = new List<int>();
            private readonly List<string> conditionStrings = new List<string>();
            private readonly List<int> optionTargets = new List<int>();
            private readonly List<int> optionConditions = new List<int>();
            private readonly List<string> optionLabels = new List<string>();
            private readonly SortedDictionary<string, Sprite> sprites = new SortedDictionary<string, Sprite>(StringComparer.Ordinal);
            private readonly SortedDictionary<string, AudioClip> audio = new SortedDictionary<string, AudioClip>(StringComparer.Ordinal);

            public Compilation(StoryAsset story)
            {
                this.story = story;
                if (string.IsNullOrWhiteSpace(story.StoryId))
                    throw new InvalidOperationException("The story has no stable ID.");
                if (story.Nodes == null || story.Nodes.Count == 0 || story.Nodes.Count > 4096 ||
                    story.Nodes.Any(node => node == null))
                    throw new InvalidOperationException("A story needs 1 to 4096 valid nodes.");
                if (story.Variables == null || story.Variables.Count > 128 ||
                    story.Variables.Any(variable => variable == null))
                    throw new InvalidOperationException("A story can have at most 128 valid variables.");

                nodes = story.Nodes.OrderBy(Scene, StringComparer.Ordinal).ThenBy(node => node.Id, StringComparer.Ordinal).ToArray();
                variables = story.Variables.OrderBy(variable => variable.Scene ?? "", StringComparer.Ordinal)
                    .ThenBy(variable => variable.Name, StringComparer.Ordinal).ToArray();
                IndexNodes();
                IndexVariables();
            }

            public StoryProgram Build()
            {
                if (string.IsNullOrEmpty(story.Entry) || !addresses.TryGetValue(story.Entry, out int start) ||
                    nodes[start].Op != StoryOp.Start)
                    throw new InvalidOperationException("Connect the story entry to a Start node.");

                int count = nodes.Length;
                string assetPath = AssetDatabase.GetAssetPath(story);
                string assetId = string.IsNullOrEmpty(assetPath) ? "" : AssetDatabase.AssetPathToGUID(assetPath);
                var program = new StoryProgram
                {
                    StoryId = string.IsNullOrEmpty(assetId) ? story.StoryId : assetId,
                    Start = start,
                    Ids = nodes.Select(node => node.Id).ToArray(),
                    Scenes = nodes.Select(Scene).ToArray(),
                    Ops = new int[count],
                    Next = new int[count],
                    A = new int[count],
                    B = new int[count],
                    C = new int[count],
                    Numbers = new float[count],
                    Text = new string[count],
                    Speakers = new string[count],
                    Assets = new string[count],
                    VariableNames = variables.Select(variable => variable.Name).ToArray(),
                    VariableScenes = variables.Select(variable => variable.Scene ?? "").ToArray(),
                    VariableTypes = variables.Select(variable => (int)variable.Type).ToArray(),
                    VariableDefaults = variables.Select(NormalizeDefault).ToArray()
                };

                for (int pc = 0; pc < count; pc++)
                    Lower(program, pc, nodes[pc]);

                program.ConditionOps = conditionOps.ToArray();
                program.ConditionArgs = conditionArgs.ToArray();
                program.ConditionStrings = conditionStrings.ToArray();
                program.OptionTargets = optionTargets.ToArray();
                program.OptionConditions = optionConditions.ToArray();
                program.OptionLabels = optionLabels.ToArray();
                program.SpriteKeys = sprites.Keys.ToArray();
                program.AudioKeys = audio.Keys.ToArray();
                // Unity object instance IDs are process-local. Hash the bytecode and stable asset
                // GUID/file-ID pairs before attaching any Unity object references to the program.
                var fingerprint = new StringBuilder(JsonUtility.ToJson(program)).Append('\n');
                foreach (var asset in sprites.Values) fingerprint.Append(AssetIdentity(asset)).Append('\n');
                foreach (var asset in audio.Values) fingerprint.Append(AssetIdentity(asset)).Append('\n');
                using (var sha = SHA256.Create())
                    program.ContentHash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(fingerprint.ToString())))
                        .Replace("-", "").ToLowerInvariant();
                program.Sprites = sprites.Values.ToArray();
                program.AudioClips = audio.Values.ToArray();
                return program;
            }

            private void IndexNodes()
            {
                var starts = new HashSet<string>(StringComparer.Ordinal);
                var labels = new HashSet<(string Scene, string Name)>();
                for (int pc = 0; pc < nodes.Length; pc++)
                {
                    StoryNode node = nodes[pc];
                    if (string.IsNullOrWhiteSpace(node.Id) || !addresses.TryAdd(node.Id, pc))
                        throw NodeError(node, "Each node needs a unique ID.");
                    if (!Enum.IsDefined(typeof(StoryOp), node.Op))
                        throw NodeError(node, "The node operation is unsupported.");
                    if (node.Op == StoryOp.Start && !starts.Add(Scene(node)))
                        throw NodeError(node, "This scene already has a Start node.");
                    if (node.Op == StoryOp.Label &&
                        (string.IsNullOrWhiteSpace(node.Text) || !labels.Add((Scene(node), node.Text))))
                        throw NodeError(node, "Each label needs a unique name within its scene.");
                }
            }

            private void IndexVariables()
            {
                var scenes = new HashSet<string>(nodes.Select(Scene), StringComparer.Ordinal);
                for (int slot = 0; slot < variables.Length; slot++)
                {
                    StoryVariable variable = variables[slot];
                    string scene = variable.Scene ?? "";
                    if (!IsVariableName(variable.Name) || !Enum.IsDefined(typeof(StoryValueType), variable.Type))
                        throw new InvalidOperationException($"Invalid variable declaration '{variable.Name}'.");
                    if (scene.Length > 0 && !scenes.Contains(scene))
                        throw new InvalidOperationException($"Variable '{variable.Name}' refers to unknown scene '{scene}'.");
                    if (!variableSlots.TryAdd((scene, variable.Name), slot))
                        throw new InvalidOperationException($"Variable '{variable.Name}' is declared twice in the same scope.");
                }
            }

            private void Lower(StoryProgram program, int pc, StoryNode node)
            {
                program.Ops[pc] = (int)node.Op;
                program.Next[pc] = program.A[pc] = program.B[pc] = program.C[pc] = -1;
                program.Text[pc] = program.Speakers[pc] = program.Assets[pc] = "";

                switch (node.Op)
                {
                    case StoryOp.Choice:
                        LowerChoice(program, pc, node);
                        return;
                    case StoryOp.Branch:
                        program.A[pc] = Condition(node.Condition, node, false);
                        program.B[pc] = Link(node.Next, node, "True");
                        program.C[pc] = Link(node.Else, node, "False");
                        return;
                    case StoryOp.Jump:
                        program.A[pc] = Link(node.Target, node, "Jump target", true);
                        return;
                    case StoryOp.Return:
                    case StoryOp.End:
                        return;
                }

                program.Next[pc] = Link(node.Next, node, node.Op == StoryOp.Call ? "After return" : "Next");
                switch (node.Op)
                {
                    case StoryOp.Dialogue:
                        program.Text[pc] = node.Text ?? "";
                        program.Speakers[pc] = node.Speaker ?? "";
                        break;
                    case StoryOp.Wait:
                        program.Numbers[pc] = Number(node.Number, 0, 3600, node, "Duration");
                        break;
                    case StoryOp.Set:
                        LowerAssignment(program, pc, node);
                        break;
                    case StoryOp.Call:
                        program.A[pc] = Link(node.Target, node, "Call target", true);
                        break;
                    case StoryOp.Background:
                        program.Assets[pc] = StoreAsset(sprites, ":" + node.Id, node.Sprite, node);
                        program.A[pc] = node.Flag ? 1 : 0;
                        break;
                    case StoryOp.Show:
                    case StoryOp.Expression:
                        string character = Character(node);
                        string expression = node.Text ?? "";
                        StoreAsset(sprites, character + ":" + expression, node.Sprite, node);
                        program.Assets[pc] = character;
                        program.Text[pc] = expression;
                        if (node.Op == StoryOp.Show)
                        {
                            if (node.Slot < 0 || node.Slot > 2)
                                throw NodeError(node, "Choose a left, center, or right portrait slot.");
                            program.A[pc] = node.Slot;
                        }
                        break;
                    case StoryOp.Hide:
                        program.Assets[pc] = Character(node);
                        break;
                    case StoryOp.PlayMusic:
                    case StoryOp.PlaySound:
                        program.Assets[pc] = StoreAsset(audio, node.Id, node.Audio, node);
                        program.Numbers[pc] = Number(node.Volume, 0, 1, node, "Volume");
                        if (node.Op == StoryOp.PlayMusic) program.A[pc] = node.Flag ? 1 : 0;
                        else program.B[pc] = node.Flag ? 1 : 0;
                        break;
                    case StoryOp.Signal:
                        if (string.IsNullOrWhiteSpace(node.Text) || node.Text.Any(char.IsWhiteSpace))
                            throw NodeError(node, "Enter a Udon custom event name without whitespace.");
                        program.Text[pc] = node.Text;
                        break;
                }
            }

            private void LowerChoice(StoryProgram program, int pc, StoryNode node)
            {
                if (node.Choices == null || node.Choices.Count < 1 || node.Choices.Count > 8)
                    throw NodeError(node, "A choice needs one to eight options.");
                program.Text[pc] = node.Text ?? "";
                program.A[pc] = optionTargets.Count;
                program.B[pc] = node.Choices.Count;
                for (int i = 0; i < node.Choices.Count; i++)
                {
                    StoryChoice option = node.Choices[i];
                    if (option == null || string.IsNullOrWhiteSpace(option.Label))
                        throw NodeError(node, $"Choice {i + 1} needs a label.");
                    optionTargets.Add(Link(option.Target, node, $"Choice {i + 1}"));
                    optionConditions.Add(Condition(option.Condition, node, true));
                    optionLabels.Add(option.Label);
                }
            }

            private void LowerAssignment(StoryProgram program, int pc, StoryNode node)
            {
                if (!TryVariable(node.Variable, Scene(node), out int slot))
                    throw NodeError(node, $"Variable '{node.Variable}' is outside the current scope.");
                StoryValueType type = variables[slot].Type;
                int operation = (node.Operation ?? "set").Trim().ToLowerInvariant() switch
                {
                    "set" => 0,
                    "assign" => 0,
                    "add" => 1,
                    "subtract" => 2,
                    "toggle" => 3,
                    _ => -1
                };
                if (operation < 0 || ((operation == 1 || operation == 2) && type != StoryValueType.Int) ||
                    (operation == 3 && type != StoryValueType.Bool))
                    throw NodeError(node, $"Operation '{node.Operation}' cannot be applied to {type}.");
                program.A[pc] = slot;
                program.B[pc] = operation;
                program.Text[pc] = operation == 3 ? "false" : Normalize(type, node.Text ?? "", $"node '{node.Id}'");
            }

            private int Condition(string expression, StoryNode node, bool optional)
            {
                if (string.IsNullOrWhiteSpace(expression))
                {
                    if (optional) return -1;
                    throw NodeError(node, "A branch needs a Boolean condition.");
                }
                string scene = Scene(node);
                var parsed = new ConditionParser().Parse(expression, new Scope(this, scene), GrammarVersion.V1);
                if (!parsed.Success)
                    throw NodeError(node, "Invalid condition: " + string.Join(", ",
                        parsed.Diagnostics.Select(diagnostic => $"{diagnostic.Kind} at character {diagnostic.SourceOffset + 1}")));
                ConditionAst root = parsed.Ast;
                while (root is Parenthesis parentheses) root = parentheses.Inner;
                if (root is LiteralInt || root is LiteralString ||
                    (root is VariableRef variable && variables[VariableSlot(variable.VariableName, scene)].Type != StoryValueType.Bool))
                    throw NodeError(node, "The condition must produce a Boolean value.");

                int start = conditionOps.Count;
                Emit(parsed.Ast, scene);
                AddCondition(99);
                return start;
            }

            private void Emit(ConditionAst ast, string scene)
            {
                switch (ast)
                {
                    case LiteralBool literal: AddCondition(0, literal.Value ? 1 : 0); return;
                    case LiteralInt literal: AddCondition(1, literal.Value); return;
                    case LiteralString literal: AddCondition(2, value: literal.Value); return;
                    case VariableRef variable: AddCondition(3, VariableSlot(variable.VariableName, scene)); return;
                    case Parenthesis parentheses: Emit(parentheses.Inner, scene); return;
                    case BooleanUnary unary:
                        Emit(unary.Operand, scene);
                        AddCondition(4);
                        return;
                    case Comparison comparison:
                        Emit(comparison.Left, scene);
                        Emit(comparison.Right, scene);
                        AddCondition(10 + (int)comparison.Op);
                        return;
                    case BooleanBinary binary:
                        Emit(binary.Left, scene);
                        int branch = AddCondition(binary.Op == BooleanBinaryOp.And ? 20 : 21);
                        Emit(binary.Right, scene);
                        conditionArgs[branch] = conditionOps.Count;
                        return;
                    default: throw new InvalidOperationException("The condition syntax tree contains an unknown operation.");
                }
            }

            private int AddCondition(int operation, int argument = 0, string value = "")
            {
                int pc = conditionOps.Count;
                conditionOps.Add(operation);
                conditionArgs.Add(argument);
                conditionStrings.Add(value);
                return pc;
            }

            private int VariableSlot(string name, string scene)
            {
                if (!TryVariable(name, scene, out int index))
                    throw new InvalidOperationException($"Variable '{name}' is outside scene '{scene}'.");
                return index;
            }

            private bool TryVariable(string name, string scene, out int index)
            {
                string key = name ?? "";
                return variableSlots.TryGetValue((scene, key), out index) ||
                    variableSlots.TryGetValue(("", key), out index);
            }

            private int Link(string id, StoryNode source, string output, bool mayCrossScenes = false)
            {
                if (string.IsNullOrEmpty(id) || !addresses.TryGetValue(id, out int pc))
                    throw NodeError(source, $"Connect {output} to an existing node.");
                if (!mayCrossScenes && !string.Equals(Scene(source), Scene(nodes[pc]), StringComparison.Ordinal))
                    throw NodeError(source, $"Use Jump or Call to connect {output} to another scene.");
                return pc;
            }

            private sealed class Scope : IConditionScopeIndex
            {
                private readonly Compilation owner;
                private readonly string scene;

                public Scope(Compilation owner, string scene)
                {
                    this.owner = owner;
                    this.scene = scene;
                }

                public bool TryGetVariable(string name, out ConditionVariableType type)
                {
                    bool found = owner.TryVariable(name, scene, out int slot);
                    type = found ? (ConditionVariableType)owner.variables[slot].Type : default;
                    return found;
                }
            }

            private static string Scene(StoryNode node) => string.IsNullOrWhiteSpace(node.Scene) ? "main" : node.Scene;

            private static bool IsVariableName(string name) =>
                !string.IsNullOrEmpty(name) && name != "true" && name != "false" &&
                (char.IsLetter(name[0]) || name[0] == '_') &&
                name.All(character => char.IsLetterOrDigit(character) || character == '_');

            private static string NormalizeDefault(StoryVariable variable)
            {
                string value = variable.Default ?? "";
                if (value.Length == 0 && variable.Type == StoryValueType.Bool) value = "false";
                if (value.Length == 0 && variable.Type == StoryValueType.Int) value = "0";
                return Normalize(variable.Type, value, $"variable '{variable.Name}'");
            }

            private static string Normalize(StoryValueType type, string value, string source)
            {
                if (type == StoryValueType.String) return value;
                if (type == StoryValueType.Bool && bool.TryParse(value, out bool flag)) return flag ? "true" : "false";
                if (type == StoryValueType.Int &&
                    int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int integer))
                    return integer.ToString(CultureInfo.InvariantCulture);
                throw new InvalidOperationException($"Invalid {type} value for {source}.");
            }

            private static float Number(float value, float minimum, float maximum, StoryNode node, string field)
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value < minimum || value > maximum)
                    throw NodeError(node, $"{field} must be between {minimum} and {maximum}.");
                return value;
            }

            private static string Character(StoryNode node)
            {
                if (string.IsNullOrWhiteSpace(node.Character) || node.Character.Contains(":"))
                    throw NodeError(node, "Enter a character key without colons.");
                return node.Character;
            }

            private static string StoreAsset<T>(IDictionary<string, T> map, string key, T asset, StoryNode node)
                where T : UnityEngine.Object
            {
                if (asset == null) throw NodeError(node, "Assign a media asset.");
                if (map.TryGetValue(key, out T previous) && previous != asset)
                    throw NodeError(node, $"The media key '{key}' refers to two different assets.");
                map[key] = asset;
                return key;
            }

            private static string AssetIdentity(UnityEngine.Object asset)
            {
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long fileId) &&
                    !string.IsNullOrEmpty(guid))
                    return guid + "#" + fileId.ToString(CultureInfo.InvariantCulture);
                throw new InvalidOperationException($"Save media asset '{asset.name}' in the Unity project before baking.");
            }

            private static InvalidOperationException NodeError(StoryNode node, string detail) =>
                new InvalidOperationException($"{node.Op} [{Scene(node)}/{node.Id}]: {detail}");
        }
    }
}

