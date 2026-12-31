---
name: xerox-udon-diagnostics
description: Audit and diagnose native VRChat Udon Graphs, compiled program snapshots, scene UdonBehaviour bindings, and Xerox contracts using read-only inspection or targeted verification. Use when debugging broken Udon interactions, missing events, compile errors, dangling wires, or surveying an existing VRChat Worlds project in Xerox MCP Read Only mode.
---

# Xerox Udon Diagnostics

Systematically isolate Udon Graph and scene-wiring faults before editing anything. Every inspection step below works in **Tools → Xerox → MCP → Start Read Only** mode (or manually in Unity’s Udon Graph editor).

- For symptom-to-cause tables, contract checks, and structured audit reports, read [Udon audit checklist](references/audit-checklist.md).

## Read-only diagnostic workflow

1. **Confirm environment state.** Call `xerox_status` to check Unity version, Worlds SDK version, and whether the bridge is read-only or writable.
2. **Inventory graphs and scene bindings.**
   - Call `xerox_assets` (`kind: "all"`) to map all Udon Graphs, Story Pack assets, and Xerox contracts.
   - Call `xerox_scene_behaviours` to see which saved scene objects actually reference which graph assets—unassigned `graph: null` entries immediately reveal broken Inspector hooks.
3. **Check compile snapshots without mutating.**
   - Call `xerox_validate(asset=...)` with `compile` omitted/`false`. Inspect `valid`, `diagnostic` (`AssemblyError`), and `snapshot_present` (`Assets/SerializedUdonPrograms/<guid>.asset`).
   - Validate any `XeroxContractAsset` against its live scene target with `xerox_validate(asset=..., target="<GlobalObjectId>")`.
4. **Trace the failing execution path.**
   - Call `xerox_inspect(asset=..., view="summary")` to check node counts, then inspect full graph or relevant `node_ids`.
   - Follow `flow_outputs` from the entry event (`Event_Interact`, `Event_Start`, `Event_Custom`, `Event_OnDeserialization`) through every action node, verifying `value_inputs` and `defaults` at each step.
5. **Report findings with exact evidence.** Cite asset paths, node `uid`s, pin indices, and scene object names. Separate **graph defects** (fixable in Udon Graph / MCP) from **scene/Inspector defects** (unassigned public variables, missing colliders, wrong sync mode, unsaved scene).

## Escalating to a fix

Only switch to **Start With Editing** after confirming the root cause. Preview the minimal edit, apply with `expected_revision` and `compile: true`, and verify in Play Mode or Build & Test.
