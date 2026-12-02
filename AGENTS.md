# Xerox workspace instructions

- Xerox owns Udon Graph tooling, Story Pack, its sample worlds, and their verification. This repository has its own Git work. Keep product source and release files on G:.
- The editable demo is `Hosts/VRChatDemo`. Use Unity 2022.3.22f1 and VRChat Worlds 3.10.6 for the verified release. Use disposable G: hosts for tests. Keep VRChat testing local or private.
- Preserve UPM identifiers, assembly names, serialized types, and existing Unity asset metadata across compatible releases.
- Treat `Library`, `Logs`, `Temp`, local SDK dependencies, and runtime witnesses as generated state. Restore pinned dependencies through `Tools/RestoreUnityDependencies.py`.
- Follow the canonical LapArt [shared rules](G:/LapArt/.claude/SHARED-RULES.md) and [G-only launcher](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/storage-g-only-audit/Invoke-G-Only.ps1). Run Unity only with the verified G storage configuration and shared host lease.
- New releases go under `G:/LapArt/output/Xerox/releases`. New verification goes under `G:/LapArt/output/Xerox/verification`. Keep historical evidence at its recorded paths.
