# Xerox

Xerox is a standalone Unity tooling project for VRChat Udon. Xerox Story Pack adds optional visual novel authoring and Udon playback. The local releases use the established Unity package identifiers so existing projects can upgrade in place.

| Component | Location |
| --- | --- |
| Xerox Udon Graph tooling and its samples | `Packages/com.portalflow.xerox/` |
| Story Pack | `Packages/com.portalflow.xerox.story/` |
| Editable Three Ways to Talk world | `Hosts/VRChatDemo/` |
| Package builders and verification | `Tools/` |
| Legacy importer fixture | `Fixtures/LegacyStory/` |

## Open the editable demo

Use Unity **2022.3.22f1** and VRChat Worlds **3.10.6**. The project's UPM manifest points to the Xerox, Story Pack, and MCP source packages in this repository. The VPM manifest records the SDK pin. On a workstation provisioned with the exact local G: SDK snapshot, run the following inside the G-only launcher before opening the project.

~~~powershell
python -B G:/LapArt/Projects/Xerox/Tools/RestoreUnityDependencies.py --host G:/LapArt/Projects/Xerox/Hosts/VRChatDemo --vendor G:/LapArt/output/Xerox/dependencies/Worlds-3.10.6
~~~

Open `Assets/XeroxNpcDemo/Generated/ThreeWaysToTalk.unity`. The left-wall introduction explains the tools. Bex shows stock Udon, Tero shows Story Pack, and Lock combines Story Pack with room effects.

## Use the standalone release

In a compatible VRChat Worlds project, install the Xerox base tarball through Unity Package Manager. Add the Story Pack tarball for visual novel tools. Import the separate demo archive to explore the example world. [Standalone local release](G:/LapArt/output/Xerox/releases/standalone-preview.73)

Build both tarballs from source using an empty G: output directory.

~~~powershell
python -B G:/LapArt/Projects/Xerox/Tools/BuildPackages.py --output G:/LapArt/output/Xerox/releases/my-local-build
~~~

[Migration plan](.planning/SEPARATION-PLAN.md) · [Migration verification](G:/LapArt/output/Xerox/verification/PF-XEROX-SEPARATION-20261202)

## Xerox MCP

Open the demo in Unity 2022.3.22f1 with VRChat Worlds 3.10.6. Choose **Tools > Xerox > MCP > Start Read Only** to inspect assets or **Start With Editing** to apply graph changes. The trusted Xerox Codex project has a local stdio configuration for the demo.

For another MCP client, use this local stdio command and point it to your Worlds project on G:.

~~~powershell
python -B G:/LapArt/Projects/Xerox/Tools/XeroxMcpServer.py --project G:/LapArt/Projects/Xerox/Hosts/VRChatDemo
~~~

- Use `xerox_catalog` to search SDK nodes, Blueprint and Bolt references, recipes, and Story Pack operations. Entries report their placement status.
- Use `xerox_assets`, `xerox_scene_behaviours`, and `xerox_inspect` to find graph assets, saved scene bindings, node UIDs, and revision hashes.
- Use `xerox_edit_udon` to preview operations. Apply with the current `expected_revision`. Native graph edits support Unity Undo. Use `xerox_validate` to read diagnostics or request a compile in editing mode.
- Use `xerox_create_graph`, `xerox_edit_story`, and `xerox_bake_story` to create graphs, validate and apply batches of dialogue edits, and bake new Story Pack prefabs.

The Cooldown recipe uses the imported sample graph as its donor. The Synced Door operation uses scene behaviour IDs from an open saved scene. Save the scene after changing its door bindings. Use the native graph sidebar for variable declarations and the VRChat SDK's **Build & Test** for local client testing.

To use the bridge in a separate Unity project, install Xerox, Story Pack, and Xerox MCP in that order. Pass `--include-mcp` to `Tools/BuildPackages.py` to include the optional package and stdio server in a local release.

[MCP preview downloads](G:/LapArt/output/Xerox/releases/mcp-preview.2/README.md)

### Compact discovery and batch edits

- Use `xerox_catalog` with `view: "compact"` and a small `limit` to find candidates. Add `id` for an exact definition, `placeable: true` for eligible Udon nodes, or `tags` for topics such as `flow-control`, `networking`, and `dialogue`. Use the default full view to read the selected node's help and pins.
- To find nodes that accept a Boolean output, add `pin: {"direction": "input", "type": "System.Boolean"}`. Use `{"direction": "input", "flow": true}` for an execution output. The final connection is checked in Unity.
- Use `xerox_inspect` with `view: "summary"` to fetch a revision and node count, or `node_ids` to inspect selected graph nodes. Both views return the same revision as full inspection.
- For stock Udon edits, pass `operations` to `xerox_edit_udon`. A place operation can declare an alias such as `"as": "$trigger"` for later operations. Preview checks definitions and references without changing the graph. Apply with the preview revision and set `compile: true` to compile the completed batch. The batch is a single Unity Undo step. Synced Door and recipes still use their individual operations.
- Clients that list MCP prompts can request `wire_udon`, `wire_synced_door`, or `branch_dialogue`. Each accepts an optional Unity asset path or GUID.

[Efficiency plan](.planning/MCP-EFFICIENCY-PLAN.md) · [Verification and measurements](G:/LapArt/output/Xerox/verification/PF-XEROX-MCP-EFFICIENCY-20261202/RESULTS.md)
