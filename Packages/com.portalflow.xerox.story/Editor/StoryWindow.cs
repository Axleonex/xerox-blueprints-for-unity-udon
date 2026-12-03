using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace PortalFlow.Xerox.Story.Editor
{
    public sealed class StoryWindow : EditorWindow
    {
        private const string BlueprintPreference = "PortalFlow.Xerox.UdonGraph.BlueprintInspired";
        private const string BlueprintClass = "xerox-blueprint";
        private const string BlueprintSheetPath = "Packages/com.portalflow.xerox/Editor/VRChat/XeroxBlueprint.uss";
        private static StyleSheet blueprintSheet;
        private static event Action<StoryWindow, StoryAsset> StoryChanged;

        [SerializeField] private StoryAsset story;
        [SerializeField] private string selectedNodeId;
        private StoryGraphView graph;
        private IMGUIContainer inspector;
        private GUIStyle wrappedTextArea;
        private StoryOp newNodeOp = StoryOp.Dialogue;
        private Vector2 inspectorScroll;
        private bool showVariables;
        private string status;
        private MessageType statusType;

        [MenuItem("Window/Xerox/Story Pack")]
        public static void Open()
        {
            var window = GetWindow<StoryWindow>("Xerox Story");
            window.minSize = new Vector2(790, 440);
        }

        [OnOpenAsset]
        private static bool OpenAsset(int instanceId, int line)
        {
            if (!(EditorUtility.InstanceIDToObject(instanceId) is StoryAsset asset))
                return false;

            Open();
            GetWindow<StoryWindow>().SetStory(asset);
            return true;
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndo;
            StoryChanged += OnOtherWindowChanged;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndo;
            StoryChanged -= OnOtherWindowChanged;
        }

        public void CreateGUI()
        {
            const float dividerWidth = 8;
            rootVisualElement.Clear();
            rootVisualElement.Add(new IMGUIContainer(DrawToolbar));

            var workspace = new TwoPaneSplitView(1, 320, TwoPaneSplitViewOrientation.Horizontal)
            {
                viewDataKey = "xerox-story-workspace"
            };
            workspace.style.flexGrow = 1;
            workspace.style.minHeight = 0;

            graph = new StoryGraphView(this);
            workspace.Add(graph);

            var detailsPane = new VisualElement();
            detailsPane.style.minHeight = 0;
            detailsPane.style.paddingLeft = 8 + dividerWidth;
            detailsPane.style.paddingRight = 8;
            detailsPane.style.paddingTop = 8;
            inspector = new IMGUIContainer(DrawInspector);
            inspector.style.flexGrow = 1;
            inspector.style.minHeight = 0;
            detailsPane.Add(inspector);
            workspace.Add(detailsPane);

            var divider = workspace.Q("unity-dragline-anchor");
            divider.style.width = dividerWidth;
            divider.tooltip = "Drag to resize node details";
            divider.style.backgroundColor = new Color(0.42f, 0.46f, 0.51f);
            workspace.Q("unity-dragline").style.opacity = 0;

            // Unity lets docked tabs become narrower than their floating minimum size.
            workspace.RegisterCallback<GeometryChangedEvent>(change =>
            {
                graph.style.minWidth = Mathf.Min(260, change.newRect.width * 0.32f);
                detailsPane.style.minWidth = Mathf.Min(220, change.newRect.width * 0.60f);
            });
            rootVisualElement.Add(workspace);

            ReconcileBlueprintTheme();
            workspace.schedule.Execute(ReconcileBlueprintTheme).Every(250);
            RebuildGraph(true);
        }

        private void ReconcileBlueprintTheme()
        {
            var root = rootVisualElement;
            bool enabled = EditorPrefs.GetBool(BlueprintPreference, false);
            if (enabled == root.ClassListContains(BlueprintClass))
                return;

            if (enabled)
            {
                if (blueprintSheet == null)
                    blueprintSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(BlueprintSheetPath);
                if (blueprintSheet == null)
                    return;
                root.styleSheets.Add(blueprintSheet);
            }
            else if (blueprintSheet != null)
                root.styleSheets.Remove(blueprintSheet);

            root.EnableInClassList(BlueprintClass, enabled);
        }

        public static StoryAsset CreateExample()
        {
            var story = CreateInstance<StoryAsset>();
            story.name = "Two-Path Story";
            if (string.IsNullOrEmpty(story.StoryId))
                story.StoryId = NewId();

            var start = CreateNode(StoryOp.Start, new Vector2(20, 150));
            var introduction = CreateNode(StoryOp.Dialogue, new Vector2(260, 150));
            introduction.Speaker = "Guide";
            introduction.Text = "The path splits at the river.";

            var choice = CreateNode(StoryOp.Choice, new Vector2(500, 150));
            choice.Text = "Which way will you go?";

            var crossing = CreateNode(StoryOp.Dialogue, new Vector2(790, 45));
            crossing.Text = "You cross the bridge into the village.";
            var trail = CreateNode(StoryOp.Dialogue, new Vector2(790, 260));
            trail.Text = "You follow the trail into the hills.";
            var end = CreateNode(StoryOp.End, new Vector2(1060, 150));

            story.Entry = start.Id;
            start.Next = introduction.Id;
            introduction.Next = choice.Id;
            choice.Choices.Clear();
            choice.Choices.Add(new StoryChoice { Label = "Cross the bridge", Target = crossing.Id });
            choice.Choices.Add(new StoryChoice { Label = "Follow the trail", Target = trail.Id });
            crossing.Next = end.Id;
            trail.Next = end.Id;
            story.Nodes.AddRange(new[] { start, introduction, choice, crossing, trail, end });
            return story;
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("New Story", EditorStyles.toolbarButton))
                    CreateStarterAsset();

                var selected = EditorGUILayout.ObjectField(story, typeof(StoryAsset), false,
                    GUILayout.MinWidth(110), GUILayout.MaxWidth(230)) as StoryAsset;
                if (selected != story)
                    SetStory(selected);

                using (new EditorGUI.DisabledScope(story == null))
                {
                    newNodeOp = (StoryOp)EditorGUILayout.EnumPopup(newNodeOp, EditorStyles.toolbarPopup,
                        GUILayout.Width(110));
                    if (GUILayout.Button("Add Node", EditorStyles.toolbarButton))
                        AddNode();
                    if (GUILayout.Button("Frame", EditorStyles.toolbarButton))
                        graph.FrameAll();
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Save", EditorStyles.toolbarButton))
                        AssetDatabase.SaveAssetIfDirty(story);
                    if (GUILayout.Button("Validate", EditorStyles.toolbarButton))
                        Validate();
                    if (GUILayout.Button("Bake Prefab", EditorStyles.toolbarButton))
                        Bake();
                }
            }
        }

        private void DrawInspector()
        {
            if (story == null)
            {
                EditorGUILayout.HelpBox("Create a starter story or open a Story asset from this project.",
                    MessageType.Info);
                if (GUILayout.Button("Create a Two-Path Story"))
                    CreateStarterAsset();
                return;
            }

            using (var scroll = new EditorGUILayout.ScrollViewScope(inspectorScroll))
            {
                inspectorScroll = scroll.scrollPosition;
                if (!string.IsNullOrEmpty(status))
                    EditorGUILayout.HelpBox(status, statusType);

                EditorGUILayout.LabelField(story.name, EditorStyles.boldLabel);
                SetField(story.AutoStart, EditorGUILayout.Toggle("Start automatically", story.AutoStart),
                    value => story.AutoStart = value);
                SetField(story.PersistentCheckpoints,
                    EditorGUILayout.Toggle("Save checkpoints", story.PersistentCheckpoints),
                    value => story.PersistentCheckpoints = value);

                showVariables = EditorGUILayout.Foldout(showVariables, "Variables", true);
                if (showVariables)
                    DrawVariables();

                var node = story.Nodes.FirstOrDefault(item => item != null && item.Id == selectedNodeId);
                if (node == null)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.HelpBox("Select a graph node to edit its settings.", MessageType.Info);
                    return;
                }

                EditorGUILayout.Space();
                EditorGUILayout.LabelField(ObjectNames.NicifyVariableName(node.Op.ToString()), EditorStyles.boldLabel);
                EditText("Scene", node.Scene, value => node.Scene = value);
                DrawNodeFields(node);
            }
        }

        private void DrawVariables()
        {
            for (int i = 0; i < story.Variables.Count; i++)
            {
                var variable = story.Variables[i];
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditText("Name", variable.Name, value => variable.Name = value);
                    EditText("Scene scope", variable.Scene, value => variable.Scene = value);
                    SetField(variable.Type, (StoryValueType)EditorGUILayout.EnumPopup("Type", variable.Type),
                        value => variable.Type = value);
                    EditText("Default", variable.Default, value => variable.Default = value);
                    if (GUILayout.Button("Remove Variable"))
                    {
                        Record("Remove story variable");
                        story.Variables.RemoveAt(i);
                        Changed();
                        return;
                    }
                }
            }

            if (GUILayout.Button("Add Variable"))
            {
                Record("Add story variable");
                int suffix = 1;
                while (story.Variables.Any(variable => variable.Name == "variable" + suffix))
                    suffix++;
                story.Variables.Add(new StoryVariable
                {
                    Name = "variable" + suffix, Scene = "", Type = StoryValueType.Bool, Default = "false"
                });
                Changed();
            }
        }

        private void DrawNodeFields(StoryNode node)
        {
            switch (node.Op)
            {
                case StoryOp.Start:
                    if (story.Entry == node.Id)
                        EditorGUILayout.LabelField("Story entry");
                    else if (GUILayout.Button("Set as Entry"))
                    {
                        SetField(story.Entry, node.Id, value => story.Entry = value);
                        RebuildGraph();
                    }
                    break;
                case StoryOp.Dialogue:
                    EditText("Speaker", node.Speaker, value => node.Speaker = value);
                    EditMultiline("Dialogue", node.Text, value => node.Text = value);
                    break;
                case StoryOp.Choice:
                    EditMultiline("Prompt", node.Text, value => node.Text = value);
                    DrawChoices(node);
                    break;
                case StoryOp.Branch:
                    EditText("Condition", node.Condition, value => node.Condition = value);
                    break;
                case StoryOp.Set:
                    EditText("Variable", node.Variable, value => node.Variable = value);
                    EditText("Operation", node.Operation, value => node.Operation = value);
                    EditText("Value", node.Text, value => node.Text = value);
                    break;
                case StoryOp.Label:
                    EditText("Label", node.Text, value => node.Text = value);
                    break;
                case StoryOp.Signal:
                    EditText("Udon event", node.Text, value => node.Text = value);
                    break;
                case StoryOp.Wait:
                    SetField(node.Number, EditorGUILayout.DelayedFloatField("Seconds", node.Number),
                        value => node.Number = value);
                    break;
                case StoryOp.Background:
                    DrawSprite(node);
                    SetField(node.Flag, EditorGUILayout.Toggle("Clear portraits", node.Flag),
                        value => node.Flag = value);
                    break;
                case StoryOp.Show:
                    SetField(node.Slot, EditorGUILayout.IntSlider("Portrait slot", node.Slot, 0, 2),
                        value => node.Slot = value);
                    goto case StoryOp.Expression;
                case StoryOp.Expression:
                    EditText("Expression", node.Text, value => node.Text = value);
                    DrawSprite(node);
                    goto case StoryOp.Hide;
                case StoryOp.Hide:
                    EditText("Character", node.Character, value => node.Character = value);
                    break;
                case StoryOp.PlayMusic:
                case StoryOp.PlaySound:
                    SetField(node.Audio, EditorGUILayout.ObjectField("Clip", node.Audio, typeof(AudioClip), false)
                        as AudioClip, value => node.Audio = value);
                    SetField(node.Volume, EditorGUILayout.Slider("Volume", node.Volume, 0, 1),
                        value => node.Volume = value);
                    SetField(node.Flag, EditorGUILayout.Toggle(
                        node.Op == StoryOp.PlayMusic ? "Loop" : "Wait for clip", node.Flag), value => node.Flag = value);
                    break;
            }
        }

        private void DrawChoices(StoryNode node)
        {
            for (int i = 0; i < node.Choices.Count; i++)
            {
                var option = node.Choices[i];
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditMultiline("Option", option.Label, value => option.Label = value);
                    EditText("Condition", option.Condition, value => option.Condition = value);
                    if (GUILayout.Button("Remove Option"))
                    {
                        Record("Remove story option");
                        node.Choices.RemoveAt(i);
                        Changed();
                        RebuildGraph();
                        return;
                    }
                }
            }

            using (new EditorGUI.DisabledScope(node.Choices.Count >= 8))
            {
                if (GUILayout.Button("Add Option"))
                {
                    Record("Add story option");
                    node.Choices.Add(new StoryChoice { Label = "Option " + (node.Choices.Count + 1) });
                    Changed();
                    RebuildGraph();
                }
            }
        }

        private void DrawSprite(StoryNode node)
        {
            SetField(node.Sprite, EditorGUILayout.ObjectField("Sprite", node.Sprite, typeof(Sprite), false) as Sprite,
                value => node.Sprite = value);
        }

        private void EditText(string label, string current, Action<string> apply)
        {
            var previous = current ?? string.Empty;
            SetField(previous, EditorGUILayout.DelayedTextField(label, previous), apply);
        }

        private void EditMultiline(string label, string current, Action<string> apply)
        {
            wrappedTextArea ??= new GUIStyle(EditorStyles.textArea)
            {
                wordWrap = true,
                stretchWidth = true
            };

            var previous = current ?? string.Empty;
            EditorGUILayout.LabelField(label);
            // Measure the height at the inspector width, even for text with a very long word.
            SetField(previous, EditorGUILayout.TextArea(previous, wrappedTextArea, GUILayout.MinWidth(1)), apply);
        }

        private bool SetField<T>(T current, T value, Action<T> apply)
        {
            if (EqualityComparer<T>.Default.Equals(current, value))
                return false;

            Record("Edit story");
            apply(value);
            Changed();
            return true;
        }

        private void CreateStarterAsset()
        {
            string path = EditorUtility.SaveFilePanelInProject("New Xerox Story", "New Xerox Story", "asset",
                "Choose where to save the story asset.");
            if (string.IsNullOrEmpty(path))
                return;

            var asset = CreateExample();
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath(path));
            AssetDatabase.SaveAssetIfDirty(asset);
            SetStory(asset);
            EditorGUIUtility.PingObject(asset);
        }

        private void AddNode()
        {
            Record("Add story node");
            var center = graph.contentViewContainer.WorldToLocal(graph.worldBound.center);
            var node = CreateNode(newNodeOp, center);
            var selected = story.Nodes.FirstOrDefault(item => item != null && item.Id == selectedNodeId);
            if (selected != null)
                node.Scene = selected.Scene;
            story.Nodes.Add(node);
            if (node.Op == StoryOp.Start && string.IsNullOrEmpty(story.Entry))
                story.Entry = node.Id;
            selectedNodeId = node.Id;
            Changed();
            RebuildGraph();
        }

        private static StoryNode CreateNode(StoryOp op, Vector2 position)
        {
            var node = new StoryNode { Id = NewId(), Op = op, Position = position };
            if (op == StoryOp.Choice)
            {
                node.Choices.Add(new StoryChoice { Label = "Option 1" });
                node.Choices.Add(new StoryChoice { Label = "Option 2" });
            }

            return node;
        }

        private static string NewId() => Guid.NewGuid().ToString("N");

        private void SetStory(StoryAsset asset)
        {
            story = asset;
            selectedNodeId = null;
            inspectorScroll = Vector2.zero;
            status = null;
            RebuildGraph(true);
        }

        private void RebuildGraph(bool frame = false)
        {
            if (graph == null)
                return;

            string selectionId = selectedNodeId;
            graph.Load(story);
            graph.SelectNode(selectionId);
            if (frame && story != null && story.Nodes.Count > 0)
                graph.schedule.Execute(() => graph.FrameAll());
            RefreshInspector();
        }

        private void OnUndo()
        {
            status = null;
            RebuildGraph();
        }

        private void OnOtherWindowChanged(StoryWindow sender, StoryAsset changed)
        {
            if (sender != this && changed == story)
                OnUndo();
        }

        private void RefreshInspector()
        {
            inspector?.MarkDirtyRepaint();
            Repaint();
        }

        private void Record(string action) => Undo.RegisterCompleteObjectUndo(story, action);

        private void Changed()
        {
            EditorUtility.SetDirty(story);
            status = null;
            graph?.RefreshCard(selectedNodeId);
            RefreshInspector();
            StoryChanged?.Invoke(this, story);
        }

        private void Validate()
        {
            try
            {
                StoryCompiler.Compile(story);
                SetStatus("Story is valid. " + story.Nodes.Count + " nodes and " + story.Variables.Count + " variables.",
                    MessageType.Info);
            }
            catch (InvalidOperationException error)
            {
                SetStatus(error.Message, MessageType.Error);
            }
        }

        private void Bake()
        {
            string path = EditorUtility.SaveFilePanelInProject("Bake Xerox Story Prefab", story.name, "prefab",
                "Choose a prefab path for this story.");
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                var prefab = StoryPrefabBaker.Bake(story, path);
                AssetDatabase.SaveAssetIfDirty(story);
                EditorGUIUtility.PingObject(prefab);
                SetStatus("Baked " + path, MessageType.Info);
            }
            catch (InvalidOperationException error)
            {
                SetStatus(error.Message, MessageType.Error);
            }
        }

        private void SetStatus(string message, MessageType type)
        {
            status = message;
            statusType = type;
            RefreshInspector();
        }

        private sealed class StoryGraphView : GraphView
        {
            private readonly StoryWindow window;
            private readonly Dictionary<string, StoryNodeView> cards = new(StringComparer.Ordinal);
            private bool loading;

            public StoryGraphView(StoryWindow window)
            {
                this.window = window;
                SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
                var grid = new GridBackground {name = "bg"};
                Insert(0, grid);
                grid.StretchToParentSize();
                this.AddManipulator(new ContentDragger());
                this.AddManipulator(new SelectionDragger());
                this.AddManipulator(new RectangleSelector());
                graphViewChanged = OnGraphChanged;
            }

            public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
            {
                return ports.Where(port => port.direction != startPort.direction &&
                    port.node != startPort.node && port.portType == startPort.portType).ToList();
            }

            public void Load(StoryAsset source)
            {
                loading = true;
                try
                {
                    ClearSelection();
                    DeleteElements(graphElements.ToList());
                    cards.Clear();
                    if (source == null)
                        return;

                    foreach (var node in source.Nodes)
                    {
                        if (node == null || string.IsNullOrEmpty(node.Id) || cards.ContainsKey(node.Id))
                            continue;
                        var card = new StoryNodeView(node, this, source.Entry == node.Id);
                        cards.Add(node.Id, card);
                        AddElement(card);
                    }

                    foreach (var card in cards.Values)
                    {
                        foreach (var output in card.Outputs)
                        {
                            string target = ((StoryLink)output.userData).Read();
                            if (!string.IsNullOrEmpty(target) && cards.TryGetValue(target, out var destination))
                                AddElement(output.ConnectTo(destination.Input));
                        }
                    }
                }
                finally
                {
                    loading = false;
                }
            }

            public void SelectNode(string id)
            {
                window.selectedNodeId = null;
                if (!string.IsNullOrEmpty(id) && cards.TryGetValue(id, out var card))
                    AddToSelection(card);
            }

            public void RefreshCard(string id)
            {
                if (!string.IsNullOrEmpty(id) && cards.TryGetValue(id, out var card))
                    card.RefreshSummary();
            }

            public void SelectionChanged(StoryNodeView card, bool selected)
            {
                if (loading)
                    return;
                if (selected)
                    window.selectedNodeId = card.Data.Id;
                else if (window.selectedNodeId == card.Data.Id)
                    window.selectedNodeId = selection.OfType<StoryNodeView>()
                        .LastOrDefault(other => other != card)?.Data.Id;
                window.RefreshInspector();
            }

            private GraphViewChange OnGraphChanged(GraphViewChange change)
            {
                if (loading || window.story == null)
                    return change;

                var removedEdges = change.elementsToRemove?.OfType<Edge>().ToArray() ?? Array.Empty<Edge>();
                var removedNodes = change.elementsToRemove?.OfType<StoryNodeView>().ToArray() ?? Array.Empty<StoryNodeView>();
                var addedEdges = change.edgesToCreate ?? new List<Edge>();
                var movedNodes = change.movedElements?.OfType<StoryNodeView>().ToArray() ?? Array.Empty<StoryNodeView>();

                if (removedEdges.Length == 0 && removedNodes.Length == 0 && addedEdges.Count == 0 && movedNodes.Length == 0)
                    return change;

                window.Record("Edit story graph");
                foreach (var edge in removedEdges)
                {
                    if (edge.output?.userData is StoryLink link && edge.input?.node is StoryNodeView target &&
                        link.Read() == target.Data.Id)
                        link.Write(string.Empty);
                }

                foreach (var card in removedNodes)
                {
                    RemoveNode(card.Data);
                    cards.Remove(card.Data.Id);
                }

                foreach (var edge in addedEdges)
                {
                    if (edge.output?.userData is StoryLink link && edge.input?.node is StoryNodeView target)
                        link.Write(target.Data.Id);
                }

                foreach (var card in movedNodes)
                    card.Data.Position = card.GetPosition().position;

                window.Changed();
                return change;
            }

            private void RemoveNode(StoryNode node)
            {
                var source = window.story;
                source.Nodes.Remove(node);
                if (source.Entry == node.Id)
                    source.Entry = string.Empty;
                if (window.selectedNodeId == node.Id)
                    window.selectedNodeId = null;

                foreach (var remaining in source.Nodes)
                {
                    if (remaining.Next == node.Id) remaining.Next = string.Empty;
                    if (remaining.Else == node.Id) remaining.Else = string.Empty;
                    if (remaining.Target == node.Id) remaining.Target = string.Empty;
                    foreach (var choice in remaining.Choices)
                    {
                        if (choice.Target == node.Id)
                            choice.Target = string.Empty;
                    }
                }
            }
        }

        private sealed class StoryLink
        {
            public Func<string> Read { get; }
            public Action<string> Write { get; }

            public StoryLink(Func<string> read, Action<string> write)
            {
                Read = read;
                Write = write;
            }
        }

        private sealed class StoryNodeView : Node
        {
            private readonly StoryGraphView owner;
            private readonly Label summary = new Label();
            public StoryNode Data { get; }
            public Port Input { get; }
            public List<Port> Outputs { get; } = new();

            public StoryNodeView(StoryNode data, StoryGraphView owner, bool isEntry)
            {
                Data = data;
                this.owner = owner;
                title = ObjectNames.NicifyVariableName(data.Op.ToString()) + (isEntry ? " (Entry)" : "");
                SetBlueprintStyle(data.Op);
                SetPosition(new Rect(data.Position, new Vector2(185, 85)));
                style.minWidth = 185;
                summary.style.maxWidth = 205;
                summary.style.paddingLeft = 8;
                summary.style.paddingRight = 8;
                summary.style.whiteSpace = WhiteSpace.Normal;
                extensionContainer.Add(summary);

                Input = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(StoryLink));
                Input.portName = "In";
                inputContainer.Add(Input);

                switch (data.Op)
                {
                    case StoryOp.Choice:
                        for (int i = 0; i < data.Choices.Count; i++)
                        {
                            var choice = data.Choices[i];
                            AddOutput(ChoicePortName(i), () => choice.Target, target => choice.Target = target);
                        }
                        break;
                    case StoryOp.Branch:
                        AddOutput("True", () => data.Next, target => data.Next = target);
                        AddOutput("False", () => data.Else, target => data.Else = target);
                        break;
                    case StoryOp.Jump:
                        AddOutput("Destination", () => data.Target, target => data.Target = target);
                        break;
                    case StoryOp.Call:
                        AddOutput("Destination", () => data.Target, target => data.Target = target);
                        AddOutput("Continue", () => data.Next, target => data.Next = target);
                        break;
                    case StoryOp.End:
                    case StoryOp.Return:
                        break;
                    default:
                        AddOutput("Next", () => data.Next, target => data.Next = target);
                        break;
                }

                RefreshSummary();
                expanded = true;
                RefreshExpandedState();
                RefreshPorts();
            }

            private void SetBlueprintStyle(StoryOp op)
            {
                // GraphView's node parts match the shared Xerox Udon stylesheet selectors.
                AddToClassList("UdonNode");
                switch (op)
                {
                    case StoryOp.Start:
                    case StoryOp.End:
                    case StoryOp.Label:
                        AddToClassList("Event");
                        break;
                    case StoryOp.Choice:
                    case StoryOp.Branch:
                        AddToClassList("branch");
                        break;
                    case StoryOp.Set:
                        AddToClassList("Set");
                        break;
                }

                var shadow = new VisualElement {pickingMode = PickingMode.Ignore};
                shadow.style.position = Position.Absolute;
                shadow.AddToClassList("xerox-soft-bubble-shadow");
                var parent = mainContainer.parent;
                parent.hierarchy.Insert(parent.IndexOf(mainContainer), shadow);
            }

            public void RefreshSummary()
            {
                string detail = Data.Op switch
                {
                    StoryOp.Dialogue => string.IsNullOrWhiteSpace(Data.Speaker)
                        ? Data.Text : Data.Speaker + ": " + Data.Text,
                    StoryOp.Choice or StoryOp.Label or StoryOp.Signal => Data.Text,
                    StoryOp.Branch => Data.Condition,
                    StoryOp.Set => Data.Variable,
                    StoryOp.Show or StoryOp.Hide or StoryOp.Expression => Data.Character,
                    _ => null
                };
                detail = detail?.Trim();
                summary.text = detail?.Length > 65 ? detail.Substring(0, 62) + "..." : detail;
                summary.style.display = string.IsNullOrWhiteSpace(detail) ? DisplayStyle.None : DisplayStyle.Flex;

                if (Data.Op == StoryOp.Choice)
                {
                    for (int i = 0; i < Mathf.Min(Outputs.Count, Data.Choices.Count); i++)
                    {
                        string label = ChoicePortName(i);
                        Outputs[i].portName = label.Replace('\r', ' ').Replace('\n', ' ');
                        Outputs[i].tooltip = label;
                    }
                }
            }

            private string ChoicePortName(int index)
            {
                string label = Data.Choices[index].Label;
                return string.IsNullOrWhiteSpace(label) ? "Option " + (index + 1) : label;
            }

            public override void OnSelected()
            {
                base.OnSelected();
                owner.SelectionChanged(this, true);
            }

            public override void OnUnselected()
            {
                base.OnUnselected();
                owner.SelectionChanged(this, false);
            }

            private void AddOutput(string label, Func<string> read, Action<string> write)
            {
                var port = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single,
                    typeof(StoryLink));
                port.portName = label;
                port.userData = new StoryLink(read, write);
                if (Data.Op == StoryOp.Choice && port.Q<Label>("type") is Label caption)
                {
                    caption.style.maxWidth = 140;
                    caption.style.whiteSpace = WhiteSpace.NoWrap;
                    caption.style.overflow = Overflow.Hidden;
                    caption.style.textOverflow = TextOverflow.Ellipsis;
                }
                Outputs.Add(port);
                outputContainer.Add(port);
            }
        }
    }
}
