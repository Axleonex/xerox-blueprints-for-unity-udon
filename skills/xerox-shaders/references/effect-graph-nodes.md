# Xerox Effect Graph Shader Nodes

## Architecture and generated shader

`XeroxEffectGraph` compiles via `XeroxEffectCompiler` into a Unity Built-in Render Pipeline CG/HLSL shader at `<folder>/<stem>.shader`:

- **Render setup:** `Queue=Transparent`, `RenderType=Transparent`, `Cull Off`, `Blend One One`, `ZWrite Off`, `#pragma target 3.5`, `#pragma multi_compile_instancing`.
- **VR Stereo safety:** Automatically emits `UNITY_VERTEX_INPUT_INSTANCE_ID`, `UNITY_VERTEX_OUTPUT_STEREO`, and `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO` so shaders render identically in both eyes on VRChat PC VR and standalone headsets.
- **Coordinate space:** `Coordinates` provides centered UV `p = (i.uv - 0.5) * 2` (`[-1, 1]` on both axes).
- **Time handling:** `Time` evaluates `seconds = (_SampleTime < 0) ? _Time.y : _SampleTime`, allowing deterministic frame capture when `_SampleTime >= 0` and live animation when `_SampleTime = -1`.

## Generated shader uniforms

| Uniform | Bound from `XeroxEffectGraph` field | Typical runtime use in Udon |
|---|---|---|
| `_A` (`Color`) | `primary` hex color | Swap or pulse primary surface tint (`Material.SetColor`). |
| `_B` (`Color`) | `accent` hex color | Swap or pulse highlight/accent tint (`Material.SetColor`). |
| `_Case` (`Float`) | `profile` int | Switch between multi-profile procedural variants (`Material.SetFloat`). |
| `_<parameter>` (`Float`) | `parameter` name + `amount` (`0..1`) | Drive intensity, bloom, speed, or phase (`Material.SetFloat`). |
| `_SampleTime` (`Float`) | `-1` for live playback | Freeze or scrub procedural time deterministically. |
| `_Particle` (`Float`) | `0` (`surfacePath`) / `1` (`particlePath`) | Selects fragment surface lane vs. particle sprite lane. |

## Complete shader node palette (`XeroxEffectCompiler.Ports`)

| Category | Nodes | Pins / notes |
|---|---|---|
| **Inputs** | `Coordinates`, `Time`, `Profile`, `Control`, `ParticleUV`, `Index` | No inputs. `Index` is available inside a `Sum` loop. |
| **Unary math & components** | `X`, `Y`, `Swap`, `Length`, `Abs`, `Negate`, `Sqrt`, `Fraction`, `Sin`, `Cos`, `Saturate`, `Floor`, `Round`, `Asin`, `Exp2` | Single `Value` input. |
| **Procedural noise** | `Noise`, `Fractal`, `Hash` | Single `Value` (`float2`) input. `Fractal` evaluates a 4-octave FBM (`fb`). |
| **Binary math** | `Add`, `Subtract`, `Multiply`, `Divide`, `Min`, `Max`, `Dot`, `Pow`, `Atan2` | `A`, `B`. |
| **Comparisons & logic** | `Less`, `Greater`, `Equal`, `And` | `A`, `B`. |
| **Shapes & transforms** | `Glow(Distance, Width)`, `Band(Distance, Width)`, `Vector(X, Y)`, `Step(Edge, Value)`, `Rotate(Point, Radians)`, `Voronoi(Point, Time)` | `Glow` = `exp2(-abs(d)/w)`; `Band` = soft line mask; `Voronoi` = animated cell-edge gap (`cellgap`). |
| **Blending & loops** | `Lerp(From, To, Blend)`, `Clamp(Value, Min, Max)`, `Smoothstep(Low, High, Value)`, `Select(Condition, True, False)`, `Sum(Value, Start, Count)` | `Sum` accumulates `Value` across `Count` iterations starting at `Start` using `Index`. |
| **Shader output sink** | `Radiance(Primary, Highlight, White, Fade)` → `Effect(Radiance, Emitter)` | Maps procedural scalar fields into `_A` (primary), `_B` (highlight), white core, and overall fade. |

> **Graph validation rules:** Node IDs must match `^n[0-9]+$`, the graph must be acyclic, `parameter` must match `^[A-Za-z][A-Za-z0-9_]{0,40}$`, `stem` must match `^[A-Za-z0-9 _-]+$`, and `Effect` must connect to `Radiance` (and an `Emitter` node).

## `Compile and apply` synchronization

When clicking **Compile and apply** in `XeroxEffectWindow` (Edit mode only):

1. Emits and force-imports `<folder>/<stem>.shader` and rejects any shader with Unity compiler errors.
2. Creates/updates the surface material (`surfacePath`, `_Particle = 0`) and particle material (`particlePath`, `_Particle = 1`) with current `_A`, `_B`, `_Case`, `_<parameter>`.
3. Scans scene `UdonBehaviour` graphs whose public `Material` variable named `Surface` matches the compiled surface material, keeping `_A`/`_B` `SetColor` values and `_<parameter>` `SetFloat` property names aligned.
4. Save the Unity scene after compiling if emitter or scene references changed.
