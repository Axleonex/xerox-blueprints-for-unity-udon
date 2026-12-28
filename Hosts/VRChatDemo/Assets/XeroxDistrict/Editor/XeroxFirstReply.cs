// SPDX-License-Identifier: MIT
// Editor-only, bundled with the Xerox Testing world sample.
using System;
using System.Linq;
using System.Reflection;
using PortalFlow.Xerox.Story;
using PortalFlow.Xerox.Story.Editor;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class XeroxFirstReply : EditorWindow
{
    public const string Source = "Assets/XeroxDistrict/Tero Candles.asset";
    public const string World = "Assets/XeroxDistrict/Xerox Testing world.unity";
    public const string Original = "The blue one sits on my windowsill. On a rainy day it feels right at home.";
    const string Answer = "tero-blue-shelf";
    [SerializeField] string draft, loaded;
    string result;
    bool error;

    [MenuItem("Tools/Xerox/First reply")]
    public static void Open()
    {
        var window = GetWindow<XeroxFirstReply>("First reply");
        window.minSize = new Vector2(420, 415);
    }

    static StoryNode Blue(StoryAsset story) => story.Nodes.Single(n => n.Id == Answer);

    void OnGUI()
    {
        EditorGUILayout.Space(12);
        GUILayout.Label("Tero   /   The blue candle", EditorStyles.largeLabel);
        EditorGUILayout.LabelField("Change what Tero says when someone asks where he keeps the blue candle.", EditorStyles.wordWrappedLabel);
        var story = AssetDatabase.LoadAssetAtPath<StoryAsset>(Source);
        if (!story || story.Nodes.Count(n => n.Id == Answer) != 1)
        {
            EditorGUILayout.HelpBox("The district story or blue candle reply is missing. Restore the sample before editing.", MessageType.Error);
            return;
        }
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (SceneManager.GetActiveScene().path != World)
            {
                if (GUILayout.Button("Open Xerox Testing world", GUILayout.Height(30)) &&
                    EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(World);
                return;
            }
            string current = Blue(story).Text;
            if (loaded == null || (draft == loaded && current != loaded)) draft = loaded = current;
            EditorGUILayout.Space(12);
            GUILayout.Label("What Tero says", EditorStyles.boldLabel);
            string next = EditorGUILayout.TextArea(draft, new GUIStyle(EditorStyles.textArea){wordWrap=true}, GUILayout.Height(64));
            if (next != draft) { draft = next; result = null; }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reload from story")) { draft = loaded = current; result = null; GUI.FocusControl(null); }
                if (GUILayout.Button("Use original line")) { draft = Original; result = null; GUI.FocusControl(null); }
            }
            bool stale = current != loaded;
            if (stale) EditorGUILayout.HelpBox("The story changed. Reload it before applying another edit.", MessageType.Warning);
            if (string.IsNullOrWhiteSpace(draft) || draft.Length > 120)
                EditorGUILayout.HelpBox("Write a reply of 1 to 120 characters.", MessageType.Info);
            using (new EditorGUI.DisabledScope(stale || string.IsNullOrWhiteSpace(draft) || draft.Length > 120))
            {
                if (GUILayout.Button("Apply story to Tero", GUILayout.Height(32)))
                {
                    try
                    {
                        Apply(draft);
                        draft = loaded = Blue(story).Text;
                        error = false;
                        result = "Story saved. Save the scene to keep the change, then press Play.";
                    }
                    catch (Exception ex) { result = ex.Message; error = true; }
                }
            }
            if (!string.IsNullOrEmpty(result)) EditorGUILayout.HelpBox(result, error ? MessageType.Error : MessageType.Info);
            EditorGUILayout.Space(10);
            GUILayout.Label("Check your reply", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Press Play. Talk to Tero, choose the blue candle and ask where he keeps it. Try the birthday candle too. Only the blue answer should change.", EditorStyles.wordWrappedLabel);
            if (GUILayout.Button("Explore the full story graph")) AssetDatabase.OpenAsset(story);
        }
    }

    // Compile the district's own asset into the existing player, preserving UI and event bindings.
    public static void Install(StoryAsset story, StoryPlayer player)
    {
        if (story.PersistentCheckpoints) throw new InvalidOperationException("This local sample uses a fresh story for each visit. Disable checkpoints first.");
        var program = StoryCompiler.Compile(story);
        UdonSharpEditorUtility.CopyUdonToProxy(player);
        var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(player);
        Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[]{player, backing}, "Apply Tero story");
        foreach (var field in typeof(StoryProgram).GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            var destination = typeof(StoryPlayer).GetField(field.Name);
            if (destination != null && destination.FieldType == field.FieldType)
                destination.SetValue(player, field.GetValue(program));
        }
        player.StartPc = program.Start;
        player.Schema = StoryProgram.Schema;
        player.AutoStart = story.AutoStart;
        UdonSharpEditorUtility.CopyProxyToUdon(player);
        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(backing);
        if (PrefabUtility.IsPartOfPrefabInstance(backing))
            PrefabUtility.RecordPrefabInstancePropertyModifications(backing);
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
    }

    public static void Apply(string reply)
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != World)
            throw new InvalidOperationException("Open Xerox Testing world outside Play mode.");
        if (string.IsNullOrWhiteSpace(reply) || reply.Length > 120)
            throw new ArgumentException("Use a reply of 1 to 120 characters.");
        var story = AssetDatabase.LoadAssetAtPath<StoryAsset>(Source);
        var player = scene.GetRootGameObjects().Single(o => o.name == "Tero").GetComponentsInChildren<StoryPlayer>(true).Single();
        var node = Blue(story);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.RegisterCompleteObjectUndo(story, "Edit Tero reply");
        try
        {
            node.Text = reply.Trim();
            Install(story, player);
            EditorUtility.SetDirty(story);
            AssetDatabase.SaveAssetIfDirty(story);
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }
}
