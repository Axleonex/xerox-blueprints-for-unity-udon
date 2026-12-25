# Changelog

All notable changes to Xerox are documented in this file.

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
