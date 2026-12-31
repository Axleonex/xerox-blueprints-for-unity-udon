# Player and Pickup Patterns

## Verified native Udon event IDs

| Event | Native Udon definition | Fires for |
|---|---|---|
| Player enters trigger | `Event_OnPlayerTriggerEnter` | Any player entering (passes `VRCPlayerApi` `player`) |
| Player exits trigger | `Event_OnPlayerTriggerExit` | Any player exiting (passes `VRCPlayerApi` `player`) |
| Player joins / leaves | `Event_OnPlayerJoined`, `Event_OnPlayerLeft` | Any player joining/leaving (passes `VRCPlayerApi`) |
| Pickup grabbed / released | `Event_OnPickup`, `Event_OnDrop` | Local player grabbing/dropping |
| Pickup Use pressed / released | `Event_OnPickupUseDown`, `Event_OnPickupUseUp` | Local player pressing/releasing Use while holding |

## Discovering `VRCPlayerApi` and `Physics` nodes

Query the installed SDK catalog before wiring (signatures vary slightly across SDK versions):

```json
{
  "source": "udon",
  "tags": ["player"],
  "view": "compact",
  "placeable": true,
  "query": "TeleportTo"
}
```

Common `VRCPlayerApi` lookups:
- `get_isLocal` — check before running local-only actions on trigger/join events.
- `TeleportTo(Vector3, Quaternion)` — teleport local player to a Transform anchor's `position` and `rotation`.
- `SetWalkSpeed`, `SetRunSpeed`, `SetJumpImpulse`, `SetGravityStrength` — zone movement modifiers (always restore defaults in `Event_OnPlayerTriggerExit`).
- `GetPosition`, `GetRotation`, `GetBonePosition`, `displayName` — read player pose or identity.

Common physics lookup:
- `UnityEnginePhysics.__Raycast__UnityEngineRay_SystemSingle__SystemBoolean` (verify overload with `RaycastHit` / `LayerMask` in `xerox_catalog(tags=["physics"])`).

## Safe zone & pickup patterns

- **Local zone guard:**
  `Event_OnPlayerTriggerEnter(player)` → `VRCPlayerApi.get_isLocal(player)` → `Branch` → `True` runs local UI/audio/teleport/speed change; `False` does nothing.
- **Speed/gravity zone cleanup:** Always implement both `Event_OnPlayerTriggerEnter` (apply modified values) and `Event_OnPlayerTriggerExit` (restore world baseline values), gated by `player.isLocal`, so players never get stuck with boosted speed or low gravity.
- **Pickup with networked use effect:**
  - `Event_OnPickupUseDown` fires only on the holding player (who owns the pickup).
  - For a visual/audio cue everyone sees (e.g., wand spark or flashlight toggle), either update a `Manual`-synced variable + `RequestSerialization()` (persistent state like flashlight on/off) or call `SendCustomNetworkEvent(All, "FireCue")` (ephemeral burst).
  - On `Event_OnDrop`, stop any held continuous loops (audio, particles, trails) unless the item is meant to stay active when dropped.
- **Pickup reset:** Keep a respawn button or out-of-bounds trigger that transfers ownership to the caller (`Networking.SetOwner`), clears any `TrailRenderer`, resets `Rigidbody` velocity, and restores the saved start pose.

## PC vs. Quest/Android notes

- Verify pickup colliders are simple primitives or convex meshes (non-convex `MeshCollider` fails with dynamic `Rigidbody`).
- Keep trigger zones on dedicated trigger layers and avoid continuous per-frame raycasts in `Event_Update` across dozens of objects; trigger raycasts on `Event_OnPickupUseDown` or rate-limit with `xerox.cooldown`.
- Always test actual Android/Quest builds before claiming Quest compatibility.
