---
name: xerox-player-zones-and-pickups
description: Wire VRChat player trigger zones, VRCPlayerApi actions, VRC_Pickup interactions, and VRCStation logic in native Udon Graph using Xerox. Use when building enter/exit zones, teleports, player speed or gravity areas, held pickup triggers (OnPickup, OnDrop, OnPickupUseDown/Up), or Quest/PC-safe player mechanics with Udon Graph and Xerox MCP.
---

# Xerox Player Zones and Pickups

Build reliable player-driven mechanics by guarding local vs. remote player events, respecting pickup ownership, and wiring native `VRCPlayerApi` and `VRC_Pickup` events cleanly through Xerox.

- For exact player/pickup event IDs, local-player guards, teleport/station patterns, and PC/Quest constraints, read [Player and pickup patterns](references/player-pickup-patterns.md).

## Build a player zone or pickup

1. **Always check `player.isLocal` on player events.**
   - `Event_OnPlayerTriggerEnter`, `Event_OnPlayerTriggerExit`, `Event_OnPlayerJoined`, and `Event_OnPlayerLeft` fire for **every** player in the instance.
   - Unless you intentionally want remote players to affect the local client, branch on `VRCPlayerApi.isLocal` immediately after the event node before teleporting, changing player movement, or toggling local UI/audio.
2. **Configure Unity physics and VRChat components first.**
   - **Trigger zone:** Add a `Collider` with **Is Trigger** enabled on an appropriate layer (do not block raycasts unintentionally).
   - **Pickup:** Add `VRC_Pickup`, `Collider`, `Rigidbody`, and `UdonBehaviour` (plus `VRCObjectSync` if the pickup's transform should synchronize across players).
3. **Wire native Udon events (Editor or MCP).**
   - Search `xerox_catalog(source="udon", tags=["player"], view="compact", placeable=true)` and `tags=["physics"]` to look up exact `VRCPlayerApi` and `Physics` definitions.
   - For pickups, wire `Event_OnPickup`, `Event_OnDrop`, `Event_OnPickupUseDown`, and `Event_OnPickupUseUp`. Remember that grabbing a pickup transfers ownership to the grabbing player; if pickup use should trigger a shared effect, use `Manual` sync or `SendCustomNetworkEvent` safely.
   - For teleports, call `VRCPlayerApi.TeleportTo(destination.position, destination.rotation)` using a dedicated empty `Transform` anchor placed slightly above the floor with its local `+Z` facing the desired forward direction.
4. **Verify local, remote, and platform behavior.** Test desktop and VR controls (trigger grab/use, zone entry/exit, respawning or resetting dropped pickups) and run two-client Build & Test whenever pickup or zone effects are shared across players.
