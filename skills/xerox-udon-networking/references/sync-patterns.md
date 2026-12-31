# Sync Patterns and Verification

## Choosing a VRChat Udon sync strategy

| Use case | Sync mode | Pattern | Late-joiner safe? |
|---|---|---|---|
| Personal UI, local audio/FX, Story Pack dialogue | `None` | Local `Interact` / `SendCustomEvent` | N/A (local per player) |
| Doors, switches, lights, puzzle locks, counters | `Manual` | Owner updates synced variable(s) + calls `RequestSerialization`; everyone applies visuals in `OnDeserialization` | Yes |
| Transient one-shot cue (chime, burst) with no persistent state | `None` or `Manual` | `SendCustomNetworkEvent(All, "PlayCue")` | No (intentional for ephemeral cues) |
| Continuously moving physics/pickups | `Continuous` | Owner drives transform/rigidbody; keep count low to stay within bandwidth | Yes |

## Native Udon networking node IDs

Verify exact overloads in `xerox_catalog(source="udon", tags=["networking"], view="compact")`:

| Operation | Native Udon definition |
|---|---|
| Check ownership | `VRCSDKBaseNetworking.__IsOwner__UnityEngineGameObject__SystemBoolean` |
| Read owner | `VRCSDKBaseNetworking.__GetOwner__UnityEngineGameObject__VRCSDKBaseVRCPlayerApi` |
| Transfer ownership | `VRCSDKBaseNetworking.__SetOwner__VRCSDKBaseVRCPlayerApi_UnityEngineGameObject__SystemVoid` |
| Push manual sync | `VRCUdonCommonInterfacesIUdonEventReceiver.__RequestSerialization__SystemVoid` |
| Send local custom event | `VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomEvent__SystemString__SystemVoid` |
| Send networked event | `VRCUdonCommonInterfacesIUdonEventReceiver.__SendCustomNetworkEvent__VRCUdonCommonInterfacesNetworkEventTarget_SystemString__SystemVoid` |
| Sync events | `Event_OnDeserialization`, `Event_OnPreSerialization`, `Event_OnPostSerialization`, `Event_OnOwnershipTransferred`, `Event_OnOwnershipRequest` |

## Owner-request pattern (Synced Door model)

When multiple scene buttons share one graph (e.g., Door A and Door B):

1. **Receiver graph (`SyncedDoor`):**
   - Public Inspector reference to its own visual `GameObject` (or Animator/Collider).
   - Synced variable(s) (e.g., `isOpen`, `Bool`, synced) declared in the native Udon Graph blackboard.
   - Custom events `RequestOpen` / `RequestClose` (or `Toggle`):
     - If needed, check `Networking.IsOwner(thisGameObject)` or call `Networking.SetOwner(Networking.LocalPlayer, thisGameObject)` before writing synced state.
     - Update the synced variable, apply visuals locally, and call `RequestSerialization()`.
   - `Event_OnDeserialization` (and `Event_Start`): apply the visual state from the synced variable.
2. **Caller graph (`SyncedDoorCaller`):**
   - Holds a public target `UdonBehaviour` reference bound per scene instance (`Door A` vs. `Door B`).
   - Sends `RequestOpen` / `RequestClose` to the assigned target via `SendCustomNetworkEvent(Owner, ...)` or local `SendCustomEvent` depending on whether the caller routes to the owner.

## Using Xerox contracts & MCP

- List contracts with `xerox_assets(kind="contract")`.
- Inspect a contract with `xerox_inspect` to check `entry_event` and required `variables`.
- Validate a live scene receiver against a contract:

```json
{
  "asset": "Assets/Path/To/DoorContract.asset",
  "target": "<GlobalObjectId from xerox_scene_behaviours>"
}
```

- When converting an `Interact` node with `xerox_edit_udon` (`kind: "door"`), ensure the scene is saved before lookup, apply against `expected_revision`, and **save the scene again in Unity** afterward so the Inspector binding persists.

## Common failure modes

- **Both buttons affect the same object:** Inspect each caller's `target` slot in the scene Inspector before editing the shared graph.
- **Late joiner sees stale state:** Check that the receiver uses `Manual` sync (not `None`), calls `RequestSerialization()` after mutating synced variables, and applies visuals inside `OnDeserialization`.
- **Non-owner edits silently revert:** Confirm the mutator checks `IsOwner` or transfers ownership (`SetOwner`) before writing synced variables, or forwards a network request to the `Owner`.
- **Bandwidth spikes:** Avoid calling `RequestSerialization()` every frame in `Update`; gate mutations with `Xerox` flow recipes or state-change checks.
