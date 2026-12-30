# Build particles and edit a museum effect

Pick a starting point. The first exercise uses the base package in a test scene. The museum exercises use the [full demo from main](../XEROX-MANUAL.md#open-the-demo).

| What you control | Where you work | What changes |
| --- | --- | --- |
| When an effect starts | Native Udon Graph with Xerox Find | Events, object references and playback |
| How particles move | Unity Particle System, or **Emitter** in a museum design | Emission, motion and lifetime |
| How the surface and each particle look | Xerox Effect Graph in the demo | Surface radiance, particle mask and brightness |

## Build a burst from scratch

**Goal.** Press a button to emit 16 particles. They should fade and stop. Press again to get another burst.

Start in a spare Worlds scene with a floor, a spawn point and an active world descriptor. Keep a clear area in front of the player. [Install the base package](../XEROX-MANUAL.md#install-xerox) if needed.

### Make the emitter

1. Add a Cube named `BurstButton` within reach. Keep its collider enabled.
2. Choose **GameObject → Effects → Particle System**. Name the new object `BurstFX`.
3. Place `BurstFX` above the floor beside the button. Aim its local Z axis upward.
4. Create a material with **Particles/Standard Unlit** in the Built-in Render Pipeline. Choose **Fade**.
5. Assign the material in the Particle System’s **Renderer** module.
6. Set the following values. Keep the object active.

| Module | Settings |
| --- | --- |
| Main | Disable **Play On Awake** and **Looping**. Set **Simulation Space** to **World**. |
| Main | **Start Lifetime** 0.55 seconds, **Start Speed** 2, **Start Size** 0.075, **Max Particles** 64 |
| Emission | **Rate over Time** 0. Remove any configured bursts. |
| Shape | **Cone**, angle 25°, radius 0.03 |
| Color over Lifetime | Use white and fade alpha from 100% at birth to 0% at the end. |
| Renderer | **Billboard** |

**Check.** The system should emit nothing on its own. The next step supplies a count directly through Udon.

### Wire the trigger

1. On `BurstButton`, [create an Udon Graph](First-interaction.md#create-the-graph). Start with **Interact** and skip the Do Once recipe.
2. In the graph’s variable list, add a public `ParticleSystem` variable named `burst`.
3. On the button’s Udon Behaviour, assign the `BurstFX` Particle System to `burst`.
4. In **Xerox Find**, search for **ParticleSystem Emit**. Choose the overload with an **Int32** count.
5. Connect the **Interact** flow output to **Emit**.
6. Connect **Get Variable → burst** to the **Emit** receiver. Set the count to `16`.
7. Compile, save and enter Play mode with ClientSim.

~~~text
Interact ──────────→ Emit
Get Variable: burst → receiver
16 ─────────────────→ count
~~~

**Test.** Wait a moment before pressing the button. There should be no idle particles. Press twice, a second apart. Each press should produce a separate burst.

**Try it yourself.** Stop Play mode. Change only the count to `8` and retest. Expect fewer particles with the same speed and lifetime. Restore `16`.

If nothing appears, check the receiver and the material. If particles appear continuously, check **Rate over Time**. For a moving emitter, follow the [impact and stream examples](../../skills/xerox-particles/references/starter-builds.md).

## Read an exhibit

[![Hearth Bloom’s still preview shows the original exhibit before playback](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Previews/01%20Hearth%20Bloom.png)](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Previews/01%20Hearth%20Bloom.png)

**Hearth Bloom, case 01.** You can try the controls in the [VRChat world](https://vrchat.com/home/world/wrld_98750f80-8245-469d-9696-9ea2501ad449) or in the demo with ClientSim.

1. Face the shopkeepers and follow the lit passage on the right toward the orrery.
2. Find **01 Hearth Bloom**. All 48 cases start on still previews.
3. Press **ZOOM**. Choose **UDON**, **EFFECT** or **PREVIEW**. Changing the picture leaves playback alone.
4. Press **+** to enlarge the image. Drag, scroll or use either scrollbar. **−** reduces the scale.
5. Press **FIT** to return to the whole picture. Choose **CLOSE** to return to the case.

[![Hearth Bloom reader at 1× with Udon, Effect and Preview tabs, both scrollbars and Fit](../images/manual/reader.png)](../images/manual/reader.png)

*The reader goes from 1× to 32×. Walking away closes it.*

### Test playback

1. Press **PLAY**. The live effect replaces the still, and the panel switches to the effect graph.
2. Press **STOP**. The still and Udon graph return.

**Try it yourself.** Start case 01 and then case 02. Only case 02 should stay active for you. Cross the gold bridge to reach cases 25–48.

### Follow the two graphs

Open each screenshot at full size to read the pins. These pictures record the supplied design.

[![Hearth Bloom Udon graph with material controls and Emit](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Screens/01%20Hearth%20Bloom.png)](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Screens/01%20Hearth%20Bloom.png)

**UDON · Playback.** In [Graphs/01 Hearth Bloom](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Graphs/01%20Hearth%20Bloom.asset), follow the path that enables the live object. **SetColor** sets its palette. **SetFloat** sets its parameters. **Emit** adds the opening burst.

[![Hearth Bloom’s Radiance, Sprite and Emitter branches](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Designs/01%20Hearth%20Bloom.png)](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Designs/01%20Hearth%20Bloom.png)

**EFFECT · Appearance.** Start at **Effect** on the right. Trace **Radiance** back to the surface calculations. Follow **Emitter** back to **Sprite** for the particle look and **Spawn** for the particle count.

## Change Hearth Bloom

Work in a spare checkout. **Compile and apply** updates generated files, materials, the Particle System and its Udon controls. Keep edits in the design graph. Recompiling replaces the generated shader.

1. Exit Play mode and keep **Xerox Testing world** open.
2. In the Project window, open `Assets/XeroxMuseum/Designs`.
3. Double-click [01 Hearth Bloom.asset](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Designs/01%20Hearth%20Bloom.asset). Select the graph asset beside the PNG.
4. Choose **Fit**. Locate **Sprite** on the lower path.
5. Change the unwired **Gain** input from `1.8` to `0.9`.
6. Choose **Compile and apply**. Check the Console for `Xerox compiled Hearth Bloom`.
7. Save the scene. Enter Play mode and press **PLAY** at case 01.

**Check.** Look for dimmer particles with the same emission rate. The saved preview and panel pictures stay unchanged. To check your edits, use the live display or reopen the graph.

### Change the rate independently

1. Stop Play mode. Restore **Sprite → Gain** to `1.8`.
2. On **Spawn**, change **Rate** from `14` to `7`. Keep **Burst** at `24`.
3. Compile and apply, save, then replay case 01.

**Check.** Watch beyond the opening burst. The ongoing stream should be thinner. The first burst still requests 24 particles.

| Control on the original graph | Value | What it changes |
| --- | --- | --- |
| First and second color swatches | `#FF5723` and `#FFDD66` | Primary and accent colors |
| **Height** | `0.82` | The surface parameter for this design |
| **Spawn → Limit** | `104` | Maximum live particles |
| **Spawn → Seed** | `57` | Random sequence for this emitter |

**Restore.** Exit Play mode. Set **Rate** to `14` and **Gain** to `1.8`. Compile and apply, save and reopen the design. If you started with custom values, restore those instead.

[Next lesson · Shared doors](Shared-doors.md) · [Museum guide](../../Hosts/VRChatDemo/Assets/XeroxMuseum/Start%20here.txt) · [Manual](../XEROX-MANUAL.md)
