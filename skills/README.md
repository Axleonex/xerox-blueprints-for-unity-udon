# Xerox Agent Skills

Standalone agent skills and creator workflow guides for **Xerox**, **VRChat Udon Graph**, **Story Pack**, **Xerox Effect Graph**, and **Xerox MCP**.

Each skill lives in its own folder (`skills/<skill-name>/SKILL.md`) so you can copy only what you need into your agent harness’s skills directory—start with the **Core** set, then add **Domain Packs** for the features your world uses.

## Core Skills

Install these first for everyday Xerox, Udon Graph, Story Pack, and MCP workflows.

| Skill | Use for |
|---|---|
| [xerox-mcp-udon-authoring](xerox-mcp-udon-authoring/SKILL.md) | Driving `XeroxMcpServer.py` safely: compact catalog lookups, revisioned preview/apply, `$alias` batches, atomic compile rollback, and MCP-to-Unity handoffs. |
| [xerox-blueprint-recipes](xerox-blueprint-recipes/SKILL.md) | Composing Xerox’s native-expanding recipes (`DoOnce`, `DoN`, `FlipFlop`, `Gate`, `MultiGate`, `Switch`, `Cooldown`, loops, trail buffers) and translating Blueprint/Bolt patterns. |
| [xerox-udon-networking](xerox-udon-networking/SKILL.md) | Ownership, `Manual` synced variables, owner-request patterns (`Synced Door`, `XeroxContractAsset`), `OnDeserialization`, and multi-client late-joiner verification. |
| [xerox-udon-diagnostics](xerox-udon-diagnostics/SKILL.md) | Read-only (and safe fix) auditing of Udon Graphs, compile snapshots, scene `UdonBehaviour` bindings, `SendCustomEvent` mismatches, and contracts. |
| [xerox-story-world-wiring](xerox-story-world-wiring/SKILL.md) | Building talking NPCs with Story Pack (`StartStory`, **Insert Story Node**, portraits/conditions, `xerox_edit_story`, `xerox_bake_story`) and wiring `Signal` / Completion events to native Udon world reactions. |

## Domain Packs

Add these when building specific visual, interactive, or player systems in your VRChat world.

| Skill | Use for |
|---|---|
| [xerox-shaders](xerox-shaders/SKILL.md) | Authoring Blueprint-style procedural shaders with **Xerox Effect Graph** (`XeroxEffectGraph` / `XeroxEffectCompiler`), VR stereo shaders, and runtime Udon `Material.SetFloat`/`SetColor` control. |
| [xerox-particles](xerox-particles/SKILL.md) | Building stock Unity `ParticleSystem` effects (bursts, streams, loops, timed strikes) and driving them with native Udon Graph in Xerox. |
| [xerox-world-ui-and-menus](xerox-world-ui-and-menus/SKILL.md) | World-space `Canvas` + `VRCUiShape`, multi-tab info boards, reusable 3D Interact caller buttons, toggles, sliders, and UI Text/TMP updates. |
| [xerox-audio-and-animation](xerox-audio-and-animation/SKILL.md) | `AudioSource` cues, `Animator` Bool/Trigger/Float transitions, anti-spam cooldowns, and late-joiner-safe shared animations. |
| [xerox-player-zones-and-pickups](xerox-player-zones-and-pickups/SKILL.md) | `VRCPlayerApi.isLocal` trigger zones, teleports, speed/gravity areas, `VRC_Pickup` events (`OnPickup`, `OnDrop`, `OnPickupUseDown/Up`), and PC/Quest checks. |

## Installing in an agent harness

Copy any skill folder (for example, `skills/xerox-mcp-udon-authoring/`)—including its `SKILL.md` and `references/` subfolder—into your agent’s skills directory. Every skill works in the stock Unity + Xerox editor and includes Xerox MCP workflows where supported.
