---
name: xerox-shaders
description: Author Blueprint-style procedural shaders with Xerox Effect Graph and drive Unity material and shader properties from native VRChat Udon Graphs. Use when building visual shaders, procedural surface glow/patterns, Voronoi or fractal effects, compiling XeroxEffectGraph assets to HLSL/CG shaders, or animating shader parameters from Udon and Xerox MCP (distinct from Particle System authoring in xerox-particles).
---

# Xerox Blueprint Shaders

Author VRChat-ready surface shaders visually with **Xerox Effect Graph** (`XeroxEffectGraph` / `XeroxEffectCompiler`) or standalone Built-in Render Pipeline shaders, then drive live material parameters from native Udon Graph. Keep Particle System emission and simulation workflows in `xerox-particles`.

- For the complete `XeroxEffectGraph` node palette, generated HLSL/CG uniforms, and `Compile and apply` rules, read [Xerox Effect Graph shader nodes](references/effect-graph-nodes.md).
- For wiring `Material.SetFloat`/`SetColor` in native Udon Graph, instancing safety, and PC/Quest shader constraints, read [Driving shaders from native Udon](references/udon-material-control.md).

## Choose the right shader lane

1. **Xerox Effect Graph (additive procedural surfaces):** Best for glowing signage, energy fields, runes, portals, holograms, blooms, ripples, and procedural patterns. Compiles visual Blueprint nodes directly into a stereo-safe Built-in RP `.shader` (`Blend One One`, `ZWrite Off`, `#pragma target 3.5`).
2. **Standalone Built-in RP `.shader` (custom lighting/opaque/alpha):** Use when the surface needs opaque depth writing, cutout/alpha blending, Fresnel/rim shading, or Quest-tuned mobile complexity beyond `XeroxEffectGraph`'s additive pass.
3. **Runtime Udon Graph control (Editor or MCP):** Use native Udon Graph to switch shader presets (`_Case`), animate float controls (`_<parameter>`), or update primary/accent colors (`_A`, `_B`) from player interaction, timers, or synced world state.

## Build and compile a Xerox Blueprint Shader

1. **Create or open a `XeroxEffectGraph`.** Choose **Assets → Create → Xerox → Effect Graph** or open **Window → PortalFlow → Xerox Effect Graph** (double-clicking a graph asset opens it directly).
2. **Configure graph metadata and outputs.** Set `title`, `stem`, `folder`, `surfacePath`, `primary` / `accent` hex colors, `profile`, `parameter` (alphanumeric identifier, e.g. `Amount`), and initial `amount`.
3. **Wire the procedural surface lane.** Build from `Coordinates` (`p` in `[-1, 1]`), `Time`, `Profile`, and `Control` through math/shape/noise nodes (`Glow`, `Band`, `Rotate`, `Noise`, `Fractal`, `Voronoi`, `Smoothstep`, `Sum`) into `Radiance(Primary, Highlight, White, Fade)` and then `Effect.Radiance`.
4. **Compile in Edit mode.** Click **Compile and apply** (exit Play Mode first). Xerox emits the `.shader`, imports and validates it for shader errors, binds the material(s), and synchronizes matching Udon `Material.SetColor` / `Material.SetFloat` nodes.
5. **Wire runtime controls in native Udon Graph.** Use **Xerox Find** or Xerox MCP (`xerox_catalog`, `xerox_edit_udon`) to wire `Material.SetFloat` / `Material.SetColor` on the target material, bind public `Material` references in Unity’s Inspector, save the scene, and test in Play Mode and VRChat **Build & Test** (including VR stereo rendering).
