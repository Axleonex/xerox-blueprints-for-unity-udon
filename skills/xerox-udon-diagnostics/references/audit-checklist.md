# Udon Audit Checklist

## Common failure patterns to check

| Symptom | What to inspect | Typical root cause |
|---|---|---|
| Pressing Interact does nothing | `xerox_scene_behaviours`, `xerox_inspect` (`Event_Interact` `flow_outputs`), Unity Inspector | Missing `Collider` on the interactable object, `Proximity` too small, `graph: null` on `UdonBehaviour`, or unwired `Event_Interact` flow port. |
| Custom event never runs | Caller `SendCustomEvent` `defaults` vs. receiver `Event_Custom` `defaults` | Case-sensitive event name typo, missing target receiver wire on `SendCustomEvent`, or empty public `target` slot on the scene `UdonBehaviour`. |
| Graph compiles in editor but fails at runtime | `xerox_validate` (`snapshot_present`, `diagnostic`), Unity Console, scene Inspector | Public `GameObject`/`Transform`/`Component` variable left unassigned (`null`) on the scene instance (graphs compile cleanly with null scene refs). |
| Action runs once then breaks or stops responding | Controller GameObject hierarchy & `SetActive(false)` targets | The graph called `SetActive(false)` on its own controller GameObject instead of a separate visual child object. |
| Node edit rejected or silently ignored | `xerox_inspect` node list & `xerox_catalog(id=..., placeable=true)` | Duplicate event node in the same graph, incompatible pin types, or unsupported Unity/SDK version for direct placement. |
| Shared action only works for one player / breaks for late joiners | Sync mode, `OnDeserialization`, `RequestSerialization`, `SetOwner` | Receiver set to `Synchronization: None`, missing `RequestSerialization()`, or non-owner writing synced variables without ownership transfer. |
| Story Pack Signal has no effect | `StoryAsset` `Signal` node `Target` vs. Udon receiver `Event_Custom` | Mismatched signal string, unbaked prefab changes, or missing scene reference on the Story receiver bridge. |

## Read-only MCP inspection sequence

1. `xerox_status` → record Unity & Worlds SDK versions.
2. `xerox_scene_behaviours(query="<object>")` → confirm the scene object exists in a saved scene and points to the expected `graph` asset path.
3. `xerox_validate(asset="<graph>")` → verify `valid: true`, `snapshot_present: true`, and empty `diagnostic`.
4. `xerox_inspect(asset="<graph>")` → audit:
   - Entry nodes (`Event_*`) have non-empty `flow_outputs`.
   - Instance methods (e.g., `SetActive`, `Play`, `Emit`, `SetFloat`, `SendCustomEvent`) have their receiver input (`value_inputs[0]`) connected unless intentionally targeting `this`.
   - `SendCustomEvent` / `SendCustomNetworkEvent` event name strings match the destination `Event_Custom` string byte-for-byte.
   - No orphaned or disconnected branches left behind from partial edits.
5. `xerox_validate(asset="<contract>", target="<sceneBehaviourId>")` → confirm required contract variables and entry events match the live scene behaviour.

## Audit report structure

When reporting diagnostic results to the user, organize by:

1. **Confirmed status:** Unity/SDK version, compile snapshot validity, and scene binding status.
2. **Root cause(s):** Exact asset path, node `uid` / `definition`, and broken wire or mismatch.
3. **Graph vs. Unity split:** Which fixes can be applied via Udon Graph / MCP and which require Unity Inspector or scene edits.
4. **Verification test:** The exact user action (Play Mode, ClientSim, or multi-client Build & Test) that proves the fix worked.
