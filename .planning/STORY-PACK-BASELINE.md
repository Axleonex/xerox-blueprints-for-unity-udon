# Xerox Story Pack Implementation Plan

> **For the executing agent:** Follow the canonical actual lane. Use subagent-driven development for eligible independent tasks and preserve the verification and release gates below.

Registry routing follows [PLAN-REGISTRY.md](G:/LapArt/.planning/PLAN-REGISTRY.md), [PLAN-REGISTRY.json](G:/LapArt/.planning/PLAN-REGISTRY.json), [the Xerox checkpoint](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/CHECKPOINT.md), and [the owner decision](G:/LapArt/Projects/PortalFlow/Memory/decisions-PortalFlow.md:3).

**Goal.** Ship an optional local Xerox package that authors Ren’Py-inspired branching stories, runs them in Udon, and exposes entry and outcome events to stock Udon Graph.

**Architecture.** Keep story assets, the visual editor, lowering to primitive arrays, and the Udon player inside the Story Pack. Install it alongside Xerox and the Worlds SDK. Use the established Unity visual novel interpreter and prefab layout as the starting point. The legacy adapter reads the serialized graph format during migration into a new story asset. The authoring and runtime paths use the new asset format.

**Tech stack.** Unity 2022.3.22f1, Unity GraphView, VRChat Worlds SDK 3.10.6, UdonSharp, Unity uGUI, and Json.NET for legacy graph data.

## 1. Establish the package boundary

- Create `Xerox/com.portalflow.xerox.story/package.json` and the independent editor and runtime assembly definitions in `Editor/` and `Runtime/`.
- Pin the verified Xerox preview for the first install proof. Resolve Worlds and uGUI through the pinned SDK host. Build a clean host with the Xerox archive, the Story Pack, and the SDK.
- Inspect the install manifest and assembly references. Assert the absence of existing PortalFlow Core, Visual Novel and Visual Novel VRChat packages in the test host.

## 2. Author and validate stories

- Implement `Editor/StoryAsset.cs` and `Editor/StoryCompiler.cs`. Use stable story, node and scene IDs, explicit control links, typed Boolean/integer/string variables, and ordinary Unity media references.
- Test lowering for dialogue, choices, conditional branches, variable changes, labels, jumps, calls and returns, staging, audio, waits, endings and world signals. Reject missing exits, unsupported feature values, invalid variable operations and dangling targets before baking.
- Implement `Editor/StoryWindow.cs`. Show the graph with named input/output ports, editable node fields, wiring and Unity Undo. Include a starter story with a dialogue prompt and two outcomes. Save and reopen it.
- Implement `Editor/LegacyStoryImport.cs`. Read the serialized legacy graph, keep supported node IDs and scene links, resolve media and preserve source assets. Report unsupported data before creating an output. Verify a branching legacy sample with a saved ID and edges against the migrated asset.

## 3. Bake and connect to official Udon Graph

- Port the established story interpreter and optional checkpoint handling into `Runtime/StoryPlayer.cs` and `Runtime/StoryPersistence.cs`. Use local per-visitor state.
- Implement `Editor/StoryPrefabBaker.cs`. Emit a world-space dialogue prefab with bound buttons, baked tables and the UdonSharp program. Preserve existing world IDs and reject an incompatible prefab at an update path.
- Implement `Editor/StoryUdonCaller.cs`. Generate an editable stock graph with `Interact` connected to a story `StartStory` custom event, an exposed receiver per instance, and a menu to open it. Bind story outcomes to a scene Udon receiver and a named custom event.
- Save and reopen the official graph, confirm the emitted extern and event, and verify both story instances have isolated state.

## 4. Package and verify

- Use a disposable host and G-only settings. Exercise compiler rejection, legacy import, official GraphView reopen, prefab and UdonSharp compilation, and the two-way stock call in tests.
- Run a desktop SDK Local Test with two independently bound stories and distinct outcomes when the installed SDK and client admit the test. Keep all testing local or private.
- Publish a local install archive and proof under `G:/LapArt/output/PortalFlow/verification/PF-XEROX-STORY-20261201/`. Record exact SDK, package hashes, any unverified runtime tiers, and the steps to use the pack. Preserve the earlier world, package and qualification evidence.

## Execution status

Implemented and verified on the pinned SDK. The clean install, legacy migration, prefab bake, fresh story and stock GraphView reopen, and two Windows desktop Local Tests completed. The [closeout report](G:/LapArt/output/PortalFlow/verification/PF-XEROX-STORY-20261201/RESULTS.md) records the package and exact evidence.
