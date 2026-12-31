---
name: xerox-blueprint-recipes
description: Compose Blueprint-inspired flow-control recipes in VRChat Udon Graph and translate Unreal Blueprint or Unity Bolt logic to native Udon nodes using Xerox. Use when implementing Do Once, Do N, Flip Flop, Gate, MultiGate, Switch, Cooldown, or loop patterns in Udon Graph, or when migrating Blueprint/Bolt concepts into native Udon.
---

# Xerox Blueprint Recipes

Prefer Xerox’s native-expanding recipes over hand-wiring brittle counter and branch boilerplate. Every Xerox recipe expands directly into ordinary editable Udon Graph nodes with no custom runtime dependency.

- For the full recipe catalog, exact MCP IDs, parameters, and composition patterns, read [Recipe catalog and patterns](references/recipe-catalog.md).

## Choose the right recipe

| Need | Xerox recipe ID | Notes |
|---|---|---|
| Fire only once (with Reset) | `xerox.flow.DoOnce` | Stops repeat triggers until reset. |
| Fire up to N times (with Reset) | `xerox.flow.DoN` | `count >= 0`. |
| Alternate A / B outputs | `xerox.flow.FlipFlop` | Ideal for on/off switches; includes Reset. |
| Allow/block flow dynamically | `xerox.flow.Gate` | Open, Close, Toggle, Enter ports. |
| Step through 2–8 outputs in order / loop / random | `xerox.flow.OrderedMultiGate`, `LoopingMultiGate`, `RandomMultiGate`, `LoopingRandomMultiGate` | `count` in `2..8`. |
| Dispatch on int, string, or DataToken type | `xerox.flow.IntegerSwitch`, `StringSwitch`, `TokenTypeSwitch` | `count` in `2..8`. |
| Bounded index loops | `xerox.flow.InclusiveFor`, `ForEachInteger` | Cleaner than manual `While` counters. |
| Rate-limit an action in seconds | `xerox.cooldown` | Requires the imported Cooldown sample graph as `donor` + positive `seconds`. |
| Sample TrailRenderer positions | `xerox.trail.ReadPositions`, `ReadVisiblePositions` | Expands native `TrailRenderer.GetPositions` buffer handling. |
| Convert Interact to synced door caller | `xerox.synced_door` | Uses `kind: "door"` in MCP with scene caller/target IDs. |

## Workflow (Editor and MCP)

1. **Translate unfamiliar Blueprint/Bolt terms first.** In Unity, search in **Xerox Find** by Blueprint or Bolt name. Over MCP, call `xerox_catalog(source="blueprint", query="...", view="compact")` or `source="bolt"` to inspect native Udon equivalents.
2. **Insert the recipe first, then wire around it.**
   - *Editor:* Insert the recipe from **Xerox Find**, then connect its native entry/reset/output pins to your actions.
   - *MCP:* Insert each recipe via an individual `xerox_edit_udon` call (`operation: { "kind": "recipe", "id": "xerox.flow.FlipFlop", "x": 200, "y": 0 }`), inspect the resulting node UIDs with `xerox_inspect`, then wire your stock Udon nodes in a follow-up `operations` batch with `compile: true`.
3. **Compile and test edge cases.** Exercise repeated presses, reset events, boundary counts (0, max, wrap-around), and cooldown expiry in Play Mode or Build & Test.
