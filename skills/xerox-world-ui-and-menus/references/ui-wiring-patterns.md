# UI Wiring Patterns

## Discovering native UI nodes (Editor or MCP)

Search with the `ui` tag to inspect exact available nodes in the installed SDK:

```json
{
  "source": "udon",
  "tags": ["ui"],
  "view": "compact",
  "placeable": true,
  "query": "Text"
}
```

Common verified/typical nodes (confirm exact overloads via `xerox_catalog`):

| Action | Native Udon definition / lookup |
|---|---|
| Show/hide panel | `UnityEngineGameObject.__SetActive__SystemBoolean__SystemVoid` |
| Set legacy UI Text | `UnityEngineUIText.__set_text__SystemString__SystemVoid` |
| Set TextMeshPro text | Search `TMP_Text` / `TextMeshProUGUI` `set_text` in `xerox_catalog` (distinct from legacy `UnityEngine.UI.Text`). |
| Read Toggle / Slider | Search `UnityEngineUIToggle` `get_isOn` and `UnityEngineUISlider` `get_value` in `xerox_catalog`. |
| Route button event | `VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomEvent__SystemString__SystemVoid` |

## Pattern 1: Multi-tab panel switcher (Instructions / Graph / Deep Dive)

1. Put each tab page on its own child `GameObject` (`PageInstructions`, `PageGraph`, `PageDeepDive`) under an active `BoardController`.
2. On `BoardController`, declare public `GameObject` variables for each page and wire custom events (`ShowInstructions`, `ShowGraph`, `ShowDeepDive`) — or a single `SelectTab` event using `xerox.flow.IntegerSwitch` / `xerox.flow.StringSwitch`.
3. In each branch, turn off inactive pages (`SetActive(false)`) and turn on the selected page (`SetActive(true)`).
4. Initialize the default tab in `Event_Start` so the board always loads in a known state regardless of how it was left in the scene.

## Pattern 2: Reusable 3D Interact caller button

- Create one native Udon Graph (`ButtonCaller.asset`) with public blackboard variables:
  - `target` (`UdonBehaviour` / `IUdonEventReceiver`)
  - `eventName` (`String`)
- Wire `Event_Interact` → `SendCustomEvent(target, eventName)`.
- Duplicate the button GameObject for each menu action and change only `eventName` (and `target` if needed) in the Inspector—zero duplicate graph assets.

## MCP handoff boundaries for UI

- **MCP can do:** Create the menu controller graph (`xerox_create_graph`), insert `xerox.flow.FlipFlop` / `IntegerSwitch` / `StringSwitch` recipes, wire `Event_Custom` → `SetActive` / `set_text` / `SendCustomEvent`, and compile/validate.
- **Unity Inspector must do:** Create the `Canvas` + `VRCUiShape`, hook `Button.OnClick` / `Slider.OnValueChanged` → `UdonBehaviour.SendCustomEvent`, declare blackboard variables, assign UI component references, and save the scene.

## Common UI pitfalls

- **Clicks do nothing in VRChat:** Missing `VRCUiShape` on the World Space `Canvas`, blocking collider in front of the Canvas, or missing `GraphicRaycaster`.
- **Wrong Text node:** Using `UnityEngineUIText.__set_text__` on a `TextMeshProUGUI` component fails to bind in the Inspector; check which component is on the label first.
- **UI disables its own script:** Never call `SetActive(false)` on the `GameObject` holding the menu controller `UdonBehaviour`; hide a child panel instead.
