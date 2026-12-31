# Recipe Catalog and Patterns

## Flow recipes (`xerox.flow.*`)

All flow recipes expand into native Udon Graph nodes that can be inspected, edited, and compiled with the standard VRChat Udon SDK.

| Recipe ID | `count` parameter | Typical VRChat world pattern |
|---|---|---|
| `xerox.flow.DoOnce` | None | One-time discovery cue, tutorial popup, first-press trigger (wire `Reset` when reusable). |
| `xerox.flow.DoN` | `>= 0` | Limited-use dispenser, 3-strike trigger, bounded ammo/charges. |
| `xerox.flow.FlipFlop` | None | Light switch, toggleable booth sign, open/close local drawer. |
| `xerox.flow.Gate` | None | Lockable button (only triggers while puzzle/door/zone gate is open). |
| `xerox.flow.OrderedMultiGate` | `2..8` | Sequential multi-step exhibit or phased tutorial that stops at the final step. |
| `xerox.flow.LoopingMultiGate` | `2..8` | Cycling presets (lighting moods, camera angles, color themes). |
| `xerox.flow.RandomMultiGate` | `2..8` | Non-repeating random reveal or clue selector. |
| `xerox.flow.LoopingRandomMultiGate` | `2..8` | Endless shuffled ambient cues or randomized sound/FX picker. |
| `xerox.flow.IntegerSwitch` | `2..8` | Mode selector driven by an integer index or tab ID. |
| `xerox.flow.StringSwitch` | `2..8` | Topic router or command dispatcher driven by event/topic string. |
| `xerox.flow.TokenTypeSwitch` | `2..8` | Inspecting VRChat `DataToken` JSON/DataList entries by runtime type. |
| `xerox.flow.InclusiveFor` | None | Updating a contiguous range of array indices `start..end` inclusive. |
| `xerox.flow.ForEachInteger` | None | Iterating an `Int32[]` array cleanly. |

## Other Xerox recipes

- **`xerox.cooldown`:** Rate-limits repeated triggers by `seconds` (finite, `> 0`). Requires importing the **Cooldown Recipe** sample (`XeroxCooldownRecipe.asset`) and passing its asset path or GUID as `donor`.
- **`xerox.trail.ReadPositions` / `xerox.trail.ReadVisiblePositions`:** Expands buffer-backed calls to `TrailRenderer.GetPositions` / `GetVisiblePositions` into native Udon nodes (allocate/read `Vector3[]` positions and count without hand-wiring buffer setup).
- **`xerox.synced_door`:** Converts an unwired `Event_Interact` into a caller targeting a saved scene door `UdonBehaviour` (see `xerox-udon-networking`).

## MCP insertion examples

Recipes must be called via individual `operation` calls (not inside a stock `operations` batch):

```json
{
  "asset": "Assets/Worlds/BoothSwitch.asset",
  "apply": true,
  "expected_revision": "<revision>",
  "operation": {
    "kind": "recipe",
    "id": "xerox.flow.LoopingMultiGate",
    "count": 3,
    "x": 240,
    "y": 0
  }
}
```

Cooldown insertion with donor asset:

```json
{
  "asset": "Assets/Worlds/Button.asset",
  "apply": true,
  "expected_revision": "<revision>",
  "operation": {
    "kind": "recipe",
    "id": "xerox.cooldown",
    "donor": "Assets/Samples/Xerox/Cooldown Recipe/XeroxCooldownRecipe.asset",
    "seconds": 2.5,
    "x": 240,
    "y": 0
  }
}
```

After inserting a recipe, run `xerox_inspect` to read the newly created node UIDs, then connect your event and action nodes in a single Undoable `operations` batch with `compile: true`.

## Blueprint / Bolt translation workflow

When a creator asks for an Unreal Blueprint or Unity Bolt node (e.g., `Delay`, `Timeline`, `Sequence`, `Switch on String`, `Flip Flop`, `Set Visibility`):

1. Query `xerox_catalog(source="blueprint", query="<term>", view="compact")` (or `source="bolt"`).
2. Check whether the match maps to:
   - a placeable native Udon node (e.g., `SendCustomEventDelayedSeconds` for `Delay`, `GameObject.SetActive` for visibility),
   - a Xerox recipe (e.g., `xerox.flow.FlipFlop`, `xerox.flow.StringSwitch`), or
   - a Unity-authored asset (e.g., Animator/AnimationClip instead of Unreal Timeline/pose graphs).
3. Document any semantic differences (e.g., `SendCustomEventDelayedSeconds` fires a named custom event rather than pausing inline execution).
