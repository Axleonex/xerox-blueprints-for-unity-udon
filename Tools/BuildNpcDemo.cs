using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PortalFlow.Xerox.Story;
using PortalFlow.Xerox.Story.Editor;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VRC.Core;
using VRC.SDK3.Components;
using VRC.Udon;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram;
using VRC.Udon.Graph;
using VRC.Udon.Serialization;

public static class BuildNpcDemo
{
    public const string Root = "Assets/XeroxNpcDemo";
    public const string Content = Root + "/Generated";
    public const string WorkflowScreenshots = Root + "/WorkflowScreenshots";
    private const string District = "Assets/XeroxDistrict";
    public const string ScenePath = District + "/Xerox Testing world.unity";

    // Room construction and layout mutations are for disposable test fixtures only.
    private const string FixturePath = Content + "/NpcFixture.unity";
    public const string WorkflowPagesGraph = Content + "/WorkflowPages.asset";
    public const string BexGraph = Content + "/Bex_Blueprints.asset";
    public const string LockGraph = Content + "/Lock_Hybrid.asset";
    public const string ParticleGraph = Content + "/ParticleControls.asset";
    public const string BeaconLightGraph = Content + "/BeaconLightControls.asset";
    public const string RoomLightGraph = Content + "/RoomLightControls.asset";
    public const string ShaderGlowGraph = Content + "/ShaderGlowControls.asset";
    public const string ReactionGraph = Content + "/RoomReactions.asset";
    public const string StandardJumpGraph = Content + "/StandardJump.asset";
    public const string EffectsRoot = "Effects controls";
    private const float StationSpacing = 3.9f;
    private const string XeroxIntroduction = "Xerox introduction";
    private const string XeroxUdonIntroduction = "Xerox is a free Unity tool that brings Blueprint-style workflows to the VRChat Udon SDK. Connect player actions to lights, particles, and other world effects.";
    private const string XeroxGitHubGuide = "GitHub guide  https://github.com/Axleonex/xerox";
    private const string IntroductionTryIt = "Talk to Bex, Tero, and Lock to try three ways to build dialogue. Try the wall controls to see how Lock reacts.";
    private const string EffectsInstruction = "Try these controls to change the room and see how Lock reacts.";

    private static readonly Color Indigo = new Color(.36f, .43f, .88f);
    private static readonly Color Teal = new Color(.11f, .63f, .57f);
    private static readonly Color Amber = new Color(.93f, .50f, .21f);
    private static readonly Color Paper = new Color(.91f, .92f, .94f);
    private static readonly Color Ink = new Color(.058f, .075f, .11f);
    private static readonly Color Muted = new Color(.68f, .73f, .81f);

    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        int exit = 1;
        try
        {
            Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
            Require(Application.unityVersion == "2022.3.22f1" &&
                UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.vrchat.worlds/package.json")?.version == "3.10.6",
                "Expected the pinned Unity and Worlds SDK.");
            Require(!AssetDatabase.IsValidFolder(Content), "Generated demo assets already exist.");
            AssetDatabase.CreateFolder(Root, "Generated");
            AssetDatabase.CreateFolder(Content, "Materials");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildRoom();

            var bex = Station("Bex", "XEROX BLUEPRINTS", "A dialogue box built in Udon", "h", -StationSpacing, Teal);
            var tero = Station("Tero", "STORY PACK", "Branching conversation", "a", 0f, Indigo);
            var lockStation = Station("Lock", "HYBRID", "A conversation and room reactions", "p", StationSpacing, Amber);

            var teroStory = MakeTero();
            var teroPlayer = PlaceStory(teroStory, tero.transform, Indigo);
            var teroBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(teroPlayer);
            CreateTalkButton(tero.transform, Indigo, teroBacking, "Restart");

            var bexPanel = MakeBlueprintBox(bex.transform);
            var bexBehaviour = BuildBlueprints(bex, bexPanel);
            CreateTalkButton(bex.transform, Teal, bexBehaviour, "OpenDialogue");
            WireBexButtons(bexPanel, bexBehaviour);
            bexPanel.gameObject.SetActive(false);

            var lockStory = MakeLock();
            var lockPlayer = PlaceStory(lockStory, lockStation.transform, Amber);
            var lockBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(lockPlayer);
            var sun = Beacon("Sun beacon", lockStation.transform, new Vector3(-1.03f, .21f, -.26f), new Color(1f, .64f, .22f));
            var moon = Beacon("Moon beacon", lockStation.transform, new Vector3(-.57f, .21f, -.26f), new Color(.35f, .69f, 1f));
            sun.SetActive(false);
            moon.SetActive(false);
            AddEffects(lockStation.transform);
            AddRoomReactions(tero.transform, bex.transform, lockStation.transform);
            var lockBehaviour = BuildHybrid(lockStation, lockBacking, sun, moon, GameObject.Find(EffectsRoot).transform);
            CreateTalkButton(lockStation.transform, Amber, lockBehaviour, "OpenDialogue");
            ExplainComparison(tero.transform, bex.transform, lockStation.transform);

            Require(EditorSceneManager.SaveScene(scene, FixturePath), "Could not save the demo scene.");
            AssetDatabase.SaveAssets();
            ValidateScene();
            PreviewEffects(output);
            Preview(output, teroPlayer, lockPlayer, bexPanel.gameObject);
            Export(output);

            File.WriteAllText(Path.Combine(output, "BUILD-PASS.txt"), FixturePath);
            exit = 0;
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "BUILD-ERROR.txt"), error.ToString());
            Debug.LogException(error);
        }
        EditorApplication.Exit(exit);
    }

    private static void BuildRoom()
    {
        var descriptorObject = new GameObject("VRChat World");
        var description = descriptorObject.AddComponent<VRCSceneDescriptor>();
        var pipeline = descriptorObject.GetComponent<PipelineManager>() ?? descriptorObject.AddComponent<PipelineManager>();
        Require(string.IsNullOrEmpty(pipeline.blueprintId), "A new local world must have a blank blueprint ID.");
        AddStandardJump(descriptorObject);

        var spawn = new GameObject("Spawn").transform;
        spawn.position = new Vector3(0, .15f, -4.3f);
        description.spawns = new[] { spawn };
        var floor = Material("Floor", new Color(.22f, .25f, .31f));
        var wall = Material("Walls", new Color(.64f, .68f, .73f));
        var trim = Material("Trim", new Color(.105f, .14f, .19f));
        Cube("Floor", null, new Vector3(0, -.16f, 0), new Vector3(13.8f, .32f, 12.2f), floor);
        Cube("Back wall", null, new Vector3(0, 2.25f, 4.25f), new Vector3(13.8f, 4.5f, .22f), wall);
        Cube("Left wall", null, new Vector3(-6.9f, 2.25f, -.5f), new Vector3(.25f, 4.5f, 9.7f), wall);
        Cube("Right wall", null, new Vector3(6.9f, 2.25f, -.5f), new Vector3(.25f, 4.5f, 9.7f), wall);
        Cube("Baseboard", null, new Vector3(0, .16f, 4.1f), new Vector3(13.8f, .32f, .18f), trim);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.64f, .69f, .78f);
        var key = new GameObject("Soft overhead light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = .92f;
        key.color = new Color(1f, .95f, .87f);
        key.transform.rotation = Quaternion.Euler(44, -24, 0);
    }

    public static void AddStandardJump(GameObject world)
    {
        var graph = new StockGraph();
        var player = graph.Add("VRCSDKBaseNetworking.__get_LocalPlayer__VRCSDKBaseVRCPlayerApi", 30, 180,
            Array.Empty<string>(), Array.Empty<string>());
        var jump = graph.Add("VRCSDKBaseVRCPlayerApi.__SetJumpImpulse__SystemSingle__SystemVoid", 345, 30,
            new[] {Wire(player), ""}, new[] {""}, Value<VRC.SDKBase.VRCPlayerApi>(null), Value(3f));
        graph.Add("Event_Start", 30, 30, Array.Empty<string>(), new[] {jump.uid});
        var behaviour = graph.Save(StandardJumpGraph, world, "");
        behaviour.SyncMethod = VRC.SDKBase.Networking.SyncType.None;
    }

    private static GameObject Station(string title, string badge, string description, string model, float x, Color tint)
    {
        var root = new GameObject(title);
        root.transform.position = new Vector3(x, 0, 1.35f);
        var slate = Material(title + " slate", Ink);
        var accent = Material(title + " accent", tint);
        Cube("Platform", root.transform, new Vector3(0, .065f, .09f), new Vector3(3.54f, .13f, 1.62f), slate);
        Cube("Platform stripe", root.transform, new Vector3(0, .135f, -.71f), new Vector3(3.54f, .03f, .045f), accent);

        string path = Root + "/Models/character-" + model + ".fbx";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Require(asset != null, "Missing imported Kenney model " + path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
        instance.name = title + " - Kenney character " + model;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/texture-" + model + ".png");
        Require(texture != null, "Missing Kenney texture " + model);
        var skin = Material(title + " skin", Color.white, texture);
        var renderers = instance.GetComponentsInChildren<Renderer>();
        Require(renderers.Length > 0, "The Kenney model has no renderers.");
        foreach (var renderer in renderers)
            renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => skin).ToArray();
        instance.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var bounds = BoundsFor(renderers);
        Require(bounds.size.y > .001f, "The Kenney model has no usable height.");
        instance.transform.localScale *= 1.66f / bounds.size.y;
        bounds = BoundsFor(renderers);
        var destination = root.transform.TransformPoint(new Vector3(-.80f, .135f, .24f));
        instance.transform.position += destination - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        if (title != "Tero")
        {
            var hit = root.AddComponent<BoxCollider>();
            hit.center = root.transform.InverseTransformPoint(BoundsFor(renderers).center);
            hit.size = new Vector3(.92f, 1.64f, .62f);
        }

        var sign = CanvasAt("Station title", root.transform, new Vector3(0, 2.36f, .15f), new Vector2(740, 235), .0037f);
        var plate = Panel(sign.transform, "Plate", Vector2.zero, new Vector2(740, 227), Ink);
        Panel(plate.transform, "Accent", new Vector2(-366, 0), new Vector2(8, 227), tint);
        TextAt(plate.transform, "Mode", badge, new Vector2(14, 76), new Vector2(654, 39), 25, TextAnchor.MiddleLeft, tint, true);
        TextAt(plate.transform, "Speaker", title, new Vector2(14, 11), new Vector2(654, 73), 58, TextAnchor.MiddleLeft, Paper, true);
        TextAt(plate.transform, "About", description, new Vector2(14, -66), new Vector2(654, 48), 27, TextAnchor.MiddleLeft, Muted);
        return root;
    }

    private static StoryAsset MakeTero()
    {
        var start = Node("mira-start", StoryOp.Start, 0, 30);
        var intro = Node("mira-intro", StoryOp.Dialogue, 210, 30, "I collect candles. When I come home from a trip, I bring back something that smells like the place.");
        intro.Speaker = "Tero";
        var shelf = Node("tero-shelf", StoryOp.Dialogue, 440, 30, "My two favorites are a birthday candle and a blue one from a rainy weekend.");
        shelf.Speaker = "Tero";
        var choice = Node("mira-choice", StoryOp.Choice, 680, 30, "Which candle do you want to hear about?");
        var river = Node("mira-river", StoryOp.Dialogue, 950, -85, "My sister stuck it in a pancake and sang before I was fully awake. It's still got syrup on the bottom.");
        river.Speaker = "Tero";
        var lantern = Node("mira-lantern", StoryOp.Dialogue, 950, 180, "It smells like cedar. I light it when it rains, and for a second I'm back in that cabin.");
        lantern.Speaker = "Tero";
        var end = Node("mira-end", StoryOp.End, 2220, 345);
        start.Next = intro.Id; intro.Next = shelf.Id; shelf.Next = choice.Id;
        choice.Choices.Add(new StoryChoice {Label = "The birthday candle", Target = river.Id});
        choice.Choices.Add(new StoryChoice {Label = "The blue candle", Target = lantern.Id});
        var birthday = ExtendTeroReply(river, "birthday", end,
            "The next year she put a candle in a whole stack of pancakes. She said a cake would be showing off.",
            "I bought a candle that smelled like maple after that. It got about half the story right.",
            "Now the little candle sits by the stove. Seeing it there is enough to make me laugh.");
        var blue = ExtendTeroReply(lantern, "blue", end,
            "I bought it on the walk back to the cabin. The shopkeeper wrapped it in last week's weather report.",
            "There was a spot by the window where you could hear the rain hit the lake.",
            "I've been looking for another one ever since. I keep bringing home the wrong little blue candles.");
        var followUp = Node("tero-follow-up", StoryOp.Choice, 1900, 30, "What else would you like to know?");
        followUp.Choices.Add(new StoryChoice {Label = "Where do you keep it?", Target = "tero-remember-candle"});
        followUp.Choices.Add(new StoryChoice {Label = "Ask about the other candle", Target = choice.Id});
        followUp.Choices.Add(new StoryChoice {Label = "Say goodbye", Target = end.Id});
        var remember = Node("tero-remember-candle", StoryOp.Branch, 2220, 30);
        remember.Condition = "askedAboutBirthday";
        remember.Next = "tero-birthday-shelf";
        remember.Else = "tero-blue-shelf";
        var birthdayShelf = DemoLine(remember.Next, "Tero", "The birthday candle stays by the stove. I can smell pancakes without lighting it.", followUp.Id, 2510, -85);
        var blueShelf = DemoLine(remember.Else, "Tero", "The blue one sits on my windowsill. On a rainy day it feels right at home.", followUp.Id, 2510, 180);
        var rememberBirthday = Node("tero-set-birthday", StoryOp.Set, 850, -230, "true");
        rememberBirthday.Variable = "askedAboutBirthday";
        rememberBirthday.Next = river.Id;
        var rememberBlue = Node("tero-set-blue", StoryOp.Set, 850, 336, "false");
        rememberBlue.Variable = "askedAboutBirthday";
        rememberBlue.Next = lantern.Id;
        choice.Choices[0].Target = rememberBirthday.Id;
        choice.Choices[1].Target = rememberBlue.Id;
        birthday.Last().Next = followUp.Id;
        blue.Last().Next = followUp.Id;
        return SaveStory("Tero_StoryPack", new[] {new StoryVariable
        {
            Name = "askedAboutBirthday", Type = StoryValueType.Bool, Default = "false"
        }}, new[] {start, intro, shelf, choice, river, lantern, followUp, remember, birthdayShelf, blueShelf, rememberBirthday, rememberBlue}
            .Concat(birthday).Concat(blue).Append(end).ToArray());
    }

    private static StoryNode[] ExtendTeroReply(StoryNode first, string route, StoryNode end, params string[] lines)
    {
        var extra = new StoryNode[lines.Length];
        var previous = first;
        for (int i = 0; i < lines.Length; i++)
        {
            var next = Node($"tero-{route}-{i + 2}", StoryOp.Dialogue, 1180 + 230 * i, first.Position.y, lines[i]);
            next.Speaker = "Tero";
            previous.Next = next.Id;
            extra[i] = next;
            previous = next;
        }
        previous.Next = end.Id;
        return extra;
    }

    private static readonly (string Event, string Slider, float Value)[] LockPresets =
    {
        ("BurstSmall", "Particles/Particles per burst", 8f),
        ("BurstLarge", "Particles/Particles per burst", 40f),
        ("BurstLow", "Particles/Burst height", .55f),
        ("BurstHigh", "Particles/Burst height", 1.45f),
        ("BeaconDim", "Beacon light/Beacon brightness", .65f),
        ("BeaconBright", "Beacon light/Beacon brightness", 3.5f),
        ("BeaconNear", "Beacon light/Beacon reach", 1.5f),
        ("BeaconFar", "Beacon light/Beacon reach", 4.5f),
        ("RoomDim", "Whole room/Room brightness", .35f),
        ("RoomBright", "Whole room/Room brightness", 1.3f),
        ("RoomCool", "Whole room/Room warmth", .15f),
        ("RoomWarm", "Whole room/Room warmth", .85f)
    };

    private static StoryAsset MakeLock()
    {
        const string menu = "sol-choice";
        var start = Node("sol-start", StoryOp.Start, 0, 40);
        var intro = DemoLine("sol-intro", "Lock", "I steal pens. My favorites are the clicky ones people set down in the middle of a sentence.", "lock-pen", 215, 40);
        var pen = DemoLine("lock-pen", "Lock", "There was one with a duck on the clip. I returned it, but I still think about that duck.", menu, 465, 40);
        start.Next = intro.Id;
        var nodes = new List<StoryNode>
        {
            start, intro, pen,
            DemoLine("lock-favorites", "Lock", "Clicky ones. A cap just gives me one more thing to lose.", "lock-favorites-2", 970, -220),
            DemoLine("lock-favorites-2", "Lock", "Blue ink if I have a choice. The purple ones usually belong to somebody who counts them.", menu, 1230, -220),
            DemoLine("lock-returns", "Lock", "If it has a name on it, I put it back before lunch.", "lock-returns-2", 970, 40),
            DemoLine("lock-returns-2", "Lock", "If it doesn't, I still put it back. I just give it a slightly longer tour.", menu, 1230, 40),
            DemoLine("lock-writing", "Lock", "Lists, mostly. The first item is always 'find a pen.'", "lock-writing-2", 970, 300),
            DemoLine("lock-writing-2", "Lock", "The second is 'return the last one.' I like to leave myself room for improvement.", menu, 1230, 300),
            Node("sol-end", StoryOp.End, 970, 560)
        };
        AddDemoMenu(nodes, menu, "What do you want to know?", 705, 40,
            ("Which pens do you like?", "lock-favorites"), ("Do you give them back?", "lock-returns"),
            ("What do you write?", "lock-writing"), ("Goodbye", "sol-end"));
        return SaveStory("Lock_HybridStory", nodes.ToArray());
    }

    private static StoryNode DemoLine(string id, string speaker, string copy, string next, int x, int y)
    {
        var line = Node(id, StoryOp.Dialogue, x, y, copy);
        line.Speaker = speaker;
        line.Next = next;
        return line;
    }

    private static void AddDemoMenu(List<StoryNode> nodes, string id, string prompt, int x, int y,
        params (string Label, string Target)[] choices)
    {
        var menu = Node(id, StoryOp.Choice, x, y, prompt);
        foreach (var (label, target) in choices) menu.Choices.Add(new StoryChoice {Label = label, Target = target});
        nodes.Add(menu);
    }

    private static StoryNode Node(string id, StoryOp op, float x, float y, string text = "") =>
        new StoryNode {Id = id, Op = op, Position = new Vector2(x,y), Text = text};

    private static StoryAsset SaveStory(string name, params StoryNode[] nodes) =>
        SaveStory(name, Array.Empty<StoryVariable>(), nodes);

    private static StoryAsset SaveStory(string name, StoryVariable[] variables, params StoryNode[] nodes)
    {
        string path = Content + "/" + name + ".asset";
        var story = AssetDatabase.LoadAssetAtPath<StoryAsset>(path);
        if (story == null)
        {
            story = ScriptableObject.CreateInstance<StoryAsset>();
            AssetDatabase.CreateAsset(story, path);
        }
        story.Entry = nodes[0].Id;
        story.Nodes.Clear();
        story.Nodes.AddRange(nodes);
        story.Variables.Clear();
        story.Variables.AddRange(variables);
        EditorUtility.SetDirty(story);
        StoryCompiler.Compile(story);
        return story;
    }

    private static StoryPlayer PlaceStory(StoryAsset story, Transform station, Color tint)
    {
        var prefab = StoryPrefabBaker.Bake(story, Content + "/" + story.name + ".prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, station);
        // The scene owns the styled dialogue UI.
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        instance.name = "Story Player";
        instance.transform.localPosition = new Vector3(.70f, 1.18f, -.32f);
        var player = instance.GetComponent<StoryPlayer>();
        UdonSharpEditorUtility.CopyUdonToProxy(player);
        var canvas = instance.GetComponentInChildren<Canvas>(true);
        canvas.transform.localScale = Vector3.one * .00158f;
        var panel = canvas.transform.Find("Dialogue panel").GetComponent<Image>();
        panel.color = Ink;
        Layout(panel.rectTransform, 0, 0, 980, 430);
        Panel(canvas.transform, "Accent", new Vector2(-487, 0), new Vector2(6, 430), tint).transform.SetSiblingIndex(5);
        player.Background.enabled = false;
        foreach (var portrait in player.Characters) portrait.enabled = false;
        StyleLabel(player.SpeakerText, 0, 147, 900, 58, 40);
        Layout(player.DialogueScroll.viewport, -11, 22, 875, 160);
        player.DialogueText.fontSize = 37;
        Layout((RectTransform)player.DialogueScroll.verticalScrollbar.transform, 451, 22, 20, 160);
        StyleLabel(player.ChoicePromptText, 0, 147, 900, 62, 38);
        player.ChoicePromptText.color = tint;
        player.ChoicePromptText.gameObject.SetActive(false);
        StyleLabel(player.StatusText, 0, -155, 900, 54, 30);
        player.ReadyText = "";
        player.DialogueText.text = "Choose Talk to begin.";
        StyleStoryButton(player.AdvanceButton, tint, 308, -155, 275, 72);
        player.AdvanceButton.gameObject.SetActive(false);
        StyleDemoChoices(player, tint);
        canvas.transform.Find("Restart").gameObject.SetActive(false);
        UdonSharpEditorUtility.CopyProxyToUdon(player);
        return player;
    }

    private static void StyleDemoChoices(StoryPlayer player, Color tint)
    {
        for (int i = 0; i < player.ChoiceButtons.Length; i++)
            StyleStoryButton(player.ChoiceButtons[i], tint, i % 2 == 0 ? -226 : 226, 53 - (i / 2) * 67, 430, 59);
    }

    private static void Layout(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void StyleLabel(Text text, float x, float y, float width, float height, int size)
    {
        Layout(text.rectTransform, x, y, width, height);
        text.fontSize = size;
        text.resizeTextForBestFit = false;
    }

    private static void StyleStoryButton(Button button, Color tint, float x, float y, float width, float height)
    {
        Layout((RectTransform)button.transform, x, y, width, height);
        button.targetGraphic.color = tint;
        var text = button.GetComponentInChildren<Text>(true);
        StyleLabel(text, 0, 0, width - 24, height, 34);
        text.color = Ink;
        text.fontStyle = FontStyle.Bold;
    }

    private const string BexInitial = "I leave sticky notes for my friends. Want to hear how I use them, or which kinds I keep?";
    private const string BexKindsTopic = "Kinds of notes";
    private const string BexKindsEvent = "AskKinds";

    private static readonly (int Page, string Copy, int Next)[] BexContinuedLines =
    {
        (1, "For a friend on a rough day, I leave something tiny. The last one just said, \"There's tea in the cupboard.\"", 2),
        (2, "I found one in my own pocket once. It said, \"You remembered everyone else. Eat lunch.\"", 3),
        (3, "Sometimes I write a joke and stick it under a mug. They find it halfway through their tea.", 4),
        (4, "If they write back, I save their note in the drawer with my spare colors.", 0),
        (5, "Yellow squares are for little reminders. They're the first thing I see when I open my notebook.", 6),
        (6, "I use skinny blue tabs for recipes. One sticks out of the cookie page so far it looks like a bookmark.", 7),
        (7, "The pink ones are for surprises. A heart-shaped one goes under a mug when I make someone tea.", 8),
        (8, "I keep a few clear notes for maps. I can mark where to meet without covering up the street names.", 0)
    };

    private static UdonBehaviour BuildBlueprints(GameObject station, Transform panel)
    {
        var graph = new StockGraph();
        string panelWire = graph.Variable("UnityEngineGameObject", "dialoguePanel", panel.gameObject, 190, 170);
        string copyWire = graph.Variable("UnityEngineUIText", "dialogueText", panel.Find("Dialogue").GetComponent<Text>(), 190, 600);
        string topicsWire = graph.Variable("UnityEngineGameObject", "topicButtons", panel.Find("Topics").gameObject, 195, 840);
        string advanceWire = graph.Variable("UnityEngineGameObject", "continueButton", panel.Find("Continue").gameObject, 195, 1130);
        var cursor = graph.Add("Variable_SystemInt32", 0, 1240, new string[5], Array.Empty<string>(),
            Value(0), Value("nextDialoguePage"), Value(false), Value(false), Value("none"));
        var read = graph.Add("Get_Variable", 260, 1375, new[] {""}, Array.Empty<string>(), Value(cursor.uid));
        var show = graph.SetActive(panelWire, true, 1610, 30);
        var revealTopics = graph.SetActive(topicsWire, true, 1320, 30, show);
        var open = BexPage(graph, copyWire, advanceWire, cursor, BexInitial, 0, 355, 30, revealTopics);
        graph.Event(null, open, 30, 30);
        graph.Event("OpenDialogue", open, 30, 240);
        graph.Event("CloseDialogue", graph.SetActive(panelWire, false, 590, 440), 30, 440);
        int[] firstPages = {0, 4};
        string[] topics = {"AskFriends", BexKindsEvent};
        for (int i = 0; i < topics.Length; i++)
        {
            var first = BexContinuedLines[firstPages[i]];
            int y = 740 + 330 * i;
            var hide = graph.SetActive(topicsWire, false, 1360, y);
            graph.Event(topics[i], BexPage(graph, copyWire, advanceWire, cursor, first.Copy, first.Next, 435, y, hide), 30, y);
        }
        UdonNodeData match = null;
        for (int i = BexContinuedLines.Length - 1; i >= 0; i--)
        {
            var page = BexContinuedLines[i];
            if (page.Page == 1 || page.Page == 5) continue;
            int y = 1530 + 195 * i;
            var equals = graph.Add("SystemInt32.__op_Equality__SystemInt32_SystemInt32__SystemBoolean", 340, y + 62,
                new[] {Wire(read), ""}, Array.Empty<string>(), Value(0), Value(page.Page));
            var write = BexPage(graph, copyWire, advanceWire, cursor, page.Copy, page.Next, 850, y);
            match = graph.Add("Branch", 640, y, new[] {Wire(equals)}, new[] {write.uid, match?.uid ?? ""}, Value(false));
        }
        graph.Event("ContinueDialogue", match, 30, 1725);
        var existing = station.GetComponent<UdonBehaviour>();
        return existing == null ? graph.Save(BexGraph, station, "Talk to Bex") : graph.Replace(existing);
    }

    private static UdonNodeData BexPage(StockGraph graph, string copy, string advance, UdonNodeData cursor,
        string line, int next, int x, int y, UdonNodeData follow = null)
    {
        var updateButton = graph.SetActive(advance, next != 0, x + 595, y, follow);
        var updateCursor = graph.Add("Set_Variable", x + 300, y, new[] {"", "", ""}, new[] {updateButton.uid},
            Value(cursor.uid), Value(next), Value(false));
        return graph.SetText(copy, line, x, y, updateCursor);
    }

    private static UdonBehaviour BuildHybrid(GameObject station, UdonBehaviour story, GameObject sun, GameObject moon, Transform effects)
    {
        var graph = new StockGraph();
        string receiver = graph.Variable("VRCUdonCommonInterfacesIUdonEventReceiver", "storyReceiver", story, 230, 135);
        string sunWire = graph.Variable("UnityEngineGameObject", "sunBeacon", sun, 220, 380);
        string moonWire = graph.Variable("UnityEngineGameObject", "moonBeacon", moon, 220, 570);
        graph.Event(null, graph.Send(receiver, "Restart", 550, 30), 30, 30);
        graph.Event("OpenDialogue", graph.Send(receiver, "Restart", 550, 220), 30, 220);
        graph.Event("MarkSun", graph.SetActive(sunWire, true, 550, 440, graph.SetActive(moonWire, false, 900, 440)), 30, 440);
        graph.Event("MarkMoon", graph.SetActive(moonWire, true, 550, 670, graph.SetActive(sunWire, false, 900, 670)), 30, 670);

        var panel = effects.Find("Panel");
        var particleGraph = effects.Find("Particles").GetComponent<UdonBehaviour>();
        string particles = graph.Variable("VRCUdonCommonInterfacesIUdonEventReceiver", "particleControls", particleGraph, 275, 995);
        graph.Event("FireBurst", graph.Send(particles, "PlayBurst", 860, 820), 30, 820);
        var sliders = LockPresets.GroupBy(preset => preset.Slider).ToArray();
        for (int i = 0; i < sliders.Length; i++)
        {
            var slider = panel.Find(sliders[i].Key).GetComponent<Slider>();
            int y = 1240 + i * 410;
            string wire = graph.Variable("UnityEngineUISlider", "slider" + i, slider, 285, y);
            int row = 0;
            foreach (var preset in sliders[i])
            {
                int actionY = y - 88 + row++ * 175;
                var action = graph.Add("UnityEngineUISlider.__set_value__SystemSingle__SystemVoid", 650, actionY,
                    new[] {wire, ""}, new[] {""}, Value<Slider>(null), Value(preset.Value));
                graph.Event(preset.Event, action, 30, actionY);
            }
        }

        var toggle = panel.Find("Shader glow/Glow toggle").GetComponent<Toggle>();
        string glowWire = graph.Variable("UnityEngineUIToggle", "glowToggle", toggle, 285, 3710);
        var glowOn = graph.Add("UnityEngineUIToggle.__set_isOn__SystemBoolean__SystemVoid", 650, 3620,
            new[] {glowWire, ""}, new[] {""}, Value<Toggle>(null), Value(true));
        var glowOff = graph.Add("UnityEngineUIToggle.__set_isOn__SystemBoolean__SystemVoid", 650, 3795,
            new[] {glowWire, ""}, new[] {""}, Value<Toggle>(null), Value(false));
        graph.Event("GlowOn", glowOn, 30, 3620);
        graph.Event("GlowOff", glowOff, 30, 3795);
        var existing = station.GetComponent<UdonBehaviour>();
        return existing == null ? graph.Save(LockGraph, station, "Talk to Lock") : graph.Replace(existing);
    }

    private static readonly Color RoomCool = new Color(.78f, .87f, 1f);
    private static readonly Color RoomWarm = new Color(1f, .84f, .63f);
    private const float DefaultRoomWarmth = .65f;
    private const float DefaultBurstHeight = .76f;

    private static void AddEffects(Transform lockStation)
    {
        var root = new GameObject(EffectsRoot);
        var size = new Vector2(1520, 840);
        var canvas = CanvasAt("Panel", root.transform, new Vector3(6.68f, 1.40f, -1.57f), size, .0021f, true);
        canvas.transform.localRotation = Quaternion.Euler(0, 90, 0);
        var panel = canvas.transform;
        Panel(panel, "Backdrop", Vector2.zero, size, Ink);
        TextAt(panel, "Title", "EFFECTS CONTROLS", new Vector2(0, 320), new Vector2(1390, 94), 75, TextAnchor.MiddleLeft, Paper, true);
        TextAt(panel, "Instruction", EffectsInstruction, new Vector2(0, 237),
            new Vector2(1390, 55), 39, TextAnchor.MiddleLeft, Muted);

        var particleCard = EffectCard(panel, "Particles", -481, Amber);
        var count = SliderAt(particleCard, "Particles per burst", "4 to 48", 77, 4, 48, 24, Amber, true);
        var height = SliderAt(particleCard, "Burst height", "0.45 to 1.55 m", -88, .45f, 1.55f, DefaultBurstHeight, Amber);
        var burst = ButtonAt(particleCard, "Play burst", new Vector2(0, -233), new Vector2(380, 72), Amber, 37);

        var beaconCard = EffectCard(panel, "Beacon light", 0, Teal);
        var beaconBrightness = SliderAt(beaconCard, "Beacon brightness", "0 to 4", 77, 0, 4, 1.8f, Teal);
        var beaconRange = SliderAt(beaconCard, "Beacon reach", "1 to 5 m", -88, 1, 5, 2.6f, Teal);
        TextAt(beaconCard, "Scope", "Affects the area around Lock.", new Vector2(0, -234), new Vector2(380, 58), 29,
            TextAnchor.MiddleLeft, Muted);

        var roomCard = EffectCard(panel, "Whole room", 481, Indigo);
        var roomBrightness = SliderAt(roomCard, "Room brightness", "0 to 1.5", 77, 0, 1.5f, .92f, Indigo);
        var roomWarmth = SliderAt(roomCard, "Room warmth", "Cool to warm", -88, 0, 1, DefaultRoomWarmth, Indigo);
        TextAt(roomCard, "Scope", "Changes the overhead light.", new Vector2(0, -234), new Vector2(380, 58), 29,
            TextAnchor.MiddleLeft, Muted);

        var particles = MakeParticles(lockStation);
        var lightObject = new GameObject("Beacon point light");
        lightObject.transform.SetParent(lockStation, false);
        lightObject.transform.localPosition = new Vector3(-.75f, .67f, -.32f);
        var beacon = lightObject.AddComponent<Light>();
        beacon.type = LightType.Point;
        beacon.color = new Color(1f, .65f, .31f);
        beacon.intensity = beaconBrightness.value;
        beacon.range = beaconRange.value;
        beacon.shadows = LightShadows.None;

        var room = GameObject.Find("Soft overhead light").GetComponent<Light>();
        room.intensity = roomBrightness.value;
        room.color = Color.Lerp(RoomCool, RoomWarm, roomWarmth.value);
        BindParticleControls(root.transform, particles, count, height, burst);
        BindLightControls(root.transform, beacon, beaconBrightness, beaconRange, false);
        BindLightControls(root.transform, room, roomBrightness, roomWarmth, true);
    }

    private static Transform EffectCard(Transform parent, string name, float x, Color tint)
    {
        var card = Panel(parent, name, new Vector2(x, -86), new Vector2(451, 578), new Color(.096f, .12f, .166f)).transform;
        Panel(card, "Accent", new Vector2(0, 285), new Vector2(451, 8), tint);
        TextAt(card, "Heading", name, new Vector2(0, 213), new Vector2(382, 85), 57, TextAnchor.MiddleLeft, tint, true);
        return card;
    }

    private static Slider SliderAt(Transform parent, string name, string hint, float y, float minimum,
        float maximum, float initial, Color tint, bool wholeNumbers = false)
    {
        TextAt(parent, name + " label", name, new Vector2(0, y + 62), new Vector2(380, 48), 35, TextAnchor.MiddleLeft, Paper, true);
        TextAt(parent, name + " range", hint, new Vector2(0, y - 45), new Vector2(380, 37), 28, TextAnchor.MiddleLeft, Muted);
        var sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
        sliderObject.name = name;
        Place((RectTransform)sliderObject.transform, parent, new Vector2(0, y), new Vector2(382, 57));
        var slider = sliderObject.GetComponent<Slider>();
        slider.minValue = minimum;
        slider.maxValue = maximum;
        slider.wholeNumbers = wholeNumbers;
        slider.SetValueWithoutNotify(initial);
        sliderObject.transform.Find("Background").GetComponent<Image>().color = new Color(.25f, .29f, .37f);
        slider.fillRect.GetComponent<Image>().color = tint;
        slider.handleRect.GetComponent<Image>().color = Paper;
        slider.handleRect.sizeDelta = new Vector2(28, 0);
        return slider;
    }

    private static ParticleSystem MakeParticles(Transform station)
    {
        var obj = new GameObject("Beacon burst");
        obj.transform.SetParent(station, false);
        obj.transform.localPosition = new Vector3(.55f, DefaultBurstHeight, -.50f);
        var particles = obj.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.65f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.60f, 1.65f);
        main.startSize = new ParticleSystem.MinMaxCurve(.09f, .18f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .48f, .17f), new Color(1f, .91f, .55f));
        main.gravityModifier = .20f;
        main.maxParticles = 144;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 24f;
        shape.radius = .10f;
        shape.rotation = new Vector3(-90, 0, 0);

        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {name = "Burst soft dot", wrapMode = TextureWrapMode.Clamp};
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var fromCenter = new Vector2(x + .5f, y + .5f) / (size / 2f) - Vector2.one;
            texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - fromCenter.magnitude), .7f)));
        }
        texture.Apply();
        AssetDatabase.CreateAsset(texture, Content + "/BurstDot.asset");
        var material = new Material(Shader.Find("Legacy Shaders/Particles/Additive")) {mainTexture = texture};
        AssetDatabase.CreateAsset(material, Content + "/Materials/Beacon burst.mat");
        obj.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        return particles;
    }

    private static void BindParticleControls(Transform parent, ParticleSystem particles, Slider count, Slider height, Button burst)
    {
        var graph = new StockGraph();
        string particleWire = graph.Variable("UnityEngineParticleSystem", "particleSystem", particles, 30, 180);
        string countWire = graph.ReadSlider(count, "burstCount", 338);
        var integer = graph.Add("UnityEngineMathf.__RoundToInt__SystemSingle__SystemInt32", 540, 338,
            new[] {countWire}, Array.Empty<string>(), Value(0f));
        var emit = graph.Add("UnityEngineParticleSystem.__Emit__SystemInt32__SystemVoid", 820, 50,
            new[] {particleWire, Wire(integer)}, new[] {""}, Value<ParticleSystem>(null), Value(0));
        graph.Event("PlayBurst", emit, 30, 50);

        string heightWire = graph.ReadSlider(height, "burstHeight", 755);
        string transformWire = graph.Variable("UnityEngineTransform", "emitterTransform", particles.transform, 30, 650);
        var position = graph.Add("UnityEngineVector3.__ctor__SystemSingle_SystemSingle_SystemSingle__UnityEngineVector3", 540, 705,
            new[] {"", heightWire, ""}, Array.Empty<string>(), Value(.55f), Value(DefaultBurstHeight), Value(-.50f));
        var move = graph.Add("UnityEngineTransform.__set_localPosition__UnityEngineVector3__SystemVoid", 820, 525,
            new[] {transformWire, Wire(position)}, new[] {""}, Value<Transform>(null), Value(Vector3.zero));
        graph.Event("SetBurstHeight", move, 30, 525);

        var target = graph.Save(ParticleGraph, GraphObject("Particles", parent), "");
        Bind(burst, target, "PlayBurst");
        BindSlider(height, target, "SetBurstHeight");
    }

    private static void BindLightControls(Transform parent, Light light, Slider brightness, Slider second, bool wholeRoom)
    {
        var graph = new StockGraph();
        string lightWire = graph.Variable("UnityEngineLight", "targetLight", light, 300, 80);
        string brightnessWire = graph.ReadSlider(brightness, "brightness", 220);
        var intensity = graph.Add("UnityEngineLight.__set_intensity__SystemSingle__SystemVoid", 845, 65,
            new[] {lightWire, brightnessWire}, new[] {""}, Value<Light>(null), Value(0f));
        graph.Event("SetBrightness", intensity, 30, 65);

        if (wholeRoom)
        {
            string warmthWire = graph.ReadSlider(second, "warmth", 565);
            var color = graph.Add("UnityEngineColor.__Lerp__UnityEngineColor_UnityEngineColor_SystemSingle__UnityEngineColor", 535, 505,
                new[] {"", "", warmthWire}, Array.Empty<string>(), Value(RoomCool), Value(RoomWarm), Value(DefaultRoomWarmth));
            var tint = graph.Add("UnityEngineLight.__set_color__UnityEngineColor__SystemVoid", 845, 440,
                new[] {lightWire, Wire(color)}, new[] {""}, Value<Light>(null), Value(Color.white));
            graph.Event("SetWarmth", tint, 30, 440);
        }
        else
        {
            string rangeWire = graph.ReadSlider(second, "reach", 565);
            var range = graph.Add("UnityEngineLight.__set_range__SystemSingle__SystemVoid", 845, 440,
                new[] {lightWire, rangeWire}, new[] {""}, Value<Light>(null), Value(1f));
            graph.Event("SetReach", range, 30, 440);
        }

        string secondEvent = wholeRoom ? "SetWarmth" : "SetReach";
        var target = graph.Save(wholeRoom ? RoomLightGraph : BeaconLightGraph,
            GraphObject(wholeRoom ? "Room light" : "Beacon light", parent), "");
        BindSlider(brightness, target, "SetBrightness");
        BindSlider(second, target, secondEvent);
    }

    private static GameObject GraphObject(string name, Transform parent)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static void BindSlider(Slider slider, UdonBehaviour target, string eventName) =>
        UnityEventTools.AddStringPersistentListener(slider.onValueChanged, target.SendCustomEvent, eventName);

    private const string LockBurstLine = "There go the sparks. Nobody's looking at my pockets now.";

    private static readonly (string Event, string Line)[] LockCues =
    {
        ("ReactParticles", LockBurstLine),
        ("ReactGlowOn", "The trim's glowing. Now everyone can see the pen I borrowed."),
        ("ReactGlowOff", "The glow's off. The pen is back on the desk. Probably."),
        ("ReactBeaconDim", "Beacon's dim. I can still hear a clicky pen from here."),
        ("ReactBeaconBright", "Beacon's bright. Bex can see exactly which pen I'm holding."),
        ("ReactBeaconNear", "The beacon only lights this corner. Keep the pens close."),
        ("ReactBeaconFar", "That light reaches across the floor. There goes my quiet shortcut."),
        ("ReactRoomDim", "Lights down. Time to put the pen back."),
        ("ReactRoomBright", "Lights up. Fine, you can see whose pen it is."),
        ("ReactRoomCool", "Cool light. My blue pen finally looks the part."),
        ("ReactRoomWarm", "Warm light. This borrowed pen looks almost respectable.")
    };

    private static void AddRoomReactions(Transform tero, Transform bex, Transform lockStation)
    {
        var effects = GameObject.Find(EffectsRoot).transform;
        var receiver = BuildRoomReactionRouter(tero, bex, lockStation, effects);
        AppendEffectCue(effects.Find("Particles").GetComponent<UdonBehaviour>(), receiver, "ReactParticles", "PlayBurst");
        SetLightingRoutes(effects, receiver);
        AddShaderGlow(effects, receiver);
    }

    private static UdonBehaviour BuildRoomReactionRouter(Transform tero, Transform bex, Transform lockStation, Transform effects)
    {
        foreach (var station in new[] {tero, bex, lockStation})
        {
            var readers = station.Find("Reaction readers");
            if (readers != null) UnityEngine.Object.DestroyImmediate(readers.gameObject);
            if (station == lockStation) continue;
            var panel = station.Find("Room reaction");
            if (panel != null) UnityEngine.Object.DestroyImmediate(panel.gameObject);
        }
        var caption = GetReactionCaption(lockStation, Amber);
        var router = new StockGraph();
        string card = router.Variable("UnityEngineGameObject", "lockCard", CaptionCard(caption), 285, 0);
        string copy = router.Variable("UnityEngineUIText", "lockCaption", caption, 575, 0);
        for (int i = 0; i < LockCues.Length; i++)
        {
            int y = 250 + 170 * i;
            var cue = LockCues[i];
            var reveal = router.SetActive(card, true, 990, y);
            router.Event(cue.Event, router.SetText(copy, cue.Line, 640, y, reveal), 30, y);
        }
        var existing = effects.Find("NPC reactions");
        return existing == null
            ? router.Save(ReactionGraph, GraphObject("NPC reactions", effects), "")
            : router.Replace(existing.GetComponent<UdonBehaviour>());
    }

    private static Text GetReactionCaption(Transform station, Color tint)
    {
        var existing = station.Find("Room reaction/Card/Caption");
        if (existing == null) return MakeReactionCard(station, tint);
        var caption = existing.GetComponent<Text>();
        caption.text = "";
        CaptionCard(caption).SetActive(false);
        return caption;
    }

    private static RectTransform ConfigureXeroxIntroduction()
    {
        foreach (string name in new[] {"Room title", "Header band"})
        {
            var banner = GameObject.Find(name);
            if (banner != null) UnityEngine.Object.DestroyImmediate(banner);
        }
        var existing = GameObject.Find(XeroxIntroduction);
        var card = existing == null ? CreateXeroxIntroduction() : (RectTransform)existing.transform;
        card.Find("Udon description").GetComponent<Text>().text = XeroxUdonIntroduction;
        var guide = card.Find("GitHub guide");
        if (guide == null)
            TextAt(card, "GitHub guide", XeroxGitHubGuide, new Vector2(0, -350), new Vector2(1072, 56), 34,
                TextAnchor.MiddleLeft, Teal, true);
        else
            guide.GetComponent<Text>().text = XeroxGitHubGuide;
        card.Find("Try it description").GetComponent<Text>().text = IntroductionTryIt;
        return card;
    }

    private static RectTransform CreateXeroxIntroduction()
    {
        var size = new Vector2(1200, 780);
        var card = (RectTransform)CanvasAt(XeroxIntroduction, null, new Vector3(-6.70f, 1.58f, -2.05f), size, .0028f).transform;
        card.rotation = Quaternion.Euler(0f, -90f, 0f);
        Panel(card, "Backdrop", Vector2.zero, size, Ink);
        Panel(card, "Accent", new Vector2(-594, 0), new Vector2(12, 780), Teal);
        TextAt(card, "Heading", "What is Xerox?", new Vector2(0, 310), new Vector2(1072, 90), 66,
            TextAnchor.MiddleLeft, Paper, true);
        TextAt(card, "Udon heading", "Blueprint-style nodes for Udon", new Vector2(0, 214), new Vector2(1072, 56), 40,
            TextAnchor.MiddleLeft, Teal, true);
        TextAt(card, "Udon description", XeroxUdonIntroduction,
            new Vector2(0, 117), new Vector2(1072, 126), 35, TextAnchor.UpperLeft, Paper);
        TextAt(card, "Story Pack heading", "Ren'Py-inspired visual novel nodes", new Vector2(0, 13), new Vector2(1072, 56), 40,
            TextAnchor.MiddleLeft, Teal, true);
        TextAt(card, "Story Pack description",
            "Story Pack makes VRChat storytelling easier with nodes for dialogue, choices, and conditions. An NPC can remember a choice and use it to change a later reply.",
            new Vector2(0, -84), new Vector2(1072, 126), 35, TextAnchor.UpperLeft, Paper);
        TextAt(card, "Try it heading", "Try it here", new Vector2(0, -190), new Vector2(1072, 48), 35,
            TextAnchor.MiddleLeft, Paper, true);
        TextAt(card, "Try it description", IntroductionTryIt,
            new Vector2(0, -266), new Vector2(1072, 92), 33, TextAnchor.UpperLeft, Muted);
        return card;
    }

    private static Text MakeReactionCard(Transform station, Color tint)
    {
        var size = new Vector2(880, 144);
        var canvas = CanvasAt("Room reaction", station, new Vector3(0, 3.06f, .15f), size, .00306f);
        var card = Panel(canvas.transform, "Card", Vector2.zero, size, Ink);
        Panel(card.transform, "Accent", new Vector2(-436, 0), new Vector2(8, 144), tint);
        var caption = TextAt(card.transform, "Caption", "", new Vector2(8, 0), new Vector2(820, 130), 36,
            TextAnchor.MiddleLeft, Paper);
        card.gameObject.SetActive(false);
        return caption;
    }

    private static GameObject CaptionCard(Text caption) => caption.transform.parent.gameObject;

    private static void WriteStoryProgram(StoryPlayer player, StoryProgram program)
    {
        foreach (var field in typeof(StoryProgram).GetFields())
        {
            var destination = typeof(StoryPlayer).GetField(field.Name);
            if (destination != null && destination.FieldType == field.FieldType)
                destination.SetValue(player, field.GetValue(program));
        }
        player.StartPc = program.Start;
    }

    private static void AppendEffectCue(UdonBehaviour behaviour, UdonBehaviour receiver, string cue, params string[] entryNames)
    {
        var asset = (UdonGraphProgramAsset)behaviour.programSource;
        var graph = new StockGraph(asset.graphData);
        string wire = graph.Variable("VRCUdonCommonInterfacesIUdonEventReceiver", "roomReactions", receiver, 1110, 231);
        foreach (string name in entryNames)
        {
            var entry = asset.graphData.nodes.Single(node => node.fullName == "Event_Custom" &&
                (string)node.nodeValues[0].Deserialize() == name);
            var action = asset.graphData.nodes.Single(node => node.uid == entry.flowUIDs[0]);
            Require(action.flowUIDs.Length == 1 && string.IsNullOrEmpty(action.flowUIDs[0]), name + " already has a follow-up.");
            action.flowUIDs[0] = graph.Send(wire, cue, 1315, (int)action.position.y).uid;
        }
        graph.CompileAndBind(asset, behaviour);
    }

    private static void SetLightingRoutes(Transform effects, UdonBehaviour receiver)
    {
        var beaconLight = effects.Find("Beacon light").GetComponent<UdonBehaviour>();
        var roomLight = effects.Find("Room light").GetComponent<UdonBehaviour>();
        RouteLightSettings(beaconLight, receiver,
            ("SetBrightness", "brightness", 2f, "ReactBeaconDim", "ReactBeaconBright"),
            ("SetReach", "reach", 3f, "ReactBeaconNear", "ReactBeaconFar"));
        RouteLightSettings(roomLight, receiver,
            ("SetBrightness", "brightness", .75f, "ReactRoomDim", "ReactRoomBright"),
            ("SetWarmth", "warmth", .5f, "ReactRoomCool", "ReactRoomWarm"));
    }

    private static void RouteLightSettings(UdonBehaviour behaviour, UdonBehaviour receiver,
        params (string Entry, string Slider, float Boundary, string Low, string High)[] settings)
    {
        var asset = (UdonGraphProgramAsset)behaviour.programSource;
        var data = asset.graphData;
        var graph = new StockGraph(data);
        var receiverGetter = GetVariableReader(data, "roomReactions");
        string receiverWire = receiverGetter == null
            ? graph.Variable("VRCUdonCommonInterfacesIUdonEventReceiver", "roomReactions", receiver, 1130, 10)
            : Wire(receiverGetter);
        if (receiverGetter != null) receiverGetter.position = new Vector2(1130, 10);
        foreach (var setting in settings)
        {
            var entry = data.nodes.Single(node => node.fullName == "Event_Custom" &&
                (string)node.nodeValues[0].Deserialize() == setting.Entry);
            var action = data.nodes.Single(node => node.uid == entry.flowUIDs[0]);
            Require(action.flowUIDs.Length == 1, "Unexpected light action flow.");
            if (!string.IsNullOrEmpty(action.flowUIDs[0]))
            {
                var previous = data.nodes.Single(node => node.uid == action.flowUIDs[0]);
                Require(previous.fullName == StoryUdonCaller.SendNode &&
                    (string)previous.nodeValues[1].Deserialize() == "ReactLighting", "Expected the previous generic lighting cue.");
                data.nodes.Remove(previous);
            }

            string sliderInput = Wire(GetVariableReader(data, setting.Slider));
            var value = data.nodes.Single(node => node.fullName == "UnityEngineUISlider.__get_value__SystemSingle" &&
                node.nodeUIDs[0] == sliderInput);
            int y = (int)action.position.y;
            var comparison = graph.Add("SystemSingle.__op_LessThan__SystemSingle_SystemSingle__SystemBoolean", 1060, y + 200,
                new[] {Wire(value), ""}, Array.Empty<string>(), Value(0f), Value(setting.Boundary));
            var below = graph.Send(receiverWire, setting.Low, 1590, y + 47);
            var above = graph.Send(receiverWire, setting.High, 1590, y + 199);
            action.flowUIDs[0] = graph.Add("Branch", 1320, y + 76, new[] {Wire(comparison)},
                new[] {below.uid, above.uid}, Value(false)).uid;
        }
        graph.CompileAndBind(asset, behaviour);
    }

    private static UdonNodeData GetVariableReader(UdonGraphData data, string name)
    {
        var declaration = data.nodes.SingleOrDefault(node => node.fullName.StartsWith("Variable_", StringComparison.Ordinal) &&
            (string)node.nodeValues[1].Deserialize() == name);
        if (declaration == null) return null;
        return data.nodes.Single(node => node.fullName == "Get_Variable" &&
            (string)node.nodeValues[0].Deserialize() == declaration.uid);
    }

    private static void AddShaderGlow(Transform effects, UdonBehaviour receiver)
    {
        var panel = effects.Find("Panel");
        panel.localPosition = new Vector3(6.68f, 1.53f, -1.57f);
        ((RectTransform)panel).sizeDelta = new Vector2(1520, 1080);
        Layout((RectTransform)panel.Find("Backdrop"), 0, 0, 1520, 1080);
        Layout((RectTransform)panel.Find("Title"), 0, 440, 1390, 94);
        Layout((RectTransform)panel.Find("Instruction"), 0, 357, 1390, 55);
        foreach (var name in new[] {"Particles", "Beacon light", "Whole room"})
        {
            var card = (RectTransform)panel.Find(name);
            card.anchoredPosition += new Vector2(0, 102);
        }
        var row = Panel(panel, "Shader glow", new Vector2(0, -410), new Vector2(1413, 138), new Color(.096f, .12f, .166f));
        TextAt(row.transform, "Heading", "Shader glow", new Vector2(-348, 27), new Vector2(632, 63), 47, TextAnchor.MiddleLeft, Amber, true);
        TextAt(row.transform, "Scope", "Turns on emission along the station edges.", new Vector2(-231, -34), new Vector2(866, 48),
            33, TextAnchor.MiddleLeft, Muted);
        var toggleFace = Panel(row.transform, "Glow toggle", new Vector2(494, 0), new Vector2(319, 103), new Color(.23f, .29f, .38f));
        toggleFace.raycastTarget = true;
        var mark = Panel(toggleFace.transform, "Check mark", new Vector2(-113, 0), new Vector2(42, 42), Amber);
        Panel(toggleFace.transform, "Check border", new Vector2(-113, 0), new Vector2(54, 54), new Color(.12f, .15f, .2f))
            .transform.SetAsFirstSibling();
        TextAt(toggleFace.transform, "Label", "Glow", new Vector2(44, 0), new Vector2(204, 72), 44, TextAnchor.MiddleLeft, Paper, true);
        var toggle = toggleFace.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = toggleFace;
        toggle.graphic = mark;
        toggle.SetIsOnWithoutNotify(false);

        var graph = new StockGraph();
        string toggleWire = graph.Variable("UnityEngineUIToggle", "glowToggle", toggle, 30, 240);
        string reactionWire = graph.Variable("VRCUdonCommonInterfacesIUdonEventReceiver", "roomReactions", receiver, 1230, 260);
        var isOn = graph.Add("UnityEngineUIToggle.__get_isOn__SystemBoolean", 300, 240, new[] {toggleWire},
            Array.Empty<string>(), Value<Toggle>(null));
        var on = graph.Send(reactionWire, "ReactGlowOn", 1610, 40);
        var off = graph.Send(reactionWire, "ReactGlowOff", 1610, 545);
        var materials = new[] {"Tero", "Bex", "Lock"};
        var colors = new[] {Indigo, Teal, Amber};
        for (int i = materials.Length - 1; i >= 0; i--)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Content + "/Materials/" + materials[i] + " accent.mat");
            Require(material != null && material.HasProperty("_EmissionColor"), "Missing station material for " + materials[i]);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(material);
            int column = 670 + i * 310;
            string mat = graph.Variable("UnityEngineMaterial", materials[i] + "Trim", material, column, 285);
            on = WriteEmission(graph, mat, colors[i] * 1.8f, column, 40, on);
            off = WriteEmission(graph, mat, Color.black, column, 545, off);
        }
        var branch = graph.Add("Branch", 360, 62, new[] {Wire(isOn)}, new[] {on.uid, off.uid}, Value(false));
        graph.Event("SetGlow", branch, 30, 40);
        var behaviour = graph.Save(ShaderGlowGraph, GraphObject("Shader glow", effects), "");
        UnityEventTools.AddStringPersistentListener(toggle.onValueChanged, behaviour.SendCustomEvent, "SetGlow");
    }

    private static UdonNodeData WriteEmission(StockGraph graph, string material, Color color, int x, int y, UdonNodeData next) =>
        graph.Add("UnityEngineMaterial.__SetColor__SystemString_UnityEngineColor__SystemVoid", x, y,
            new[] {material, "", ""}, new[] {next.uid}, Value<Material>(null), Value("_EmissionColor"), Value(color));

    private static SerializableObjectContainer Value<T>(T value) => SerializableObjectContainer.Serialize(value, typeof(T));
    private static string Wire(UdonNodeData node) => node.uid + "|0";

    private sealed class StockGraph
    {
        private readonly UdonGraphData data;
        private readonly List<Action<UdonBehaviour, IUdonProgram>> bindings = new List<Action<UdonBehaviour, IUdonProgram>>();

        public StockGraph(UdonGraphData existing = null) { data = existing ?? new UdonGraphData(); }

        public UdonNodeData Add(string id, int x, int y, string[] inputs, string[] flows, params SerializableObjectContainer[] values)
        {
            var node = new UdonNodeData(data, id)
            {
                fullName = id, uid = Guid.NewGuid().ToString(), position = new Vector2(x, y),
                nodeUIDs = inputs, flowUIDs = flows, nodeValues = values
            };
            node.SetGraph(data);
            data.nodes.Add(node);
            return node;
        }

        public string Variable<T>(string type, string name, T value, int x, int y) where T : UnityEngine.Object
        {
            var variable = Add("Variable_" + type, 0, y, new string[5], Array.Empty<string>(),
                Value<T>(null), Value(name), Value(true), Value(false), Value("none"));
            var get = Add("Get_Variable", x, y, new[] {""}, Array.Empty<string>(), Value(variable.uid));
            bindings.Add((behaviour, program) =>
            {
                var symbolType = program.SymbolTable.GetSymbolType(name);
                bool added = symbolType == typeof(IUdonEventReceiver)
                    ? behaviour.publicVariables.TryAddVariable(new UdonVariable<IUdonEventReceiver>(name, value as UdonBehaviour))
                    : behaviour.publicVariables.TryAddVariable(new UdonVariable<T>(name, value));
                Require(added, "Could not bind stock variable " + name + " (" + symbolType + ").");
            });
            return Wire(get);
        }

        public void Event(string name, UdonNodeData next, int x, int y)
        {
            if (name == null) Add("Event_Interact", x, y, Array.Empty<string>(), new[] {next.uid});
            else Add("Event_Custom", x, y, new[] {""}, new[] {next.uid}, Value(name));
        }

        public UdonNodeData SetActive(string wire, bool active, int x, int y, UdonNodeData next = null) =>
            Add("UnityEngineGameObject.__SetActive__SystemBoolean__SystemVoid", x, y,
                new[] {wire, ""}, new[] {next?.uid ?? ""}, Value<GameObject>(null), Value(active));

        public UdonNodeData SetText(string wire, string copy, int x, int y, UdonNodeData next = null) =>
            Add("UnityEngineUIText.__set_text__SystemString__SystemVoid", x, y,
                new[] {wire, ""}, new[] {next?.uid ?? ""}, Value<Text>(null), Value(copy));

        public UdonNodeData Send(string wire, string eventName, int x, int y, UdonNodeData next = null) =>
            Add(StoryUdonCaller.SendNode, x, y, new[] {wire, ""}, new[] {next?.uid ?? ""}, Value<UdonBehaviour>(null), Value(eventName));

        public string ReadSlider(Slider slider, string name, int y)
        {
            string sliderWire = Variable("UnityEngineUISlider", name, slider, 30, y);
            return Wire(Add("UnityEngineUISlider.__get_value__SystemSingle", 275, y,
                new[] {sliderWire}, Array.Empty<string>(), Value<Slider>(null)));
        }

        public UdonBehaviour Save(string path, GameObject station, string prompt)
        {
            var graph = ScriptableObject.CreateInstance<UdonGraphProgramAsset>();
            graph.graphData = data;
            AssetDatabase.CreateAsset(graph, path);
            var behaviour = station.AddComponent<UdonBehaviour>();
            behaviour.programSource = graph;
            behaviour.interactText = prompt;
            behaviour.proximity = 2.2f;
            CompileAndBind(graph, behaviour);
            return behaviour;
        }

        public UdonBehaviour Replace(UdonBehaviour behaviour)
        {
            var graph = (UdonGraphProgramAsset)behaviour.programSource;
            graph.graphData = data;
            foreach (string symbol in behaviour.publicVariables.VariableSymbols.ToArray())
                behaviour.publicVariables.RemoveVariable(symbol);
            CompileAndBind(graph, behaviour);
            return behaviour;
        }

        public void CompileAndBind(UdonGraphProgramAsset graph, UdonBehaviour behaviour)
        {
            EditorUtility.SetDirty(graph);
            graph.RefreshProgram();
            var program = graph.SerializedProgramAsset?.RetrieveProgram();
            Require(program != null && string.IsNullOrEmpty(graph.AssemblyError),
                AssetDatabase.GetAssetPath(graph) + " did not compile. " + graph.AssemblyError);
            AssetDatabase.SaveAssetIfDirty(graph.SerializedProgramAsset);
            AssetDatabase.SaveAssetIfDirty(graph);
            foreach (var bind in bindings) bind(behaviour, program);
            behaviour.AssignProgramAndVariables(graph.SerializedProgramAsset, behaviour.publicVariables);
            EditorUtility.SetDirty(behaviour);
        }
    }

    private static Material Material(string name, Color color, Texture texture = null)
    {
        var material = new Material(Shader.Find("Standard")) {color = color, mainTexture = texture};
        material.SetFloat("_Glossiness", .12f);
        AssetDatabase.CreateAsset(material, Content + "/Materials/" + name + ".mat");
        return material;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position;
        cube.transform.localScale = size;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        return cube;
    }

    private static GameObject Beacon(string name, Transform parent, Vector3 position, Color tint)
    {
        var material = Material(name, tint);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", tint * .42f);
        var beacon = Cube(name, parent, position, new Vector3(.27f, .15f, .20f), material);
        beacon.GetComponent<Collider>().enabled = false;
        return beacon;
    }

    private static Bounds BoundsFor(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static Canvas CanvasAt(string name, Transform parent, Vector3 position, Vector2 size, float scale, bool interactive = false)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        var canvas = obj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)canvas.transform;
        rect.SetParent(parent, false);
        rect.localPosition = position;
        rect.localScale = Vector3.one * scale;
        rect.sizeDelta = size;
        if (interactive)
        {
            obj.AddComponent<GraphicRaycaster>();
            obj.AddComponent<VRCUiShape>();
        }
        return canvas;
    }

    private static void Place(RectTransform rect, Transform parent, Vector2 position, Vector2 size)
    {
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Text TextAt(Transform parent, string name, string copy, Vector2 position, Vector2 size, int pixels,
        TextAnchor align, Color color, bool bold = false)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        var label = obj.GetComponent<Text>();
        Place(label.rectTransform, parent, position, size);
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = pixels;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.text = copy;
        label.color = color;
        label.alignment = align;
        label.supportRichText = false;
        label.raycastTarget = false;
        return label;
    }

    private static Image Panel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        var image = obj.GetComponent<Image>();
        Place(image.rectTransform, parent, position, size);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Button ButtonAt(Transform parent, string label, Vector2 position, Vector2 size, Color tint, int pixels)
    {
        var image = Panel(parent, label, position, size, tint);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        TextAt(image.transform, "Label", label, Vector2.zero, size, pixels, TextAnchor.MiddleCenter, Ink, true);
        return button;
    }

    private static void Bind(Button button, UdonBehaviour behaviour, string name) =>
        UnityEventTools.AddStringPersistentListener(button.onClick, behaviour.SendCustomEvent, name);

    private static void CreateTalkButton(Transform station, Color tint, UdonBehaviour target, string entry)
    {
        var size = new Vector2(350, 92);
        var canvas = CanvasAt("Talk controls", station, new Vector3(-.79f, .57f, -.21f), size, .00215f, true);
        Bind(ButtonAt(canvas.transform, "Talk", Vector2.zero, size, tint, 42), target, entry);
    }

    private static Transform MakeBlueprintBox(Transform station)
    {
        var size = new Vector2(930, 382);
        var panel = CanvasAt("Bex dialogue", station, new Vector3(.70f, 1.01f, -.32f), size, .00158f, true).transform;
        Panel(panel, "Frame", Vector2.zero, size, Ink);
        Panel(panel, "Accent", new Vector2(-462, 0), new Vector2(6, 382), Teal);
        TextAt(panel, "Speaker", "Bex", new Vector2(0, 130), new Vector2(858, 54), 34, TextAnchor.MiddleLeft, Teal, true);
        TextAt(panel, "Dialogue", BexInitial, new Vector2(0, 26), new Vector2(858, 138), 31, TextAnchor.UpperLeft, Paper);
        var topics = new GameObject("Topics", typeof(RectTransform)).GetComponent<RectTransform>();
        Place(topics, panel, Vector2.zero, size);
        ButtonAt(topics, "Notes for friends", new Vector2(-272, -135), new Vector2(302, 65), Teal, 28);
        ButtonAt(topics, BexKindsTopic, new Vector2(38, -135), new Vector2(270, 65), Teal, 28);
        ButtonAt(panel, "Close", new Vector2(310, -135), new Vector2(214, 65), Muted, 28);
        ButtonAt(panel, "Continue", new Vector2(0, -135), new Vector2(273, 65), Teal, 28).gameObject.SetActive(false);
        return panel;
    }

    private static void WireBexButtons(Transform panel, UdonBehaviour behaviour)
    {
        Bind(panel.Find("Topics/Notes for friends").GetComponent<Button>(), behaviour, "AskFriends");
        Bind(panel.Find("Topics/" + BexKindsTopic).GetComponent<Button>(), behaviour, BexKindsEvent);
        Bind(panel.Find("Close").GetComponent<Button>(), behaviour, "CloseDialogue");
        Bind(panel.Find("Continue").GetComponent<Button>(), behaviour, "ContinueDialogue");
    }

    public static void ValidateScene()
    {
        var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
        var tero = roots.Single(obj => obj.name == "Tero");
        var bex = roots.Single(obj => obj.name == "Bex");
        var lockStation = roots.Single(obj => obj.name == "Lock");
        var descriptor = roots.Single(obj => obj.name == "VRChat World");
        Require(descriptor.GetComponent<VRCSceneDescriptor>().spawns.Length == 1 &&
            string.IsNullOrEmpty(descriptor.GetComponent<PipelineManager>().blueprintId), "Expected a local scene with one spawn.");
        var teroStory = AssetDatabase.LoadAssetAtPath<StoryAsset>(
            EditorSceneManager.GetActiveScene().path == ScenePath
                ? District + "/Tero Candles.asset"
                : Content + "/Tero_StoryPack.asset");
        var lockStory = AssetDatabase.LoadAssetAtPath<StoryAsset>(Content + "/Lock_HybridStory.asset");
        Require(tero.transform.Find("Story Player").GetComponent<StoryPlayer>() != null &&
            tero.GetComponentsInChildren<UdonBehaviour>(true).All(udon => !(udon.programSource is UdonGraphProgramAsset) ||
                udon.transform.IsChildOf(tero.transform.Find("Station title")) &&
                AssetDatabase.GetAssetPath(udon.programSource) == WorkflowPagesGraph) &&
            teroStory.Nodes.All(node => node.Op != StoryOp.Signal), "Tero should only use Story Pack nodes.");
        var teroPlayer = tero.GetComponentInChildren<StoryPlayer>(true);
        Require(tero.transform.Find("Station title/Plate/Speaker").GetComponent<Text>().text == "Tero" &&
            teroStory.Nodes.Where(node => node.Op == StoryOp.Dialogue).All(node => node.Speaker == "Tero") &&
            teroPlayer.Speakers.Count(speaker => speaker == "Tero") == teroStory.Nodes.Count(node => node.Op == StoryOp.Dialogue),
            "Tero's saved sign and speaker names must agree.");
        Require(bex.GetComponentsInChildren<StoryPlayer>(true).Length == 0 &&
            bex.GetComponent<UdonBehaviour>().programSource is UdonGraphProgramAsset bexGraph &&
            bexGraph.graphData.nodes.Any(node => node.fullName == "Branch"), "Bex should only use stock Udon Graph.");
        var lockPlayer = lockStation.GetComponentInChildren<StoryPlayer>(true);
        var lockGraph = lockStation.GetComponent<UdonBehaviour>();
        Require(lockPlayer.SignalTarget == null && lockStory.Nodes.All(node => node.Op != StoryOp.Signal),
            "Lock's dialogue must stay independent of the room controls.");
        Require(((UdonGraphProgramAsset)lockGraph.programSource).graphData.nodes.Any(node =>
            node.fullName == "Event_Custom" && (string)node.nodeValues[0].Deserialize() == "OpenDialogue"),
            "Lock needs the stock Talk event to open his Story Pack dialogue.");
        Require(tero.transform.Find("Room reaction") == null && bex.transform.Find("Room reaction") == null &&
            bex.transform.Find("Desk lamp") == null && lockStation.transform.Find("Room reaction/Card/Caption") != null,
            "Tero and Bex must stay dialogue-only. Lock must receive the room captions.");
        Require(lockStation.transform.Find("Station title/Plate/Speaker").GetComponent<Text>().text == "Lock" &&
            lockGraph.interactText == "Talk to Lock" &&
            lockStory.Nodes.Where(node => node.Op == StoryOp.Dialogue).All(node => node.Speaker == "Lock") &&
            lockPlayer.Speakers.Count(speaker => speaker == "Lock") == lockStory.Nodes.Count(node => node.Op == StoryOp.Dialogue),
            "Lock's saved sign, prompt and story speaker must agree.");
        foreach (var npc in new[] {tero, bex, lockStation})
            Require(npc.GetComponentsInChildren<Renderer>(true).Any(renderer =>
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(renderer.gameObject).EndsWith(".fbx", StringComparison.Ordinal)) &&
                npc.transform.Find("Talk controls/Talk").GetComponent<Button>().onClick.GetPersistentEventCount() == 1,
                "Missing model or Talk wiring for " + npc.name);
    }

    private static void Preview(string output, StoryPlayer tero, StoryPlayer lockStory, GameObject bexPanel)
    {
        var camera = new GameObject("Temporary preview camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0, 2.1f, -7.7f);
        camera.transform.LookAt(new Vector3(0, 1.95f, 1.9f));
        camera.fieldOfView = 43;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.12f, .15f, .2f);
        try
        {
            PreviewLine(tero, "Tero", FirstLine("Tero_StoryPack"));
            PreviewLine(lockStory, "Lock", FirstLine("Lock_HybridStory"));
            bexPanel.SetActive(true);
            Capture(camera, Path.Combine(output, "NpcFixture.png"));
            if (GameObject.Find(EffectsRoot)?.transform.Find("NPC reactions") != null)
            {
                ShowPreviewReaction("Lock", LockBurstLine);
                var particles = GameObject.Find("Beacon burst").GetComponent<ParticleSystem>();
                particles.Play();
                particles.Emit(38);
                particles.Simulate(.33f, false, false, false);
                Capture(camera, Path.Combine(output, "NpcReactions.png"));
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
        }
    }

    private static void PreviewEffects(string output)
    {
        var panel = GameObject.Find(EffectsRoot)?.transform.Find("Panel");
        if (panel == null) return;
        var camera = new GameObject("Temporary effects camera").AddComponent<Camera>();
        try
        {
            camera.transform.position = panel.position - panel.forward * ((RectTransform)panel).rect.height / 307f;
            camera.transform.LookAt(panel.position);
            camera.fieldOfView = 40;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            Capture(camera, Path.Combine(output, "EffectsControls.png"));
        }
        finally { UnityEngine.Object.DestroyImmediate(camera.gameObject); }
    }

    private static void Capture(Camera camera, string filename)
    {
        var target = RenderTexture.GetTemporary(1800, 1012, 24);
        var previousTarget = RenderTexture.active;
        var frame = new Texture2D(1800, 1012, TextureFormat.RGB24, false);
        try
        {
            Canvas.ForceUpdateCanvases();
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            frame.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
            frame.Apply();
            File.WriteAllBytes(filename, frame.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previousTarget;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(frame);
        }
    }

    private static void PreviewLine(StoryPlayer player, string speaker, string line)
    {
        UdonSharpEditorUtility.CopyUdonToProxy(player);
        player.SpeakerText.text = speaker;
        player.DialogueText.text = line;
        player.StatusText.text = "";
        player.AdvanceButton.gameObject.SetActive(true);
    }

    private static string FirstLine(string asset) => AssetDatabase.LoadAssetAtPath<StoryAsset>(Content + "/" + asset + ".asset")
        .Nodes.First(node => node.Op == StoryOp.Dialogue).Text;

    private static void ShowPreviewReaction(string npc, string copy)
    {
        var card = GameObject.Find(npc).transform.Find("Room reaction/Card");
        card.gameObject.SetActive(true);
        card.Find("Caption").GetComponent<Text>().text = copy;
    }

    private static void Export(string output)
    {
        bool district = EditorSceneManager.GetActiveScene().path == ScenePath;
        var demoAssets = AssetDatabase.GetAllAssetPaths()
            .Where(path => path == Root || path.StartsWith(Root + "/", StringComparison.Ordinal) ||
                (district && (path == District || path.StartsWith(District + "/", StringComparison.Ordinal))))
            .Where(path => !district || path != FixturePath)
            .Where(path => path != Content + "/Tero_RoomReactions.asset" && path != Content + "/Lock_RoomReactions.asset")
            .Append("Assets/XeroxStory/Programs/StoryRuntimeAssembly.asset").ToArray();
        var exported = demoAssets.Concat(AssetDatabase.GetDependencies(demoAssets, true))
            .Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)).Distinct().ToArray();
        AssetDatabase.ExportPackage(exported, Path.Combine(output, district ? "Xerox Testing world.unitypackage" : "NpcFixture.unitypackage"), ExportPackageOptions.Default);
    }

    public static void ExportSaved()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        try
        {
            Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateScene();
            Export(output);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "EXPORT-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void WriteSavedOutputs(string output)
    {
        ValidateScene();
        PreviewEffects(output);
        Preview(output, GameObject.Find("Tero").GetComponentInChildren<StoryPlayer>(true),
            GameObject.Find("Lock").GetComponentInChildren<StoryPlayer>(true),
            GameObject.Find("Bex").transform.Find("Bex dialogue").gameObject);
        Export(output);
    }

    public static void AddEffectsToSavedScene()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        try
        {
            Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
            var scene = EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            ValidateScene();
            Require(GameObject.Find(EffectsRoot) == null && AssetDatabase.LoadMainAssetAtPath(ParticleGraph) == null &&
                AssetDatabase.LoadMainAssetAtPath(BeaconLightGraph) == null && AssetDatabase.LoadMainAssetAtPath(RoomLightGraph) == null,
                "The effects were already installed or staged.");
            AddEffects(GameObject.Find("Lock").transform);
            Require(EditorSceneManager.SaveScene(scene), "Could not save the effects controls.");
            AssetDatabase.SaveAssets();
            WriteSavedOutputs(output);
            File.WriteAllText(Path.Combine(output, "EFFECTS-BUILD-PASS.txt"), FixturePath);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "EFFECTS-BUILD-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildComparisonInSavedScene()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        try
        {
            Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
            var scene = EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            var tero = GameObject.Find("Tero").transform;
            var bex = GameObject.Find("Bex").transform;
            var lockStation = GameObject.Find("Lock").transform;
            var effects = GameObject.Find(EffectsRoot).transform;
            Require(effects.Find("Panel/Shader glow/Glow toggle") != null, "Expected the demo with room effects installed.");
            RefreshSceneStory(tero, MakeTero());
            RefreshSceneStory(lockStation, MakeLock());
            StyleDemoChoices(tero.Find("Story Player").GetComponent<StoryPlayer>(), Indigo);
            var lockPlayer = lockStation.Find("Story Player").GetComponent<StoryPlayer>();
            StyleDemoChoices(lockPlayer, Amber);
            UpdateBexDialogue(bex);
            BuildRoomReactionRouter(tero, bex, lockStation, effects);
            BuildHybrid(lockStation.gameObject, UdonSharpEditorUtility.GetBackingUdonBehaviour(lockPlayer),
                lockStation.Find("Sun beacon").gameObject, lockStation.Find("Moon beacon").gameObject, effects);
            ExplainComparison(tero, bex, lockStation);
            Require(EditorSceneManager.SaveScene(scene), "Could not save the comparison scene.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            WriteSavedOutputs(output);
            File.WriteAllText(Path.Combine(output, "COMPARISON-BUILD-PASS.txt"), FixturePath);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "COMPARISON-BUILD-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildPlacardsInSavedScene()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        try
        {
            Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
            var scene = EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            ValidateScene();
            ExplainComparison(GameObject.Find("Tero").transform, GameObject.Find("Bex").transform,
                GameObject.Find("Lock").transform);
            Require(EditorSceneManager.SaveScene(scene), "Could not save the workflow placards.");
            EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            Canvas.ForceUpdateCanvases();
            Require(Mathf.Approximately(GameObject.Find("Bex").transform.position.x, -StationSpacing) &&
                Mathf.Approximately(GameObject.Find("Tero").transform.position.x, 0f) &&
                Mathf.Approximately(GameObject.Find("Lock").transform.position.x, StationSpacing),
                "Expected Bex, Tero, and Lock from left to right after reopening.");
            var verified = new List<string>();
            foreach (string name in new[] {"Bex", "Tero", "Lock"})
            {
                var plate = GameObject.Find(name).transform.Find("Station title/Plate");
                var heading = plate.Find("Page 1/Heading").GetComponent<Text>();
                var details = plate.Find("Page 1/Explanation").GetComponent<Text>();
                Require(details.gameObject.activeInHierarchy && !details.raycastTarget &&
                    heading.preferredWidth <= heading.rectTransform.rect.width &&
                    details.preferredHeight <= details.rectTransform.rect.height,
                    name + "'s explanation does not fit its saved, non-interactive placard.");
                verified.Add(name + " | " + heading.text + " | " + details.text);
            }
            var lockStation = GameObject.Find("Lock").transform;
            var captionRect = (RectTransform)lockStation.Find("Room reaction");
            var placardRect = (RectTransform)lockStation.Find("Station title");
            var captionCorners = new Vector3[4];
            var placardCorners = new Vector3[4];
            captionRect.GetWorldCorners(captionCorners);
            placardRect.GetWorldCorners(placardCorners);
            Require(captionCorners[0].y > placardCorners[1].y, "Lock's reaction caption overlaps the placard.");
            WriteSavedOutputs(output);
            File.WriteAllLines(Path.Combine(output, "PLACARDS-PASS.txt"), verified);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "PLACARDS-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildXeroxSidePanelInSavedScene()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        try
        {
            Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
            var scene = EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            ValidateScene();
            ConfigureXeroxIntroduction();
            Require(EditorSceneManager.SaveScene(scene), "Could not save the Xerox side panel.");
            EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            Canvas.ForceUpdateCanvases();
            var card = (RectTransform)GameObject.Find(XeroxIntroduction).transform;
            var labels = card.GetComponentsInChildren<Text>();
            var wallFace = GameObject.Find("Left wall").GetComponent<Renderer>().bounds.max.x;
            var spawn = GameObject.Find("VRChat World").GetComponent<VRCSceneDescriptor>().spawns[0];
            Require(card.position.x > wallFace && card.position.x < wallFace + .2f &&
                Vector3.Dot(-card.forward, (spawn.position - card.position).normalized) > .75f,
                "The introduction should face the room from the left wall.");
            Require(GameObject.Find("Room title") == null && GameObject.Find("Header band") == null,
                "The old title banner is still in the saved scene.");
            Require(labels.Length == 8 && labels.All(label => !label.raycastTarget &&
                label.preferredHeight <= label.rectTransform.rect.height), "The explanation text does not fit its saved panel.");
            Require(card.Find("Udon description").GetComponent<Text>().text == XeroxUdonIntroduction,
                "The free Udon tool explanation is missing.");
            var guide = card.Find("GitHub guide").GetComponent<Text>();
            Require(guide.text == XeroxGitHubGuide && guide.preferredWidth <= guide.rectTransform.rect.width,
                "The GitHub address should fit on a single line.");
            var tryIt = (RectTransform)card.Find("Try it description");
            var footerBottom = guide.rectTransform.anchoredPosition.y + guide.rectTransform.rect.yMin;
            var footerTop = guide.rectTransform.anchoredPosition.y + guide.rectTransform.rect.yMax;
            Require(footerBottom >= card.rect.yMin && footerTop <= tryIt.anchoredPosition.y + tryIt.rect.yMin,
                "The GitHub guide overlaps the introduction or extends beyond the card.");
            var savedCopy = labels.Select(label => label.text).ToArray();
            CaptureIntroductionPanel(card, output);
            WriteSavedOutputs(output);
            File.WriteAllLines(Path.Combine(output, "INTRODUCTION-PASS.txt"), savedCopy);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "INTRODUCTION-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void CaptureIntroductionPanel(RectTransform card, string output)
    {
        var cardCorners = new Vector3[4];
        card.GetWorldCorners(cardCorners);
        var camera = new GameObject("Temporary side-panel camera").AddComponent<Camera>();
        camera.fieldOfView = 39f;
        camera.aspect = 1800f / 1012f;
        try
        {
            camera.transform.position = card.position - card.forward * 3.8f;
            camera.transform.LookAt(card.position);
            Require(cardCorners.Select(camera.WorldToViewportPoint).All(corner =>
                corner.z > 0 && corner.x > 0 && corner.x < 1 && corner.y > 0 && corner.y < 1),
                "The side-panel preview crops the introduction.");
            Capture(camera, Path.Combine(output, "XeroxSidePanel.png"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }

    private static void ExplainComparison(Transform tero, Transform bex, Transform lockStation)
    {
        bex.position = new Vector3(-StationSpacing, bex.position.y, bex.position.z);
        tero.position = new Vector3(0f, tero.position.y, tero.position.z);
        ConfigureXeroxIntroduction();
        ConfigureWorkflowScreenshots(tero, bex, lockStation);
        GameObject.Find(EffectsRoot).transform.Find("Panel/Instruction").GetComponent<Text>().text =
            EffectsInstruction;
    }

    private static void ConfigureWorkflowScreenshots(Transform tero, Transform bex, Transform lockStation)
    {
        SetWorkflowPlacard(bex, Teal,
            ("Talk to Bex", "Press Talk, pick a sticky-note topic, then press Continue. Bex shows how a button can open a dialogue box and change the words you see.",
                "Bex-Dialogue-View", new RectInt(164, 525, 380, 240)),
            ("A box does one job", "Udon tells the world what to do. Xerox styles this graph. Each box is a node. Follow the white wire from the player action to the box that changes the text.",
                "Bex-Native-Udon", new RectInt(390, 93, 895, 276)),
            ("How Continue knows what to show", "Bex remembers a page number. When you press Continue, it checks the number, shows the matching line, then updates the number for the next click.",
                "Bex-Continue-Graph", new RectInt(256, 255, 1157, 426)));
        SetWorkflowPlacard(tero, Indigo,
            ("Pick a candle", "Each button leads to a different candle story. Later, ask Tero where he keeps it. See how the reply changes when you pick the other candle.",
                "Tero-Choice-View", new RectInt(860, 460, 637, 285)),
            ("Write a line, then offer a choice", "Story Pack gives writers a Dialogue box for each line and a Choice box for the buttons. Draw a wire from each option to the next line players should read.",
                "Tero-Build-Graph", new RectInt(23, 335, 741, 223)),
            ("Let one question have two answers", "The story remembers which candle you picked. The same follow-up can lead to either reply. The box that picks a path based on that answer is called Branch.",
                "Tero-Story-Pack", new RectInt(449, 263, 654, 323)));
        ConfigureLockWorkflowScreenshots(lockStation);
    }

    private static void ConfigureLockWorkflowScreenshots(Transform lockStation)
    {
        SetWorkflowPlacard(lockStation, Amber,
            ("Talk about pens", "Press Talk, then Continue to reach the choices. Pick a topic and Story Pack shows Lock's reply before returning to the menu.",
                "Lock-Menu-View", new RectInt(105, 157, 1590, 458)),
            ("Tell Lock what changed", "The wall controls send a named message when something changes. This Udon graph sets the words in Lock's reaction and shows them above him.",
                "Lock-World-Udon", new RectInt(386, 285, 908, 291)),
            ("Try a room reaction while you talk", "Press Play burst on the wall. Lock's comment appears above him. You can continue the same conversation when you're ready.",
                "Lock-Sparks-View", new RectInt(1239, 178, 370, 71)));

        ((RectTransform)lockStation.Find("Room reaction")).anchoredPosition3D = new Vector3(0, 4.13f, .55f);
    }

    private static void SetWorkflowPlacard(Transform station, Color tint,
        params (string Heading, string Explanation, string Screenshot, RectInt Crop)[] content)
    {
        var sign = (RectTransform)station.Find("Station title");
        sign.anchoredPosition3D = new Vector3(0, 2.85f, .55f);
        sign.sizeDelta = new Vector2(900, 520);
        var plate = (RectTransform)sign.Find("Plate");
        Layout(plate, 0, 0, 900, 520);
        Layout((RectTransform)plate.Find("Accent"), -446, 0, 8, 520);
        StyleLabel(plate.Find("Mode").GetComponent<Text>(), 12, 224, 800, 30, 24);
        StyleLabel(plate.Find("Speaker").GetComponent<Text>(), 12, 179, 800, 58, 48);
        foreach (string old in new[] {"About", "Workflow explanation", "Graph screenshot", "Page 1", "Page 2", "Page 3"})
        {
            var child = plate.Find(old);
            if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
        var oldTabs = sign.Find("Page tabs");
        if (oldTabs != null) UnityEngine.Object.DestroyImmediate(oldTabs.gameObject);

        var pages = new GameObject[content.Length];
        for (int index = 0; index < content.Length; index++)
        {
            var data = content[index];
            var page = new GameObject($"Page {index + 1}", typeof(RectTransform));
            Place((RectTransform)page.transform, plate, Vector2.zero, plate.sizeDelta);
            TextAt(page.transform, "Page number", $"{index + 1} of {content.Length}", new Vector2(352, 224),
                new Vector2(120, 30), 24, TextAnchor.MiddleRight, Muted);
            TextAt(page.transform, "Heading", data.Heading, new Vector2(12, 132),
                new Vector2(800, 36), 30, TextAnchor.MiddleLeft, Paper, true);
            PlaceWorkflowScreenshot(page.transform, data.Screenshot, data.Crop);
            TextAt(page.transform, "Explanation", data.Explanation, new Vector2(12, -154),
                new Vector2(800, 92), 26, TextAnchor.UpperLeft, Muted);
            page.SetActive(index == 0);
            pages[index] = page;
        }

        var tabs = CanvasAt("Page tabs", sign, new Vector3(12, -226, -.9f), new Vector2(800, 50), 1f, true);
        var receiver = AttachWorkflowPages(tabs.gameObject, pages);
        string[] labels = {"Try it", "Behind the scenes", "One step further"};
        for (int index = 0; index < labels.Length; index++)
        {
            var button = ButtonAt(tabs.transform, labels[index], new Vector2((index - 1) * 269, 0),
                new Vector2(260, 48), tint, 24);
            Bind(button, receiver, $"ShowPage{index + 1}");
        }
    }

    private static void PlaceWorkflowScreenshot(Transform parent, string name, RectInt crop)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{WorkflowScreenshots}/{name}.png");
        Require(texture != null && crop.xMax <= texture.width && crop.yMax <= texture.height,
            $"Missing or undersized walkthrough screenshot {name}.");
        var graphic = new GameObject("Screenshot", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        graphic.texture = texture;
        graphic.raycastTarget = false;
        graphic.uvRect = new Rect((float)crop.x / texture.width, (float)(texture.height - crop.yMax) / texture.height,
            (float)crop.width / texture.width, (float)crop.height / texture.height);
        float scale = Mathf.Min(800f / crop.width, 210f / crop.height);
        float width = crop.width * scale;
        Place(graphic.rectTransform, parent, new Vector2(-388 + width / 2, 5), new Vector2(width, crop.height * scale));
    }

    private static UdonBehaviour AttachWorkflowPages(GameObject target, GameObject[] pages)
    {
        var source = AssetDatabase.LoadAssetAtPath<UdonGraphProgramAsset>(WorkflowPagesGraph);
        UdonBehaviour receiver;
        if (source == null)
        {
            var graph = new StockGraph();
            var wires = pages.Select((page, index) =>
                graph.Variable("UnityEngineGameObject", $"page{index + 1}", page, 220, 320 + 135 * index)).ToArray();
            for (int selected = 0; selected < pages.Length; selected++)
            {
                int y = 90 * selected;
                var show = graph.SetActive(wires[selected], true, 1040, y);
                foreach (int hidden in Enumerable.Range(0, pages.Length).Where(index => index != selected).Reverse())
                    show = graph.SetActive(wires[hidden], false, 460 + hidden * 190, y, show);
                graph.Event($"ShowPage{selected + 1}", show, 30, y);
            }
            receiver = graph.Save(WorkflowPagesGraph, target, "");
        }
        else
        {
            receiver = target.AddComponent<UdonBehaviour>();
            receiver.programSource = source;
            for (int index = 0; index < pages.Length; index++)
                Require(receiver.publicVariables.TryAddVariable(new UdonVariable<GameObject>($"page{index + 1}", pages[index])),
                    "Could not bind a walkthrough page.");
            receiver.AssignProgramAndVariables(source.SerializedProgramAsset, receiver.publicVariables);
        }
        receiver.SyncMethod = VRC.SDKBase.Networking.SyncType.None;
        EditorUtility.SetDirty(receiver);
        return receiver;
    }

    public static void UpdateLockConversation()
    {
        var scene = EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
        var station = GameObject.Find("Lock").transform;
        var story = MakeLock();
        RefreshSceneStory(station, story);
        ConfigureXeroxIntroduction();
        GameObject.Find(EffectsRoot).transform.Find("Panel/Instruction").GetComponent<Text>().text = EffectsInstruction;
        Require(EditorSceneManager.SaveScene(scene), "Could not save Lock's conversation.");
        AssetDatabase.SaveAssets();

        var player = station.Find("Story Player").GetComponent<StoryPlayer>();
        var choice = story.Nodes.Single(node => node.Op == StoryOp.Choice);
        player.DialogueScroll.gameObject.SetActive(false);
        player.DialogueScroll.verticalScrollbar.gameObject.SetActive(false);
        player.SpeakerText.text = "";
        player.StatusText.text = "";
        player.AdvanceButton.gameObject.SetActive(false);
        player.ChoicePromptText.text = choice.Text;
        player.ChoicePromptText.gameObject.SetActive(true);
        for (int i = 0; i < player.ChoiceButtons.Length; i++)
        {
            bool visible = i < choice.Choices.Count;
            player.ChoiceButtons[i].gameObject.SetActive(visible);
            if (visible) player.ChoiceTexts[i].text = choice.Choices[i].Label;
        }

        string path = WorkflowScreenshots + "/Lock-Menu-View.png";
        var canvas = player.GetComponentInChildren<Canvas>(true).transform;
        var camera = new GameObject("Temporary dialogue camera").AddComponent<Camera>();
        try
        {
            camera.transform.SetPositionAndRotation(canvas.position - canvas.forward * 1.5f, canvas.rotation);
            camera.orthographic = true;
            camera.orthographicSize = .50f;
            camera.aspect = 1800f / 1012f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            Capture(camera, path);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
    }

    public static void SaveWorkflowScreenshots(string output, bool lockOnly = false)
    {
        Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
        var scene = EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
        ValidateScene();
        var lockStation = GameObject.Find("Lock").transform;
        if (lockOnly) ConfigureLockWorkflowScreenshots(lockStation);
        else ConfigureWorkflowScreenshots(GameObject.Find("Tero").transform, GameObject.Find("Bex").transform, lockStation);
        Require(EditorSceneManager.SaveScene(scene), "Could not save the three screenshot placards.");
        EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
        ValidateScene();
        Canvas.ForceUpdateCanvases();

        var camera = new GameObject("Temporary station preview camera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 1.11f;
        camera.aspect = 1800f / 1012f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Ink;
        try
        {
            foreach (string name in new[] {"Bex", "Tero", "Lock"})
            {
                var sign = (RectTransform)GameObject.Find(name).transform.Find("Station title");
                var plate = sign.Find("Plate");
                var pages = Enumerable.Range(1, 3).Select(index => plate.Find($"Page {index}").gameObject).ToArray();
                var tabs = sign.Find("Page tabs");
                var receiver = tabs.GetComponent<UdonBehaviour>();
                var speaker = plate.Find("Speaker").GetComponent<Text>();
                Require(pages[0].activeSelf && !pages[1].activeSelf && !pages[2].activeSelf &&
                    receiver.SyncMethod == VRC.SDKBase.Networking.SyncType.None &&
                    speaker.preferredHeight <= speaker.rectTransform.rect.height &&
                    tabs.GetComponent<VRCUiShape>() != null && sign.GetComponent<GraphicRaycaster>() == null,
                    $"{name}'s first page or local page controls did not survive reopening.");
                var program = ((UdonGraphProgramAsset)receiver.programSource).SerializedProgramAsset.RetrieveProgram();
                var buttons = tabs.GetComponentsInChildren<Button>();
                camera.transform.position = sign.position - sign.forward * 3.2f;
                camera.transform.LookAt(sign.position);
                for (int index = 0; index < pages.Length; index++)
                {
                    var sceneButton = buttons[index];
                    string eventName = $"ShowPage{index + 1}";
                    var argument = new SerializedObject(sceneButton)
                        .FindProperty("m_OnClick.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_StringArgument");
                    Require(buttons.Length == pages.Length && sceneButton.onClick.GetPersistentTarget(0) == receiver &&
                        sceneButton.onClick.GetPersistentMethodName(0) == nameof(UdonBehaviour.SendCustomEvent) &&
                        argument?.stringValue == eventName && program.EntryPoints.HasExportedSymbol(eventName),
                        $"{name}'s page {index + 1} button is missing its compiled event.");

                    pages[index].SetActive(true);
                    var graph = pages[index].transform.Find("Screenshot").GetComponent<RawImage>();
                    var heading = pages[index].transform.Find("Heading").GetComponent<Text>();
                    var explanation = pages[index].transform.Find("Explanation").GetComponent<Text>();
                    Canvas.ForceUpdateCanvases();
                    Require(graph.texture != null && graph.gameObject.activeInHierarchy && !graph.raycastTarget &&
                        heading.preferredWidth <= heading.rectTransform.rect.width &&
                        explanation.preferredHeight <= explanation.rectTransform.rect.height,
                        $"Screenshot or explanation does not fit {name}'s saved page {index + 1}.");
                    Capture(camera, Path.Combine(output, $"{name}-page-{index + 1}.png"));
                    pages[index].SetActive(false);
                }
                pages[0].SetActive(true);
            }
            var lockSign = (RectTransform)GameObject.Find("Lock").transform.Find("Station title");
            var reaction = (RectTransform)GameObject.Find("Lock").transform.Find("Room reaction");
            var signCorners = new Vector3[4];
            var reactionCorners = new Vector3[4];
            lockSign.GetWorldCorners(signCorners);
            reaction.GetWorldCorners(reactionCorners);
            Require(reactionCorners[0].y > signCorners[1].y && reactionCorners[1].y < 4.5f,
                "Lock's reaction caption must fit above his screenshot placard.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }

        Preview(output, GameObject.Find("Tero").GetComponentInChildren<StoryPlayer>(true),
            GameObject.Find("Lock").GetComponentInChildren<StoryPlayer>(true),
            GameObject.Find("Bex").transform.Find("Bex dialogue").gameObject);
        File.Copy(FixturePath, Path.Combine(output, "NpcFixture.unity"));
    }

    private static void RefreshSceneStory(Transform station, StoryAsset story)
    {
        StoryPrefabBaker.Bake(story, Content + "/" + story.name + ".prefab");
        var player = station.Find("Story Player").GetComponent<StoryPlayer>();
        UdonSharpEditorUtility.CopyUdonToProxy(player);
        WriteStoryProgram(player, StoryCompiler.Compile(story));
        if (story.name == "Lock_HybridStory") player.SignalTarget = null;
        EditorUtility.SetDirty(player);
        UdonSharpEditorUtility.CopyProxyToUdon(player);
    }

    public static void BuildBexTopicsInSavedScene()
    {
        string output = Environment.GetEnvironmentVariable("XEROX_NPC_OUTPUT");
        try
        {
            Require(Directory.Exists(output) && Path.GetPathRoot(output) == @"G:\", "Expected a physical G output directory.");
            var scene = EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            ValidateScene();
            var station = GameObject.Find("Bex");
            var panel = station.transform.Find("Bex dialogue");
            var topic = panel.Find("Topics/" + BexKindsTopic) ?? panel.Find("Topics/Notes for Lock");
            Require(topic != null, "Expected Bex's second topic button.");
            topic.name = BexKindsTopic;
            topic.Find("Label").GetComponent<Text>().text = BexKindsTopic;
            panel.Find("Dialogue").GetComponent<Text>().text = BexInitial;
            var behaviour = BuildBlueprints(station, panel);
            var button = topic.GetComponent<Button>();
            Require(button.onClick.GetPersistentEventCount() == 1, "Expected one saved Bex topic callback.");
            UnityEventTools.RegisterStringPersistentListener(button.onClick, 0, behaviour.SendCustomEvent, BexKindsEvent);
            Require(EditorSceneManager.SaveScene(scene), "Could not save Bex's sticky-note topics.");
            EditorSceneManager.OpenScene(FixturePath, OpenSceneMode.Single);
            WriteSavedOutputs(output);
            File.WriteAllText(Path.Combine(output, "BEX-TOPICS-PASS.txt"), BexKindsTopic);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            if (Directory.Exists(output)) File.WriteAllText(Path.Combine(output, "BEX-TOPICS-ERROR.txt"), error.ToString());
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void UpdateBexDialogue(Transform station)
    {
        foreach (string name in new[] {"Desk lamp", "Bex dialogue"})
        {
            var old = station.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var panel = MakeBlueprintBox(station);
        var behaviour = BuildBlueprints(station.gameObject, panel);
        WireBexButtons(panel, behaviour);
        panel.gameObject.SetActive(false);
    }

    private static void Require(bool passed, string message)
    {
        if (!passed) throw new InvalidOperationException(message);
    }
}
