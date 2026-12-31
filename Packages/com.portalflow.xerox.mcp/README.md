# Xerox MCP (`com.portalflow.xerox.mcp`)

Local Model Context Protocol (MCP) bridge for Unity's official Udon Graph editor, Xerox node/recipe tooling, and Xerox Story Pack.

## Requirements

- **Unity 2022.3** (verified on `2022.3.22f1`)
- **VRChat Worlds SDK** `>=3.10.6 <4.0.0` (`com.vrchat.worlds`)
- **`com.portalflow.xerox`** `0.4.0`
- **`com.portalflow.xerox.story`** `0.3.0`
- **Python 3.10+** (standard library only — no third-party pip packages required)

## Installation

Install `com.portalflow.xerox` and `com.portalflow.xerox.story` first, then install `com.portalflow.xerox.mcp` using one of these methods:

- **VRChat Creator Companion (1-click VPM — Recommended)**: add `https://axleonex.github.io/xerox-blueprints-for-unity-udon/index.json` via the [VPM listing](https://axleonex.github.io/xerox-blueprints-for-unity-udon/) and install **Xerox Complete Suite** or **Xerox MCP**.
- **Unity Package Manager — Git URL**:
  `https://github.com/Axleonex/xerox-blueprints-for-unity-udon.git?path=/Packages/com.portalflow.xerox.mcp#v0.4.0`
- **Unity Package Manager — Tarball**: download `com.portalflow.xerox.mcp-0.4.0.tgz` from [GitHub Releases](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases) and use **Package Manager -> + -> Add package from tarball...**.
- **Unity Package Manager — Local disk**: select `Packages/com.portalflow.xerox.mcp/package.json` via **Add package from disk...**.

Also download `XeroxMcpServer.py` from the release assets (or use `Tools/XeroxMcpServer.py` from a clone of this repository).

## Starting the Bridge

1. Open your VRChat Worlds project in Unity.
2. In the menu bar, choose:
   - **`Tools -> Xerox -> MCP -> Start Read Only`** to allow inspection and validation only, or
   - **`Tools -> Xerox -> MCP -> Start With Editing`** to allow graph/story edits and baking.
3. Choose **`Tools -> Xerox -> MCP -> Stop`** when finished.

The bridge communicates strictly through a local project mailbox inside `Library/XeroxMcp/` (no network ports opened).

## Connecting an MCP Client

Point your MCP client (Codex, Claude Desktop, Cursor, etc.) at `XeroxMcpServer.py` with `--project` set to your Unity project folder:

```toml
[mcp_servers.xerox]
command = "python"
args = ["-B", "/path/to/XeroxMcpServer.py", "--project", "/path/to/YourVRChatWorld"]
```

## Available Tools & Prompts

- **Inspection & Validation**: `xerox_status`, `xerox_catalog`, `xerox_assets`, `xerox_scene_behaviours`, `xerox_inspect`, `xerox_validate`
- **Authoring** (requires *Start With Editing* and `apply=true` with `expected_revision`): `xerox_edit_udon`, `xerox_edit_story`, `xerox_create_graph`, `xerox_bake_story`
- **Prompts**: `wire_udon`, `wire_synced_door`, `branch_dialogue`

See the full **[Xerox Manual](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/blob/main/docs/XEROX-MANUAL.md#connect-an-ai-assistant-with-mcp)** for step-by-step setup and troubleshooting.

## License

MIT License — see `LICENSE.md`.
