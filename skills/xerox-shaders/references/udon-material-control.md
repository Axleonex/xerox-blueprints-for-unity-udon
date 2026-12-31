# Driving Shaders from Native Udon

## Native Udon Material & Renderer operations

Always verify exact signatures in the installed Worlds SDK via **Xerox Find** or `xerox_catalog(source="udon", query="Material SetFloat", view="compact", placeable=true)`.

Common native Udon definitions:

| Action | Typical native Udon definition | Notes |
|---|---|---|
| Set float parameter | `UnityEngineMaterial.__SetFloat__SystemString_SystemSingle__SystemVoid` | Drives `_Amount`, `_Case`, `_SampleTime`, `_Glossiness`, etc. |
| Set color parameter | `UnityEngineMaterial.__SetColor__SystemString_UnityEngineColor__SystemVoid` | Drives `_A`, `_B`, `_Color`, `_EmissionColor`. |
| Set vector parameter | `UnityEngineMaterial.__SetVector__SystemString_UnityEngineVector4__SystemVoid` | Drives tiling/offset (`_MainTex_ST`) or custom `float4` params. |
| Set integer parameter | `UnityEngineMaterial.__SetInt__SystemString_SystemInt32__SystemVoid` | Drives mode/stencil/int uniforms where supported. |
| Get per-instance material | `UnityEngineRenderer.__get_material__UnityEngineMaterial` | Instantiates a runtime material copy for this renderer only. |
| Get shared material | `UnityEngineRenderer.__get_sharedMaterial__UnityEngineMaterial` | Mutates all renderers sharing the asset—use intentionally. |

## Avoiding material leaks and unintended shared edits

- **Cache once in `Event_Start`:** If modifying a per-instance material via `Renderer.material`, cache the returned `Material` in a private graph variable during `Event_Start` instead of accessing `.material` every frame.
- **Public `Material` asset vs. instance:** Binding a project `Material` asset directly to a public variable (like `Surface` in Xerox exhibits) modifies that shared material for every renderer using it in the scene—great when a controller is meant to drive a whole booth, wrong if two independent props should differ.
- **Use `MaterialPropertyBlock` when available:** For many independent instances sharing one draw-call material (e.g., glowing tiles or status indicators), check `xerox_catalog(query="MaterialPropertyBlock", placeable=true)` for per-renderer overrides without cloning materials.

## MCP fast path for shader-driving Udon graphs

1. Confirm editing support with `xerox_status`.
2. Look up the exact `Material.SetFloat` / `Material.SetColor` node IDs with `xerox_catalog(source="udon", query="UnityEngineMaterial", view="compact", placeable=true)`.
3. Have the user declare the public `Material` variable (e.g., `Surface`) in the Udon Graph blackboard and bind it on the scene `UdonBehaviour` Inspector.
4. Inspect the graph (`xerox_inspect`) to get the variable getter node `uid` and `revision`.
5. Preview and apply an atomic `xerox_edit_udon` batch wiring `Event_Interact` (or `Event_Custom` / `xerox.flow.LoopingMultiGate`) → `Material.SetFloat("_Amount", ...)` / `Material.SetColor("_A", ...)` with `compile: true`.

## Standalone Built-in RP shaders & Quest/Android rules

When authoring a custom `.shader` outside `XeroxEffectGraph`:

- **VR Stereo (mandatory):** Include `UNITY_VERTEX_INPUT_INSTANCE_ID`, `UNITY_VERTEX_OUTPUT_STEREO`, `UNITY_SETUP_INSTANCE_ID(v)`, `UNITY_INITIALIZE_OUTPUT`, `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o)`, and `UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i)` in fragment shaders that sample screen-space coordinates.
- **No GrabPass on Quest:** Avoid `GrabPass` and heavy multi-tap screen-space distortion on Android/Quest targets; prefer procedural UV/Fresnel/matcap effects or simplified Quest material variants.
- **Keep loops bounded:** Unroll small fixed loops (`[unroll]`), cap `Voronoi` / `Sum` / `Fractal` counts, and keep transparent overdraw small in screen area.
- **Syncing shader changes:** Keep personal shader previews local (`Synchronization: None`). For shared room-wide shader modes (e.g., Lock's lighting/shader toggle), store the mode index or float in a `Manual`-synced variable and apply `Material.SetFloat`/`SetColor` inside both the owner setter and `Event_OnDeserialization`.
