# MCP Tool Workflows

## Session prerequisites

The bridge communicates strictly through a local project mailbox inside `Library/XeroxMcp/` (no network ports opened).

- Start in Unity with **Tools → Xerox → MCP → Start Read Only** for inspection/auditing, or **Start With Editing** for graph/story mutations.
- Stop with **Tools → Xerox → MCP → Stop** when finished.
- In read-only mode, open the target graph in the official Udon Graph window before running a preview.

## Tool quick reference

| Tool | Mode | Purpose |
|---|---|---|
| `xerox_status` | Read | Unity version, Worlds SDK version, `editing_enabled`, `udon_editing_supported`. |
| `xerox_catalog` | Read | Search `udon`, `blueprint`, `bolt`, `recipe`, or `story` entries; filter by `tags`, `placeable`, or `pin`. |
| `xerox_assets` | Read | List `udon`, `story`, or `contract` assets under `Assets/` with GUIDs. |
| `xerox_scene_behaviours` | Read | List saved scene `UdonBehaviour` instances with `GlobalObjectId` strings and assigned graph paths. |
| `xerox_inspect` | Read | Read `full`, `summary`, or `node_ids` slice plus SHA-256 `revision`. |
| `xerox_validate` | Read / Edit | Read Udon diagnostics and snapshot status; pass `compile: true` (editing mode) to run `RefreshProgram()`. |
| `xerox_create_graph` | Edit | Create a new `udon` or `story` `.asset` at a free `Assets/...` path. |
| `xerox_edit_udon` | Preview / Edit | Preview or apply a single `operation` or atomic 1–32 stock `operations` batch. |
| `xerox_edit_story` | Preview / Edit | Preview or apply 1–100 `put_node`, `remove_node`, or `settings` ops on a Story Pack asset. |
| `xerox_bake_story` | Edit | Compile a Story Pack asset and bake a `.prefab` at a new `Assets/...` path. |

Built-in MCP prompts exposed by `Tools/XeroxMcpServer.py`: `wire_udon`, `wire_synced_door`, and `branch_dialogue`.

## Catalog search patterns

Always narrow queries before fetching full entries:

```json
{
  "query": "SetActive",
  "source": "udon",
  "view": "compact",
  "placeable": true,
  "limit": 10
}
```

Filter by pin compatibility when looking for a matching consumer or producer (supply exactly one of `flow: true` or a fully qualified `type` from a prior catalog lookup):

```json
{
  "source": "udon",
  "view": "compact",
  "placeable": true,
  "tags": ["audio"],
  "pin": { "direction": "input", "type": "UnityEngine.AudioSource" }
}
```

Supported domain tags: `flow-control`, `networking`, `dialogue`, `player`, `audio`, `animation`, `physics`, `ui`.

## Stock batch authoring pattern

1. Inspect the graph (`view: "summary"` or `node_ids`) to get `revision`.
2. Preview first (omit `apply` and `expected_revision`):

```json
{
  "asset": "Assets/Worlds/MySwitch.asset",
  "compile": true,
  "operations": [
    { "kind": "place", "id": "Event_Interact", "x": 0, "y": 0, "as": "$interact" },
    { "kind": "place", "id": "UnityEngineDebug.__Log__SystemObject__SystemVoid", "x": 320, "y": 0, "as": "$log" },
    { "kind": "set_value", "uid": "$log", "input": 0, "value": "Switch pressed" },
    { "kind": "connect", "from": "$interact", "output": 0, "to": "$log", "input": 0, "flow": true }
  ]
}
```

3. Apply with the preview's `revision`:
   - Add `"apply": true` and `"expected_revision": "<sha256>"`.
   - On apply, the response returns `aliases` mapping each `$alias` to the created Unity node `uid`, plus `validation` when `compile: true`.

## Supported `set_value` JSON types

- Primitives (`string`, `boolean`, finite numbers), `null` for reference types.
- Unity enums by exact enum member name (case-sensitive).
- `Vector2` (`[x, y]`), `Vector3` (`[x, y, z]`), `Vector4` / `Color` / `Quaternion` (`[x, y, z, w]`).
- Unity `Object` references via asset path, GUID, or `GlobalObjectId` from `xerox_scene_behaviours`.
- 1D arrays of supported element types.

## Error recovery

- **Revision mismatch:** The graph changed in Unity or by another edit. Re-run `xerox_inspect`, verify nothing conflicts, re-preview, and apply against the new revision.
- **`invalid_connection`:** Check `output_type` and `input_type` in `error_details`; confirm `flow: true` is set only for execution ports and omitted/false for value ports, and check whether a single-capacity port is already occupied.
- **`compile_failed`:** The batch was automatically reverted via Unity Undo. Read `diagnostic` in `error_details`, adjust the batch, and preview again.
- **Variable or Inspector error:** Hand the variable declaration or scene Inspector assignment to the user in Unity, then re-inspect after they save.
