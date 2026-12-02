using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;

namespace PortalFlow.Xerox.VRChat.Editor
{
    [InitializeOnLoad]
    internal static class XeroxGraphTheme
    {
        private const string MenuPath = "Window/PortalFlow/Udon Graph Theme/Blueprint Inspired";
        private const string Preference = "PortalFlow.Xerox.UdonGraph.BlueprintInspired";
        private const string ThemeClass = "xerox-blueprint";
        private const string SheetPath = "Packages/com.portalflow.xerox/Editor/VRChat/XeroxBlueprint.uss";
        private const string ShadowClass = "xerox-soft-bubble-shadow";
        private static double nextScan;
        private static StyleSheet sheet;

        static XeroxGraphTheme()
        {
            EditorApplication.update += ReconcileAppearance;
        }

        private static bool Enabled => EditorPrefs.GetBool(Preference, false);

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            bool enabled = !Enabled;
            EditorPrefs.SetBool(Preference, enabled);
            ApplyToOpenWindows(enabled);
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        private static void ReconcileAppearance()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < nextScan)
                return;

            nextScan = now + 0.5;
            if (Enabled)
                ApplyToOpenWindows(true);
            else if (EditorWindow.focusedWindow is UdonGraphWindow graphWindow)
                ApplyToWindow(graphWindow, false);
        }

        private static void ApplyToOpenWindows(bool enabled)
        {
            if (sheet == null)
                sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(SheetPath);

            foreach (var window in Resources.FindObjectsOfTypeAll<UdonGraphWindow>())
                ApplyToWindow(window, enabled);
        }

        private static void ApplyToWindow(UdonGraphWindow window, bool enabled)
        {
            if (sheet == null)
                return;

            var root = window.rootVisualElement;
            if (!enabled && !root.ClassListContains(ThemeClass) && !root.styleSheets.Contains(sheet))
                return;

            root.EnableInClassList(ThemeClass, enabled);
            if (root.styleSheets.Contains(sheet) != enabled)
            {
                if (enabled)
                    root.styleSheets.Add(sheet);
                else
                    root.styleSheets.Remove(sheet);
                window.Repaint();
            }

            if (enabled)
            {
                root.Query<UdonNode>().ForEach(AddShadow);
                return;
            }

            foreach (var shadow in root.Query<VisualElement>(className: ShadowClass).ToList())
                shadow.RemoveFromHierarchy();
        }

        private static void AddShadow(UdonNode node)
        {
            if (node.Q(className: ShadowClass) != null)
                return;

            var border = node.Q("node-border");
            if (border?.parent == null)
                return;

            var shadow = new VisualElement { pickingMode = PickingMode.Ignore };
            shadow.AddToClassList(ShadowClass);
            border.parent.hierarchy.Insert(border.parent.IndexOf(border), shadow);
        }
    }
}
