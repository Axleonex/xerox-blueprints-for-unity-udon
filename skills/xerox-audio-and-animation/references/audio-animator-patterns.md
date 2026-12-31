# Audio and Animator Patterns

## Verified & common native Udon definitions

Confirm exact overloads in your installed Worlds SDK via `xerox_catalog(source="udon", tags=["audio"], view="compact", placeable=true)` or `tags=["animation"]`:

| Operation | Native Udon definition / lookup |
|---|---|
| Play clip on AudioSource | `UnityEngineAudioSource.__Play__SystemVoid` |
| Play overlapping one-shot | Search `AudioSource` `PlayOneShot` in `xerox_catalog` (allows rapid overlapping SFX without cutting off the previous sound). |
| Stop / Pause audio | Search `AudioSource` `Stop` / `Pause` / `set_volume` / `set_pitch` in `xerox_catalog`. |
| Set Animator Bool | `UnityEngineAnimator.__SetBool__SystemString_SystemBoolean__SystemVoid` |
| Fire Animator Trigger | `UnityEngineAnimator.__SetTrigger__SystemString__SystemVoid` |
| Set Animator Float / Int | Search `UnityEngineAnimator` `SetFloat` / `SetInteger` in `xerox_catalog`. |

## Preventing common audiovisual bugs

- **Audio spam on rapid Interact:** Insert `xerox.cooldown` (with the imported Cooldown donor graph) ahead of `AudioSource.Play` or `PlayOneShot` so players cannot stack dozens of overlapping sounds per second.
- **Late-joiner animation desync:** Never rely on `Animator.SetTrigger` alone for persistent open/closed states—triggers are consumed once and lost for late joiners. Drive persistent states with `Animator.SetBool("IsOpen", isOpen)` backed by a `Manual`-synced boolean applied in `Event_Start` and `Event_OnDeserialization`.
- **Silent or noisy initial join:** If playing a transition sound inside `OnDeserialization`, compare the new synced value against a private `lastAppliedState` variable so late joiners snap to the visual pose without blasting every door/switch sound on world load.
- **Random cue variation:** Pair `xerox.flow.LoopingRandomMultiGate` (count 2–8) with multiple `AudioSource` or `AudioClip` one-shots to avoid repetitive sound playback.

## MCP fast path

1. Ask the user to declare public `AudioSource` / `Animator` variables on the graph blackboard and bind them on the scene `UdonBehaviour`.
2. Inspect the graph (`xerox_inspect`) to get variable getter UIDs and `revision`.
3. Optionally insert a Xerox recipe (`xerox.flow.FlipFlop` or `xerox.cooldown`) via an individual `xerox_edit_udon` call.
4. Wire `Event_Interact` / `Event_Custom` / `Event_OnDeserialization` → `Animator.SetBool` / `SetTrigger` / `AudioSource.Play` in one `operations` batch with `compile: true`.
5. Hand back to Unity to save the scene and test in Play Mode / Build & Test.
