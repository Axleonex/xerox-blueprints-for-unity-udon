---
name: xerox-world-ui-and-menus
description: Design and wire world-space Unity UI menus, multi-tab info boards, reusable caller buttons, toggles, and sliders in VRChat Udon Graph using Xerox. Use when building VRChat world-space Canvases, panel switchers, UI Text or TextMeshPro updates, or interactive booths controlled by Udon Graph and Xerox MCP.
---

# Xerox World UI and Menus

Build responsive VRChat world-space UI by keeping Canvas layout in Unity, routing clicks cleanly through reusable Udon callers or `VRCUiShape`, and driving tab/panel state with Xerox flow recipes.

- For world-space Canvas setup, reusable caller buttons, tab switching, and native UI node lookups, read [UI wiring patterns](references/ui-wiring-patterns.md).

## Build a world-space menu

1. **Configure the Canvas for VRChat.** Create a **World Space** `Canvas`, scale it appropriately (e.g., `0.001`–`0.002` per pixel), and attach VRChat’s **VRCUiShape** component (required for VR laser pointer and desktop click interaction on UI elements). Keep the root UI controller `GameObject` active even when hiding child panels.
2. **Choose button routing:**
   - **Unity UI `Button` (`OnClick`):** Bind `OnClick` in the Inspector to `UdonBehaviour.SendCustomEvent(string)` with the exact custom event name on the menu controller.
   - **Physical 3D world buttons (`Interact`):** Use one shared reusable Interact caller graph (public `target` `UdonBehaviour` + `eventName` `String`) so many buttons share one graph asset with distinct Inspector values.
3. **Drive panel state cleanly in native Udon Graph.**
   - For multi-tab boards (e.g., *Instructions / Graph / Deep Dive*), use `xerox.flow.IntegerSwitch` or `xerox.flow.StringSwitch` to toggle panel `GameObject.SetActive` states and update title/body labels (`UnityEngineUIText.__set_text__SystemString__SystemVoid` or the verified TextMeshPro setter).
   - For toggles and sliders, read the UI control’s value (`Toggle.isOn`, `Slider.value`) inside a custom event wired from `OnValueChanged`.
4. **Decide local vs. shared UI.** Keep personal menus, info boards, and settings local (`Synchronization: None`). Only sync menu actions that intentionally alter shared world state (route those into a `Manual`-synced world controller).
5. **Verify in ClientSim and VRChat Build & Test.** Test desktop pointer, VR laser reach, tab switching, default initial state on `Event_Start`, and rapid repeated clicks.
