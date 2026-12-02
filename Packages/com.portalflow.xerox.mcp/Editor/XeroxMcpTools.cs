using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PortalFlow.Xerox.Editor;
using PortalFlow.Xerox.Story.Editor;
using PortalFlow.Xerox.VRChat.Editor;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Udon;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.ProgramSources;
using Object = UnityEngine.Object;

namespace PortalFlow.Xerox.Mcp
{
    public static class XeroxMcpTools
    {
        private static readonly Lazy<XeroxNodeEntry[]> References = new Lazy<XeroxNodeEntry[]>(XeroxNodeSearch.LoadLibraryReferences);

        public static JObject Run(string tool, JObject args)
        {
            switch (tool)
            {
                case "xerox_status": return new JObject {
                    ["unity"] = Application.unityVersion,
                    ["worlds_sdk"] = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.vrchat.worlds/package.json")?.version,
                    ["editing_enabled"] = XeroxMcpEditor.CanWrite,
                    ["udon_editing_supported"] = XeroxStockNodePlacement.SupportsEditing };
                case "xerox_catalog": return Catalog(args);
                case "xerox_assets": return Assets(args);
                case "xerox_scene_behaviours": return SceneBindings(args);
                case "xerox_inspect": return Inspect(Load(args));
                case "xerox_validate": return Validate(args);
                case "xerox_edit_udon": return EditUdon(args);
                case "xerox_edit_story": return EditStory(args);
                case "xerox_create_graph": return CreateGraph(args);
                case "xerox_bake_story": return Bake(args);
                default: throw new ArgumentException("Unknown Xerox tool.");
            }
        }

        private static bool Match(string text, string query) =>
            text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private static JObject Catalog(JObject args)
        {
            string query = args.Value<string>("query") ?? "";
            string source = args.Value<string>("source") ?? "all";
            IEnumerable<JObject> rows = Enumerable.Empty<JObject>();
            if (new[] { "all", "udon", "blueprint", "bolt" }.Contains(source))
            {
                var catalog = XeroxUdonNodeCatalog.Current;
                var prefix = source is "blueprint" or "bolt" ? source + " " : "";
                var entries = query.Length == 0 && prefix == "" ? catalog.Entries : catalog.Find(prefix + query, limit: int.MaxValue);
                if (source != "udon")
                    entries = entries.Concat(References.Value.Where(entry =>
                        (source != "blueprint" || !string.IsNullOrEmpty(entry.Library?.blueprints)) &&
                        (source != "bolt" || !string.IsNullOrEmpty(entry.Library?.bolt)) &&
                        Match(entry.Id + " " + entry.Title + " " + entry.Library?.blueprints + " " + entry.Library?.bolt, query)))
                        .GroupBy(entry => entry.Id, StringComparer.Ordinal).Select(group => group.First()).ToArray();
                rows = entries.Select(entry => new JObject
                {
                    ["id"] = entry.Id, ["title"] = entry.Title, ["category"] = entry.Category,
                    ["can_place"] = entry.CanPlace && XeroxStockNodePlacement.SupportsEditing,
                    ["reference_reason"] = entry.Library?.referenceStatus,
                    ["library"] = entry.Library == null ? null : JObject.FromObject(entry.Library),
                    ["help"] = entry.Help == null ? null : JObject.FromObject(entry.Help),
                    ["ports"] = new JArray(entry.Pins.Select(pin => new JObject
                        { ["name"] = pin.Name, ["type"] = pin.Type?.FullName, ["output"] = pin.Output, ["flow"] = pin.Flow }))
                });
            }
            if (source is "all" or "recipe")
            {
                var ids = XeroxFlowRecipes.Kinds.Select(kind => XeroxFlowRecipes.IdPrefix + kind)
                    .Concat(Enum.GetNames(typeof(XeroxTrailBufferRecipes.Kind)).Select(kind => XeroxTrailBufferRecipes.IdPrefix + kind))
                    .Concat(new[] { "xerox.cooldown", "xerox.synced_door" });
                rows = rows.Concat(ids.Where(id => Match(id, query)).Select(id =>
                    new JObject { ["id"] = id, ["category"] = "recipe", ["can_place"] = XeroxStockNodePlacement.SupportsEditing }));
            }
            if (source is "all" or "story")
                rows = rows.Concat(Enum.GetNames(typeof(StoryOp)).Where(op => Match(op, query))
                    .Select(op => new JObject { ["id"] = op, ["category"] = "story" }));
            return Page(rows, args);
        }

        private static JObject Assets(JObject args)
        {
            var kinds = new Dictionary<string,string> { ["udon"] = nameof(UdonGraphProgramAsset),
                ["story"] = nameof(StoryAsset), ["contract"] = nameof(XeroxContractAsset) };
            string kind = args.Value<string>("kind") ?? "all";
            string filter = args.Value<string>("query") ?? "";
            return Page(kinds.Where(pair => kind == "all" || kind == pair.Key)
                .SelectMany(pair => AssetDatabase.FindAssets("t:" + pair.Value, new[] { "Assets" })
                    .Select(id => (id, path: AssetDatabase.GUIDToAssetPath(id), kind: pair.Key)))
                .Where(item => Match(item.path, filter)).OrderBy(item => item.path, StringComparer.Ordinal)
                .Select(item => new JObject { ["id"] = item.id, ["path"] = item.path, ["kind"] = item.kind }), args);
        }

        private static JObject Page(IEnumerable<JObject> rows, JObject args)
        {
            int offset = args.Value<int?>("offset") ?? 0, limit = args.Value<int?>("limit") ?? 30;
            if (offset < 0 || limit < 1 || limit > 100) throw new ArgumentException("Invalid page range.");
            var page = rows.Skip(offset).Take(limit + 1).ToArray();
            return new JObject { ["items"] = new JArray(page.Take(limit)),
                ["next_offset"] = page.Length > limit ? new JValue(offset + limit) : JValue.CreateNull() };
        }

        private static Object Load(JObject args) => LoadAsset(Required(args, "asset"));
        private static Object LoadAsset(string id)
        {
            string path = Guid.TryParseExact(id, "N", out _) ? AssetDatabase.GUIDToAssetPath(id) : id;
            CheckPath(path, false);
            return AssetDatabase.LoadMainAssetAtPath(path) ?? throw new ArgumentException("Asset was not found.");
        }

        private static void CheckPath(string path, bool write)
        {
            if (string.IsNullOrEmpty(path) || !(path.StartsWith("Assets/", StringComparison.Ordinal) ||
                (!write && path.StartsWith("Packages/", StringComparison.Ordinal))) ||
                path.Contains("\\") || path.Contains(":") ||
                path.Split('/').Any(part => part is "" or "." or ".." || part.Trim() != part))
                throw new ArgumentException("Use a Unity asset GUID or project asset path. Writes require Assets/.");
            if (!write) return;
            var file = new FileInfo(Path.GetFullPath(Path.Combine(Application.dataPath, "..", path)));
            for (FileSystemInfo item = file; item != null;
                item = item is FileInfo child ? child.Directory : ((DirectoryInfo)item).Parent)
                if (item.Exists && (item.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new ArgumentException("Write targets must be physical project assets.");
            if (file.Exists && (file.IsReadOnly || !AssetDatabase.IsOpenForEdit(path)))
                throw new ArgumentException("Asset is read only.");
        }

        private static JObject Inspect(Object asset)
        {
            JObject result;
            if (asset is UdonGraphProgramAsset graph)
                result = new JObject { ["kind"] = "udon", ["nodes"] = new JArray(graph.graphData.nodes.Select(node => new JObject
                {
                    ["uid"] = node.uid, ["definition"] = node.fullName, ["position"] = Value(node.position),
                    ["value_inputs"] = Wires(node.nodeUIDs),
                    ["flow_outputs"] = Wires(node.flowUIDs),
                    ["defaults"] = new JArray(node.nodeValues?.Select(value => Value(value?.Deserialize())) ?? Enumerable.Empty<JToken>())
                })) };
            else if (asset is StoryAsset story)
                result = new JObject { ["kind"] = "story", ["entry"] = story.Entry, ["story_id"] = story.StoryId,
                    ["auto_start"] = story.AutoStart, ["persistent_checkpoints"] = story.PersistentCheckpoints,
                    ["nodes"] = new JArray(story.Nodes.Select(Fields)), ["variables"] = new JArray(story.Variables.Select(Fields)) };
            else if (asset is XeroxContractAsset contract)
                result = new JObject { ["kind"] = "contract", ["id_in_contract"] = contract.contractId,
                    ["entry_event"] = contract.entryEvent, ["variables"] = JArray.FromObject(contract.variables) };
            else throw new ArgumentException("Expected an Udon Graph, Story Pack or contract asset.");
            string path = AssetDatabase.GetAssetPath(asset);
            result["path"] = path;
            result["id"] = AssetDatabase.AssetPathToGUID(path);
            using (var sha = SHA256.Create())
                result["revision"] = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(result.ToString(Formatting.None)))).Replace("-", "");
            return result;
        }

        // The SDK can deserialize an empty slot as either null or an empty string.
        private static JArray Wires(string[] slots) =>
            new JArray((slots ?? Array.Empty<string>()).Select(slot => slot ?? ""));

        private static JObject Validate(JObject args)
        {
            var asset = Load(args);
            if (asset is StoryAsset story)
                return new JObject { ["valid"] = true, ["instructions"] = StoryCompiler.Compile(story).Ops.Length };
            if (asset is XeroxContractAsset contract)
            {
                var target = args.Value<string>("target");
                var diagnostics = target == null ? XeroxContractRules.Validate(contract) :
                    (XeroxServices.Backend ?? throw new InvalidOperationException("Udon backend is unavailable.")).Inspect(SceneObject(target), contract);
                return new JObject { ["valid"] = !diagnostics.Any(item => item.error), ["diagnostics"] = JArray.FromObject(diagnostics) };
            }
            var graph = asset as UdonGraphProgramAsset ?? throw new ArgumentException("No Xerox validator for this asset.");
            bool compile = args.Value<bool?>("compile") == true;
            if (compile) { RequireWrite(graph); graph.RefreshProgram(); }
            string error = graph.AssemblyError;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(graph));
            // The SDK property can create or replace the compiled asset. A read uses its saved snapshot.
            var snapshot = compile ? graph.SerializedProgramAsset : AssetDatabase.LoadAssetAtPath<AbstractSerializedUdonProgramAsset>(
                "Assets/SerializedUdonPrograms/" + guid + ".asset");
            return new JObject { ["valid"] = string.IsNullOrEmpty(error) && snapshot?.RetrieveProgram() != null,
                ["compiled_now"] = compile, ["diagnostic"] = error, ["snapshot_present"] = snapshot != null };
        }

        private static JObject EditUdon(JObject args)
        {
            var asset = Load(args) as UdonGraphProgramAsset ?? throw new ArgumentException("Expected an Udon Graph asset.");
            var op = args["operation"] as JObject ?? throw new ArgumentException("Provide an operation object.");
            var kind = Required(op, "kind");
            bool apply = CheckRevision(asset, args);
            if (!XeroxStockNodePlacement.SupportsEditing)
                throw new InvalidOperationException("Udon edits require Unity 2022.3.22f1 and Worlds SDK 3.10.6.");
            string id = op.Value<string>("id");
            var position = new Vector2(op.Value<float?>("x") ?? 0, op.Value<float?>("y") ?? 0);
            if (float.IsNaN(position.x) || float.IsInfinity(position.x) || float.IsNaN(position.y) || float.IsInfinity(position.y))
                throw new ArgumentException("Node positions must be finite.");
            var view = OpenGraph(asset);
            if (!XeroxStockNodePlacement.IsEditable(view, asset)) throw new InvalidOperationException("The graph is not editable.");
            string detail;
            switch (kind)
            {
                case "place":
                case "place_with_receiver":
                    var entry = XeroxUdonNodeCatalog.Current.Exact(id) ?? throw new ArgumentException("Unknown SDK node ID.");
                    if (!entry.CanPlace || view.IsDuplicateEventNode(id))
                        throw new InvalidOperationException(entry.Library?.referenceStatus ?? "This node cannot be placed here.");
                    if (kind == "place_with_receiver" && !XeroxStockNodePlacement.CanPlaceWithManagedReceiver(id))
                        throw new ArgumentException("This definition has no managed receiver recipe.");
                    detail = !apply ? entry.Title : kind == "place"
                        ? XeroxStockNodePlacement.Place(view, asset, id, position).uid
                        : XeroxStockNodePlacement.PlaceWithManagedReceiver(view, asset, id, position);
                    break;
                case "recipe":
                    if (XeroxTrailBufferRecipes.TryKind(id, out var trail))
                        detail = apply ? XeroxTrailBufferRecipes.Insert(view, asset, trail, position)
                            : XeroxTrailBufferRecipes.Preview(asset.graphData, trail);
                    else if (id == "xerox.cooldown")
                    {
                        var donor = LoadAsset(Required(op, "donor")) as UdonGraphProgramAsset
                            ?? throw new ArgumentException("Provide the imported Cooldown Recipe graph.");
                        float seconds = op.Value<float?>("seconds") ?? 1;
                        if (!(seconds > 0) || float.IsInfinity(seconds)) throw new ArgumentException("Cooldown must be finite and positive.");
                        detail = apply ? XeroxStockRecipeInsertion.Insert(view, asset, donor, seconds, position)
                            : XeroxStockRecipeInsertion.Preview(asset);
                    }
                    else
                    {
                        var flow = XeroxFlowRecipes.Kinds.SingleOrDefault(candidate => XeroxFlowRecipes.IdPrefix + candidate == id);
                        if (XeroxFlowRecipes.IdPrefix + flow != id) throw new ArgumentException("Unknown recipe ID.");
                        int count = op.Value<int?>("count") ?? 2;
                        if (!XeroxFlowRecipes.ValidCount(flow, count)) throw new ArgumentException("Invalid recipe count.");
                        detail = apply ? XeroxFlowRecipes.Insert(view, asset, flow, count, position)
                            : XeroxFlowRecipes.Preview(asset.graphData, flow);
                    }
                    break;
                case "door":
                    var caller = SceneObject(Required(op, "caller")) as UdonBehaviour;
                    var target = SceneObject(Required(op, "target")) as UdonBehaviour;
                    var uid = Required(op, "uid");
                    bool open = op.Value<bool?>("open") ?? true;
                    var error = XeroxDoorConversion.Validate(asset, uid, caller, target, open);
                    if (error != null) throw new InvalidOperationException(error);
                    detail = apply ? XeroxDoorConversion.Convert(asset, uid, caller, target, open)
                        : XeroxDoorConversion.Describe(caller, target, open);
                    break;
                case "connect":
                case "disconnect":
                    detail = Wire(view, asset, op, kind == "disconnect", apply);
                    break;
                case "set_value":
                    var node = Node(view, Required(op, "uid"));
                    int index = Index(op, "input");
                    if (!node.portsIn.TryGetValue(index, out var port) || port.connections.Any())
                        throw new ArgumentException("Select an unconnected value input.");
                    var value = FromJson(op["value"] ?? throw new ArgumentException("Supply a value."), port.portType);
                    var valueType = port.portType == typeof(object) && value != null ? value.GetType() : port.portType;
                    if (apply) WithUndo(asset, view, () => node.SetNewValue(value, index, valueType));
                    detail = port.portName;
                    break;
                case "remove":
                    var remove = Node(view, Required(op, "uid"));
                    if (remove.IsVariableNode || remove.definition.fullName.StartsWith("Variable_", StringComparison.Ordinal))
                        throw new ArgumentException("Edit variable declarations in the native graph sidebar.");
                    if (apply) WithUndo(asset, view, () => view.DeleteElements(new[] { remove }));
                    detail = remove.title;
                    break;
                default: throw new ArgumentException("Unknown Udon edit operation.");
            }
            if (apply) AssetDatabase.SaveAssetIfDirty(asset);
            return new JObject { ["applied"] = apply, ["detail"] = detail, ["revision"] = Inspect(asset)["revision"] };
        }

        private static string Wire(UdonGraph view, UdonGraphProgramAsset asset, JObject op, bool disconnect, bool apply)
        {
            var from = Node(view, Required(op, "from"));
            var to = Node(view, Required(op, "to"));
            int output = Index(op, "output"), input = Index(op, "input");
            bool flow = op.Value<bool?>("flow") ?? false;
            var left = flow ? from.portsFlowOut.ElementAtOrDefault(output)
                : from.portsOut.TryGetValue(output, out var outPort) ? outPort : null;
            var right = flow ? to.portsFlowIn.ElementAtOrDefault(input)
                : to.portsIn.TryGetValue(input, out var inPort) ? inPort : null;
            if (left == null || right == null || from == to) throw new ArgumentException("Select existing ports on different nodes.");
            var existing = left.connections.SingleOrDefault(edge => edge.input == right);
            if (disconnect)
            {
                if (existing == null) throw new ArgumentException("Those ports are not connected.");
                if (apply) WithUndo(asset, view, () => view.DeleteElements(new[] { existing }));
            }
            else
            {
                if (!view.GetCompatiblePorts(left, new NodeAdapter()).Contains(right) ||
                    existing != null || (left.capacity == Port.Capacity.Single && left.connections.Any()))
                    throw new ArgumentException("The ports are incompatible or occupied.");
                if (apply) WithUndo(asset, view, () =>
                {
                    var edge = new Edge { output = left, input = right };
                    to.OnDrop(view, edge);
                    if (!left.connections.Contains(edge)) throw new InvalidOperationException("The SDK rejected the connection.");
                });
            }
            return from.uid + ":" + output + " -> " + to.uid + ":" + input;
        }

        private static void WithUndo(UdonGraphProgramAsset asset, UdonGraph view, Action change)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Xerox MCP graph edit");
            Undo.RegisterCompleteObjectUndo(asset, "Xerox MCP graph edit");
            try
            {
                change();
                view.SaveGraphToDisk();
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                view.Reload();
                throw;
            }
        }

        private static UdonNode Node(UdonGraph graph, string uid) =>
            graph.Query<UdonNode>().ToList().SingleOrDefault(node => node.uid == uid)
            ?? throw new ArgumentException("Unknown graph node UID.");

        private static UdonGraph OpenGraph(UdonGraphProgramAsset asset)
        {
            var graph = Resources.FindObjectsOfTypeAll<UdonGraphWindow>()
                .SelectMany(window => window.rootVisualElement.Query<UdonGraph>().ToList())
                .FirstOrDefault(view => view.graphProgramAsset == asset && view.panel != null);
            if (graph != null) return graph;
            if (!XeroxMcpEditor.CanWrite)
                throw new InvalidOperationException("Open the target in the official Udon Graph window before previewing in read-only mode.");
            var window = EditorWindow.GetWindow<UdonGraphWindow>();
            window.Show();
            window.LoadGraphFromAsset(asset);
            graph = window.rootVisualElement.Query<UdonGraph>().ToList().FirstOrDefault(view => view.graphProgramAsset == asset)
                ?? throw new InvalidOperationException("Open the target graph in the official Udon Graph window.");
            // The SDK schedules a tab reload. An MCP edit can arrive in the same editor update.
            graph.Reload();
            return graph;
        }

        private static JObject SceneBindings(JObject args) =>
            Page(Resources.FindObjectsOfTypeAll<UdonBehaviour>()
                .Where(behaviour => !EditorUtility.IsPersistent(behaviour) && behaviour.gameObject.scene.IsValid() &&
                    !string.IsNullOrEmpty(behaviour.gameObject.scene.path))
                .Select(behaviour => new JObject
                {
                    ["id"] = GlobalObjectId.GetGlobalObjectIdSlow(behaviour).ToString(),
                    ["name"] = behaviour.name, ["scene"] = behaviour.gameObject.scene.path,
                    ["graph"] = behaviour.programSource == null ? null : AssetDatabase.GetAssetPath(behaviour.programSource)
                })
                .Where(item => Match(item.Value<string>("name"), args.Value<string>("query") ?? ""))
                .OrderBy(item => item.Value<string>("scene"), StringComparer.Ordinal)
                .ThenBy(item => item.Value<string>("id"), StringComparer.Ordinal), args);

        private static JObject EditStory(JObject args)
        {
            var story = Load(args) as StoryAsset ?? throw new ArgumentException("Expected a Story Pack asset.");
            bool apply = CheckRevision(story, args);
            var edits = args["operations"] as JArray ?? throw new ArgumentException("Provide an operations array.");
            if (edits.Count < 1 || edits.Count > 100) throw new ArgumentException("Use 1 through 100 story operations.");
            var candidate = Object.Instantiate(story);
            try
            {
                foreach (var item in edits)
                {
                    var edit = item as JObject ?? throw new ArgumentException("Expected a story operation object.");
                    switch (Required(edit, "kind"))
                    {
                        case "put_node":
                            string id = Required(edit, "id");
                            var node = candidate.Nodes.SingleOrDefault(existing => existing.Id == id);
                            if (node == null)
                            {
                                node = new StoryNode { Id = id };
                                candidate.Nodes.Add(node);
                            }
                            Assign(node, edit["fields"] as JObject, nameof(StoryNode.Id));
                            break;
                        case "remove_node":
                            var removeId = Required(edit, "id");
                            if (candidate.Nodes.RemoveAll(existing => existing.Id == removeId) != 1)
                                throw new ArgumentException("Unknown story node.");
                            break;
                        case "settings":
                            Assign(candidate, edit["fields"] as JObject, nameof(StoryAsset.StoryId), nameof(StoryAsset.Nodes));
                            break;
                        default: throw new ArgumentException("Unknown story edit operation.");
                    }
                }
                var program = StoryCompiler.Compile(candidate);
                if (apply)
                {
                    Undo.RegisterCompleteObjectUndo(story, "Xerox MCP story edit");
                    EditorUtility.CopySerialized(candidate, story);
                    EditorUtility.SetDirty(story);
                    AssetDatabase.SaveAssetIfDirty(story);
                }
                return new JObject { ["applied"] = apply, ["instructions"] = program.Ops.Length, ["revision"] = Inspect(story)["revision"] };
            }
            finally { Object.DestroyImmediate(candidate); }
        }

        private static JObject CreateGraph(JObject args)
        {
            RequireWrite();
            string path = FreePath(Required(args, "path"), ".asset");
            ScriptableObject asset;
            switch (Required(args, "kind"))
            {
                case "udon":
                    if (!XeroxStockNodePlacement.SupportsEditing) throw new InvalidOperationException("Unsupported Udon editing version.");
                    asset = ScriptableObject.CreateInstance<UdonGraphProgramAsset>();
                    break;
                case "story":
                    var story = ScriptableObject.CreateInstance<StoryAsset>();
                    var end = new StoryNode { Op = StoryOp.End };
                    var start = new StoryNode { Op = StoryOp.Start, Next = end.Id };
                    story.Entry = start.Id;
                    story.Nodes.AddRange(new[] { start, end });
                    asset = story;
                    break;
                default: throw new ArgumentException("Create either an udon or story asset.");
            }
            AssetDatabase.CreateAsset(asset, path);
            return Inspect(asset);
        }

        private static JObject Bake(JObject args)
        {
            var story = Load(args) as StoryAsset ?? throw new ArgumentException("Expected a Story Pack asset.");
            RequireWrite(story);
            VerifyRevision(story, args);
            var path = FreePath(Required(args, "path"), ".prefab");
            StoryPrefabBaker.Bake(story, path);
            return new JObject { ["path"] = path, ["id"] = AssetDatabase.AssetPathToGUID(path) };
        }

        private static string FreePath(string path, string extension)
        {
            CheckPath(path, true);
            if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ||
                AssetDatabase.LoadMainAssetAtPath(path) != null ||
                File.Exists(Path.Combine(Application.dataPath, "..", path)))
                throw new ArgumentException("Choose a new " + extension + " asset path.");
            if (!AssetDatabase.IsValidFolder(Path.GetDirectoryName(path).Replace('\\', '/')))
                throw new ArgumentException("The destination Assets folder must exist.");
            return path;
        }

        private static bool CheckRevision(Object asset, JObject args)
        {
            if (args.Value<bool?>("apply") != true) return false;
            RequireWrite(asset);
            VerifyRevision(asset, args);
            return true;
        }

        private static void VerifyRevision(Object asset, JObject args)
        {
            if (Inspect(asset).Value<string>("revision") != Required(args, "expected_revision"))
                throw new InvalidOperationException("Asset changed. Inspect its current revision before writing.");
        }

        private static void RequireWrite(Object asset = null)
        {
            if (!XeroxMcpEditor.CanWrite || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Start Xerox MCP with editing in Unity edit mode to write assets.");
            if (asset != null) CheckPath(AssetDatabase.GetAssetPath(asset), true);
        }

        private static Object SceneObject(string id)
        {
            if (!GlobalObjectId.TryParse(id, out var identity)) throw new ArgumentException("Provide a Unity GlobalObjectId.");
            return GlobalObjectId.GlobalObjectIdentifierToObjectSlow(identity)
                ?? throw new ArgumentException("Unity object is unavailable. Open its saved scene if applicable.");
        }

        private static JObject Fields(object value) => new JObject(value.GetType()
            .GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Select(field => new JProperty(field.Name, Value(field.GetValue(value)))));

        private static void Assign(object target, JObject fields, params string[] reserved)
        {
            if (fields == null) throw new ArgumentException("Provide a fields object.");
            foreach (var property in fields.Properties())
            {
                var field = target.GetType().GetField(property.Name, BindingFlags.Public | BindingFlags.Instance);
                if (field == null || reserved.Contains(property.Name)) throw new ArgumentException("Field is not editable: " + property.Name);
                field.SetValue(target, FromJson(property.Value, field.FieldType));
            }
        }

        private static JToken Value(object value)
        {
            if (value == null) return JValue.CreateNull();
            if (value is Object asset)
                return asset == null ? JValue.CreateNull() : new JValue(GlobalObjectId.GetGlobalObjectIdSlow(asset).ToString());
            if (value is Vector2 v2) return new JArray(v2.x, v2.y);
            if (value is Vector3 v3) return new JArray(v3.x, v3.y, v3.z);
            if (value is Vector4 v4) return new JArray(v4.x, v4.y, v4.z, v4.w);
            if (value is Quaternion q) return new JArray(q.x, q.y, q.z, q.w);
            if (value is Color color) return new JArray(color.r, color.g, color.b, color.a);
            if (value is Enum) return new JValue(value.ToString());
            if (value is StoryChoice choice) return Fields(choice);
            if (value is System.Collections.IEnumerable list && !(value is string))
                return new JArray(list.Cast<object>().Select(Value));
            if (value is string || value is decimal || value.GetType().IsPrimitive) return JToken.FromObject(value);
            return new JObject { ["type"] = value.GetType().FullName, ["display"] = value.ToString() };
        }

        private static object FromJson(JToken token, Type type)
        {
            if (token.Type == JTokenType.Null)
            {
                if (!type.IsValueType) return null;
                throw new ArgumentException(type.Name + " cannot be null.");
            }
            if (typeof(Object).IsAssignableFrom(type))
            {
                var asset = SceneObject(token.Value<string>());
                if (type.IsInstanceOfType(asset)) return asset;
                throw new ArgumentException("Object is not a " + type.Name + ".");
            }
            if (type == typeof(object))
            {
                switch (token.Type)
                {
                    case JTokenType.String: return token.Value<string>();
                    case JTokenType.Boolean: return token.Value<bool>();
                    case JTokenType.Integer: return token.Value<int>();
                    case JTokenType.Float: return FromJson(token, typeof(float));
                    default: throw new ArgumentException("Use a primitive JSON value or connect a typed Udon output.");
                }
            }
            if (type.IsEnum)
            {
                if (Enum.TryParse(type, token.Value<string>(), false, out var value) && Enum.IsDefined(type, value)) return value;
                throw new ArgumentException("Unknown " + type.Name + " value.");
            }
            if (type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4) ||
                type == typeof(Color) || type == typeof(Quaternion))
            {
                var a = token as JArray ?? throw new ArgumentException("Supply coordinates as an array.");
                int expected = type == typeof(Vector2) ? 2 : type == typeof(Vector3) ? 3 : 4;
                if (a.Count != expected) throw new ArgumentException("Expected " + expected + " coordinates.");
                var f = a.Select(item => item.Value<float>()).ToArray();
                if (f.Any(value => float.IsNaN(value) || float.IsInfinity(value))) throw new ArgumentException("Coordinates must be finite.");
                if (type == typeof(Vector2)) return new Vector2(f[0], f[1]);
                if (type == typeof(Vector3)) return new Vector3(f[0], f[1], f[2]);
                if (type == typeof(Vector4)) return new Vector4(f[0], f[1], f[2], f[3]);
                if (type == typeof(Quaternion)) return new Quaternion(f[0], f[1], f[2], f[3]);
                return new Color(f[0], f[1], f[2], f[3]);
            }
            if (type == typeof(List<StoryChoice>)) return token.ToObject<List<StoryChoice>>();
            if (type == typeof(List<StoryVariable>)) return token.ToObject<List<StoryVariable>>();
            if (type.IsArray && token is JArray entries && type.GetArrayRank() == 1)
            {
                var itemType = type.GetElementType();
                var array = Array.CreateInstance(itemType, entries.Count);
                for (int i = 0; i < entries.Count; i++) array.SetValue(FromJson(entries[i], itemType), i);
                return array;
            }
            if (type == typeof(string) || type == typeof(decimal) || type.IsPrimitive)
            {
                var value = token.ToObject(type);
                if (value is float f && (float.IsNaN(f) || float.IsInfinity(f)) ||
                    value is double d && (double.IsNaN(d) || double.IsInfinity(d)))
                    throw new ArgumentException("Numeric values must be finite.");
                return value;
            }
            throw new ArgumentException("This value requires the native " + type.Name + " inspector.");
        }

        private static string Required(JObject args, string field)
        {
            var value = args.Value<string>(field);
            return string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Missing field: " + field) : value;
        }

        private static int Index(JObject args, string field)
        {
            var value = args.Value<int?>(field);
            return value >= 0 ? value.Value : throw new ArgumentException("Provide a non-negative port index: " + field);
        }
    }
}
