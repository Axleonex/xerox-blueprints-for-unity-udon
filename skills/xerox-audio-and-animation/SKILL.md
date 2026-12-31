---
name: xerox-audio-and-animation
description: Wire Unity AudioSource playback and Animator state-machine parameters in VRChat Udon Graph using Xerox. Use when triggering sound effects, ambient loops, spatial audio cues, Animator Bool/Trigger/Float transitions, or synchronized audiovisual feedback with Udon Graph and Xerox MCP.
---

# Xerox Audio and Animation

Keep sound mixing, spatial curves, and animation clips authored in Unity, and use native Udon Graph (via **Xerox Find** or Xerox MCP) strictly to trigger cues, switch states, and synchronize shared state cleanly.

- For exact `AudioSource`/`Animator` node IDs, local vs. networked cue rules, and MCP wiring patterns, read [Audio and Animator patterns](references/audio-animator-patterns.md).

## Wire audio and animation cleanly

1. **Author assets in Unity first.**
   - **Audio:** Configure `AudioSource` (`Play On Awake` off for triggered SFX, `Spatial Blend = 1` for 3D world cues, appropriate `Min/Max Distance` and rolloff, plus `VRCSpatialAudioSource` if using VRChat spatialization).
   - **Animation:** Build an `AnimatorController` with explicit parameters (`Bool`, `Trigger`, `Float`, `Integer`) and clean entry/exit transitions. Avoid driving raw bone transforms in Udon `Update`.
2. **Choose local vs. synced playback:**
   - **Local UI / personal cues:** `Synchronization: None`; call `AudioSource.Play` / `PlayOneShot` or `Animator.SetTrigger` directly on the local event.
   - **Shared persistent animation state (doors, levers, curtains):** Use `Manual` sync with a synced `Bool`/`Int` variable; apply `Animator.SetBool` / `SetInteger` inside both the owner mutator and `Event_OnDeserialization` so late joiners see the correct pose.
   - **Shared ephemeral one-shot sound:** Fire `SendCustomNetworkEvent(All, "PlayChime")` (or trigger the sound when a synced state actually changes in `OnDeserialization`, guarding against firing on initial join).
3. **Wire nodes via Xerox Find or MCP.**
   - Search `xerox_catalog(source="udon", tags=["audio"], view="compact", placeable=true)` and `tags=["animation"]` to confirm exact installed overloads (`AudioSource.Play`, `PlayOneShot`, `Stop`, `Animator.SetBool`, `SetTrigger`, `SetFloat`).
   - Use Xerox flow recipes (`xerox.flow.FlipFlop`, `xerox.cooldown`, `xerox.flow.RandomMultiGate`) to toggle loops, prevent spam-clicking audio, or vary sound cues.
4. **Verify timing, overlap, and late join.** Test repeated rapid triggers, stop/reset behavior, 3D audio falloff, and two-client + late-joiner behavior for shared animations.
