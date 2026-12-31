---
name: xerox-udon-networking
description: Design, wire, validate, and test networked VRChat Udon Graph interactions with proper ownership, synchronization modes, and late-joiner consistency using Xerox. Use when building shared doors, synced toggles, owner-authorized controls, network events, or debugging multiplayer desync and late-joiner issues in VRChat Worlds.
---

# Xerox Udon Networking

Build multiplayer-safe Udon Graphs by separating local effects from owner-authoritative shared state, validating bindings with Xerox contracts, and testing with multiple local clients.

- For sync mode selection, owner-request wiring, contract validation, and multi-client checks, read [Sync patterns and verification](references/sync-patterns.md).

## Choose the sync model first

1. **Decide whether state must be shared.** Purely personal UI, cosmetic previews, or local dialogue progress should use **Synchronization: None** and local events.
2. **Use Manual sync for persistent world state.** For doors, switches, lights, or puzzle progress that late joiners must see, set the receiver `UdonBehaviour` to **Manual** synchronization with synced variables (e.g., `isOpen`). Avoid relying on one-shot `SendCustomNetworkEvent` alone for persistent state—late joiners will miss past events.
3. **Separate callers from the owner-authoritative receiver.** Keep the synced state and visual application on one receiver behaviour. Have scene buttons send named custom requests (e.g., `RequestOpen`, `RequestClose`) so any player can trigger an action while the owner updates state and calls `RequestSerialization`.
4. **Apply state in one shared path.** Run the same visual-update logic after the owner mutates state and inside `Event_OnDeserialization` so owner, remote players, and late joiners converge identically.

## Build with Xerox (Editor or MCP)

- **Editor path:** Use **Xerox Find** (filter by networking nodes or **Synced Door**) to convert an unwired native `Interact` event into a caller targeting a configured receiver, or wire `Networking.IsOwner`, `Networking.SetOwner`, `RequestSerialization`, and `OnDeserialization`.
- **MCP path:**
  1. Call `xerox_scene_behaviours` to get saved scene `GlobalObjectId` values for caller and target `UdonBehaviour` instances.
  2. If a `XeroxContractAsset` exists, run `xerox_validate` with `target` set to the receiver ID.
  3. For a Synced Door caller, preview and apply `xerox_edit_udon` with `operation: { "kind": "door", "uid": "<interactUid>", "caller": "<callerId>", "target": "<targetId>", "open": true }` (matches the built-in `wire_synced_door` prompt).
  4. Hand off to Unity to declare synced blackboard variables, verify **Synchronization: Manual**, bind Inspector visual targets, and **save the scene** so bindings persist.

## Verify with multi-client Build & Test

Never infer multiplayer correctness from a single editor window. Verify locally with VRChat SDK **Build & Test**:

1. Launch **2 clients**; confirm initial state matches on both.
2. Trigger the action from **client 2** (non-owner); confirm state updates on both clients and unrelated instances stay untouched.
3. Join with a **3rd client (late joiner)** after state changes; confirm it immediately matches the current world state without re-triggering.
