---
id: PF-XEROX-MCP-EFFICIENCY-20261202
owner: Xerox
date: 2026-12-02
---

[LapArt plan registry](G:/LapArt/.planning/PLAN-REGISTRY.md) · [Registry JSON](G:/LapArt/.planning/PLAN-REGISTRY.json) · [Xerox owner plan](SEPARATION-PLAN.md)

# Xerox MCP efficiency implementation plan

**Goal.** Make common native Udon, Xerox recipe, and Story Pack tasks use less context and fewer recovery calls. Preserve the 0.1.0 tool entry points for existing clients.

**Architecture.** Keep the Python stdio server and Unity editor bridge. Share the existing SDK node catalog, compiler, and edit functions. Use compact views and explicit filters at discovery time. Apply stock graph batches in Unity as one Undo operation with revision protection. Deliver optional workflows on demand.

**Toolchain.** MCP stdio, Python standard library, Unity 2022.3.22f1, and VRChat Worlds SDK 3.10.6. Use a disposable host and the verified G-only launcher. Keep VRChat testing local.

## 1. Record the baseline

- Run native Interact → Branch, an Interact-based Synced Door, and a branching Story Pack edit through the 0.1.0 transport.
- Count task tool calls and exact UTF-8 request and response bytes. Verify each resulting graph or story. Keep the model and paid APIs out of the instrumentation.

## 2. Narrow discovery

- In `Tools/XeroxMcpServer.py` and `XeroxMcpTools.cs`, add an opt-in compact catalog view, exact lookup, curated capability tags, placement filtering, and pin compatibility filtering based on Xerox's existing pin matcher.
- Add a revision-only summary and selected-node inspection. Compute the revision from the whole asset for every view. Preserve full views for existing callers.
- Verify reference-only entries stay discoverable, the stock search still spans the installed SDK catalogue, and selective inspection preserves the same revision.

## 3. Validate tool arguments and responses

- Define individual operation shapes in `Tools/XeroxMcpServer.py` for stock graph edits, recipes, Synced Door, and Story Pack. Validate operation-specific required fields before sending a Unity request.
- Publish schemas for predictable tool results and structured errors for malformed arguments, stale revisions, and incompatible pin types. Preserve text fallback for clients using older MCP versions.
- Verify that invalid input is rejected before Unity, and that typed errors still include a human-readable explanation.

## 4. Batch stock Udon edits

- Extend `xerox_edit_udon` with bounded operations from the existing stock edit set, with aliases for nodes created in the batch. Preview returns a plan and its revision without writing to the graph.
- Apply under one Unity Undo group. Reuse native SDK connection checks, roll back the entire group on failure, save only the completed graph, and optionally compile the resulting graph once through the SDK. Keep Synced Door's existing scene-binding workflow and Story Pack's existing batch.
- Verify stale edits, failure after an earlier operation, same-batch wiring, compiled result, and one Undo restoring the original graph.

## 5. Document and compare

- Expose discoverable on-demand MCP prompts for native wiring, Synced Door, and Story Pack dialogue, and document the opt-in selectors and batch contract.
- Repeat the three tasks through the updated server. Compare calls and bytes by task. Exercise invalid calls separately. Record verification and measured scope, including that model token and dollar savings require a live model benchmark.
- Build a new G: preview archive and keep the 0.1.0 release intact. Stay on the local Xerox work branch.

## Verification commands

Run the scripts through the [verified G-only launcher](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/storage-g-only-audit/Invoke-G-Only.ps1). The [disposable verification directory](G:/LapArt/output/Xerox/verification/PF-XEROX-MCP-EFFICIENCY-20261202) owns the test host and receipts.

| Command in the G-only launcher | Expected result |
| --- | --- |
| `python -B schema-proof.py` | Strict operation shapes reject malformed arguments before Unity. MCP prompt discovery and legacy text fallback pass. |
| `powershell -NoProfile -File run-reused-host.ps1` | The 0.1.0 and 0.2.0 archives pass the same workflows on the warmed disposable G: host. The candidate also passes the original proof and new batch and search checks. Both stages record exact request and response bytes. The launcher restores prior host configuration and fixture files. |
| `python -B publish-local.py` | The tested archive matches source and the existing Xerox and Story Pack archives retain their checksums. |

Acceptance requires fewer calls for the native wiring workflow, fewer response bytes across the three tasks, and valid saved output on both versions. Report any change to tool discovery size separately. [Results](G:/LapArt/output/Xerox/verification/PF-XEROX-MCP-EFFICIENCY-20261202/RESULTS.md)
