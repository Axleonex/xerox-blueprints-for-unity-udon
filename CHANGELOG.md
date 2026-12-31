# Changelog

All notable changes to Xerox are documented in this file.

## [0.4.0] - 2026-12-31

### Packages
- `com.portalflow.xerox` **0.4.0** (MIT)
- `com.portalflow.xerox.story` **0.3.0** (MIT)
- `com.portalflow.xerox.mcp` **0.4.0** (MIT)
- `com.portalflow.xerox.suite` **0.4.0** (MIT)

### Added
- **Xerox Effect Graph / Blueprint Shader compiler** (`XeroxEffectGraph`, `XeroxEffectCompiler`, `XeroxEffectWindow`) included in the `com.portalflow.xerox` release archive.
- **1-click VRChat Creator Companion (VPM) listing** hosted on GitHub Pages (`https://axleonex.github.io/xerox-blueprints-for-unity-udon/index.json`) with the `com.portalflow.xerox.suite` metapackage.
- **Core Skills and Domain Packs** catalog under `skills/` (10 standalone agent skills including MCP Udon Authoring, Blueprint Recipes, Udon Networking, Udon Diagnostics, Story Pack NPC & World Wiring, Xerox Blueprint Shaders, Xerox Particles, World UI, Audio & Animation, and Player Zones & Pickups).
- **Light Museum & four illustrated lessons** (`docs/lessons/`) plus the full-panel zoom reader in the demo world.

## [0.3.0] - 2026-12-25

### Packages
- `com.portalflow.xerox` **0.3.0** (MIT)
- `com.portalflow.xerox.story` **0.2.0** (MIT)
- `com.portalflow.xerox.mcp` **0.3.0** (MIT)

### Added
- Unity Package Manager Git URL installation instructions (`?path=/Packages/...#v0.3.0`) and prebuilt release tarballs (`PACKAGES.json`, `.tgz` archives, and `XeroxMcpServer.py`) on GitHub Releases.
- `LICENSE` at repository root and per-package `LICENSE.md` files (MIT across all three packages), plus `license`, `repository`, `documentationUrl`, `changelogUrl`, and `licensesUrl` metadata in every `package.json`.
- `Packages/com.portalflow.xerox.mcp/README.md`.
- `defineConstraints` and `versionDefines` (`XEROX_STORY_HAS_WORLDS` for `com.vrchat.worlds` `[3.10.6,4.0.0)`) on `Xerox.Story.Editor.asmdef` and `Xerox.Story.Runtime.asmdef` so Story Pack skips compilation cleanly when the VRChat Worlds SDK is not installed yet.
- Portable `.codex/config.toml.example`.

### Changed
- Removed hardcoded `G:` drive restrictions from `XeroxMcpEditor.cs`, `Tools/XeroxMcpServer.py`, and `Tools/BuildPackages.py` so Xerox MCP and package builds work from any local drive or OS path while keeping local-mailbox symlink safety checks intact.
- Replaced machine-specific `G:` paths in `README.md`, `docs/XEROX-MANUAL.md`, and package READMEs with portable examples.
- Removed `.codex/config.toml` containing maintainer-specific local paths in favor of `.codex/config.toml.example`.
