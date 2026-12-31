---
name: xerox-mcp-udon-authoring
description: Author, inspect, wire, and compile native VRChat Udon Graph assets through the Xerox MCP bridge in Unity. Use when connecting an AI assistant to XeroxMcpServer.py, searching the Udon SDK catalog over MCP, batch-editing Udon graphs with $alias references, or coordinating MCP edits with manual Unity editor steps.
---

# Xerox MCP Udon Authoring

Use the local Xerox MCP bridge (`com.portalflow.xerox.mcp` + `Tools/XeroxMcpServer.py`) to inspect and edit native VRChat Udon Graphs safely without guessing node IDs or corrupting assets.

- For complete tool arguments, `$alias` batch examples, and error recovery, read [MCP tool workflows](references/tool-workflows.md).

## Standard MCP loop

1. **Check session capabilities first.** Call `xerox_status` to confirm the Unity version, Worlds SDK version, `editing_enabled`, and `udon_editing_supported`. Graph editing requires Unity `2022.3.22f1`, Worlds SDK `3.10.6`, and **Tools → Xerox → MCP → Start With Editing** in Edit mode.
2. **Discover exact node IDs compactly.** Call `xerox_catalog` with `view: "compact"`, `placeable: true`, and targeted filters (`source`, `tags`, or `pin`) instead of paging full schemas. Look up an exact `id` only when you need pin indices and types.
3. **Inspect narrowly and record the revision.** Locate assets with `xerox_assets` and scene behaviours with `xerox_scene_behaviours`. Call `xerox_inspect` with `view: "summary"` first, then fetch only needed nodes via `node_ids` to capture the current `revision`.
4. **Preview before applying.** Call `xerox_edit_udon` without `apply` first. Review the proposed operations, pin connections, and returned `revision`.
5. **Apply atomically with compilation.** Re-send the reviewed edit with `apply: true`, the exact `expected_revision`, and (for stock batches) `compile: true`. If compilation fails, Unity rolls the batch back cleanly to one Undo step.
6. **Verify saved state.** Re-inspect affected `node_ids` or call `xerox_validate` to confirm diagnostics are clear and the compiled snapshot is present.

## Batch vs. single operations

- Use `operations` (1–32 stock ops) for `place`, `connect`, `disconnect`, `set_value`, and `remove`. Bind new nodes with `"as": "$alias"` (matching `^\$[A-Za-z][A-Za-z0-9_]{0,31}$`) and reference them in later steps of the same batch.
- Call `place_with_receiver`, `recipe`, and `door` individually using `operation` (they cannot be mixed inside a stock `operations` batch).

## Handoff boundary to Unity

MCP edits native Udon Graph logic, not scene authoring or blackboard declarations. Stop and hand off clearly to the user whenever a task needs:

- Declaring, renaming, or deleting Udon Graph blackboard variables (`Variable_` nodes cannot be removed via MCP).
- Assigning public references on scene `UdonBehaviour` Inspectors, creating GameObjects/materials/components, or saving the active scene after a `door` binding.
- Specialized non-primitive inspector fields rejected by `set_value`.
- Running ClientSim Play Mode or VRChat SDK **Build & Test**.
