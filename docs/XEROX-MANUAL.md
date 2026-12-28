# Xerox Manual

Xerox adds Blueprint-style graph tools to VRChat’s official Udon Graph. The optional Story Pack adds a visual editor for dialogue and choices. The optional MCP bridge connects an AI assistant to a local Unity editor.

- [Install Xerox](#install-xerox)
- [Build your first Udon interaction](#build-your-first-udon-interaction)
- [Build a talking NPC](#build-a-talking-npc)
- [Open the demo](#open-the-demo)
- [Connect an AI assistant](#connect-an-ai-assistant)
- [Test and troubleshoot](#test-and-troubleshoot)

## Install Xerox

Use **Unity 2022.3.22f1** and **VRChat Worlds SDK 3.10.6**, the combination used for Xerox’s graph editing checks. Create or open a **Worlds** project in VRChat Creator Companion. Use **Manage Project** to check the SDK version before opening Unity. [Manage an existing Worlds project](https://vcc.docs.vrchat.com/vpm/#manage-packages-in-existing-projects)

### Install via VRChat Creator Companion / VPM (recommended, 1-click)

1. Open the [Xerox VCC Listing](https://axleonex.github.io/xerox-blueprints-for-unity-udon/) and click **Add to VRChat Creator Companion** (or add `https://axleonex.github.io/xerox-blueprints-for-unity-udon/index.json` under **VCC → Settings → Packages → Add Repository**).
2. Open your VRChat **Worlds** project in VCC → **Manage Project**.
3. Click **+** next to **Xerox Complete Suite (All Packages)** to install **Xerox**, **Xerox Story Pack**, and **Xerox MCP** together in one click — or install individual packages from the same list.

### Install via Git URL

Open your VRChat Worlds project in Unity, choose **Window → Package Manager → + → Add package from git URL...**, and add the packages you need in this order:

1. `https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox#v0.3.0`
2. `https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox.story#v0.3.0` *(optional — Story Pack)*
3. `https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox.mcp#v0.3.0` *(optional — MCP bridge; requires both packages above)*

### Install from a checkout or release tarballs

1. Clone or download the Xerox repository (or download the `.tgz` archives from [GitHub Releases](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases)). Keep a cloned folder where Unity can access it after installation.
2. Open your Worlds project in Unity. Choose **Window → Package Manager → + → Add package from disk** (or **Add package from tarball** for `.tgz` files).
3. Select the `package.json` (or `.tgz`) for each feature you need. Install in this order. [Unity local package installation](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-ui-local.html)

| Order | Package | Install when you want |
| --- | --- | --- |
| 1 | [Xerox](../Packages/com.portalflow.xerox/package.json) | Native Udon node search, themes, recipes, and samples |
| 2 | [Xerox Story Pack](../Packages/com.portalflow.xerox.story/package.json) | Branching dialogue and story prefabs |
| 3 | [Xerox MCP](../Packages/com.portalflow.xerox.mcp/package.json) | AI-assisted graph and story editing. Requires both packages above and a local Unity project. |

For `.tgz` archives, choose **Add package from tarball** in the same menu and use the same order. The MCP archive is paired with its separate `XeroxMcpServer.py` script. The repository’s [package builder](../Tools/BuildPackages.py) can produce the archives from source. Give it an empty output directory and add `--include-mcp` when you need the MCP package and server. [Unity tarball installation](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-ui-tarball.html)

Run this from the checkout root to build all three UPM tarballs (add `--vpm` to also build the VPM `.zip` archives, the `com.portalflow.xerox.suite` metapackage, and `index.json`).

~~~powershell
python -B Tools/BuildPackages.py --output ./dist-packages --include-mcp --vpm
~~~

After installation, open a native Udon Graph and look for **Xerox Find**. Check for **Window → Xerox → Story Pack** and **Tools → Xerox → MCP** if you installed those add-ons.

## Build your first Udon interaction

1. Add an **Udon Behaviour** component to a scene object with a collider. Create an Udon Graph program under `Assets` and open it from the component. Use a separate object for the effect you’re controlling, such as an initially disabled light.
2. Add a native **Interact** event. Open **Xerox Find** in the graph toolbar, search for **Do Once**, and insert the recipe. Note the generated custom event ending in `Enter`, such as `XeroxDoOnce1_Enter`.
3. Wire **Interact → Send Custom Event**. Set the event name to the exact generated `Enter` name. Leave the receiver blank to call an event on this same Udon Behaviour. [VRChat graph and event reference](https://creators.vrchat.com/worlds/udon/graph/special-nodes/#sendcustomevent)
4. Find the recipe’s terminal **Block** after it sets `LastOutput`. Wire that Block to the action you want to run once. To turn on a light object, use **GameObject SetActive** with `true` and bind its target to the light object. You can drag the object from the Hierarchy into the graph to create a reference, or expose a GameObject variable and assign it on the Udon Behaviour. [VRChat Udon Graph guide](https://creators.vrchat.com/worlds/udon/graph/)
5. For a visible record of repeated clicks, add a **Debug Log** after the action with the message `Do Once fired`. Compile the graph, save the scene, and run the SDK’s **Build & Test**. Interact twice. The light should turn on and the message should appear once in the client log. A new local instance or this recipe’s generated `Reset` event re-arms the recipe. Reset clears the recipe state. To turn the light off as well, add that action to your reset control. [Xerox recipe guide](../Packages/com.portalflow.xerox/README.md#stock-flow-recipe-preview)

### Find a node or choose a recipe

- **Search by intent.** Try `wait three seconds`, a stock node name, or a familiar Blueprint or Bolt term. Select a result to see its pins, help, and placement status. Reference entries explain the mapping and whether that SDK can place an equivalent.
- **Find a compatible pin.** Select a node and choose the relevant port in Xerox Find. Review the direction and type of the pin, then check the wire in the official graph.
- **Reuse a small graph.** Start with **Do Once**, **Gate**, **FlipFlop**, or a switch. Each insertion creates its own event names and state. For **Editable Cooldown**, import **Cooldown Recipe** in Package Manager first. [Cooldown sample instructions](../Packages/com.portalflow.xerox/Samples~/Cooldown%20Recipe/QUICKSTART.md)
- **Set up a shared door.** Import **Two-Door Starter Scene**. Connect a free stock `Interact` event to the configured Synced Door through **Xerox Find → Synced Door**. Check each caller’s separate target, then save the scene. The door handles synced state. [Two-Door sample instructions](../Packages/com.portalflow.xerox/Samples~/Two-Door%20Starter%20Scene/QUICKSTART.md)

### Set up the graph editor

Use **Window → PortalFlow → Udon Graph Theme → Blueprint Inspired** to enable the Blueprint-style palette. **Node Title Icons** in the same menu is a separate toggle. In the Udon Graph toolbar settings, choose **Extended Helper** for usage guidance, **Basic Helper** for labels, or **No Helper** to hide hover help. These are editor preferences. [Themes and title icons](../Packages/com.portalflow.xerox/README.md#blueprint-inspired-udon-graph-theme)

## Build a talking NPC

1. Install Story Pack and open **Window → Xerox → Story Pack**.
2. Choose **New Story** to save a starter graph. Select a **Dialogue** node to edit its speaker and text in the side panel. Edit a **Choice** node’s labels and wire each choice to its own reply. Use the node picker and **Add Node** to extend the graph.
3. The starter already wires **Start → Dialogue → Choice**. Edit the two choices and their separate Dialogue replies, then follow both reply wires to **End**. Use the same pattern to add another branch.
4. Choose **Save**, **Validate**, then **Bake Prefab**. Save the prefab under `Assets` and drag it into the world beside your NPC model.
5. Select the prefab instance and choose **GameObject → Xerox → Create Story Interact Caller**. Position the generated interaction object where a player can use it. If the NPC already has an interaction, send the custom event `StartStory` to the story’s backing Udon Behaviour.
6. Save the scene and use **Build & Test** to try both choices. Revalidate and rebake after changing the story. [Story Pack guide](../Packages/com.portalflow.xerox.story/README.md)

### Remember a choice or trigger a world effect

Use a story variable and a **Set** node to remember a choice, then use a **Branch** node to choose a later reply. Tero’s candle conversation shows this workflow. Each viewer’s story progress is local. If you enable persistence and use multiple instances of the same story, assign distinct checkpoint **Slot** values for independent progress. [Tero’s story asset](../Hosts/VRChatDemo/Assets/XeroxDistrict/Tero%20Candles.asset)

To change the room from dialogue, add a **Signal** node with a custom event name, assign the receiver’s Udon Behaviour to the story player’s **Signal Target**, and wire that event to the world action in the receiver’s graph. Lock’s scene combines this pattern with native room controls. Set scene references on the prefab instance. [Lock’s story graph](../Hosts/VRChatDemo/Assets/XeroxNpcDemo/Generated/Lock_HybridStory.asset) · [Lock’s native graph](../Hosts/VRChatDemo/Assets/XeroxNpcDemo/Generated/Lock_Hybrid.asset)

## Open the demo

1. In Creator Companion, choose **Add Existing Project** and select [`Hosts/VRChatDemo`](../Hosts/VRChatDemo) from your checkout.
2. In **Manage Project**, install Worlds SDK **3.10.6** and its dependencies if needed. Open the project in Unity **2022.3.22f1**. The demo manifest already references the Xerox source packages in this checkout. [Demo manifest](../Hosts/VRChatDemo/Packages/manifest.json) · [VPM SDK pin](../Hosts/VRChatDemo/Packages/vpm-manifest.json)
3. Open [Xerox Testing world](../Hosts/VRChatDemo/Assets/XeroxDistrict/Xerox%20Testing%20world.unity). Press **Play** with ClientSim enabled or use **Build & Test**.
4. At **Compare** on the left, try both switches. Follow the [illustrated guide](District/README.md) to compare the manual Branch with the Xerox Flip Flop recipe.
5. Press **Talk** at the middle counter. Choose a candle, ask Tero where he keeps it, then try the other candle. Stop Play mode and choose **Tools → Xerox → First reply** to edit the blue candle answer.

**Bex** uses native Udon Graph for sticky-note dialogue. **Tero** uses Story Pack for a candle conversation with choices and a remembered reply. **Lock** uses both to offer dialogue choices and react to lighting, particles, and shader controls. Open their graph assets to see how the three approaches are wired.

## Connect an AI assistant

The current **Xerox MCP 0.3.0** bridge runs locally on any local filesystem path. Install all three Xerox packages, make sure Python 3.10+ is available to your client (standard library only), and open the target Unity project. In Unity, choose **Tools → Xerox → MCP → Start Read Only** for inspection or **Start With Editing** to allow writes while Unity is in Edit mode.

### Configure a client

For Codex, copy [`.codex/config.toml.example`](../.codex/config.toml.example) or add this server entry to your client’s `config.toml`. Replace `/path/to/xerox-blueprints-for-unity-udon` with your checkout directory (or point directly at your downloaded `XeroxMcpServer.py`) and `/path/to/YourVRChatWorld` with the exact Unity project folder that contains `Assets` and `ProjectSettings`.

~~~toml
[mcp_servers.xerox]
command = "python"
args = ["-B", "/path/to/xerox-blueprints-for-unity-udon/Tools/XeroxMcpServer.py", "--project", "/path/to/YourVRChatWorld"]
cwd = "/path/to/xerox-blueprints-for-unity-udon"
tool_timeout_sec = 90
~~~

For another MCP client, use a local **stdio** server with the same command, argument list, and working directory. If `python` is unavailable to the client, set `command` to the full path to the Python executable. For an archive install, point the arguments at the supplied `XeroxMcpServer.py`. Reload the MCP client after changing its configuration.

### Verify the connection

Ask your assistant to call **`xerox_status`** with no arguments. Check that `unity` is `2022.3.22f1` and `worlds_sdk` is `3.10.6`. The pinned setup reports `udon_editing_supported: true`. In **Start Read Only**, `editing_enabled` should be `false`. Switch Unity to **Start With Editing** when you’re ready to apply changes and call status again.

Try a read next. Ask the assistant to find the stock Interact node using `xerox_catalog`.

~~~json
{
  "source": "udon",
  "id": "Event_Interact",
  "view": "compact",
  "limit": 5
}
~~~

### Preview, apply, and validate

Start with a scratch graph under `Assets/`. For example, ask the assistant to preview wiring Interact to a Branch, inspect the proposed change, and apply it using the returned revision. Ask Unity to compile the completed batch, then review the saved nodes. A native stock batch supports one Unity Undo. Use the graph sidebar for variable declarations and specialized pin fields.

For Story Pack, inspect the story to get its current revision and node IDs. Preview an edit that adds a Choice and connects both replies to a valid continuation. Apply with the returned revision, validate the saved story, and bake a prefab at a new path if you need one.

| Tool | Use it for |
| --- | --- |
| `xerox_status` | Editor and SDK versions, bridge mode, and graph-editing support |
| `xerox_catalog` | Native definitions, Blueprint and Bolt references, recipes, and Story Pack operations |
| `xerox_assets`, `xerox_scene_behaviours` | Project assets and saved scene behavior IDs |
| `xerox_inspect` | Graph or story fields and the revision. Use summaries or selected node IDs to keep replies small. |
| `xerox_edit_udon`, `xerox_edit_story` | Preview or apply changes with a current revision |
| `xerox_validate` | Read diagnostics or request a native SDK compile in editing mode |
| `xerox_create_graph`, `xerox_bake_story` | Create a graph or bake a new story prefab |

Clients that list MCP prompts can request **wire_udon**, **wire_synced_door**, or **branch_dialogue**. For a stock Udon batch, use `operations`, refer to earlier placed nodes with aliases such as `"$trigger"`, and request one compile with `compile: true`. Synced Door and recipe placements use individual operations. [MCP tool schema](../Tools/XeroxMcpServer.py)

## Test and troubleshoot

Use the SDK’s **Build & Test** to try interactions in the VRChat client. For shared behavior, test with two clients and check a late joiner separately. In the door sample, verify that each caller changes only its assigned door and that both clients see the same state. [VRChat Local Build & Test](https://creators.vrchat.com/worlds/udon/using-build-test/)

| What you see | What to check |
| --- | --- |
| Xerox Find is missing | Open a native Udon Graph tab and check that the base Xerox package and Worlds SDK are installed. |
| A node shows as reference only | Read the result’s placement status and description. Choose a placeable Udon equivalent or a recipe where available. |
| Interact does nothing | Check the collider, the Udon Behaviour’s graph assignment, the exact event name, and the graph compile status. |
| Two door buttons open the same door | In each caller, check the target Udon Behaviour and its own door instance, then save the scene. |
| An NPC choice stops the story | Validate the graph, follow the choice wire to a valid reply or End node, then rebake and retry. |
| A story changes locally but another player sees different dialogue | Each player has local dialogue state. Synchronize shared world state in a receiving Udon behavior when the design calls for it. |
| MCP can't reach Unity | Make sure the intended Unity editor is open, the bridge has been started from the Xerox menu, and `--project` points to that exact local Unity project folder. |
| MCP reports a stale revision | Inspect the current asset and preview again against its new revision. |
| MCP lists nodes but won't apply a change | Check `editing_enabled`, `udon_editing_supported`, and whether Unity is in Edit mode. |

[Return to the README](../README.md)
