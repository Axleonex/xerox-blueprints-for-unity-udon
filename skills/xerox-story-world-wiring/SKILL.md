---
name: xerox-story-world-wiring
description: Author talking NPCs and branching conversations in Xerox Story Pack, bake dialogue prefabs, enter story nodes from Udon Graph, and wire Story Pack Signal and Completion events to native Udon world reactions. Use when creating or editing StoryAsset dialogue trees, setting up NPC characters, portraits, choices, and story variables, connecting NPC choices to doors, lights, particles, or shaders, or updating Story Pack prefabs via Xerox MCP.
---

# Xerox Story World Wiring

Combine Xerox Story Pack (`com.portalflow.xerox.story`) for local NPC dialogue with native Udon Graph for world reactions—matching the hybrid **Tero** (Story Pack) and **Lock** (Story Pack + Udon world controls) architecture.

- For NPC setup (`StartStory`, **Insert Story Node**, **Signal Target** + **Completion Event**, portraits/expressions, typed conditions, checkpoint slots, and a starter NPC template), read [NPC authoring guide](references/npc-authoring-guide.md).
- For `StoryOp` field bindings, `xerox_edit_story` JSON batches, and Signal-to-Udon rules, read [Story schema and signals](references/story-schema-and-signals.md).

## Build and connect a talking NPC

1. **Author or inspect the `StoryAsset`.**
   - *Unity editor:* Open **Window → Xerox → Story Pack**, create or select a story, and add `Start`, `Dialogue`, `Choice`, `Set`/`Branch`, `Signal`, character staging (`Show`/`Expression`/`Hide`), and `End` nodes.
   - *MCP:* Find stories via `xerox_assets(kind="story")` or create one via `xerox_create_graph(kind="story", path="Assets/...")`. Call `xerox_inspect` to read exact node IDs, variables, `Entry`, and `revision`.
2. **Edit and validate dialogue structure.**
   - Preview edits with `xerox_edit_story` (`put_node`, `remove_node`, `settings`) using exact PascalCase field names (`Op`, `Speaker`, `Text`, `Next`, `Choices`, `Condition`, `Variable`, `Operation`, `Target`, `Else`, `Character`, `Slot`, `Flag`, `Number`).
   - Apply with `apply: true` and `expected_revision`, then verify with `xerox_validate` (`StoryCompiler` checks all links, variable scopes, and condition expressions).
3. **Bake the dialogue prefab safely.**
   - Bake to a **new** prefab path (`xerox_bake_story` or **Bake Prefab**) to preserve existing scene overrides, or rebake the dedicated story prefab intentionally and reapply it to the scene player.
4. **Connect NPC entry points and world reactions in Unity.**
   - Place the baked prefab beside the NPC and choose **GameObject → Xerox → Create Story Interact Caller**, send `StartStory` from an existing Udon Graph, enable **Auto Start**, or use **Xerox Find → Story Pack Dialogue/Choice/Branch → Insert Story Node** to jump directly into a stable node ID.
   - Wire `Signal` nodes (`Text` = Udon custom event name, no whitespace) to the player’s **Signal Target** Udon Behaviour, and optionally set **Completion Event** for end-of-story reactions.
   - Keep `StoryPlayer` local per visitor; synchronize any shared world reaction on the receiving native Udon Graph.

## Verify dialogue and world coupling

- Exercise every choice branch, variable condition (`True` and `False`), `Signal` / **Completion Event**, and restart from `Entry`.
- If a Signal changes shared world state, verify with two local Build & Test clients.
