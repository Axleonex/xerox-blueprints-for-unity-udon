using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using PortalFlow.Xerox.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using VRC.Udon.Editor;
using VRC.Udon.Editor.ProgramSources.UdonGraphProgram.UI.GraphView;
using VRC.Udon.Graph;

namespace PortalFlow.Xerox.VRChat.Editor
{
    internal enum XeroxHelperMode { Basic, Extended, None }

    internal static class XeroxUdonHelpers
    {
        private const string Preference = "PortalFlow.Xerox.UdonGraph.HelperMode";
        private static readonly ConditionalWeakTable<ToolbarMenu, object> Menus = new();
        private static readonly Dictionary<string, string> Guidance = new(StringComparer.Ordinal);
        private static readonly Dictionary<VisualElement, string> MutedTooltips = new();
        private static IReadOnlyDictionary<string, XeroxNodeHelp> help;

        internal static XeroxHelperMode Mode { get; private set; } = ReadMode();

        internal static void Attach(VisualElement root, VisualElement toolbar)
        {
            var settings = toolbar.Q<ToolbarMenu>();
            if (settings == null || Menus.TryGetValue(settings, out _))
                return;

            Menus.Add(settings, new object());
            settings.menu.AppendSeparator();
            AddChoice(settings, "Extended Helper", XeroxHelperMode.Extended);
            AddChoice(settings, "Basic Helper", XeroxHelperMode.Basic);
            AddChoice(settings, "No Helper", XeroxHelperMode.None);

            // Registration on the root covers new nodes and rebuilt graphs without scanning either.
            root.RegisterCallback<TooltipEvent>(OverrideTooltip, TrickleDown.TrickleDown);
            root.RegisterCallback<TooltipEvent>(AddBasicLabel);
        }

        private static XeroxHelperMode ReadMode()
        {
            int value = EditorPrefs.GetInt(Preference, (int)XeroxHelperMode.Basic);
            return Enum.IsDefined(typeof(XeroxHelperMode), value) ? (XeroxHelperMode)value : XeroxHelperMode.Basic;
        }

        private static void AddChoice(ToolbarMenu settings, string label, XeroxHelperMode mode)
        {
            settings.menu.AppendAction(label, _ =>
            {
                RestoreTooltips();
                Mode = mode;
                EditorPrefs.SetInt(Preference, (int)mode);
            }, _ => Mode == mode ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
        }

        private static void OverrideTooltip(TooltipEvent evt)
        {
            if (Mode == XeroxHelperMode.None)
            {
                MuteTargetTooltip(evt.target as VisualElement);
                evt.tooltip = string.Empty;
                evt.StopImmediatePropagation();
                return;
            }

            if (Mode == XeroxHelperMode.Extended && FindTitle(evt.target as VisualElement, out var title) is UdonNode node)
            {
                MuteTargetTooltip(evt.target as VisualElement);
                SetTooltip(evt, title, title.text + "\n" + Describe(node.definition));
            }
        }

        private static void MuteTargetTooltip(VisualElement target)
        {
            // Unity 2022.3 can run the leaf element's built-in tooltip default action after propagation stops.
            string original = target?.tooltip;
            if (string.IsNullOrEmpty(original))
                return;

            if (MutedTooltips.Count == 0)
                EditorApplication.delayCall += RestoreTooltips;
            MutedTooltips[target] = original;
            target.tooltip = string.Empty;
        }

        private static void RestoreTooltips()
        {
            EditorApplication.delayCall -= RestoreTooltips;
            foreach (var pair in MutedTooltips)
                if (string.IsNullOrEmpty(pair.Key.tooltip))
                    pair.Key.tooltip = pair.Value;
            MutedTooltips.Clear();
        }

        private static void AddBasicLabel(TooltipEvent evt)
        {
            if (Mode == XeroxHelperMode.Basic && string.IsNullOrEmpty(evt.tooltip) &&
                FindTitle(evt.target as VisualElement, out var title) != null)
                SetTooltip(evt, title, title.text);
        }

        private static UdonNode FindTitle(VisualElement element, out Label title)
        {
            title = null;
            // SDK node headers can pick the wrapper, subtitle or decorative icon instead of the title label.
            for (; element != null && !(element is UdonNode); element = element.parent)
            {
                if (element.name != "title-container")
                    continue;

                title = element.Q<Label>("title-label");
                for (var parent = element.parent; parent != null; parent = parent.parent)
                    if (parent is UdonNode node)
                        return title == null ? null : node;
                break;
            }
            return null;
        }

        private static void SetTooltip(TooltipEvent evt, VisualElement anchor, string text)
        {
            evt.tooltip = text;
            evt.rect = anchor.worldBound;
            evt.StopPropagation();
        }

        internal static string DescribeStock(string id) => Describe(UdonEditorManager.Instance.GetNodeDefinition(id));

        private static string Describe(UdonNodeDefinition definition)
        {
            if (definition == null)
                return "Use the node’s input and output pins to connect it to the graph.";
            string id = definition.fullName;
            if (Guidance.TryGetValue(id, out string cached))
                return cached;

            help ??= XeroxNodeSearch.LoadHelp();
            help.TryGetValue(id, out var authored);
            var lines = new List<string>();
            if (!string.IsNullOrWhiteSpace(authored?.summary)) lines.Add(authored.summary);
            if (!string.IsNullOrWhiteSpace(authored?.example)) lines.Add(authored.example);
            if (!string.IsNullOrWhiteSpace(authored?.sync)) lines.Add(authored.sync);
            if (lines.Count == 0)
            {
                lines.Add(DescribeOperation(definition));
                if (id.StartsWith("Event_", StringComparison.Ordinal))
                    lines.Add("Connect its flow output to what should happen when the event fires.");
                else if (id.StartsWith("Variable_", StringComparison.Ordinal))
                    lines.Add("Set the name and initial value in the variable editor.");
                else if (definition.flow)
                    lines.Add("Connect an incoming flow wire to run it, then wire the outgoing flow to the next step.");
                else if (definition.Outputs.Any())
                    lines.Add("Connect its output to the input that needs this value.");
            }

            var inputs = definition.Inputs.Take(4).Select(pin => PinLabel(pin.name, pin.type));
            var outputs = definition.Outputs.Take(4).Select(pin => PinLabel(pin.name, pin.type));
            if (definition.Inputs.Any()) lines.Add("Inputs: " + string.Join(", ", inputs));
            if (definition.Outputs.Any()) lines.Add("Outputs: " + string.Join(", ", outputs));
            return Guidance[id] = string.Join("\n", lines);
        }

        private static string PinLabel(string name, Type type)
        {
            string typeName = type?.Name ?? "value";
            return string.IsNullOrWhiteSpace(name) ? typeName : name + " (" + typeName + ")";
        }

        private static string DescribeOperation(UdonNodeDefinition definition)
        {
            string id = definition.fullName;
            if (id.StartsWith("Event_", StringComparison.Ordinal)) return "Runs when Udon raises this event.";
            if (id.StartsWith("Const_", StringComparison.Ordinal)) return "Provides a literal value set on the node.";
            if (id.StartsWith("Variable_", StringComparison.Ordinal)) return "Declares a graph variable. Use Get Variable or Set Variable to access it.";
            if (id == "Get_Variable") return "Reads the selected graph variable.";
            if (id == "Set_Variable") return "Updates the selected graph variable.";
            string[] parts = id.Split(new[] {"__"}, StringSplitOptions.None);
            if (parts.Length < 2) return "Runs the " + definition.name + " operation.";
            string member = parts[1];
            string owner = definition.type?.Name ?? parts[0];
            if (member.StartsWith("get_", StringComparison.Ordinal)) return "Reads " + member.Substring(4) + " from " + owner + ".";
            if (member.StartsWith("set_", StringComparison.Ordinal)) return "Sets " + member.Substring(4) + " on " + owner + ".";
            if (member == ".ctor" || member == "ctor") return "Creates a " + owner + " from the supplied inputs.";
            return "Calls " + owner + "." + member + ".";
        }
    }
}
