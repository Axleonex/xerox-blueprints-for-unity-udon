using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PortalFlow.Xerox.Story.Editor
{
    /// <summary>Reads the legacy on-disk graph contract without loading its authoring assemblies.</summary>
    public static class LegacyStoryImport
    {
        private static readonly Dictionary<string, StoryOp> Operations = new Dictionary<string, StoryOp>(StringComparer.Ordinal)
        {
            ["vn.start"] = StoryOp.Start,
            ["vn.background"] = StoryOp.Background, ["vn.set_background"] = StoryOp.Background,
            ["vn.show_character"] = StoryOp.Show, ["vn.hide_character"] = StoryOp.Hide,
            ["vn.change_expression"] = StoryOp.Expression, ["vn.wait"] = StoryOp.Wait,
            ["vn.dialogue_line"] = StoryOp.Dialogue, ["vn.narration"] = StoryOp.Dialogue,
            ["vn.choice"] = StoryOp.Choice, ["vn.if"] = StoryOp.Branch,
            ["vn.set_variable"] = StoryOp.Set, ["vn.jump"] = StoryOp.Jump,
            ["vn.call"] = StoryOp.Call, ["vn.return"] = StoryOp.Return, ["vn.label"] = StoryOp.Label,
            ["vn.play_music"] = StoryOp.PlayMusic, ["vn.stop_music"] = StoryOp.StopMusic,
            ["vn.play_sound"] = StoryOp.PlaySound, ["vn.end"] = StoryOp.End, ["vn.end_scene"] = StoryOp.End
        };

        private static readonly HashSet<string> Metadata = new HashSet<string>(StringComparer.Ordinal)
        {
            "vn.scene_header", "vn.dialogue_block", "vn.choice_option", "vn.variable_declaration", "vn.comment"
        };

        private static readonly Dictionary<StoryOp, string> PropertySchemas = new Dictionary<StoryOp, string>
        {
            [StoryOp.Start] = "sceneNameKey themeRef characterCastRef schemaRevision",
            [StoryOp.Dialogue] = "textKey text speaker speaker_ref expression voiceClipRef notes",
            [StoryOp.Choice] = "promptKey",
            [StoryOp.Branch] = "conditionExpr condition grammarVersion",
            [StoryOp.Set] = "variableRef variable_ref variableName operation op value",
            [StoryOp.Jump] = "targetSceneRef targetScene targetSceneGuid targetLabel target_label targetCommandId",
            [StoryOp.Call] = "targetSceneRef targetScene targetSceneGuid targetLabel target_label targetCommandId",
            [StoryOp.Return] = "",
            [StoryOp.Label] = "labelName name",
            [StoryOp.Background] = "backgroundRef background_ref transition durationMs clearCharacters",
            [StoryOp.Show] = "characterRef character_ref expression position slot transition layer",
            [StoryOp.Hide] = "characterRef character_ref transition",
            [StoryOp.Expression] = "characterRef character_ref expression transition",
            [StoryOp.PlayMusic] = "clipRef clip_ref audio_ref loop volume fadeInMs",
            [StoryOp.StopMusic] = "fadeOutMs",
            [StoryOp.PlaySound] = "clipRef clip_ref audio_ref volume waitForCompletion",
            [StoryOp.Wait] = "durationMs duration_seconds duration waitForClick",
            [StoryOp.End] = "endingType targetSceneRef targetScene targetSceneGuid targetLabel target_label targetCommandId"
        };

        private sealed class SourceScene
        {
            public string Id, Name;
            public readonly Dictionary<string, SourceNode> Nodes = new Dictionary<string, SourceNode>(StringComparer.Ordinal);
            public readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.Ordinal);
            public SourceNode Start;
        }

        private sealed class SourceNode
        {
            public string Id, ImportedId, Kind, Location;
            public JObject Properties;
            public Vector2 Position;
            public readonly List<(string Port, SourceNode Target)> Links = new List<(string, SourceNode)>();
        }

        public static string ReadGraphFile(string path)
        {
            var fullPath = Path.GetFullPath(path);
            string assetPath = FileUtil.GetProjectRelativePath(fullPath) ?? "";
            if (assetPath.StartsWith("Assets/", StringComparison.Ordinal) ||
                assetPath.StartsWith("Packages/", StringComparison.Ordinal))
            {
                Object legacy = AssetDatabase.LoadMainAssetAtPath(assetPath);
                if (legacy is ScriptableObject)
                {
                    using var serialized = new SerializedObject(legacy);
                    var value = serialized.FindProperty("GraphJson");
                    if (value?.propertyType == SerializedPropertyType.String && !string.IsNullOrWhiteSpace(value.stringValue))
                        return value.stringValue;
                }
            }

            string source = File.ReadAllText(fullPath).Trim();
            if (source.StartsWith("{", StringComparison.Ordinal)) return source;
            return ReadUnityGraphJson(source, fullPath);
        }

        // Unity writes multiline single-quoted scalars when long JSON crosses a YAML line.
        // This reads only the tagged GraphJson field and does not interpret arbitrary Unity YAML.
        private static string ReadUnityGraphJson(string source, string path)
        {
            var fields = Regex.Matches(source, @"(?m)^  GraphJson:[ \t]*(.*)\r?$");
            if (fields.Count != 1) throw Error(path, "Expected one GraphJson field or a raw VN graph JSON file.");
            var field = fields[0];
            string first = field.Groups[1].Value.Trim();
            string remainder = source.Substring(field.Index + field.Length).TrimStart('\r', '\n');
            var lines = remainder.Split('\n').TakeWhile(line =>
                string.IsNullOrWhiteSpace(line) || line.StartsWith("    ", StringComparison.Ordinal)).ToArray();
            if (first is "|" or "|-" or ">" or ">-")
            {
                int indent = lines.Where(line => !string.IsNullOrWhiteSpace(line))
                    .Select(line => line.TakeWhile(c => c == ' ').Count()).DefaultIfEmpty(0).Min();
                string separator = first[0] == '|' ? "\n" : " ";
                return string.Join(separator, lines.Select(line => line.Length < indent ? "" : line.Substring(indent).TrimEnd('\r')));
            }

            if (first.Length == 0 || (first[0] != '\'' && first[0] != '"'))
                throw Error(path, "Unsupported Unity GraphJson scalar format.");
            string folded = string.Join(" ", new[] { first }.Concat(lines.Select(line => line.Trim()))).TrimEnd();
            if (folded.Length < 2 || folded[folded.Length - 1] != folded[0])
                throw Error(path, "The Unity GraphJson scalar is incomplete.");
            return folded[0] == '\''
                ? folded.Substring(1, folded.Length - 2).Replace("''", "'")
                : JsonConvert.DeserializeObject<string>(folded);
        }

        public static StoryAsset Convert(IReadOnlyDictionary<string, string> graphs, string entryScene,
            string contentJson = null, string projectSettingsJson = null,
            IReadOnlyDictionary<string, string> sceneAliases = null)
        {
            if (graphs == null || graphs.Count == 0 || graphs.Count > 64 || string.IsNullOrWhiteSpace(entryScene))
                throw Error("Scenes", "Supply 1 to 64 graphs and an entry scene.");

            var scenes = graphs.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .ToDictionary(pair => pair.Key, pair => ReadScene(pair.Key, pair.Value), StringComparer.Ordinal);
            if (!scenes.TryGetValue(entryScene, out var entry))
                throw Error("Entry", $"No source scene has the ID '{entryScene}'.");

            var allNodes = scenes.Values.SelectMany(scene => scene.Nodes.Values).Where(node => Operations.ContainsKey(node.Kind)).ToArray();
            var repeated = new HashSet<string>(allNodes.GroupBy(node => node.Id, StringComparer.Ordinal)
                .Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var scene in scenes.Values)
            foreach (var node in scene.Nodes.Values.Where(node => Operations.ContainsKey(node.Kind)))
            {
                node.ImportedId = repeated.Contains(node.Id) ? scene.Id + ":" + node.Id : node.Id;
                if (!ids.Add(node.ImportedId)) throw Error(node.Location, $"The resulting ID '{node.ImportedId}' is ambiguous.");
            }

            JObject content = string.IsNullOrWhiteSpace(contentJson) ? new JObject() : ReadObject(contentJson, "Content strings");
            var story = ScriptableObject.CreateInstance<StoryAsset>();
            try
            {
                story.StoryId = entry.Id;
                story.Entry = entry.Start.ImportedId;
                WriteVariables(story, scenes.Values, projectSettingsJson);
                foreach (var scene in scenes.Values)
                foreach (var source in scene.Nodes.Values)
                {
                    if (!Operations.TryGetValue(source.Kind, out var operation)) continue;
                    var node = new StoryNode { Id = source.ImportedId, Scene = scene.Id, Position = source.Position, Op = operation };
                    WriteNode(node, source, scene, scenes, sceneAliases, content);
                    story.Nodes.Add(node);
                }

                StoryCompiler.Compile(story);
                return story;
            }
            catch
            {
                Object.DestroyImmediate(story);
                throw;
            }
        }

        private static SourceScene ReadScene(string id, string json)
        {
            if (string.IsNullOrWhiteSpace(id)) throw Error("Scenes", "A source scene ID is empty.");
            var root = ReadObject(json, id);
            var metadata = Field(root, "metadata") as JObject;
            if (StringField(root, "formatVersion") != "1" || StringField(metadata, "kind") != "vn-scene-v1")
                throw Error(id, "Expected a version 1 PortalFlow Visual Novel graph.");
            foreach (string field in new[] { "unresolvedNodes", "subgraphs", "portals" })
            {
                var children = Field(root, field);
                if (children != null && children.Type != JTokenType.Null && (!(children is JObject obj) || obj.HasValues))
                    throw Error(id, $"Resolve or replace '{field}' before importing.");
            }

            var scene = new SourceScene { Id = id, Name = StringField(metadata, "graphName") };
            foreach (var property in RequireObject(root, "resolvedNodes", id).Properties())
            {
                string location = id + "/" + property.Name;
                var raw = property.Value as JObject ?? throw Error(location, "Invalid source node.");
                string declared = StringField(raw, "nodeInstanceId", "instanceId");
                if (string.IsNullOrWhiteSpace(property.Name) || (!string.IsNullOrEmpty(declared) && declared != property.Name))
                    throw Error(location, "The stored node ID does not match its graph key.");
                string kind = StringField(raw, "nodeTypeId");
                if (kind == null || (!Operations.ContainsKey(kind) && !Metadata.Contains(kind)))
                    throw Error(location, $"Unknown node type '{kind}'.");
                var version = Field(raw, "schemaVersion") as JObject;
                if (version != null && (StringField(version, "major") != "1" || StringField(version, "minor") != "0"))
                    throw Error(location, "Unsupported node version.");
                var requirements = Field(Field(raw, "platformRequirements") as JObject, "requirements");
                if (requirements?.HasValues == true)
                    throw Error(location, "Platform-specific node requirements need manual migration.");
                var position = Field(raw, "position") as JObject;
                var props = Field(raw, "propertyBag", "properties");
                if (props != null && props.Type != JTokenType.Null && !(props is JObject))
                    throw Error(location, "The property bag must be an object.");
                var node = new SourceNode
                {
                    Id = property.Name, Kind = kind, Location = location,
                    Position = new Vector2(Float(StringField(position, "x"), 0, location), Float(StringField(position, "y"), 0, location)),
                    Properties = props as JObject ?? new JObject()
                };
                scene.Nodes.Add(node.Id, node);
                if (kind == "vn.start")
                {
                    if (scene.Start != null) throw Error(id, "A scene must have exactly one Start node.");
                    scene.Start = node;
                }
                if (kind == "vn.label")
                {
                    string label = Prop(node, "labelName", "name");
                    if (string.IsNullOrWhiteSpace(label) || !scene.Labels.TryAdd(label, node.Id))
                        throw Error(location, "Labels require a unique name in their scene.");
                }
            }
            if (scene.Start == null) throw Error(id, "This scene is missing its Start node.");
            foreach (var property in RequireObject(root, "wires", id).Properties())
            {
                string location = id + "/" + property.Name;
                var wire = property.Value as JObject ?? throw Error(location, "Invalid wire.");
                string from = StringField(wire, "sourceNodeInstanceId");
                string to = StringField(wire, "targetNodeInstanceId");
                string port = StringField(wire, "sourcePortId");
                if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || string.IsNullOrEmpty(port) ||
                    !scene.Nodes.TryGetValue(from, out var source) || !scene.Nodes.TryGetValue(to, out var target))
                    throw Error(location, "A flow wire references a missing node or port.");
                source.Links.Add((port, target));
            }
            return scene;
        }

        private static void WriteVariables(StoryAsset story, IEnumerable<SourceScene> scenes, string projectSettingsJson)
        {
            var keys = new HashSet<(string Scene, string Name)>();
            foreach (var scene in scenes)
            foreach (var node in scene.Nodes.Values.Where(node => node.Kind == "vn.variable_declaration"))
            {
                var variable = ReadVariable(Prop(node, "name"), Prop(node, "scope"), Prop(node, "type"),
                    Prop(node, "defaultValue"), scene.Id, node.Location);
                if (!keys.Add((variable.Scene, variable.Name)))
                    throw Error(node.Location, $"Duplicate variable '{variable.Name}'.");
                story.Variables.Add(variable);
            }
            if (string.IsNullOrWhiteSpace(projectSettingsJson)) return;

            var settings = ReadObject(projectSettingsJson, "Project variables");
            if (!(Field(settings, "variableDeclarations") is JArray declarations))
                throw Error("Project variables", "Expected a variableDeclarations array.");
            var projectKeys = new HashSet<(string Scope, string Name)>();
            foreach (var declaration in declarations)
            {
                if (!(declaration is JObject obj)) throw Error("Project variables", "Invalid variable declaration.");
                string name = StringField(obj, "name");
                string scope = StringField(obj, "scope");
                if (!projectKeys.Add((scope, name))) throw Error("Project variables", $"Duplicate variable '{name}'.");
                var scopes = scope == "Global" ? new[] { "" } : scenes.Select(scene => scene.Id);
                foreach (string scene in scopes)
                {
                    var variable = ReadVariable(name, scope, StringField(obj, "type"), StringField(obj, "defaultValue"), scene, "Project variables");
                    if (keys.Add((variable.Scene, variable.Name))) story.Variables.Add(variable);
                }
            }
        }

        private static StoryVariable ReadVariable(string name, string scope, string type, string value, string scene, string location)
        {
            if (string.IsNullOrWhiteSpace(name) || (scope != "Global" && scope != "SceneLocal") ||
                (type != "Bool" && type != "Int" && type != "String"))
                throw Error(location, "Variable name, scope, and type must be supported.");
            var kind = (StoryValueType)Enum.Parse(typeof(StoryValueType), type);
            return new StoryVariable
            {
                Name = name, Scene = scope == "Global" ? "" : scene, Type = kind,
                Default = string.IsNullOrEmpty(value) && kind != StoryValueType.String
                    ? (kind == StoryValueType.Bool ? "false" : "0") : value ?? ""
            };
        }

        private static void WriteNode(StoryNode node, SourceNode source, SourceScene scene,
            IReadOnlyDictionary<string, SourceScene> scenes, IReadOnlyDictionary<string, string> aliases, JObject content)
        {
            ValidateProperties(source, PropertySchemas[node.Op]);
            foreach (string property in new[] { "fadeInMs", "fadeOutMs", "layer" })
                if (Float(Prop(source, property), 0, source.Location) != 0) throw Error(source.Location, $"Unsupported {property}.");
            string transition = Prop(source, "transition");
            if (!string.IsNullOrEmpty(transition) && transition != "None" && transition != "Instant")
                throw Error(source.Location, $"Unsupported transition '{transition}'.");

            switch (node.Op)
            {
                case StoryOp.Start:
                    RejectConfigured(source, "themeRef", "characterCastRef");
                    break;
                case StoryOp.Dialogue:
                    RejectConfigured(source, "voiceClipRef", "expression");
                    node.Text = Localize(content, Prop(source, "textKey", "text"));
                    if (source.Kind != "vn.narration")
                        node.Speaker = Localize(content, ReadSpeaker(source));
                    break;
                case StoryOp.Choice:
                    node.Text = Localize(content, Prop(source, "promptKey"));
                    var options = source.Links.Select(link => (Index: OptionIndex(link.Port, source.Location), Option: link.Target))
                        .OrderBy(option => option.Index).ToArray();
                    if (options.Length == 0 || options.Select(option => option.Index).Distinct().Count() != options.Length)
                        throw Error(source.Location, "Choices require distinct numbered option wires.");
                    foreach (var option in options)
                    {
                        if (option.Option.Kind != "vn.choice_option")
                            throw Error(source.Location, "A choice output does not target a Choice Option node.");
                        ValidateProperties(option.Option, "labelKey label conditionExpr condition grammarVersion oneShot");
                        if (Flag(option.Option, "oneShot")) throw Error(option.Option.Location, "One-shot options need manual migration.");
                        CheckGrammar(option.Option);
                        node.Choices.Add(new StoryChoice
                        {
                            Label = Localize(content, Prop(option.Option, "labelKey", "label")),
                            Condition = Prop(option.Option, "conditionExpr", "condition") ?? "",
                            Target = Follow(SingleLink(option.Option), option.Option.Location)
                        });
                    }
                    return;
                case StoryOp.Branch:
                    CheckGrammar(source);
                    node.Condition = Prop(source, "conditionExpr", "condition") ?? "";
                    if (source.Links.Count != 2) throw Error(source.Location, "A branch must contain both True and False links.");
                    node.Next = Branch(source, "true");
                    node.Else = Branch(source, "false");
                    return;
                case StoryOp.Set:
                    node.Variable = Prop(source, "variableRef", "variable_ref", "variableName") ?? "";
                    node.Operation = (Prop(source, "operation", "op") ?? "set").ToLowerInvariant() switch
                    {
                        "assign" => "set",
                        "sub" => "subtract",
                        var op => op
                    };
                    node.Text = Prop(source, "value") ?? "";
                    break;
                case StoryOp.Jump:
                    RequireTerminal(source);
                    node.Target = Destination(source, scene, scenes, aliases);
                    return;
                case StoryOp.Call:
                    node.Target = Destination(source, scene, scenes, aliases);
                    break;
                case StoryOp.Return:
                    RequireTerminal(source);
                    return;
                case StoryOp.Label:
                    node.Text = Prop(source, "labelName", "name");
                    break;
                case StoryOp.Background:
                    if (Float(Prop(source, "durationMs"), 0, source.Location) != 0)
                        throw Error(source.Location, "Animated backgrounds need manual migration.");
                    node.Sprite = LoadMedia<Sprite>(Prop(source, "backgroundRef", "background_ref"), source.Location);
                    node.Flag = Flag(source, "clearCharacters");
                    break;
                case StoryOp.Show:
                case StoryOp.Hide:
                case StoryOp.Expression:
                    node.Character = MediaIdentity(Prop(source, "characterRef", "character_ref"), source.Location);
                    if (node.Op != StoryOp.Hide)
                    {
                        node.Text = Prop(source, "expression") ?? "";
                        node.Sprite = ReadExpression(node.Character, node.Text, source.Location);
                    }
                    if (node.Op == StoryOp.Show)
                    {
                        node.Slot = (Prop(source, "position", "slot") ?? "center").ToLowerInvariant() switch
                        {
                            "left" => 0, "center" => 1, "centre" => 1, "right" => 2,
                            var slot => throw Error(source.Location, $"Unsupported portrait slot '{slot}'.")
                        };
                    }
                    break;
                case StoryOp.PlayMusic:
                case StoryOp.PlaySound:
                    node.Audio = LoadMedia<AudioClip>(Prop(source, "clipRef", "clip_ref", "audio_ref"), source.Location);
                    node.Volume = Float(Prop(source, "volume"), 1, source.Location);
                    node.Flag = Flag(source, node.Op == StoryOp.PlayMusic ? "loop" : "waitForCompletion");
                    break;
                case StoryOp.Wait:
                    if (Flag(source, "waitForClick"))
                        throw Error(source.Location, "Click-to-continue Wait needs a Dialogue step.");
                    string milliseconds = Prop(source, "durationMs");
                    node.Number = milliseconds != null ? Float(milliseconds, 0, source.Location) / 1000f
                        : Float(Prop(source, "duration_seconds", "duration"), 0, source.Location);
                    break;
                case StoryOp.End:
                    RequireTerminal(source);
                    string ending = Prop(source, "endingType");
                    if (ending == "JumpToScene")
                    {
                        if (string.IsNullOrEmpty(Prop(source, "targetSceneRef", "targetScene", "targetSceneGuid")))
                            throw Error(source.Location, "An ending that jumps to another scene needs a scene target.");
                        node.Op = StoryOp.Jump;
                        node.Target = Destination(source, scene, scenes, aliases);
                    }
                    else if (ending == "ReturnFromCall") node.Op = StoryOp.Return;
                    else if (!string.IsNullOrEmpty(ending) && ending != "ReturnToTitle" && ending != "StopPlayback")
                        throw Error(source.Location, $"Unsupported ending '{ending}'.");
                    return;
            }
            node.Next = Follow(SingleLink(source), source.Location);
        }

        private static string Destination(SourceNode node, SourceScene current,
            IReadOnlyDictionary<string, SourceScene> scenes, IReadOnlyDictionary<string, string> aliases)
        {
            string reference = Prop(node, "targetSceneRef", "targetScene", "targetSceneGuid");
            SourceScene target = current;
            if (!string.IsNullOrEmpty(reference))
            {
                reference = reference.Split('#')[0];
                if (!scenes.TryGetValue(reference, out target))
                {
                    if (aliases != null && aliases.TryGetValue(reference, out string id))
                    {
                        if (!scenes.TryGetValue(id, out target)) throw Error(node.Location, $"Unknown scene alias '{reference}'.");
                    }
                    else
                    {
                        var matches = scenes.Values.Where(scene => scene.Name == reference ||
                            (!string.IsNullOrEmpty(scene.Name) && string.Concat(scene.Name.Where(char.IsLetterOrDigit)) == reference)).ToArray();
                        if (matches.Length != 1) throw Error(node.Location, $"Missing or ambiguous destination scene '{reference}'.");
                        target = matches[0];
                    }
                }
            }
            string label = Prop(node, "targetLabel", "target_label");
            string targetId = Prop(node, "targetCommandId");
            if (!string.IsNullOrEmpty(targetId))
            {
                if (!target.Nodes.TryGetValue(targetId, out var targetNode) || !Operations.ContainsKey(targetNode.Kind))
                    throw Error(node.Location, $"Missing destination node '{targetId}' in scene '{target.Id}'.");
                return targetNode.ImportedId;
            }
            if (string.IsNullOrEmpty(label)) return target.Start.ImportedId;
            if (!target.Labels.TryGetValue(label, out targetId)) throw Error(node.Location, $"Missing label '{label}' in scene '{target.Id}'.");
            return target.Nodes[targetId].ImportedId;
        }

        private static int OptionIndex(string value, string location)
        {
            var match = Regex.Match(value, @"^option_?([0-7])$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!match.Success) throw Error(location, $"Unknown choice port '{value}'.");
            return match.Groups[1].Value[0] - '0';
        }

        private static void CheckGrammar(SourceNode source)
        {
            string version = Prop(source, "grammarVersion");
            if (!string.IsNullOrEmpty(version) && version != "1") throw Error(source.Location, $"Unsupported condition grammar '{version}'.");
        }

        private static string Branch(SourceNode node, string name)
        {
            var matches = node.Links.Where(link => string.Equals(link.Port, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(link.Port, "out_" + name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1) throw Error(node.Location, $"Expected one {name} output wire.");
            return Follow(matches[0].Target, node.Location);
        }

        private static SourceNode SingleLink(SourceNode node)
        {
            if (node.Links.Count != 1) throw Error(node.Location, "Expected exactly one outgoing flow wire.");
            return node.Links[0].Target;
        }

        private static void RequireTerminal(SourceNode node)
        {
            if (node.Links.Count != 0) throw Error(node.Location, "Terminal flow contains an unexpected output wire.");
        }

        private static string Follow(SourceNode target, string location)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            while (target.ImportedId == null)
            {
                if (target.Kind == "vn.choice_option" || !visited.Add(target.Id))
                    throw Error(location, "Flow reached a choice option outside its choice or a metadata cycle.");
                target = SingleLink(target);
            }
            return target.ImportedId;
        }

        private static string ReadSpeaker(SourceNode source)
        {
            var value = Field(source.Properties, "speaker", "speaker_ref") as JObject;
            string name = Prop(source, "speaker", "speaker_ref") ?? "";
            if (string.IsNullOrEmpty(name) || StringField(value, "variant", "$type") != "asset") return name;
            var character = LoadMedia<ScriptableObject>(name, source.Location);
            using var data = new SerializedObject(character);
            return data.FindProperty("displayKey")?.stringValue ?? character.name;
        }

        private static Sprite ReadExpression(string reference, string expression, string location)
        {
            var character = LoadMedia<ScriptableObject>(reference, location);
            using var data = new SerializedObject(character);
            var names = data.FindProperty("expressionNames");
            var indexes = data.FindProperty("expressionSpriteIndices");
            var sprites = data.FindProperty("sprites");
            if (names == null || indexes == null || sprites == null || !names.isArray || !indexes.isArray || !sprites.isArray)
                throw Error(location, "Load the legacy character descriptor and its sprites before migrating portraits.");
            for (int i = 0; i < Math.Min(names.arraySize, indexes.arraySize); i++)
            {
                if (names.GetArrayElementAtIndex(i).stringValue != expression) continue;
                int index = indexes.GetArrayElementAtIndex(i).intValue;
                if (index >= 0 && index < sprites.arraySize && sprites.GetArrayElementAtIndex(index).objectReferenceValue is Sprite sprite)
                    return sprite;
                break;
            }
            throw Error(location, $"Character '{character.name}' has no sprite for expression '{expression}'.");
        }

        private static string MediaIdentity(string reference, string location)
        {
            var asset = LoadMedia<Object>(reference, location);
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId))
                throw Error(location, $"Cannot identify media '{reference}'.");
            return guid + "#" + localId.ToString(CultureInfo.InvariantCulture);
        }

        private static T LoadMedia<T>(string reference, string location) where T : Object
        {
            if (string.IsNullOrWhiteSpace(reference)) throw Error(location, $"Missing {typeof(T).Name} reference.");
            var parts = reference.Split('#');
            string path = AssetDatabase.GUIDToAssetPath(parts[0]);
            if (string.IsNullOrEmpty(path) && (parts[0].StartsWith("Assets/", StringComparison.Ordinal) ||
                parts[0].StartsWith("Packages/", StringComparison.Ordinal)))
            {
                string normalized = FileUtil.GetProjectRelativePath(Path.GetFullPath(parts[0])) ?? "";
                if (normalized.StartsWith("Assets/", StringComparison.Ordinal) || normalized.StartsWith("Packages/", StringComparison.Ordinal))
                    path = normalized;
            }
            T asset = null;
            if (!string.IsNullOrEmpty(path))
            {
                if (parts.Length == 1) asset = AssetDatabase.LoadAssetAtPath<T>(path);
                else if (parts.Length == 2 && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long id))
                    asset = AssetDatabase.LoadAllAssetsAtPath(path).OfType<T>().SingleOrDefault(candidate =>
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(candidate, out string _, out long candidateId) && candidateId == id);
            }
            if (asset == null) throw Error(location, $"Missing {typeof(T).Name} '{reference}'.");
            return asset;
        }

        private static bool Flag(SourceNode node, string key)
        {
            string value = Prop(node, key);
            if (string.IsNullOrEmpty(value)) return false;
            if (!bool.TryParse(value, out bool enabled)) throw Error(node.Location, $"Invalid Boolean '{key}'.");
            return enabled;
        }

        private static float Float(string value, float fallback, string location)
        {
            if (string.IsNullOrEmpty(value)) return fallback;
            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result) ||
                float.IsInfinity(result) || float.IsNaN(result)) throw Error(location, $"Invalid number '{value}'.");
            return result;
        }

        private static void RejectConfigured(SourceNode node, params string[] names)
        {
            foreach (string name in names)
                if (!string.IsNullOrEmpty(Prop(node, name))) throw Error(node.Location, $"'{name}' needs manual migration.");
        }

        private static void ValidateProperties(SourceNode source, string schema)
        {
            var known = schema.Split(' ');
            foreach (var property in source.Properties.Properties())
                if (property.Value.Type != JTokenType.Null && !known.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
                    throw Error(source.Location, $"Unsupported property '{property.Name}'.");
        }

        private static string Localize(JObject content, string value) =>
            value != null && content.TryGetValue(value, StringComparison.Ordinal, out var translated)
                ? (translated.Type == JTokenType.String ? translated.Value<string>() : throw Error("Content strings", $"'{value}' must map to text."))
                : value ?? "";

        private static string Prop(SourceNode node, params string[] names)
        {
            JToken raw = Field(node.Properties, names);
            if (raw == null || raw.Type == JTokenType.Null) return null;
            var value = raw as JObject ?? throw Error(node.Location, $"Invalid serialized property '{names[0]}'.");
            switch (StringField(value, "variant", "$type"))
            {
                case "primitive":
                    return StringField(value, "value");
                case "asset":
                    string guid = StringField(value, "guid");
                    string fileId = StringField(value, "fileId");
                    return !string.IsNullOrEmpty(guid) && !string.IsNullOrEmpty(fileId) && fileId != "0" ? guid + "#" + fileId : guid;
                default:
                    throw Error(node.Location, $"Unsupported reference in '{names[0]}'.");
            }
        }

        private static JObject RequireObject(JObject parent, string name, string location) =>
            Field(parent, name) as JObject ?? throw Error(location, $"Expected object '{name}'.");

        private static JObject ReadObject(string json, string location)
        {
            using var source = new StringReader(json ?? "");
            using var reader = new JsonTextReader(source) { DateParseHandling = DateParseHandling.None, MaxDepth = 64 };
            try
            {
                var result = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                if (reader.Read()) throw Error(location, "Unexpected data after JSON.");
                return result;
            }
            catch (JsonException exception)
            {
                throw Error(location, exception.Message);
            }
        }

        private static string StringField(JObject parent, params string[] names)
        {
            var value = Field(parent, names) as JValue;
            return value?.Value == null ? null : System.Convert.ToString(value.Value, CultureInfo.InvariantCulture);
        }

        private static JToken Field(JObject parent, params string[] names)
        {
            if (parent != null)
                foreach (string name in names)
                    if (parent.TryGetValue(name, StringComparison.OrdinalIgnoreCase, out var value)) return value;
            return null;
        }

        private static InvalidOperationException Error(string location, string detail) =>
            new InvalidOperationException($"Legacy story [{location}] {detail}");
    }

    internal sealed class LegacyStoryImportWindow : EditorWindow
    {
        [SerializeField] private List<string> files = new List<string>();
        [SerializeField] private int entry;
        [SerializeField] private string contentFile;
        [SerializeField] private string settingsFile;
        private Vector2 scroll;
        private string error;

        [MenuItem("Window/Xerox/Import Legacy Story")]
        private static void Open() => GetWindow<LegacyStoryImportWindow>("Import Legacy Story");

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Legacy VN scene files", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Add every scene the story links to. Choose the entry scene and optionally include a localization catalog and project variable settings.", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < files.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(files[i]);
                bool remove = GUILayout.Button("Remove", GUILayout.Width(70));
                EditorGUILayout.EndHorizontal();
                if (remove)
                {
                    files.RemoveAt(i);
                    entry = entry == i ? 0 : entry > i ? entry - 1 : entry;
                    break;
                }
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Add scene file"))
            {
                string path = EditorUtility.OpenFilePanelWithFilters("Add VN scene", Application.dataPath,
                    new[] { "Legacy story files", "asset,json" });
                if (!string.IsNullOrEmpty(path) && !files.Contains(path)) files.Add(path);
            }
            if (files.Count > 0)
                entry = EditorGUILayout.Popup("Entry scene", Mathf.Clamp(entry, 0, files.Count - 1), files.Select(SceneName).ToArray());
            FileOption("Content localization JSON", ref contentFile);
            FileOption("Project variables JSON", ref settingsFile);
            using (new EditorGUI.DisabledScope(files.Count == 0))
                if (GUILayout.Button("Create Xerox story")) Import();
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
        }

        private static void FileOption(string label, ref string file)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, string.IsNullOrEmpty(file) ? "Optional" : Path.GetFileName(file));
            if (GUILayout.Button("Choose", GUILayout.Width(65)))
            {
                string selected = EditorUtility.OpenFilePanelWithFilters(label, Application.dataPath,
                    new[] { "JSON files", "json,asset" });
                if (!string.IsNullOrEmpty(selected)) file = selected;
            }
            if (!string.IsNullOrEmpty(file) && GUILayout.Button("Clear", GUILayout.Width(50))) file = "";
            EditorGUILayout.EndHorizontal();
        }

        private void Import()
        {
            error = null;
            StoryAsset story = null;
            try
            {
                var graphs = new Dictionary<string, string>(StringComparer.Ordinal);
                var aliases = new Dictionary<string, string>(StringComparer.Ordinal);
                string entryId = null;
                for (int i = 0; i < files.Count; i++)
                {
                    string name = SceneName(files[i]);
                    string assetPath = FileUtil.GetProjectRelativePath(files[i]);
                    string guid = string.IsNullOrEmpty(assetPath) ? "" : AssetDatabase.AssetPathToGUID(assetPath);
                    string id = string.IsNullOrEmpty(guid) ? name : guid;
                    if (string.IsNullOrEmpty(name) || !aliases.TryAdd(name, id) || graphs.ContainsKey(id))
                        throw new InvalidOperationException($"Ambiguous scene '{name}'. Choose scenes with distinct names.");
                    graphs.Add(id, LegacyStoryImport.ReadGraphFile(files[i]));
                    if (i == entry) entryId = id;
                }
                story = LegacyStoryImport.Convert(graphs, entryId, ReadOptional(contentFile), ReadOptional(settingsFile), aliases);
                string destination = EditorUtility.SaveFilePanelInProject("Save Xerox Story", SceneName(files[entry]), "asset", "Choose where to save the migrated story.");
                if (string.IsNullOrEmpty(destination)) return;
                if (File.Exists(destination) || AssetDatabase.LoadMainAssetAtPath(destination) != null)
                    throw new InvalidOperationException("Choose a new story asset path.");
                AssetDatabase.CreateAsset(story, destination);
                AssetDatabase.SaveAssets();
                Selection.activeObject = story;
                EditorGUIUtility.PingObject(story);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                exception is InvalidOperationException || exception is ArgumentException || exception is JsonException)
            {
                error = exception.Message;
            }
            finally
            {
                if (story != null && !EditorUtility.IsPersistent(story)) DestroyImmediate(story);
            }
        }

        private static string ReadOptional(string path) => string.IsNullOrEmpty(path) ? null : File.ReadAllText(path);

        private static string SceneName(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            return name.EndsWith(".graph", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 6) : name;
        }
    }
}
