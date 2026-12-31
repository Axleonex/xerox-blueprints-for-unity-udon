---
name: xerox-story-world-wiring
description: Author branching NPC conversations in Xerox Story Pack, bake dialogue prefabs, and wire Story Pack Signal nodes to native Udon Graph world reactions. Use when creating or editing StoryAsset dialogue trees, adding player choices and story variables, connecting NPC dialogue choices to doors, lights, particles, or shaders, or updating Story Pack prefabs via Xerox MCP.
---

# Xerox Story World Wiring

Combine Xerox Story Pack (`com.portalflow.xerox.story`) for local branching dialogue with native Udon Graph for world reactions—matching the hybrid **Tero** (Story Pack) and **Lock** (Story Pack + Udon world controls) architecture.

- For `StoryOp` values, `StoryNode` field casing, MCP batch examples, and Signal-to-Udon wiring, read [Story schema and signals](references/story-schema-and-signals.md).

## Build and connect an interactive NPC

1. **Author or inspect the `StoryAsset`.**
   - *Unity editor:* Open **Window → Xerox → Story Pack**, create or select a story, and add `Start`, `Dialogue`, `Choice`, `Set`/`Branch`, `Signal`, and `End` nodes.
   - *MCP:* Find existing assets with `xerox_assets(kind="story")` or create one via `xerox_create_graph(kind="story", path="Assets/...")`. Call `xerox_inspect` to read exact node IDs, variables, `Entry`, and `revision`.
2. **Edit and validate dialogue structure.**
   - Preview changes with `xerox_edit_story` (`put_node`, `remove_node`, `settings`) using exact PascalCase field names returned by `xerox_inspect` (`Op`, `Speaker`, `Text`, `Next`, `Choices`, `Condition`, `Variable`, `Target`, `Else`, `Flag`, `Number`).
   - Apply with `apply: true` and `expected_revision`, then verify with `xerox_validate` (compiles via `StoryCompiler` and returns instruction count).
3. **Bake the dialogue prefab safely.**
   - Bake to a **new** prefab path (`xerox_bake_story` or **Bake Prefab** in the Story Pack window) when preserving an existing scene prefab's overrides, or update the dedicated story prefab intentionally.
4. **Wire entry and world reactions in Unity.**
   - Place the baked prefab beside the NPC and run **GameObject → Xerox → Create Story Interact Caller** (or send the story start event from an existing Udon Interact).
   - Use **Signal** nodes inside the story when a dialogue choice must trigger a door, light, particle burst, shader change, or audio cue in native Udon.
   - Remember: Story Pack progress is **local per player**. Synchronize any shared world action on the receiving native Udon Graph (not inside Story Pack).

## Verify both dialogue and world coupling

- Test every choice branch, fallback/else path, and replay/restart from `Entry`.
- Verify each `Signal` fires the exact target custom event on the receiving Udon Behaviour.
- If a Signal drives shared world state, verify with two local Build & Test clients.
