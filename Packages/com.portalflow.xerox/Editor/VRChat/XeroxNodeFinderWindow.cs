using System;
using System.Collections.Generic;
using System.Linq;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;

namespace PortalFlow.Xerox.VRChat.Editor
{
    [InitializeOnLoad]
    public sealed class XeroxNodeFinderWindow : EditorWindow
    {
        private const string ButtonName = "xerox-node-finder";
        private const string DoorId = "xerox.behavior.syncedDoor";
        private const string CooldownId = "xerox.recipe.cooldown";
        private static readonly Dictionary<string, (XeroxNodeEntry Entry, Action<UdonGraph, UdonGraphProgramAsset> Draw)>
            PackageWorkflows = new(StringComparer.Ordinal);
        private static double nextScan;
        private static UdonGraphWindow lastToolbarWindow;
        private UdonGraphWindow origin;
        private UdonGraphProgramAsset graphAsset;
        private string query = "";
        private string status;
        private Vector2 scroll;
        private int selected;
        private UdonPort selectedPort;
        private bool focusSearch;
        private XeroxNodeSearch cachedSearch;
        private string cachedQuery;
        private UdonPort cachedPort;
        private IReadOnlyList<XeroxNodeEntry> cachedResults;
        private GUIContent[] cachedRows;
        private XeroxHelperMode cachedHelperMode;
        private XeroxNodeSearch workflowSearch;
        private UdonGraphProgramAsset recipeDonor;
        private float duration = 3f;
        private int flowCount = 3;

        static XeroxNodeFinderWindow() => EditorApplication.update += AddGraphButton;

        public static void RegisterPackageWorkflow(XeroxNodeEntry entry, Action<UdonGraph, UdonGraphProgramAsset> draw)
        {
            PackageWorkflows[entry.Id] = (entry, draw);
        }

        private static void AddGraphButton()
        {
            if (EditorApplication.timeSinceStartup < nextScan)
                return;
            nextScan = EditorApplication.timeSinceStartup + 0.75;
            if (!(EditorWindow.focusedWindow is UdonGraphWindow window))
            {
                lastToolbarWindow = null;
                return;
            }
            if (lastToolbarWindow == window) return;
            var toolbar = window.rootVisualElement.Q("UdonToolbar");
            if (toolbar == null) return;
            XeroxUdonHelpers.Attach(window.rootVisualElement, toolbar);
            if (toolbar.Q(ButtonName) == null)
                toolbar.Add(new ToolbarButton(() => ShowFor(window))
                {
                    name = ButtonName,
                    text = XeroxStrings.Get("finder.button"),
                    tooltip = XeroxStrings.Get("finder.title")
                });
            lastToolbarWindow = window;
        }

        [MenuItem("Window/PortalFlow/Xerox Node Finder")]
        private static void ShowFromMenu() => ShowFor(EditorWindow.focusedWindow as UdonGraphWindow);

        public static void ShowFor(UdonGraphWindow window)
        {
            var finder = GetWindow<XeroxNodeFinderWindow>(XeroxStrings.Get("finder.title"));
            finder.origin = window;
            finder.graphAsset = Graph(window)?.graphProgramAsset;
            finder.selectedPort = null;
            finder.status = null;
            finder.focusSearch = true;
            finder.minSize = new Vector2(440, 420);
            finder.Show();
        }

        private static UdonGraph Graph(UdonGraphWindow window) => window == null ? null : window.rootVisualElement.Q<UdonGraph>();

        private void OnGUI()
        {
            if (HandleKeys(cachedResults?.Count ?? 0)) return;

            var graph = Graph(origin);
            EditorGUILayout.LabelField(XeroxStrings.Get("finder.graph"), graphAsset == null ? "—" : graphAsset.name);
            if (graphAsset == null || graph?.graphProgramAsset != graphAsset)
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.selectGraph"), MessageType.Info);

            GUI.SetNextControlName("XeroxSearch");
            string nextQuery = EditorGUILayout.TextField(XeroxStrings.Get("finder.search"), query);
            if (nextQuery != query)
            {
                query = nextQuery;
                selected = 0;
                scroll = Vector2.zero;
            }
            if (focusSearch)
            {
                EditorGUI.FocusTextInControl("XeroxSearch");
                focusSearch = false;
            }
            EditorGUILayout.LabelField(XeroxStrings.Get("finder.searchExamples"), EditorStyles.wordWrappedMiniLabel);

            var source = DrawPinFilter(graph);
            var search = XeroxUdonNodeCatalog.Current;
            if (cachedSearch != search || cachedQuery != query || cachedPort != selectedPort)
            {
                if (cachedSearch != search || workflowSearch == null)
                    workflowSearch = BuildSearch(search);
                cachedResults = workflowSearch.Find(query, source);
                cachedRows = null;
                cachedSearch = search;
                cachedQuery = query;
                cachedPort = selectedPort;
                selected = 0;
            }
            var helperMode = XeroxUdonHelpers.Mode;
            if (cachedRows == null || cachedHelperMode != helperMode)
            {
                cachedRows = cachedResults.Select(entry => ResultContent(entry, helperMode)).ToArray();
                cachedHelperMode = helperMode;
            }
            var results = cachedResults;
            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.MinHeight(100), GUILayout.MaxHeight(200));
            for (int i = 0; i < results.Count; i++)
            {
                if (GUILayout.Toggle(selected == i, cachedRows[i], EditorStyles.miniButton))
                    selected = i;
            }
            EditorGUILayout.EndScrollView();

            if (results.Count == 0)
            {
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.noResult"), MessageType.Info);
                return;
            }

            selected = Mathf.Clamp(selected, 0, results.Count - 1);
            var result = results[selected];
            DrawHelp(result);
            if (PackageWorkflows.TryGetValue(result.Id, out var workflow))
            {
                workflow.Draw(graph, graphAsset);
                return;
            }
            if (result.Library?.IsReference == true) return;
            if (XeroxTrailBufferRecipes.TryKind(result.Id, out var trail))
            {
                DrawTrailRecipe(graph, trail);
                return;
            }
            if (result.Id.StartsWith(XeroxFlowRecipes.IdPrefix, StringComparison.Ordinal) &&
                Enum.TryParse(result.Id.Substring(XeroxFlowRecipes.IdPrefix.Length), out XeroxFlowRecipes.Kind flow))
            {
                DrawFlowRecipe(graph, flow);
                return;
            }
            if (result.Id.StartsWith("xerox.coverage.", StringComparison.Ordinal))
            {
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.compatibilityUnavailable"), MessageType.Info);
                return;
            }
            if (result.Id == DoorId || result.Id == CooldownId)
            {
                DrawWorkflow(result.Id, graph);
                return;
            }
            bool canPlace = result.CanPlace && XeroxStockNodePlacement.SupportsEditing &&
                XeroxStockNodePlacement.IsEditable(graph, graphAsset);
            using (new EditorGUI.DisabledScope(!canPlace))
            {
                if (source == null && XeroxStockNodePlacement.CanPlaceWithManagedReceiver(result.Id) &&
                    GUILayout.Button(XeroxStrings.Get("finder.placeWithReceiver")))
                {
                    try
                    {
                        Vector2 position = graph.contentViewContainer.WorldToLocal(graph.worldBound.center);
                        string receiver = XeroxStockNodePlacement.PlaceWithManagedReceiver(graph, graphAsset, result.Id, position);
                        status = XeroxStrings.Get("finder.placedWithReceiver", result.Title, receiver);
                        origin.Focus();
                    }
                    catch (Exception error) { status = error.Message; }
                }

                if (GUILayout.Button(XeroxStrings.Get("finder.place")))
                {
                    try
                    {
                        Vector2 position = graph.contentViewContainer.WorldToLocal(graph.worldBound.center);
                        XeroxStockNodePlacement.Place(graph, graphAsset, result.Id, position, source);
                        status = XeroxStrings.Get("finder.placed", result.Title);
                        origin.Focus();
                    }
                    catch (Exception error) { status = error.Message; }
                }
            }
            if (!canPlace)
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.nativeSearch"), MessageType.Info);
            if (!string.IsNullOrWhiteSpace(status))
                EditorGUILayout.HelpBox(status, MessageType.None);
        }

        public static GUIContent ResultContent(XeroxNodeEntry entry) => ResultContent(entry, XeroxUdonHelpers.Mode);

        private static GUIContent ResultContent(XeroxNodeEntry entry, XeroxHelperMode mode)
        {
            bool reference = entry.Library?.IsReference == true;
            string kind = reference ? "finder.resultReference" :
                entry.CanPlace ? "finder.resultStock" : entry.Help == null ||
                entry.Id.StartsWith("xerox.coverage.", StringComparison.Ordinal) ? "finder.resultGuide" : "finder.resultWorkflow";
            string label = entry.Title + "  ·  " + (reference ? entry.Category : entry.Category + "  ·  " + XeroxStrings.Get(kind));
            if (mode != XeroxHelperMode.Extended)
                return new GUIContent(label, mode == XeroxHelperMode.Basic ? entry.Title : string.Empty);

            var lines = new List<string> { entry.Title, XeroxStrings.Get(kind) };
            if (reference)
            {
                lines.Add(entry.Library.bolt ?? entry.Library.blueprints);
                lines.Add(entry.Library.referenceStatus);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(entry.Help?.summary)) lines.Add(entry.Help.summary);
                if (!string.IsNullOrWhiteSpace(entry.Help?.example)) lines.Add(entry.Help.example);
                if (!string.IsNullOrWhiteSpace(entry.Help?.sync)) lines.Add(entry.Help.sync);
                if (!string.IsNullOrEmpty(entry.Library?.bolt)) lines.Add("Bolt 1.8 · " + entry.Library.bolt);
                if (!string.IsNullOrEmpty(entry.Library?.blueprints)) lines.Add("Blueprint · " + entry.Library.blueprints);
                if (!string.IsNullOrWhiteSpace(entry.Library?.boltScope)) lines.Add(entry.Library.boltScope);
                if (!string.IsNullOrWhiteSpace(entry.Library?.blueprintScope)) lines.Add(entry.Library.blueprintScope);
                if (entry.Help == null && entry.CanPlace)
                    lines.Add(XeroxUdonHelpers.DescribeStock(entry.Id));
                if (entry.CanPlace) lines.Add(entry.Id);
                lines.AddRange(entry.Pins.Take(5).Select(pin => pin.ToString()));
                if (entry.Pins.Count > 5) lines.Add(XeroxStrings.Get("finder.morePins", (entry.Pins.Count - 5).ToString()));
            }
            return new GUIContent(label, string.Join("\n", lines));
        }

        public static XeroxNodeSearch BuildSearch(XeroxNodeSearch stock)
        {
            var help = XeroxNodeSearch.LoadHelp();
            var matches = XeroxNodeSearch.LoadLibrary();
            var workflows = new[] {
                Workflow(DoorId, "finder.doorTitle", "finder.behaviors", help),
                Workflow(CooldownId, "finder.recipeTitle", "finder.recipes", help)
            };
            var library = help.Values.Where(entry => XeroxTrailBufferRecipes.TryKind(entry.id, out _) ||
                entry.id.StartsWith(XeroxFlowRecipes.IdPrefix, StringComparison.Ordinal) ||
                entry.id.StartsWith("xerox.coverage.", StringComparison.Ordinal))
                .Select(entry => new XeroxNodeEntry(entry.id, entry.title,
                    XeroxStrings.Get(XeroxTrailBufferRecipes.TryKind(entry.id, out _) ||
                        entry.id.StartsWith(XeroxFlowRecipes.IdPrefix, StringComparison.Ordinal)
                        ? "finder.recipes" : "finder.compatibility"),
                    Array.Empty<XeroxNodePin>(), entry, false, matches.TryGetValue(entry.id, out var match) ? match : null));
            return new XeroxNodeSearch(stock.Entries.Concat(workflows).Concat(library)
                .Concat(PackageWorkflows.Values.Select(workflow => workflow.Entry)), XeroxNodeSearch.LoadLibraryReferences);
        }

        private static XeroxNodeEntry Workflow(string id, string title, string category,
            IReadOnlyDictionary<string, XeroxNodeHelp> help)
        {
            help.TryGetValue(id, out var guidance);
            return new XeroxNodeEntry(id, XeroxStrings.Get(title), XeroxStrings.Get(category),
                Array.Empty<XeroxNodePin>(), guidance, false);
        }

        private void DrawTrailRecipe(UdonGraph graph, XeroxTrailBufferRecipes.Kind kind)
        {
            bool editable = XeroxStockNodePlacement.SupportsEditing && XeroxStockNodePlacement.IsEditable(graph, graphAsset);
            if (editable)
                EditorGUILayout.HelpBox(XeroxTrailBufferRecipes.Preview(graphAsset.graphData, kind), MessageType.Info);
            else
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.uneditable"), MessageType.Info);
            using (new EditorGUI.DisabledScope(!editable))
            {
                if (GUILayout.Button(XeroxStrings.Get("finder.insertRecipe")))
                {
                    try
                    {
                        Vector2 position = graph.contentViewContainer.WorldToLocal(graph.worldBound.center);
                        string prefix = XeroxTrailBufferRecipes.Insert(graph, graphAsset, kind, position);
                        status = XeroxStrings.Get("finder.trailInserted", prefix);
                        origin.Focus();
                    }
                    catch (Exception error) { status = error.Message; }
                }
            }
            if (!string.IsNullOrWhiteSpace(status))
                EditorGUILayout.HelpBox(status, MessageType.None);
        }

        private void DrawFlowRecipe(UdonGraph graph, XeroxFlowRecipes.Kind kind)
        {
            bool editable = XeroxStockNodePlacement.SupportsEditing && XeroxStockNodePlacement.IsEditable(graph, graphAsset);
            if (XeroxFlowRecipes.HasCount(kind))
                flowCount = EditorGUILayout.IntField(XeroxStrings.Get("finder.flowCount"), flowCount);
            if (editable)
                EditorGUILayout.HelpBox(XeroxFlowRecipes.Preview(graphAsset.graphData, kind), MessageType.Info);
            using (new EditorGUI.DisabledScope(!editable || !XeroxFlowRecipes.ValidCount(kind, flowCount)))
            {
                if (GUILayout.Button(XeroxStrings.Get("finder.insertRecipe")))
                {
                    try
                    {
                        Vector2 position = graph.contentViewContainer.WorldToLocal(graph.worldBound.center);
                        string prefix = XeroxFlowRecipes.Insert(graph, graphAsset, kind, flowCount, position);
                        status = XeroxStrings.Get("finder.flowInserted", prefix);
                        origin.Focus();
                    }
                    catch (Exception error) { status = error.Message; }
                }
            }
            if (!string.IsNullOrWhiteSpace(status))
                EditorGUILayout.HelpBox(status, MessageType.None);
        }

        private void DrawWorkflow(string id, UdonGraph graph)
        {
            bool editable = XeroxStockNodePlacement.SupportsEditing && XeroxStockNodePlacement.IsEditable(graph, graphAsset);
            if (id == DoorId)
            {
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.doorSample"), MessageType.Info);
                using (new EditorGUI.DisabledScope(!editable))
                {
                    if (GUILayout.Button(XeroxStrings.Get("finder.doorCall")))
                    {
                        try { XeroxDoorConversion.OpenFor(graph); }
                        catch (Exception error) { status = error.Message; }
                    }
                }
            }
            else
            {
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.recipeSample"), MessageType.Info);
                recipeDonor = EditorGUILayout.ObjectField(XeroxStrings.Get("finder.recipeDonor"), recipeDonor,
                    typeof(UdonGraphProgramAsset), false) as UdonGraphProgramAsset;
                duration = EditorGUILayout.FloatField(XeroxStrings.Get("finder.duration"), duration);
                if (editable)
                    EditorGUILayout.HelpBox(XeroxStockRecipeInsertion.Preview(graphAsset), MessageType.Info);
                using (new EditorGUI.DisabledScope(!editable || recipeDonor == null || duration <= 0 || float.IsNaN(duration) || float.IsInfinity(duration)))
                {
                    if (GUILayout.Button(XeroxStrings.Get("finder.insertRecipe")))
                    {
                        try
                        {
                            Vector2 position = graph.contentViewContainer.WorldToLocal(graph.worldBound.center);
                            string entry = XeroxStockRecipeInsertion.Insert(graph, graphAsset, recipeDonor, duration, position);
                            status = XeroxStrings.Get("finder.recipeInserted", entry);
                            origin.Focus();
                        }
                        catch (Exception error) { status = error.Message; }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(status))
                EditorGUILayout.HelpBox(status, MessageType.None);
        }

        private XeroxNodePin DrawPinFilter(UdonGraph graph)
        {
            var ports = new List<UdonPort>();
            if (graph?.graphProgramAsset == graphAsset && graph != null)
            {
                var selection = graph.selection.OfType<UdonNode>().ToArray();
                if (selection.Length == 1)
                    ports = graph.ports.OfType<UdonPort>().Where(port => port.node == selection[0]).ToList();
            }

            int current = ports.IndexOf(selectedPort) + 1;
            var labels = new[] { XeroxStrings.Get("finder.anyPin") }.Concat(ports.Select(port => Pin(port).ToString())).ToArray();
            int pick = EditorGUILayout.Popup(XeroxStrings.Get("finder.pinFilter"), current, labels);
            selectedPort = pick > 0 && pick <= ports.Count ? ports[pick - 1] : null;
            return selectedPort == null ? null : Pin(selectedPort);
        }

        private static XeroxNodePin Pin(UdonPort port) =>
            new XeroxNodePin(port.portName, port.portType, port.direction == Direction.Output, port.ClassListContains("flow"));

        private static void DrawHelp(XeroxNodeEntry entry)
        {
            EditorGUILayout.LabelField(entry.Title, EditorStyles.boldLabel);
            if (entry.Library?.IsReference == true)
            {
                EditorGUILayout.LabelField(entry.Library.bolt ?? entry.Library.blueprints, EditorStyles.wordWrappedLabel);
                EditorGUILayout.HelpBox(entry.Library.referenceStatus, MessageType.Info);
                return;
            }
            EditorGUILayout.SelectableLabel(entry.Id, EditorStyles.miniLabel, GUILayout.Height(18));
            if (!string.IsNullOrEmpty(entry.Library?.bolt))
            {
                EditorGUILayout.LabelField("Bolt 1.8 · " + entry.Library.bolt, EditorStyles.wordWrappedLabel);
                EditorGUILayout.HelpBox(entry.Library.boltScope ?? (entry.Library.boltRuntimeScenario
                    ? "A sampled Udon runtime scenario passed."
                    : "Exact Udon SDK signature match. Behavior still needs qualification."), MessageType.Info);
            }
            if (!string.IsNullOrEmpty(entry.Library?.blueprints))
            {
                EditorGUILayout.LabelField("Blueprint · " + entry.Library.blueprints, EditorStyles.wordWrappedLabel);
                EditorGUILayout.HelpBox(entry.Library.blueprintScope, MessageType.Info);
            }
            if (entry.Help == null)
                EditorGUILayout.HelpBox(XeroxStrings.Get("finder.signatureOnly"), MessageType.Info);
            else
            {
                EditorGUILayout.LabelField(entry.Help.summary, EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField(entry.Help.example, EditorStyles.wordWrappedLabel);
                if (!string.IsNullOrEmpty(entry.Help.sync))
                    EditorGUILayout.HelpBox(entry.Help.sync, MessageType.Info);
            }
            EditorGUILayout.LabelField(string.Join("\n", entry.Pins.Select(pin => pin.ToString())), EditorStyles.wordWrappedMiniLabel);
            if (entry.Help?.source != null && GUILayout.Button(XeroxStrings.Get("finder.documentation"), EditorStyles.miniButton))
                Application.OpenURL(entry.Help.source);
        }

        private bool HandleKeys(int count)
        {
            var evt = Event.current;
            if (evt.type != EventType.KeyDown)
                return false;
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.Use();
                Close();
                return true;
            }
            else if (count > 0 && (evt.keyCode == KeyCode.UpArrow || evt.keyCode == KeyCode.DownArrow))
            {
                selected = Mathf.Clamp(selected + (evt.keyCode == KeyCode.UpArrow ? -1 : 1), 0, count - 1);
                evt.Use();
                Repaint();
            }
            return false;
        }
    }
}

