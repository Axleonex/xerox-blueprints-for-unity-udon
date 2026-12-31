# Xerox

Xerox is a free Unity tool that brings Blueprint-inspired workflows to VRChat’s official Udon Graph. Use it to wire world interactions with native Udon nodes, build talking NPCs with branching dialogue, or connect an AI assistant to your Unity project through MCP.

## Start here

**[Read the illustrated Xerox Manual](docs/XEROX-MANUAL.md)** · [Visit the public VRChat world on PC](https://vrchat.com/home/world/wrld_98750f80-8245-469d-9696-9ea2501ad449)

| Your goal | Start here |
| --- | --- |
| Try the switches, NPCs and 48 museum exhibits | [Open the demo from main](docs/XEROX-MANUAL.md#open-the-demo). Download the full public repository and keep its folders together. |
| Add Xerox to a Worlds project | **[1-Click Add to VRChat Creator Companion](https://axleonex.github.io/xerox-blueprints-for-unity-udon/)** (`v0.4.0`) · [Manual / tarball / Git URL install](docs/XEROX-MANUAL.md#install-xerox) |
| Build something | [First interaction](docs/lessons/First-interaction.md) · [Talking NPC](docs/lessons/Dialogue.md) · [Particle burst and shader](docs/lessons/Effects.md) · [Shared doors](docs/lessons/Shared-doors.md) |
| Use an AI assistant | [Set up the optional MCP bridge](docs/XEROX-MANUAL.md#connect-an-ai-assistant-with-mcp) · [Browse agent skills](skills/README.md) |

The demo uses **Unity 2022.3.22f1** and **VRChat Worlds SDK 3.10.6**. For a first exercise, press **Try Xerox** twice at the Compare booth. Its sign turns on, then off.

## Build with Blueprint-style tools in Udon

Open a graph in the official Udon Graph editor and choose **Xerox Find** in the toolbar. Search by what you want to do, by Udon node name, or by a familiar Blueprint or Bolt term. Xerox shows the available Udon matches, their pins, and which results can be placed in the graph.

Start with a reusable recipe such as **Do Once**, **Gate**, or **Cooldown**, then edit and wire the native Udon nodes it inserts. **Synced Door** turns a stock `Interact` event into a caller for a configured door. Enable the optional **Blueprint Inspired** theme for rounded, shaded nodes, and turn on title icons if you prefer them. [Udon Graph tools and installation](Packages/com.portalflow.xerox/README.md)

**Bex uses native Udon nodes in Xerox’s Blueprint Inspired theme.** Follow **Interact** at the top. It sets the opening text, resets the page variable, and uses **SetActive** to show the dialogue panel and its topic buttons. **Xerox Find** stays available in the graph toolbar.

![Bex’s official Udon Graph with Blueprint Inspired styling, showing Interact wired to Set text, a page variable, and SetActive nodes](docs/images/xerox/bex-native-udon.png)

## Explore the Light Museum

From the NPC crossing, take the passage on the right. The first 24 exhibits surround the orrery. Cross the gold bridge for the other 24. Each of the 48 cases starts with a still preview and a complete, captioned Udon graph. **PLAY** runs the effect and displays the full effect graph. **STOP** restores the preview and Udon graph. Selecting another case switches off the previous one for that visitor.

Press **ZOOM** beside either button to inspect the picture without changing playback. Choose **UDON**, **EFFECT** or **PREVIEW**. Use **+** and **-** to zoom from 1x to 32x. Drag the image, scroll or use the scrollbars to move around. **FIT** shows the entire image. **CLOSE** returns to the lectern.

[Visit the museum](Hosts/VRChatDemo/Assets/XeroxMuseum/Start%20here.txt) · [Edit a shader and its particles](Packages/com.portalflow.xerox/README.md#edit-a-museum-effect)

## Build particle effects from scratch

[Wire your first burst](docs/lessons/Effects.md#build-a-burst-from-scratch) or [change Hearth Bloom](docs/lessons/Effects.md#change-hearth-bloom).

[Xerox Particles](skills/xerox-particles/SKILL.md) is a standalone agent skill and creator guide for building particle effects from stock Unity components and wiring them with native Udon in Xerox (impact burst, falling stream, timed strike).

[Xerox Blueprint Shaders](skills/xerox-shaders/SKILL.md) is the companion standalone skill for procedural surface shaders in **Xerox Effect Graph** (`XeroxEffectGraph` / `XeroxEffectCompiler`), VR stereo shader compilation, and driving live `Material.SetFloat`/`SetColor` parameters from native Udon Graph. Copy either skill folder into your agent harness's skills directory, or follow the guides directly in Unity.

## Build a talking NPC

1. Open **Window → Xerox → Story Pack**. Create a story and add dialogue, player choices, and branches.
2. Validate the story, bake a dialogue prefab, and place it beside your NPC model in the scene.
3. Select the prefab instance and choose **GameObject → Xerox → Create Story Interact Caller**, or connect your existing NPC’s Udon event to start the story.

**Tero’s candle conversation uses Story Pack.** Edit lines and option labels in the graph’s side panel and wire each named choice to a reply. The built-in **Choice** node handles the dialogue buttons. A single **Branch** reads which candle the player picked, so one follow-up question can lead to either reply. [Story Pack walkthrough](Packages/com.portalflow.xerox.story/README.md)

![Tero’s Story Pack graph with a shared follow-up Choice connected to a Branch that chooses between the stove and windowsill replies](docs/images/xerox/tero-story-pack.png)

## Combine dialogue with world interactions

At Lock’s counter, press **Talk**, then **Make sparks**. Udon shows a reaction caption while Story Pack remembers your place in the conversation. Press **Continue** to check that Lock keeps talking about pens.

[![Lock’s overhead graph shows the ReactParticles event updating the caption](docs/District/Lock-2.png)](Hosts/VRChatDemo/Assets/XeroxNpcDemo/WorkflowScreenshots/Lock-World-Udon.png)

[Trace Lock’s reaction and build your own dialogue](docs/lessons/Dialogue.md#lock--keep-the-story-running-during-an-effect)

## Try Xerox Testing world

[![Cyberpunk district with Bex, Tero and Lock at the night market](docs/images/manual/market.png)](docs/District/README.md)

The sample world comes with the repository. Clone it to get the scene, city, characters and graphs together. The editable project uses **Unity 2022.3.22f1** and **VRChat Worlds SDK 3.10.6**.

1. In [VRChat Creator Companion](https://vcc.docs.vrchat.com/vpm/#manage-packages-in-existing-projects), add [`Hosts/VRChatDemo`](Hosts/VRChatDemo) as an existing project. In **Manage Project**, install Worlds SDK **3.10.6** and its dependencies if they are missing.
2. Open the project with the pinned Unity editor and open [`Xerox Testing world.unity`](Hosts/VRChatDemo/Assets/XeroxDistrict/Xerox%20Testing%20world.unity).
3. Press **Play** with ClientSim enabled or use the VRChat SDK’s **Build & Test** for a local visit. At the left **Compare** booth, press **Try Udon** twice and **Try Xerox** twice. Both signs turn on and off.

The standard graph checks whether its sign is lit. The Xerox **Flip Flop** recipe builds editable nodes that remember which action comes next. Both run in Udon. [Compare the two graphs and follow the illustrated tour](docs/District/README.md).

At the shop, press **Talk** to start. **Graph** and **Deep Dive** explain the interaction above each counter.

| Station | Character | What to try |
| --- | --- | --- |
| Left | **Bex** | Pick a sticky-note topic. Her dialogue uses native Udon Graph. |
| Center | **Tero** | Talk about candles and follow different choices. His dialogue uses Story Pack. |
| Right | **Lock** | Ask about pens, then change the room’s lighting, particles, or shader. Story Pack handles his dialogue and Udon handles the room interactions and reactions. |

The project manifest references the three Xerox packages in this checkout. The [VPM manifest](Hosts/VRChatDemo/Packages/vpm-manifest.json) records the SDK version. For a workstation with a pinned offline dependency snapshot, use [the local restore script](Tools/RestoreUnityDependencies.py).

## Connect an AI assistant with MCP

With **Xerox MCP 0.4.0**, you can ask an assistant, “Find Tero’s story, preview a new candle dialogue choice, and show the validation results.” The assistant can inspect the asset, preview the changes, and apply them when editing is enabled. MCP can also find native SDK nodes, wire stock Udon graphs, run the SDK compiler, and bake Story Pack prefabs.

1. Open a VRChat Worlds project on any local drive with Xerox, Story Pack, and Xerox MCP installed.
2. In Unity, choose **Tools → Xerox → MCP → Start Read Only** to inspect the project, or **Start With Editing** to allow changes.
3. Configure your MCP client using [`.codex/config.toml.example`](.codex/config.toml.example), the [Xerox Manual MCP setup](docs/XEROX-MANUAL.md#configure-a-client), or the stdio command below (using Python 3.10+, standard library only). Point `--project` at the Worlds project you opened.
4. Ask the assistant to call `xerox_status` with no arguments. Check the reported SDK and bridge mode. [Verify and try your first read](docs/XEROX-MANUAL.md#verify-the-connection)

~~~powershell
python -B Tools/XeroxMcpServer.py --project /path/to/YourVRChatWorld
~~~

<details>
<summary>MCP tool reference</summary>

- `xerox_catalog` searches SDK nodes, Blueprint and Bolt references, recipes, and Story Pack operations. Use `view: "compact"`, an exact `id`, or filters for tags, placement, and pin compatibility.
- `xerox_assets`, `xerox_scene_behaviours`, and `xerox_inspect` return assets, scene bindings, node IDs, and revisions. Use `view: "summary"` or `node_ids` to narrow graph inspection.
- `xerox_edit_udon` previews single operations or batches of stock edits. Apply against the preview’s `expected_revision`. A batch can reference newly placed nodes with aliases such as `"$trigger"`, compile when applied, and be undone in one Unity step. Synced Door and recipes use individual operations. Cooldown uses the imported sample graph as its donor.
- `xerox_validate` reads diagnostics or compiles a native graph in editing mode. `xerox_create_graph` creates native Udon or Story Pack graphs. Use `xerox_edit_story` to edit dialogue and `xerox_bake_story` to bake a prefab. Clients with MCP prompt support can request `wire_udon`, `wire_synced_door`, or `branch_dialogue`.
- Keep variable declarations and specialized pin fields in the native Udon editor. For Synced Door, pick scene behaviors from an open, saved scene and save the scene again after binding the door. Use the VRChat SDK for **Build & Test**.

</details>

### Agent skills

Copy individual skill folders from [`skills/`](skills/README.md) into your agent harness’s skills directory. Start with the **Core Skills** and add **Domain Packs** as needed:

- **Core Skills:** [MCP Udon Authoring](skills/xerox-mcp-udon-authoring/SKILL.md) · [Blueprint Recipes](skills/xerox-blueprint-recipes/SKILL.md) · [Udon Networking](skills/xerox-udon-networking/SKILL.md) · [Udon Diagnostics](skills/xerox-udon-diagnostics/SKILL.md) · [Story World Wiring](skills/xerox-story-world-wiring/SKILL.md)
- **Domain Packs:** [Xerox Blueprint Shaders](skills/xerox-shaders/SKILL.md) · [Xerox Particles](skills/xerox-particles/SKILL.md) · [World UI & Menus](skills/xerox-world-ui-and-menus/SKILL.md) · [Audio & Animation](skills/xerox-audio-and-animation/SKILL.md) · [Player Zones & Pickups](skills/xerox-player-zones-and-pickups/SKILL.md)

[Browse the full skills catalog](skills/README.md)

## Build package archives

To build installable `.tgz` archives from source, run the [package builder](Tools/BuildPackages.py) from the checkout with `--output` pointing to an empty directory. Add `--include-mcp` to include the MCP package and standalone `XeroxMcpServer.py`, and add `--vpm` to also build the VRChat Creator Companion `.zip` packages, `com.portalflow.xerox.suite` metapackage, and VPM `index.json`. Use Unity’s tarball installer to load `.tgz` archives. [Install from a tarball](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-ui-tarball.html)

For a source checkout with Python installed, run this command from the repository root in PowerShell. Choose a new, empty output folder.

~~~powershell
python -B Tools/BuildPackages.py --output ./dist-packages --include-mcp --vpm
~~~

## License

The **[MIT License](LICENSE)** covers the Xerox code and documentation. See the [sample asset credits](Hosts/VRChatDemo/Assets/XeroxDistrict/Credits.txt) for CC0 art, SIL Open Font License fonts and third-party notices. The MIT-licensed packages include **Xerox** (`Packages/com.portalflow.xerox`), **Xerox Story Pack** (`Packages/com.portalflow.xerox.story`), **Xerox MCP** (`Packages/com.portalflow.xerox.mcp`), **Xerox Complete Suite** (`Packages/com.portalflow.xerox.suite`).

[Xerox Manual](docs/XEROX-MANUAL.md) · [Agent Skills](skills/README.md) · [Changelog](CHANGELOG.md) · [Xerox MCP README](Packages/com.portalflow.xerox.mcp/README.md) · [Legacy story import fixture](Fixtures/LegacyStory)
