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

Use Unity **2022.3.22f1** and VRChat Worlds **3.10.6**. The project's UPM manifest points to the two source packages in this repository. The VPM manifest records the SDK pin. On a workstation provisioned with the exact local G: SDK snapshot, run the following inside the G-only launcher before opening the project.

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
