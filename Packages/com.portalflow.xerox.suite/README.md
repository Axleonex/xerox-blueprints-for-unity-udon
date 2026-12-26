# Xerox Complete Suite

One-click VRChat Creator Companion (VCC / VPM) metapackage that installs all three Xerox packages together in a VRChat Worlds project:

- **Xerox** (`com.portalflow.xerox`) — Blueprint-inspired Udon Graph finder, recipes, and optional Blueprint theme.
- **Xerox Story Pack** (`com.portalflow.xerox.story`) — visual branching dialogue editor and local Udon playback for talking NPCs.
- **Xerox MCP** (`com.portalflow.xerox.mcp`) — local Model Context Protocol bridge for AI assistants.

This package contains no C# scripts or assemblies of its own; it only declares `vpmDependencies` so VCC resolves and installs the full suite in one click.

## Using MCP
To connect an AI assistant to Unity, download `XeroxMcpServer.py` from the [GitHub Releases](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/releases) page (or clone the repo) and follow the [Xerox Manual](https://github.com/Axleonex/xerox-blueprints-for-unity-udon/blob/main/docs/XEROX-MANUAL.md#configure-a-client).

## License
MIT License — see `LICENSE.md`.
