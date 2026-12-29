# Xerox

Xerox is a free Unity tool that brings Blueprint-inspired workflows to VRChat’s official Udon Graph. Use it to wire world interactions with native Udon nodes, build talking NPCs with branching dialogue, or connect an AI assistant to your Unity project through MCP.

## Start here

1. Open a VRChat **Worlds** project. This release is verified with **Unity 2022.3.22f1** and **VRChat Worlds SDK 3.10.6**.
2. Choose your install method:
   - **Museum and visual compiler** — Clone this private repository with an account that has access. Open [the demo project](Hosts/VRChatDemo) to use the local packages. The tagged v0.3.0 downloads below predate the museum.
   - **Unity Package Manager — Git URL:** open **Window → Package Manager → + → Add package from git URL...** and add (in order — **Story Pack** requires **Xerox**, and **Xerox MCP** requires both):
     - `https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox#v0.3.0`
     - `https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox.story#v0.3.0` *(optional — dialogue & NPCs)*
     - `https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox.mcp#v0.3.0` *(optional — AI assistant MCP bridge)*
   - **Prebuilt tarballs:** download the `.tgz` archives from [GitHub Releases](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases) and use **Add package from tarball...**.
   - **Local clone:** clone this repo and use **Add package from disk...** on [Xerox](Packages/com.portalflow.xerox/package.json), [Story Pack](Packages/com.portalflow.xerox.story/package.json), and [Xerox MCP](Packages/com.portalflow.xerox.mcp/package.json).
3. Pick your first task in the **[Xerox Manual](docs/XEROX-MANUAL.md)**: [wire a Do Once interaction](docs/XEROX-MANUAL.md#build-your-first-udon-interaction), [build a talking NPC](docs/XEROX-MANUAL.md#build-a-talking-npc), or [connect an MCP client](docs/XEROX-MANUAL.md#configure-a-client).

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

[Xerox Particles](skills/xerox-particles/SKILL.md) is a standalone agent skill and creator guide for building effects from stock Unity components and wiring them with native Udon in Xerox. Start with an impact burst, a falling stream, or a timed strike. Copy the complete skill folder into your agent harness's skills directory, or open the guide and follow it directly in Unity.

## Build a talking NPC

1. Open **Window → Xerox → Story Pack**. Create a story and add dialogue, player choices, and branches.
2. Validate the story, bake a dialogue prefab, and place it beside your NPC model in the scene.
3. Select the prefab instance and choose **GameObject → Xerox → Create Story Interact Caller**, or connect your existing NPC’s Udon event to start the story.

**Tero’s candle conversation uses Story Pack.** Edit lines and option labels in the graph’s side panel and wire each named choice to a reply. The built-in **Choice** node handles the dialogue buttons. A single **Branch** reads which candle the player picked, so one follow-up question can lead to either reply. [Story Pack walkthrough](Packages/com.portalflow.xerox.story/README.md)

![Tero’s Story Pack graph with a shared follow-up Choice connected to a Branch that chooses between the stove and windowsill replies](docs/images/xerox/tero-story-pack.png)

## Combine dialogue with world interactions

**Lock’s Story Pack conversation controls lights, particles, and shader glow.** Choosing **Particles → Play burst** runs a Story Pack **Signal** called `FireBurst`. The stock Udon graph receives it and uses **SendCustomEvent** to call `PlayBurst` on the particle controller. It reuses the same effect as the room’s manual controls. Story Pack handles the choices and replies while Udon handles the scene objects and effects.

![Lock’s Blueprint-styled Udon Graph receives FireBurst, calls PlayBurst on the particle controller, and uses other events to set effect sliders](docs/images/xerox/lock-world-udon.png)

<details>
<summary>See Lock’s Story Pack graph and dialogue menu</summary>

![Lock’s Story Pack graph showing Choice nodes that lead to room-control Signals and Dialogue replies](docs/images/xerox/lock-story-graph.png)

![Unity scene preview showing Lock’s dialogue options for particles, beacon light, room light, shader glow, and sun or moon props](docs/images/xerox/lock-world-menu.png)

</details>

## Try Xerox Testing world

[![Cyberpunk district with Bex, Tero and Lock at the night market](docs/District/Spawn.png)](docs/District/README.md)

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

With **Xerox MCP 0.3.0**, you can ask an assistant, “Find Tero’s story, preview a new candle dialogue choice, and show the validation results.” The assistant can inspect the asset, preview the changes, and apply them when editing is enabled. MCP can also find native SDK nodes, wire stock Udon graphs, run the SDK compiler, and bake Story Pack prefabs.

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

## Build package archives

To build installable `.tgz` archives from source, run the [package builder](Tools/BuildPackages.py) from the checkout with `--output` pointing to an empty directory. Add `--include-mcp` to include the MCP package and standalone `XeroxMcpServer.py`, and add `--vpm` to also build the VRChat Creator Companion `.zip` packages, `com.portalflow.xerox.suite` metapackage, and VPM `index.json`. Use Unity’s tarball installer to load `.tgz` archives. [Install from a tarball](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-ui-tarball.html)

## License

The **[MIT License](LICENSE)** covers the Xerox code and documentation. See the [sample asset credits](Hosts/VRChatDemo/Assets/XeroxDistrict/Credits.txt) for CC0 art, SIL Open Font License fonts and third-party notices. The MIT-licensed packages include **Xerox** (`Packages/com.portalflow.xerox`), **Xerox Story Pack** (`Packages/com.portalflow.xerox.story`), **Xerox MCP** (`Packages/com.portalflow.xerox.mcp`), **Xerox Complete Suite** (`Packages/com.portalflow.xerox.suite`).

[Xerox Manual](docs/XEROX-MANUAL.md) · [Changelog](CHANGELOG.md) · [Xerox MCP README](Packages/com.portalflow.xerox.mcp/README.md) · [Legacy story import fixture](Fixtures/LegacyStory)
