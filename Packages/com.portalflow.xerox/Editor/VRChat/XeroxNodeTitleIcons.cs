using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;

namespace PortalFlow.Xerox.VRChat.Editor
{
    [InitializeOnLoad]
    internal static class XeroxNodeTitleIcons
    {
        private const string MenuPath = "Window/PortalFlow/Udon Graph Theme/Node Title Icons";
        private const string Preference = "PortalFlow.Xerox.UdonGraph.NodeTitleIcons";
        private const string WindowClass = "xerox-node-title-icons";
        private static double nextScan;
        private static bool? reconciledEnabled;

        static XeroxNodeTitleIcons()
        {
            EditorApplication.update += Reconcile;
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

        private static void Reconcile()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < nextScan)
                return;

            nextScan = now + 0.5;
            bool enabled = Enabled;
            if (!enabled && reconciledEnabled == false)
                return;

            ApplyToOpenWindows(enabled);
        }

        private static void ApplyToOpenWindows(bool enabled)
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<UdonGraphWindow>())
            {
                var root = window.rootVisualElement;
                if (!enabled && !root.ClassListContains(WindowClass))
                    continue;

                root.EnableInClassList(WindowClass, enabled);
                root.Query<UdonNode>().ForEach(node => ApplyToNode(node, enabled));
            }
            reconciledEnabled = enabled;
        }

        private static void ApplyToNode(UdonNode node, bool enabled)
        {
            var title = node.Q<Label>("title-label");
            if (title?.parent == null)
                return;

            var icon = title.parent.Q<TitleIcon>("xerox-node-title-icon");
            if (!enabled)
            {
                if (icon != null)
                {
                    title.style.paddingLeft = icon.PreviousPadding;
                    icon.RemoveFromHierarchy();
                }

                return;
            }

            if (icon == null)
            {
                icon = new TitleIcon(title);
                title.parent.Add(icon);
                title.style.paddingLeft = 18;
            }

            icon.Refresh(node, title);
        }

        private sealed class TitleIcon : VisualElement
        {
            public readonly StyleLength PreviousPadding;
            private string glyph;
            private Color ink;

            public TitleIcon(Label title)
            {
                PreviousPadding = title.style.paddingLeft;
                name = "xerox-node-title-icon";
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = 0;
                style.height = 0;
                style.width = 15;
                generateVisualContent += Draw;
            }

            public void Refresh(UdonNode node, Label title)
            {
                // Keep the Label a leaf so UI Toolkit measures the title text.
                Rect layout = title.layout;
                if (!float.IsNaN(layout.height))
                {
                    style.left = layout.x;
                    style.top = layout.y;
                    style.height = layout.height;
                }

                Color color = title.resolvedStyle.color;
                string definition = node.data.fullName ?? "";
                string nextGlyph;
                if (definition.StartsWith("Event_", StringComparison.Ordinal))
                    nextGlyph = "event";
                else if (definition.StartsWith("Get_", StringComparison.Ordinal) ||
                         definition.StartsWith("Set_", StringComparison.Ordinal))
                    nextGlyph = "variable";
                else if (definition == "Branch")
                    nextGlyph = "branch";
                else if (definition.Contains("__"))
                    nextGlyph = "call";
                else
                    nextGlyph = "node";

                if (glyph == nextGlyph && ink == color)
                    return;

                glyph = nextGlyph;
                ink = color;
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext context)
            {
                var painter = context.painter2D;
                painter.strokeColor = ink;
                painter.lineWidth = 1.35f;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;
                float center = contentRect.center.y;

                switch (glyph)
                {
                    case "event":
                        Stroke(painter, center, new Vector2(8, -6), new Vector2(3, 0),
                            new Vector2(7, 0), new Vector2(5, 6), new Vector2(12, -2), new Vector2(8, -2));
                        break;
                    case "variable":
                        Stroke(painter, center, new Vector2(5, -5), new Vector2(2, -5),
                            new Vector2(2, 5), new Vector2(5, 5));
                        Stroke(painter, center, new Vector2(9, -5), new Vector2(12, -5),
                            new Vector2(12, 5), new Vector2(9, 5));
                        break;
                    case "branch":
                        Stroke(painter, center, new Vector2(3, 4), new Vector2(6, 4), new Vector2(6, 0),
                            new Vector2(11, -5));
                        Stroke(painter, center, new Vector2(6, 0), new Vector2(11, 4));
                        break;
                    case "call":
                        Stroke(painter, center, new Vector2(2, 0), new Vector2(11, 0));
                        Stroke(painter, center, new Vector2(7, -4), new Vector2(11, 0), new Vector2(7, 4));
                        break;
                    default:
                        Stroke(painter, center, new Vector2(7, -5), new Vector2(12, 0),
                            new Vector2(7, 5), new Vector2(2, 0), new Vector2(7, -5));
                        break;
                }
            }

            private static void Stroke(Painter2D painter, float center, params Vector2[] points)
            {
                var offset = new Vector2(0, center);
                painter.BeginPath();
                painter.MoveTo(points[0] + offset);
                for (int i = 1; i < points.Length; i++)
                    painter.LineTo(points[i] + offset);

                painter.Stroke();
            }
        }
    }
}

