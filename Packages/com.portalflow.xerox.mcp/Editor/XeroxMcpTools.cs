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
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.ProgramSources;
using Object = UnityEngine.Object;

namespace PortalFlow.Xerox.Mcp
{
    internal sealed class XeroxMcpException : InvalidOperationException
    {
        public string Code { get; }
        public JObject Details { get; }

        public XeroxMcpException(string code, string message, JObject details = null) : base(message)
        {
            Code = code;
            Details = details;
        }
    }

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
                case "xerox_inspect": return InspectView(Load(args), args);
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
            string id = args.Value<string>("id");
            bool compact = args.Value<string>("view") == "compact";
            bool? placeable = args.Value<bool?>("placeable");
            var tags = (args["tags"] as JArray)?.Values<string>().ToArray() ?? Array.Empty<string>();
            var pin = args["pin"] is JObject filter ? SearchPin(filter) : null;
            bool editable = XeroxStockNodePlacement.SupportsEditing;
            bool Select(string rowId, bool canPlace, string[] rowTags) =>
                (id == null || rowId == id) && (!placeable.HasValue || placeable.Value == canPlace) &&
                tags.All(tag => rowTags.Contains(tag));
            IEnumerable<JObject> rows = Enumerable.Empty<JObject>();
            if (new[] { "all", "udon", "blueprint", "bolt" }.Contains(source))
            {
                var catalog = XeroxUdonNodeCatalog.Current;
                var prefix = source is "blueprint" or "bolt" ? source + " " : "";
                var exact = id == null ? null : catalog.Exact(id);
                IEnumerable<XeroxNodeEntry> entries = id == null
                    ? query.Length == 0 && prefix == "" ? catalog.Entries : catalog.Find(prefix + query, limit: int.MaxValue)
                    : exact != null && Match(exact.Id + " " + exact.Title + " " + exact.Library?.blueprints + " " + exact.Library?.bolt, query) &&
                      LibrarySource(exact, source) ? new[] { exact } : Array.Empty<XeroxNodeEntry>();
                if (source != "udon" && (id == null || exact == null))
                {
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    entries = entries.Concat(References.Value.Where(entry =>
                            (id == null || entry.Id == id) && LibrarySource(entry, source) &&
                            Match(entry.Id + " " + entry.Title + " " + entry.Library?.blueprints + " " + entry.Library?.bolt, query)))
                        .Where(entry => seen.Add(entry.Id));
                }
                rows = entries.Where(entry => pin == null || entry.Pins.Any(candidate => candidate.Matches(pin)))
                    .Select(entry => (entry, tags: CatalogTags(entry.Id)))
                    .Where(row => Select(row.entry.Id, row.entry.CanPlace && editable, row.tags))
                    .Select(row =>
                {
                    var entry = row.entry;
                    var result = new JObject
                    {
                        ["id"] = entry.Id, ["title"] = entry.Title, ["category"] = entry.Category,
                        ["can_place"] = entry.CanPlace && editable
                    };
                    if (compact || tags.Length > 0) result["tags"] = new JArray(row.tags);
                    if (!compact || !string.IsNullOrEmpty(entry.Library?.referenceStatus))
                        result["reference_reason"] = entry.Library?.referenceStatus;
                    if (!compact)
                    {
                        result["library"] = entry.Library == null ? null : JObject.FromObject(entry.Library);
                        result["help"] = entry.Help == null ? null : JObject.FromObject(entry.Help);
                        result["ports"] = new JArray(entry.Pins.Select(port => new JObject
                            { ["name"] = port.Name, ["type"] = port.Type?.FullName, ["output"] = port.Output, ["flow"] = port.Flow }));
                    }
                    return result;
                });
            }
            if (pin == null && (source is "all" or "recipe"))
            {
                var ids = XeroxFlowRecipes.Kinds.Select(kind => XeroxFlowRecipes.IdPrefix + kind)
                    .Concat(Enum.GetNames(typeof(XeroxTrailBufferRecipes.Kind)).Select(kind => XeroxTrailBufferRecipes.IdPrefix + kind))
                    .Concat(new[] { "xerox.cooldown", "xerox.synced_door" });
                rows = rows.Concat(ids.Where(recipe => Match(recipe, query))
                    .Select(recipe => (recipe, tags: CatalogTags(recipe)))
                    .Where(row => Select(row.recipe, editable, row.tags))
                    .Select(row =>
                    {
                        var result = new JObject { ["id"] = row.recipe, ["category"] = "recipe", ["can_place"] = editable };
                        if (compact || tags.Length > 0)
                        {
                            result["tags"] = new JArray(row.tags);
                            result["operation"] = row.recipe == "xerox.synced_door" ? "door" : "recipe";
                        }
                        return result;
                    }));
            }
            if (pin == null && (source is "all" or "story"))
                rows = rows.Concat(Enum.GetNames(typeof(StoryOp))
                    .Where(op => Match(op, query) && Select(op, false, StoryTags))
                    .Select(op =>
                    {
                        var result = new JObject { ["id"] = op, ["category"] = "story" };
                        if (compact || tags.Length > 0) result["tags"] = new JArray(StoryTags);
                        return result;
                    }));
            return Page(rows, args);
        }

        private static readonly string[] StoryTags = { "dialogue" };

        private static bool LibrarySource(XeroxNodeEntry entry, string source) =>
            (source != "blueprint" || !string.IsNullOrEmpty(entry.Library?.blueprints)) &&
            (source != "bolt" || !string.IsNullOrEmpty(entry.Library?.bolt));

        private static string[] CatalogTags(string id)
        {
            var tags = new List<string>();
            if (id is "Branch" or "Block" or "For" or "ForEach" or "While" or "xerox.cooldown" ||
                id.StartsWith(XeroxFlowRecipes.IdPrefix, StringComparison.Ordinal)) tags.Add("flow-control");
            if (id == "xerox.synced_door" || id.StartsWith("VRCSDKBaseNetworking.", StringComparison.Ordinal) ||
                Match(id, "NetworkEvent") || id is "Event_OnDeserialization" or "Event_OnOwnershipTransferred")
                tags.Add("networking");
            foreach (var pair in DomainTags)
                if (id.StartsWith(pair.Key, StringComparison.Ordinal)) tags.Add(pair.Value);
            return tags.ToArray();
        }

        private static readonly KeyValuePair<string, string>[] DomainTags = {
            new KeyValuePair<string, string>("VRCSDKBaseVRCPlayerApi.", "player"),
            new KeyValuePair<string, string>("UnityEngineAudio", "audio"),
            new KeyValuePair<string, string>("UnityEngineAnimator.", "animation"),
            new KeyValuePair<string, string>("UnityEnginePhysics.", "physics"),
            new KeyValuePair<string, string>("UnityEngineUI", "ui")
        };

        private static readonly Lazy<IReadOnlyDictionary<string, Type>> PinTypes =
            new Lazy<IReadOnlyDictionary<string, Type>>(() => XeroxUdonNodeCatalog.Current.Entries.SelectMany(entry => entry.Pins)
                .Select(port => port.Type).Where(type => type?.FullName != null)
                .GroupBy(type => type.FullName, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(),
                    StringComparer.Ordinal));

        private static XeroxNodePin SearchPin(JObject filter)
        {
            bool flow = filter.Value<bool?>("flow") == true;
            bool input = Required(filter, "direction") == "input";
            Type type = null;
            if (!flow && !PinTypes.Value.TryGetValue(Required(filter, "type"), out type))
                throw new ArgumentException("Use a fully qualified pin type returned by the SDK catalogue.");
            return new XeroxNodePin("", type, input, flow);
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

        private static JObject InspectView(Object asset, JObject args)
        {
            var result = Inspect(asset);
            if (args.Value<string>("view") == "summary")
            {
                var summary = new JObject
                {
                    ["kind"] = result["kind"], ["path"] = result["path"],
                    ["id"] = result["id"], ["revision"] = result["revision"]
                };
                if (result["nodes"] is JArray nodes) summary["node_count"] = nodes.Count;
                return summary;
            }
            if (args["node_ids"] is JArray selected)
            {
                if (!(result["nodes"] is JArray nodes))
                    throw new ArgumentException("Node selection requires an Udon or Story graph.");
                string key = asset is StoryAsset ? "Id" : "uid";
                var requested = new HashSet<string>(selected.Values<string>(), StringComparer.Ordinal);
                var subset = nodes.Where(node => requested.Contains(node.Value<string>(key))).ToArray();
                if (subset.Length != requested.Count) throw new ArgumentException("One or more graph node IDs were not found.");
                return new JObject
                {
                    ["kind"] = result["kind"], ["path"] = result["path"], ["id"] = result["id"],
                    ["revision"] = result["revision"], ["nodes"] = new JArray(subset)
                };
            }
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
            if (compile) RequireWrite(graph);
            return ValidateGraph(graph, compile);
        }

        private static JObject ValidateGraph(UdonGraphProgramAsset graph, bool compile)
        {
            if (compile) graph.RefreshProgram();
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
            bool apply = CheckRevision(asset, args);
            if (!XeroxStockNodePlacement.SupportsEditing)
                throw new InvalidOperationException("Udon edits require Unity 2022.3.22f1 and Worlds SDK 3.10.6.");
            if (args["operations"] is JArray batch)
                return EditUdonBatch(asset, batch, apply, args.Value<bool?>("compile") == true);
            var op = args["operation"] as JObject ?? throw new ArgumentException("Provide an operation object.");
            var view = EditableView(asset);
            var detail = RunUdonOperation(asset, view, op, apply);
            if (apply) AssetDatabase.SaveAssetIfDirty(asset);
            return new JObject { ["applied"] = apply, ["detail"] = detail, ["revision"] = Inspect(asset)["revision"] };
        }

        private static UdonGraph EditableView(UdonGraphProgramAsset asset)
        {
            var view = OpenGraph(asset);
            if (!XeroxStockNodePlacement.IsEditable(view, asset)) throw new InvalidOperationException("The graph is not editable.");
            return view;
        }

        private static string RunUdonOperation(UdonGraphProgramAsset asset, UdonGraph view, JObject op, bool apply, bool inBatch = false)
        {
            var kind = Required(op, "kind");
            string id = op.Value<string>("id");
            var position = new Vector2(op.Value<float?>("x") ?? 0, op.Value<float?>("y") ?? 0);
            if (float.IsNaN(position.x) || float.IsInfinity(position.x) || float.IsNaN(position.y) || float.IsInfinity(position.y))
                throw new ArgumentException("Node positions must be finite.");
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
                    if (apply && inBatch)
                    {
                        var placed = view.AddNodeFromSearch(UdonEditorManager.Instance.GetNodeDefinition(id), position)
                            ?? throw new InvalidOperationException("The SDK did not place the selected node.");
                        detail = placed.uid;
                    }
                    else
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
                    detail = Wire(view, asset, op, kind == "disconnect", apply, inBatch);
                    break;
                case "set_value":
                    var node = Node(view, Required(op, "uid"));
                    int index = Index(op, "input");
                    if (!node.portsIn.TryGetValue(index, out var port) || port.connections.Any())
                        throw new ArgumentException("Select an unconnected value input.");
                    var value = FromJson(op["value"] ?? throw new ArgumentException("Supply a value."), port.portType);
                    var valueType = port.portType == typeof(object) && value != null ? value.GetType() : port.portType;
                    if (apply) ApplyGraphChange(asset, view, inBatch, () => node.SetNewValue(value, index, valueType));
                    detail = port.portName;
                    break;
                case "remove":
                    var remove = Node(view, Required(op, "uid"));
                    if (remove.IsVariableNode || remove.definition.fullName.StartsWith("Variable_", StringComparison.Ordinal))
                        throw new ArgumentException("Edit variable declarations in the native graph sidebar.");
                    if (apply) ApplyGraphChange(asset, view, inBatch, () => view.DeleteElements(new[] { remove }));
                    detail = remove.title;
                    break;
                default: throw new ArgumentException("Unknown Udon edit operation.");
            }
            return detail;
        }

        private static string[] NodeReferences(string kind) =>
            kind is "connect" or "disconnect" ? new[] { "from", "to" } :
            kind is "set_value" or "remove" ? new[] { "uid" } : Array.Empty<string>();

        private static JObject EditUdonBatch(UdonGraphProgramAsset asset, JArray batch, bool apply, bool compile)
        {
            if (batch.Count < 1 || batch.Count > 32) throw new ArgumentException("Use between 1 and 32 stock operations.");
            var available = new HashSet<string>(asset.graphData.nodes.Select(node => node.uid), StringComparer.Ordinal);
            var defined = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in batch)
            {
                var op = entry as JObject ?? throw new ArgumentException("Batch entries must be objects.");
                var kind = Required(op, "kind");
                if (kind == "place")
                {
                    string id = Required(op, "id");
                    if (XeroxUdonNodeCatalog.Current.Exact(id)?.CanPlace != true)
                        throw new ArgumentException("This SDK node is unavailable for placement: " + id);
                    string alias = op.Value<string>("as");
                    if (alias != null && (!alias.StartsWith("$", StringComparison.Ordinal) || !defined.Add(alias) || !available.Add(alias)))
                        throw new ArgumentException("Use a unique $alias for each new node.");
                    continue;
                }
                var references = NodeReferences(kind);
                if (references.Length == 0) throw new ArgumentException("This operation must be called individually: " + kind);
                foreach (string key in references)
                {
                    string reference = Required(op, key);
                    if (!available.Contains(reference))
                        throw new ArgumentException("Use an existing node UID or an earlier batch alias: " + reference);
                    if (kind == "remove") available.Remove(reference);
                }
            }
            if (!apply)
                return new JObject
                {
                    ["applied"] = false, ["revision"] = Inspect(asset)["revision"],
                    ["operations"] = batch.Count, ["compile_on_apply"] = compile,
                    ["checks"] = "Checked stock definitions and node references. Unity checks the live pins during apply."
                };

            var view = EditableView(asset);
            var aliases = new JObject();
            JObject validation = null;
            bool compiled = false;
            void DeferCompile(ExecuteCommandEvent evt)
            {
                if (evt.commandName == UdonGraphCommands.Compile && evt.target is VisualElement target && view.Contains(target))
                    evt.StopImmediatePropagation();
            }
            var eventRoot = view.parent ?? view;
            eventRoot.RegisterCallback<ExecuteCommandEvent>(DeferCompile, TrickleDown.TrickleDown);
            try
            {
                WithUndo(asset, view, () =>
                {
                    for (int i = 0; i < batch.Count; i++)
                    {
                        var op = (JObject)batch[i].DeepClone();
                        var kind = Required(op, "kind");
                        foreach (string key in NodeReferences(kind))
                        {
                            string reference = op.Value<string>(key);
                            if (reference.StartsWith("$", StringComparison.Ordinal))
                                op[key] = aliases.Value<string>(reference);
                        }
                        try
                        {
                            string detail = RunUdonOperation(asset, view, op, true, inBatch: true);
                            if (op.Value<string>("as") is string alias) aliases[alias] = detail;
                        }
                        catch (Exception error)
                        {
                            var typed = error as XeroxMcpException;
                            var details = typed?.Details ?? new JObject();
                            details["operation_index"] = i;
                            details["kind"] = kind;
                            throw new XeroxMcpException(typed?.Code ?? "batch_operation_failed", error.Message, details);
                        }
                    }
                    if (compile)
                    {
                        compiled = true;
                        validation = ValidateGraph(asset, true);
                        if (validation.Value<bool>("valid") != true)
                            throw new XeroxMcpException("compile_failed", "The SDK could not compile the batch. The graph was restored.", validation);
                    }
                }, save: true);
            }
            catch
            {
                // Refresh the prior program only if this batch attempted to replace it.
                if (compiled) asset.RefreshProgram();
                throw;
            }
            finally
            {
                eventRoot.UnregisterCallback<ExecuteCommandEvent>(DeferCompile, TrickleDown.TrickleDown);
            }
            var result = new JObject
            {
                ["applied"] = true, ["revision"] = Inspect(asset)["revision"], ["operations"] = batch.Count,
                ["aliases"] = aliases
            };
            if (validation != null) result["validation"] = validation;
            return result;
        }

        private static string Wire(UdonGraph view, UdonGraphProgramAsset asset, JObject op, bool disconnect, bool apply, bool inBatch)
        {
            var from = Node(view, Required(op, "from"));
            var to = Node(view, Required(op, "to"));
            int output = Index(op, "output"), input = Index(op, "input");
            bool flow = op.Value<bool?>("flow") ?? false;
            var left = flow ? from.portsFlowOut.ElementAtOrDefault(output)
                : from.portsOut.TryGetValue(output, out var outPort) ? outPort : null;
            var right = flow ? to.portsFlowIn.ElementAtOrDefault(input)
                : to.portsIn.TryGetValue(input, out var inPort) ? inPort : null;
            var pins = new JObject
            {
                ["from"] = from.uid, ["to"] = to.uid, ["output"] = output, ["input"] = input,
                ["output_type"] = left == null ? null : left.portType?.FullName ?? "flow",
                ["input_type"] = right == null ? null : right.portType?.FullName ?? "flow"
            };
            if (left == null || right == null || from == to)
                throw new XeroxMcpException("invalid_connection", "Select existing ports on different nodes.", pins);
            var existing = left.connections.SingleOrDefault(edge => edge.input == right);
            if (disconnect)
            {
                if (existing == null) throw new XeroxMcpException("invalid_connection", "Those ports are not connected.", pins);
                if (apply) ApplyGraphChange(asset, view, inBatch, () => view.DeleteElements(new[] { existing }));
            }
            else
            {
                if (!view.GetCompatiblePorts(left, new NodeAdapter()).Contains(right) ||
                    existing != null || (left.capacity == Port.Capacity.Single && left.connections.Any()))
                    throw new XeroxMcpException("invalid_connection", "The ports are incompatible or occupied.", pins);
                if (apply) ApplyGraphChange(asset, view, inBatch, () =>
                {
                    var edge = new Edge { output = left, input = right };
                    to.OnDrop(view, edge);
                    if (!left.connections.Contains(edge))
                        throw new XeroxMcpException("invalid_connection", "The SDK rejected the connection.", pins);
                });
            }
            return from.uid + ":" + output + " -> " + to.uid + ":" + input;
        }

        private static void ApplyGraphChange(UdonGraphProgramAsset asset, UdonGraph view, bool inBatch, Action change)
        {
            if (inBatch) change();
            else WithUndo(asset, view, change);
        }

        private static void WithUndo(UdonGraphProgramAsset asset, UdonGraph view, Action change, bool save = false)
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
                if (save) AssetDatabase.SaveAssetIfDirty(asset);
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
            string current = Inspect(asset).Value<string>("revision");
            if (current != Required(args, "expected_revision"))
                throw new XeroxMcpException("stale_revision", "Asset changed. Inspect its current revision before writing.",
                    new JObject { ["current_revision"] = current });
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
