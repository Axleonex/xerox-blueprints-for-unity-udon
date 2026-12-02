using System;
using System.IO;
using System.Linq;
using System.Reflection;
using PortalFlow.Xerox.Story;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.Udon;

namespace PortalFlow.Xerox.Story.Editor
{
    public static class StoryPrefabBaker
    {
        private const string ProgramFolder = "Assets/XeroxStory/Programs";
        private const string RuntimePackage = "Packages/com.portalflow.xerox.story/Runtime/";

        public static GameObject Bake(StoryAsset story, string prefabAssetPath)
        {
            if (story == null) throw new ArgumentNullException(nameof(story));
            if (string.IsNullOrWhiteSpace(prefabAssetPath) ||
                !prefabAssetPath.StartsWith("Assets/", StringComparison.Ordinal) ||
                !prefabAssetPath.EndsWith(".prefab", StringComparison.Ordinal) ||
                prefabAssetPath.Contains("\\") ||
                prefabAssetPath.Split('/').Any(part => part.Length == 0 || part == "." || part == ".."))
                throw new InvalidOperationException("Select a prefab path inside Assets.");

            var program = StoryCompiler.Compile(story);
            var existing = AssetDatabase.LoadMainAssetAtPath(prefabAssetPath);
            if (existing != null && (!(existing is GameObject prefab) ||
                prefab.GetComponent<StoryPlayer>() == null ||
                prefab.GetComponentsInChildren<StoryPlayer>(true).Length != 1))
                throw new InvalidOperationException("This path contains another asset. Choose a Xerox story prefab or a new path.");

            EnsurePrograms();
            EnsureFolder(Path.GetDirectoryName(prefabAssetPath).Replace('\\', '/'));
            var root = existing != null ? PrefabUtility.LoadPrefabContents(prefabAssetPath) : CreateUi();
            try
            {
                var player = root.GetComponent<StoryPlayer>();
                foreach (var field in typeof(StoryProgram).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    var destination = typeof(StoryPlayer).GetField(field.Name);
                    if (destination != null && destination.FieldType == field.FieldType)
                        destination.SetValue(player, field.GetValue(program));
                }

                player.Schema = 1;
                player.StartPc = program.Start;
                player.AutoStart = story.AutoStart;
                var persistence = root.GetComponent<StoryPersistence>();
                if (story.PersistentCheckpoints && persistence == null)
                    persistence = root.AddUdonSharpComponent<StoryPersistence>();
                player.Persistence = story.PersistentCheckpoints ? persistence : null;
                if (persistence != null)
                {
                    persistence.Player = player;
                    UdonSharpEditorUtility.CopyProxyToUdon(persistence);
                    UdonSharpEditorUtility.GetBackingUdonBehaviour(persistence).enabled = story.PersistentCheckpoints;
                }

                UdonSharpEditorUtility.CopyProxyToUdon(player);
                var result = PrefabUtility.SaveAsPrefabAsset(root, prefabAssetPath, out bool saved);
                if (!saved || result == null) throw new InvalidOperationException("Unity could not save the story prefab.");
                return result;
            }
            finally
            {
                if (existing != null) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void EnsurePrograms()
        {
            EnsureFolder(ProgramFolder);
            string path = ProgramFolder + "/StoryRuntimeAssembly.asset";
            var assembly = AssetDatabase.LoadAssetAtPath<UdonSharpAssemblyDefinition>(path);
            var sourceAssembly = AssetDatabase.LoadAssetAtPath<UnityEditorInternal.AssemblyDefinitionAsset>(
                RuntimePackage + "Xerox.Story.Runtime.asmdef");
            if (sourceAssembly == null) throw new InvalidOperationException("Xerox Story runtime assembly is missing.");
            if (assembly == null)
            {
                RequireFreeAssetPath(path);
                assembly = ScriptableObject.CreateInstance<UdonSharpAssemblyDefinition>();
                assembly.sourceAssembly = sourceAssembly;
                AssetDatabase.CreateAsset(assembly, path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            }
            else if (assembly.sourceAssembly != sourceAssembly)
                throw new InvalidOperationException("An incompatible assembly asset occupies " + path);

            var programs = new[] { EnsureProgram(typeof(StoryPlayer)), EnsureProgram(typeof(StoryPersistence)) };
            UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
            if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError() || programs.Any(program => program.GetRealProgram() == null))
                throw new InvalidOperationException("UdonSharp could not compile the story player. See the Unity Console.");
        }

        private static UdonSharpProgramAsset EnsureProgram(Type type)
        {
            string path = ProgramFolder + "/" + type.Name + ".asset";
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(RuntimePackage + type.Name + ".cs");
            if (script == null || script.GetClass() != type)
                throw new InvalidOperationException("The story runtime script is missing: " + type.Name);
            var program = AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(path);
            if (program != null)
            {
                if (program.sourceCsScript != script) throw new InvalidOperationException("An incompatible program occupies " + path);
                return program;
            }

            RequireFreeAssetPath(path);
            program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = script;
            program.ScriptVersion = UdonSharpProgramVersion.CurrentVersion;
            AssetDatabase.CreateAsset(program, path);
            AssetDatabase.SaveAssetIfDirty(program);
            return program;
        }

        private static void RequireFreeAssetPath(string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("Another asset occupies " + path);
        }

        private static void EnsureFolder(string path)
        {
            string current = "Assets";
            foreach (string segment in path.Split('/').Skip(1))
            {
                string child = current + "/" + segment;
                if (!AssetDatabase.IsValidFolder(child)) AssetDatabase.CreateFolder(current, segment);
                current = child;
            }
        }

        private static GameObject CreateUi()
        {
            var root = new GameObject("Xerox Story");
            StoryPlayer p = root.AddUdonSharpComponent<StoryPlayer>();
            var canvasGo = new GameObject("Story Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(VRCUiShape));
            canvasGo.transform.SetParent(root.transform,false);
            Canvas canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvasGo.transform; rect.sizeDelta = new Vector2(1000,760); rect.localScale = Vector3.one * .002f;
            p.Background = Picture(canvasGo.transform,"Background",new Vector2(0,0),new Vector2(1000,760));
            p.Characters = new Image[3];
            for (int i = 0; i < 3; i++) p.Characters[i] = Picture(canvasGo.transform,"Character " + i,new Vector2((i-1)*300,80),new Vector2(320,540));
            Picture(canvasGo.transform,"Dialogue panel",new Vector2(0,-220),new Vector2(980,300)).color = new Color(.025f,.035f,.07f,.95f);
            p.SpeakerText = Label(canvasGo.transform,"Speaker",new Vector2(0,-110),new Vector2(900,48),26);
            var viewportGo = new GameObject("Dialogue viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D),typeof(ScrollRect));
            Place(viewportGo,canvasGo.transform,new Vector2(0,-195),new Vector2(900,126)); viewportGo.GetComponent<Image>().color = Color.clear;
            p.DialogueScroll = viewportGo.GetComponent<ScrollRect>(); p.DialogueScroll.viewport = (RectTransform)viewportGo.transform; p.DialogueScroll.horizontal = false; p.DialogueScroll.movementType = ScrollRect.MovementType.Clamped;
            p.DialogueText = Label(viewportGo.transform,"Dialogue",Vector2.zero,new Vector2(900,126),28);
            p.DialogueText.alignment = TextAnchor.UpperLeft;
            var content = p.DialogueText.rectTransform; content.anchorMin = new Vector2(0,1); content.anchorMax = new Vector2(1,1); content.pivot = new Vector2(.5f,1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var fitter = p.DialogueText.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize; p.DialogueScroll.content = content;
            var scrollbarGo = DefaultControls.CreateScrollbar(new DefaultControls.Resources()); Place(scrollbarGo,canvasGo.transform,new Vector2(465,-195),new Vector2(24,126));
            var scrollbar = scrollbarGo.GetComponent<Scrollbar>(); scrollbar.direction = Scrollbar.Direction.BottomToTop; p.DialogueScroll.verticalScrollbar = scrollbar; p.DialogueScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scrollbarGo.GetComponent<Image>().color = new Color(.08f,.12f,.2f,1); scrollbar.targetGraphic.color = new Color(.4f,.55f,.8f,1);
            p.ChoicePromptText = Label(canvasGo.transform,"Choice prompt",new Vector2(0,300),new Vector2(900,48),24);
            p.ChoicePromptText.resizeTextForBestFit = true; p.ChoicePromptText.resizeTextMinSize = 14; p.ChoicePromptText.resizeTextMaxSize = 24;
            p.StatusText = Label(canvasGo.transform,"Status",new Vector2(0,340),new Vector2(900,52),20);
            p.AdvanceButton = Button(canvasGo.transform,"Continue",new Vector2(350,-320),new Vector2(220,60),p,"Advance");
            p.ChoiceButtons = new Button[8]; p.ChoiceTexts = new Text[8];
            for (int i = 0; i < 8; i++)
            {
                p.ChoiceButtons[i] = Button(canvasGo.transform,"Choice " + (i+1),new Vector2(0,240-i*65),new Vector2(820,58),p,"Choice" + i);
                p.ChoiceTexts[i] = p.ChoiceButtons[i].GetComponentInChildren<Text>(); p.ChoiceButtons[i].gameObject.SetActive(false);
            }
            Button(canvasGo.transform,"Restart",new Vector2(-350,-320),new Vector2(220,60),p,"Restart");
            p.Music = root.AddComponent<AudioSource>(); p.Sound = root.AddComponent<AudioSource>();
            p.Music.playOnAwake = p.Sound.playOnAwake = false; p.Music.spatialBlend = p.Sound.spatialBlend = 0;
            return root;
        }
        private static Image Picture(Transform parent,string name,Vector2 position,Vector2 size)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            Place(go,parent,position,size); Image image = go.GetComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false; return image;
        }
        private static Text Label(Transform parent,string name,Vector2 position,Vector2 size,int fontSize)
        {
            var go = new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text)); Place(go,parent,position,size);
            Text text = go.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize;
            text.color = Color.white; text.alignment = TextAnchor.MiddleLeft; text.supportRichText = false; text.raycastTarget = false; return text;
        }
        private static Button Button(Transform parent,string label,Vector2 position,Vector2 size,StoryPlayer player,string method)
        {
            Image image = Picture(parent,label,position,size); image.raycastTarget = true; image.preserveAspect = false; image.color = new Color(.12f,.2f,.32f,1);
            var button = image.gameObject.AddComponent<Button>();
            Text text = Label(button.transform,label,Vector2.zero,size-new Vector2(24,0),23); text.text = label; text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = 23;
            UdonBehaviour backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(player);
            UnityEventTools.AddStringPersistentListener(button.onClick,backing.SendCustomEvent,method); return button;
        }
        private static void Place(GameObject go,Transform parent,Vector2 position,Vector2 size)
        {
            go.transform.SetParent(parent,false); var rect = (RectTransform)go.transform; rect.anchoredPosition = position; rect.sizeDelta = size;
        }
    }
}
