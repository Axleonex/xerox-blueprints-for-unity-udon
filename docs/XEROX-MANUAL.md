# Xerox Manual

Turn on a neon sign, change a shopkeeper’s reply, or make an exhibit emit more sparks. Start with the night market if you are new to Xerox. You can try every booth before editing a graph.

[![Bex, Tero and Lock behind their counters, with Talk buttons below the overhead instructions](images/manual/market.png)](District/README.md)

**Choose your starting point.** The demo includes the packages. You only need a separate install for your own project.

| I want to… | Start with | What I need |
| --- | --- | --- |
| Visit the world | [Open the public VRChat world](https://vrchat.com/home/world/wrld_98750f80-8245-469d-9696-9ea2501ad449) | VRChat on PC |
| Learn by changing an example | [Open the demo](#open-the-demo) | The full repository from `main` |
| Add Xerox to my world | [Install Xerox](#install-xerox) | A VRChat Worlds project |
| Find a problem | [Test and troubleshoot](#test-and-troubleshoot) | The symptom you see |

## Open the demo

Use **Unity 2022.3.22f1** and **VRChat Worlds SDK 3.10.6** to match the tested Windows setup. Work in a fresh copy so you can restore the examples.

1. On the [repository’s main branch](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/tree/main), choose **Code → Download ZIP**.
2. Extract the entire archive. Keep the top-level `Packages` folder beside `Hosts`. The [demo manifest](../Hosts/VRChatDemo/Packages/manifest.json) uses relative paths to those packages.
3. In VRChat Creator Companion, choose **Add Existing Project**.
4. Select [Hosts/VRChatDemo](../Hosts/VRChatDemo). This folder contains `Assets`, `Packages` and `ProjectSettings`.
5. Under **Manage Project**, check the [Worlds SDK version](../Hosts/VRChatDemo/Packages/vpm-manifest.json). Install missing dependencies before opening Unity.
6. In Unity’s Project window, open [Assets/XeroxDistrict/Xerox Testing world.unity](../Hosts/VRChatDemo/Assets/XeroxDistrict/Xerox%20Testing%20world.unity).
7. With ClientSim enabled, press **Play**. You should face the three shopkeepers shown above.

If the museum folder is missing, check that you downloaded the full repository from `main` (the standalone UPM/VPM packages contain the tools and effect compiler without the full demo city).

### Try your first switch

Walk to **Compare** on the left. Face the two signs.

1. Press **Try Xerox** once. Its sign turns on.
2. Press it again. Its sign turns off.
3. Press **Try Udon**. Only the other sign should turn on.

[![The two illuminated signs and their independent controls at the Compare booth](District/SwitchesLive.png)](District/SwitchesLive.png)

**Try it yourself.** Leave both signs lit. Turn off only the Xerox sign. The Udon sign should stay lit. Stop Play mode before editing.

## Choose a lesson

Use the first row for a guided build. Each lesson includes a way to check your result.

| Lesson | What you’ll be able to do |
| --- | --- |
| [Build your first Udon interaction](lessons/First-interaction.md) | Trace a wire, bind a scene object and prove an action runs once |
| [Make Bex, Tero and Lock respond](lessons/Dialogue.md) | Follow a conversation, edit one reply and test a world reaction |
| [Create a particle burst](lessons/Effects.md#build-a-burst-from-scratch) | Connect a button to a new Particle System |
| [Explore the Light Museum](lessons/Effects.md#read-an-exhibit) | Inspect the control and effect graphs at any of the 48 cases |
| [Edit a shader and emitter](lessons/Effects.md#change-hearth-bloom) | Change one setting at a time, compile, test and restore |
| [Test two shared doors](lessons/Shared-doors.md) | Check independent targets, synchronization and a late arrival |
| [Connect an AI assistant](#connect-an-ai-assistant-with-mcp) | Inspect a graph before allowing edits |

## Install Xerox

Use this route for an existing **Worlds** project. To use the full museum demo scene, follow [Open the demo](#open-the-demo) instead. Choose **one** installation method for each project.

### Install with VRChat Creator Companion (1-click VPM — recommended)

1. Open the **[Xerox VPM listing](https://axleonex.github.io/xerox-blueprints-for-unity-udon/)** and click **Add to VRChat Creator Companion** (or paste `https://axleonex.github.io/xerox-blueprints-for-unity-udon/index.json` under **VCC → Settings → Packages → Add Repository**).
2. Open your VRChat **Worlds** project in **Manage Project**.
3. Click **+** next to **Xerox Complete Suite (All Packages)** (`0.4.0`) to install Xerox, Story Pack, and Xerox MCP together—or install individual packages.

### Install from a checkout or release tarballs

For a new interaction, start with the first package. Add the others when you need their features.

| Order | Package | File in [v0.4.0](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases/tag/v0.4.0) | Purpose |
| --- | --- | --- | --- |
| 1 | [Xerox](../Packages/com.portalflow.xerox/package.json) | [com.portalflow.xerox-0.4.0.tgz](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases/download/v0.4.0/com.portalflow.xerox-0.4.0.tgz) | Udon Graph search, recipes, Blueprint Shader effect compiler, and samples |
| 2 | [Story Pack](../Packages/com.portalflow.xerox.story/package.json) | [com.portalflow.xerox.story-0.3.0.tgz](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases/download/v0.4.0/com.portalflow.xerox.story-0.3.0.tgz) | Dialogue and choices |
| 3 | [Xerox MCP](../Packages/com.portalflow.xerox.mcp/package.json) | [com.portalflow.xerox.mcp-0.4.0.tgz](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases/download/v0.4.0/com.portalflow.xerox.mcp-0.4.0.tgz) | AI tools. Requires both packages above and the separate [server script](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases/download/v0.4.0/XeroxMcpServer.py) |

1. In Creator Companion, open your Worlds project in Unity.
2. Choose **Window → Package Manager**.
3. Choose **+ → Add package from tarball** and select the downloaded `.tgz`.
4. Wait for Unity to finish compiling before adding another package.
5. Open a native Udon Graph. Look for **Xerox Find** in its toolbar.

**Using a local checkout?** At step 3 choose **Add package from disk**. Select the package’s `package.json` under the top-level `Packages` folder. Leave that folder in place.

### Install via Git URL

If you have Git installed, choose **+ → Add package from git URL** in Package Manager. Paste one URL at a time, in the order above. These URLs use the tagged release.

~~~text
https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox#v0.4.0
https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox.story#v0.4.0
https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox.mcp#v0.4.0
~~~

For maintainers, see [Build package archives](../README.md#build-package-archives).

## Build your first Udon interaction

Follow [Make a switch fire once](lessons/First-interaction.md). The first press lights a lamp and logs a message. The second press should produce no new message.

### Find a node or choose a recipe

A **node** performs one operation. A **recipe** inserts a group of editable nodes. In **Xerox Find**, review the result’s pins and placement status before inserting it.

| Need | Search for | Check |
| --- | --- | --- |
| Run once until reset | **Do Once** | Copy the generated event name ending in `Enter` |
| Alternate two actions | **FlipFlop** | Trace both output paths |
| Delay the next use | **Editable Cooldown** | Import the [Cooldown Recipe sample](../Packages/com.portalflow.xerox/Samples~/Cooldown%20Recipe/QUICKSTART.md) first |
| Call a shared door | **Synced Door** | Select a free **Interact** node on the caller |

### Set up the graph editor

Choose **Window → PortalFlow → Udon Graph Theme → Blueprint Inspired** to match the Udon screenshots. **Node Title Icons** is a separate switch. Choose **Extended Helper** in the graph toolbar settings for hover guidance. [Theme and node finder reference](../Packages/com.portalflow.xerox/README.md#blueprint-inspired-udon-graph-theme)

## Build a talking NPC

Start with [the three counters](lessons/Dialogue.md) or [build a new conversation](lessons/Dialogue.md#build-your-own-conversation) in Story Pack.

### Remember a choice or trigger a world effect

Use **Set** to save a choice and **Branch** to read it later. Use **Signal** to send an event to a scene object. Each visitor has local story progress. See [Story Pack setup and persistence](../Packages/com.portalflow.xerox.story/README.md).

<a id="connect-an-ai-assistant"></a>

## Connect an AI assistant with MCP

This optional bridge lets an assistant inspect a local Unity project. Start in read-only mode. You need all three packages, Python 3.10 or newer, and [XeroxMcpServer.py](../Tools/XeroxMcpServer.py). The server uses Python’s standard library.

1. Open the target Worlds project in Unity.
2. Choose **Tools → Xerox → MCP → Start Read Only**.
3. Keep the editor open while the client connects.

### Configure a client

For Codex, add this example to your client’s `config.toml`. Replace both example directories with real paths. The project folder must contain `Assets` and `ProjectSettings`.

~~~toml
[mcp_servers.xerox]
command = "python"
args = ["-B", "C:/Tools/Xerox/Tools/XeroxMcpServer.py", "--project", "C:/Worlds/MyWorld"]
cwd = "C:/Tools/Xerox"
tool_timeout_sec = 90
~~~

If you downloaded the script separately, use its actual path and set `cwd` to its folder. For other clients, use the same command and arguments with **stdio** transport. Reload the client. [Repository configuration example](../.codex/config.toml.example)

### Verify the connection

1. Ask the assistant to call `xerox_status` with no arguments.
2. Check `editing_enabled`. It should be `false`. The tested setup reports Unity `2022.3.22f1`, Worlds `3.10.6` and `udon_editing_supported: true`.
3. Ask for `xerox_catalog` with these arguments. Look for the native **Interact** event.

~~~json
{"source":"udon","id":"Event_Interact","view":"compact","limit":5}
~~~

### Preview, apply, and validate

Use a scratch graph under `Assets/`. In Edit mode, choose **Tools → Xerox → MCP → Start With Editing** only when you want to allow changes.

1. Inspect the graph and record its current revision.
2. Preview a connection from **Interact** to **Branch**. Check the proposed nodes and pins.
3. Apply the reviewed change with its `expected_revision`. If the revision changed, inspect and preview again.
4. Compile the graph and inspect the saved wires. A stock Udon batch supports one Unity Undo.

For a stock batch, reference earlier nodes by alias and request one compile with `compile: true`. Clients with prompt support can use `wire_udon`, `wire_synced_door` and `branch_dialogue`.

For stories, preview both reply connections, apply the reviewed change and validate. Bake into a new prefab path to preserve the original. [Tool arguments and batch examples](../Packages/com.portalflow.xerox.mcp/README.md)

| Task | Tools |
| --- | --- |
| Check editor mode and node availability | `xerox_status`, `xerox_catalog` |
| Locate assets and scene objects | `xerox_assets`, `xerox_scene_behaviours` |
| Read a graph and its revision | `xerox_inspect` |
| Preview or apply edits | `xerox_edit_udon`, `xerox_edit_story` |
| Check diagnostics or request a compile | `xerox_validate` |
| Create a graph or bake a story | `xerox_create_graph`, `xerox_bake_story` |

## Test and troubleshoot

Use ClientSim for quick local checks. Use [SDK Build & Test](https://creators.vrchat.com/worlds/udon/using-build-test/) for a client check. Test shared behavior with two clients and a late joiner.

| Symptom | First check |
| --- | --- |
| Demo packages are missing | Extract the entire checkout and preserve the relative paths in the demo manifest. |
| ClientSim ignores input | Check **Project Settings → Player → Active Input Handling**. The demo uses **Both**. |
| Xerox Find is missing | Open a native Udon Graph and check the base package and Worlds SDK. |
| A result is reference only | Choose a placeable native equivalent or a recipe. |
| Interact does nothing | Check the collider, graph assignment, event name and compiler errors. |
| Two buttons open the same door | Inspect each caller’s **target**. [Compare the bindings](lessons/Shared-doors.md). |
| A choice ends a story early | Trace the output to a reply or **End**, validate the story and rebake. |
| Players see different dialogue | Each player has local progress. Synchronize any shared action in its receiver. |
| A museum edit seems unchanged | Compile in Edit mode. Test the live exhibit with **PLAY**. The preview is a saved image. |
| MCP cannot reach Unity | Check the running bridge, Python path and `--project` directory. |
| MCP refuses a write | Check Edit mode, editing permissions and the current revision. |

[Back to the project](../README.md) · [Illustrated district tour](District/README.md)
