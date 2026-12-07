# Starter builds using stock Unity components

Build in a new scene in a Worlds project. Make a floor with a Cube. Add a VRC Scene Descriptor, create an empty spawn Transform on the floor, and assign it to the descriptor's **Spawns** list for Build & Test. Create one new material with a vertex-color-capable particle shader supported by the project. In the Built-in Render Pipeline, **Particles/Standard Unlit** in **Fade** mode with the default white texture is enough. Assign the material to each Particle System's **Renderer** module, use **Billboard**, and set a bright **Start Color**. Use white RGB and fade only the alpha in **Color over Lifetime** so the system's Start Color remains visible.

The [native graph guide](native-udon.md) explains graph creation, receiver pins, custom events, and scene bindings. A rate of 0 or a disabled Emission module still permits scripted `Emit`. Leave the emitter GameObject active.

## Impact burst

This is a first build from an empty scene. It uses a Cube as the button, another Cube as the platform, and one Particle System as the effect.

1. Place a Cube with its Collider within reach and name it `ImpactButton`. Add an Udon Behaviour and a new native graph. Make the emitter a separate GameObject so its placement is independent of the controller's transform.
2. Place `ImpactAnchor` a little above the platform. Its blue local Z axis should point in the direction you want the particles to travel. For a starting layout, put the anchor at `(0, 0.10, 2)` just above the top of a floor at Y=0. On an upward-facing platform, a rotation of `(-90, 0, 0)` points local +Z up. For the slope test, duplicate the platform and its empty anchor, tilt the platform, then orient the anchor so its local +Z follows the desired surface direction. Use uniform scale on the hierarchy that owns the emitter.
3. Configure `ImpactFX`.

| Module | Values |
|---|---|
| Main | Play On Awake off, Looping off, World space, Start Lifetime 0.55 s, Start Speed 2 m/s, Start Size 0.075 m, Max Particles 64 |
| Emission | Rate over Time 0, no Inspector bursts |
| Shape | Cone, Angle 25°, Radius 0.03 m |
| Color over Lifetime | White RGB, alpha 1 at birth and 0 at the end |
| Renderer | Billboard, assigned particle material |

4. Declare and bind public `anchor` (`Transform`) to `ImpactAnchor`, `pose` (`Transform`) to the `ImpactFX` transform, and `impact` (`ParticleSystem`) to the `ImpactFX` component. Wire `Interact` → set `pose.position` from `anchor.position` → set `pose.rotation` from `anchor.rotation` → `impact.Emit(16)`. Use Get Variable nodes for all three receivers.
5. Test Interact twice. In the scene Inspector, reassign `ImpactButton`'s `anchor` slot to the slope anchor and rerun Build & Test. The next burst should use the new pose. World simulation space lets particles already emitted stay in place when the effect is moved. If several presses overlap, the maximum particle count bounds the population.

## Falling stream with splash

Build a simple waterfall or energy vent using two sibling Particle Systems and the common particle material above.

| Emitter | Position and rotation | Main | Shape and emission |
|---|---|---|---|
| `Stream` | About 2.2 m above the floor, rotation `(90, 0, 0)` so local +Z points down | World space, Looping on, Play On Awake off, lifetime 0.65 s, speed 3.5 m/s, size 0.12 m, max 64 | Cone radius 0.16 m and angle 0°, rate 36/s |
| `Splash` | About 0.05 m above the floor, rotation `(-90, 0, 0)` so local +Z points up | World space, Looping on, Play On Awake off, lifetime 0.55 s, speed 1.4 m/s, size 0.09 m, gravity modifier 0.3, max 32 | Cone radius 0.20 m and angle 55°, rate 24/s |

Keep both emitters active and give the stream and splash distinct tints. Use a Cube for an optional source spout or pool rim.

- An active `FlowController` owns public `stream` and `splash` Particle System references. Bind both in the scene. `StartFlow` → `stream.Play()` → `splash.Play()`. `StopFlow` → `stream.Stop()` → `splash.Stop()`.
- For an instant cut, use a separate `ResetFlow` event. Stop both emitters first, then `Clear(false)` on each sibling. For optional mesh visibility, bind a separate `GameObject` and toggle it on the same routes.
- Trigger `StartFlow` and `StopFlow` using the [reusable Interact caller](native-udon.md#route-an-interact-button-to-another-graph). Set both buttons' `target` to `FlowController` and set the `eventName` values to `StartFlow` and `StopFlow`. Check that the stream starts from idle, lands at the pool, stops emitting, drains within its configured lifetime, and restarts.

## Timed strike with cancel and restart

Use a flattened Cylinder as a warning disk and a copy of the impact Particle System above as the strike. Remove the disk's collider if the player should be able to walk through it. Color it with a bright material using a stock shader and start it inactive. Set the disk and strike emitter at the same X/Z coordinates, slightly above the floor. Aim the strike emitter upward and leave it active as a sibling of the disk, under an active root.

1. Bind public `warning` (`GameObject`) and `impact` (`ParticleSystem`) on an active controller. Add private `pending` (`Boolean`, initially false) and `dueAt` (`float`, initially 0).
2. Build the following native Udon routes. Set Variable and Get Variable use the actual blackboard entries. Use `Time.time` with Float addition and greater-than. Comparing `dueAt > Time.time` and taking the False path makes the strike eligible at or after the deadline.

| Event | Flow in order |
|---|---|
| `Arm` | Set `dueAt = Time.time + 0.75` → set `pending = true` → `warning.SetActive(true)` |
| `Cancel` | Set `pending = false` → `warning.SetActive(false)` |
| `Update` | Branch on `pending`. On True, branch on `dueAt > Time.time`. On False from the second branch, set `pending = false` → `warning.SetActive(false)` → `impact.Emit(24)`. |

3. Use the same [Interact caller](native-udon.md#route-an-interact-button-to-another-graph) with two nearby buttons. Bind both to the strike controller and enter `Arm` and `Cancel` as their event names. A second `Arm` replaces the deadline, and the graph clears `pending` before emitting. Cancel clears the pending strike. Keep one `Update` poll per controller, and exit immediately when idle.
4. Test a normal strike, cancel before the deadline, then cancel and arm again before the first deadline. The warning should stay visible until the latest deadline and the impact should occur once. Use a longer delay while first checking the button layout, then restore 0.75 s and test close to the deadline. After a frame stall, the strike can run on the first eligible update.

For a short series, keep `phase` and one next deadline on a single controller, then select the warning, flight, or impact action for that phase. Define whether a long frame advances one phase or catches up. Clear phase state on cancel and test rearming close to a phase boundary.
