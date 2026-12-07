---
name: xerox-particles
description: Build particle effects from scratch in Unity VRChat Worlds and drive them with Blueprint-style native Udon graphs using Xerox. Use for bursts, impacts, loops, phased cues, trails, or effects that need placement, start and stop, replay, or cleanup.
---

# Xerox Particles

Build the visuals in Unity. Use Xerox in the official Udon Graph editor to find and place the native nodes that control the effect. A VRChat Worlds project with the base Xerox package is enough to follow this skill. Start with Unity primitives, Particle Systems, and a built-in particle shader or other material already supported by the project.

- For a first build, start with the [impact burst](references/starter-builds.md#impact-burst). The same guide includes a falling stream and a timed strike.
- For node lookup, variable bindings, or custom events, read [Wiring native Udon with Xerox](references/native-udon.md).
- For a new effect style, read [Designing effects from stock Unity components](references/effect-design.md).

## Build an effect

1. Identify the cue, anchor, target platform, and lifetime. Choose what happens on repeat, stop, cancel, or disable. Label assumptions when the requester leaves a detail open.
2. Create an effect root with one child per visible layer. Set the renderer, material, simulation space, lifetime, and particle budget in Unity. Expose only the references and tuning the graph needs. Put an interactable controller on a separate active object if the graph will hide the effect.
3. Use Xerox Find in an editable native graph to select installed stock definitions. If direct placement is unavailable, add the matching nodes from the native graph search. Wire flow and typed receiver/value pins. Document the graph variables, scene bindings, event entry points, and node order so someone can rebuild it using the stock editor.
4. Compile, save the graph and scene, then reopen them to check bindings. Run VRChat SDK Build & Test when the client is available. Exercise the real trigger, a repeated trigger, the idle state, and cleanup. Report the level you verified and the target platform.

Use the Editor to author particle modules, geometry, materials, and animation. Let Unity simulate particles. Use Udon for state, placement, emission, and sequencing. If the installed SDK lacks a native call, author a preset or animation that the graph can select or trigger.
