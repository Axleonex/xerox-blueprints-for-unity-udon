---
id: PF-XEROX-SEPARATION-20261202
status: verified_vcc_registration_pending
date: 2026-12-02
owner: Xerox
---

# PortalFlow and Xerox separation implementation plan

[LapArt plan registry](G:/LapArt/.planning/PLAN-REGISTRY.md) · [Registry JSON](G:/LapArt/.planning/PLAN-REGISTRY.json) · [Xerox Story Pack tracker](G:/LapArt/Projects/PortalFlow/Xerox/PLAN.md) · [Xerox qualification checkpoint](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/CHECKPOINT.md)

> **For the executing agent.** Use the canonical plan router and follow its actual execution lane. Preserve the phase checks, scope of approval, and release boundaries below.

**Goal.** Give Xerox its own source repository, Unity projects, package builds, and release folder on G:. A creator should be able to install Xerox and optional Story Pack in a VRChat Worlds project independently of PortalFlow.

**Architecture.** PortalFlow owns publishing, conversion, and its existing add-ons. Xerox owns the Udon tooling, Story Pack, sample worlds, and their verification. Separate the source, projects, and distribution first. Keep the package identifiers used by existing Unity projects during the move.

**Toolchain.** For Xerox, reproduce the verified Unity 2022.3.22f1 and VRChat Worlds 3.10.6 combination first. PortalFlow uses its own existing project pins. Test with UPM tarballs and the pinned VRChat SDK. A separate VCC package listing can follow if needed.

**Execution checkpoint.** The standalone packages, editable demo, upgrade, Story Pack, and both PortalFlow host checks passed. Creator Companion project-list registration is pending because the installed companion stores that data on C:. [Current verification results](G:/LapArt/output/Xerox/verification/PF-XEROX-SEPARATION-20261202/RESULTS.md)

## Current ownership and evidence

| Item | Verified source or baseline | Destination |
| --- | --- | --- |
| PortalFlow publishing and conversion | [Core package](G:/LapArt/Projects/PortalFlow/Core/package.json), Git repository on branch `wip/08-conversion-lowering` at `802a9d5` when inventoried | Keep the Core repository and its PortalFlow hosts in place. |
| Existing PortalFlow add-ons | [PremiumTools](G:/LapArt/Projects/PortalFlow/PremiumTools) has its own Git history. Legacy Visual Novel depends on Core, and Visual Novel for VRChat depends on legacy Visual Novel. | Keep both legacy packages with PortalFlow. Xerox owns the separate Story Pack. |
| Xerox base | [The verified help.103 archive and receipt](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/identity-stockref-581/input-any-key-down-help103-1503/CANDIDATE.json). The archive was built from a prior verified archive plus specific edits. | `G:/LapArt/Projects/Xerox/Packages/com.portalflow.xerox/` |
| Xerox Story Pack and tools | [Story Pack manifest](G:/LapArt/Projects/PortalFlow/Xerox/com.portalflow.xerox.story/package.json) and [Xerox tools](G:/LapArt/Projects/PortalFlow/Xerox/Tools). The story dependency points to Xerox help.103. | `G:/LapArt/Projects/Xerox/Packages/com.portalflow.xerox.story/` and `G:/LapArt/Projects/Xerox/Tools/` |
| Three Ways to Talk demo | [Current Unity package](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NPC-DEMO-20261201/ThreeWaysToTalk.unitypackage) and [verification host](G:/LapArt/output/PortalFlow/verification/PF-XEROX-STORY-20261201/Host). The host installs the two Xerox tarballs and resolves the VRChat SDK. | `G:/LapArt/Projects/Xerox/Hosts/VRChatDemo/` for the editable demo. Keep the demo `.unitypackage` as a separate release artifact. |
| Qualification and historical receipts | [Xerox qualification history](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110) and [Story Pack closeout](G:/LapArt/output/PortalFlow/verification/PF-XEROX-STORY-20261201/RESULTS.md) | Preserve their existing paths. Send new qualification receipts to `G:/LapArt/output/Xerox/verification/`. |

`Core-xerox-native-udon-plan` is a linked worktree registered under Core Git, and its package manifest identifies `com.portalflow.core`. Its planning history is evidence. Establish Xerox base source provenance independently before treating any checkout as the source for help.103. The audit recorded the archive hash and the exact changes from the parent package.

The current independence is already functional at the package level. The Story Pack demo host declares `com.portalflow.xerox` and `com.portalflow.xerox.story` with no `com.portalflow.core`. The split moves source ownership and build workflow out of the inherited folder structure. [Demo host manifest](G:/LapArt/output/PortalFlow/verification/PF-XEROX-STORY-20261201/Host/Packages/manifest.json)

## Target layout

~~~text
G:/LapArt/Projects/
  PortalFlow/
    Core/
    PremiumTools/
    Hosts/                       PortalFlow Unity work
  Xerox/                         Independent Git repository
    Packages/
      com.portalflow.xerox/
      com.portalflow.xerox.story/
    Hosts/
      VRChatDemo/                Editable Three Ways to Talk Unity project
    Tools/
    Fixtures/
      LegacyStory/
    README.md
    AGENTS.md
G:/LapArt/output/Xerox/
  releases/<release-id>/          Xerox and Story Pack tarballs, demo .unitypackage, checksums
  verification/<run-id>/         Disposable Unity hosts, logs, and validation receipts
~~~

Use **Xerox** and **Xerox Story Pack** as the public display names. Keep `com.portalflow.xerox` and `com.portalflow.xerox.story` as compatibility identifiers in the first independent release. Preserve the script namespaces, assembly names, serialized types, event names, and GUIDs. The Story Pack has package-path references in [StoryPrefabBaker](G:/LapArt/Projects/PortalFlow/Xerox/com.portalflow.xerox.story/Editor/StoryPrefabBaker.cs:20) and [StoryWindow](G:/LapArt/Projects/PortalFlow/Xerox/com.portalflow.xerox.story/Editor/StoryWindow.cs:16). Its packer derives missing metadata GUIDs from the current package ID and file path. Use the verified shipped metadata as the starting point. [Story Pack packer](G:/LapArt/Projects/PortalFlow/Xerox/Tools/RunValidation.ps1:54) · [Unity asset metadata](https://docs.unity3d.com/2022.3/Documentation/Manual/AssetMetadata.html)

If independent technical IDs become a product requirement, handle that as a separate compatibility release after the split. Test a replacement install in an existing project and verify package lookups, assembly names, GUIDs, prefabs, Udon graphs, and Unity save and reopen. Use one version of the package assets per host during the transition.

## Phase 1. Freeze the exact inputs

- [ ] **1.1 Record a baseline manifest.** Create `G:/LapArt/output/Xerox/verification/PF-XEROX-SEPARATION-20261202/baseline.json`. Record source roots, repository identities, editor and SDK pins, loaded package IDs, tarball member hashes, and all shipped `.meta` GUIDs. Identify active Unity/VRChat processes and any qualification resource holds before staging. Record PortalFlow’s Core and PremiumTools Git heads and current host manifests.
- [ ] **1.2 Establish the Xerox base source.** Locate a Git source only if its package payload can be matched to the verified help.103 release and its archived build chain. If none matches, unpack the verified help.103 tarball into disposable G: staging and use its exact members as the initial source import. Record the import provenance, license notices, and parent receipt. Preserve case and line endings. Treat the historic package build scripts as reproducibility evidence. [Verified build recipe](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/identity-stockref-581/input-any-key-down-help103-1503/build_package.py)
- [ ] **1.3 Verify the writable baseline before relocation.** Record the package checksums independently. Expected results are the hashes listed below. If an active release has advanced, reconcile it with its own receipt and record the new baseline before staging.

| Archive | Observed SHA-256 at planning time |
| --- | --- |
| Xerox help.103 | `cea36c22a1dee9098a498dd2636ac3ea9ce04043ce0eef515ce9958afdadb2c5` |
| Story Pack 0.1.1 | `aff3b8fc4c7c12725c8daaf016dc873ce58938d072abf10af6849a0bcf533232` |
| Three Ways to Talk with the side panel | `f32763a3029f4db642c9151a0e34df72def067389a96b859a0bb505623fbff6d` |

[PowerShell] Baseline checksum example. Run from G:.

~~~powershell
$history = 'G:/LapArt/output/PortalFlow/verification'
$baseRun = "$history/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/identity-stockref-581/input-any-key-down-help103-1503"
Get-FileHash -Algorithm SHA256 -LiteralPath @(
    "$baseRun/com.portalflow.xerox-0.2.0-preview.72-axis626-help.103.tgz",
    "$history/PF-XEROX-STORY-20261201/com.portalflow.xerox.story-0.1.1.tgz",
    "$history/PF-XEROX-NPC-DEMO-20261201/ThreeWaysToTalk.unitypackage"
)
~~~

## Phase 2. Stage Xerox independently

- [ ] **2.1 Create the independent root.** Create `G:/LapArt/Projects/Xerox/` and initialize its Git metadata independently of Core and PremiumTools. Retain verified Xerox source history if it exists. Otherwise use an import with the verified archive and its provenance recorded. Copy the Xerox-owned code, docs, test tools, and assets into the target paths above. Keep the legacy source roots available for restoration during staging.
- [ ] **2.2 Preserve shipped asset identity.** Compare every base package member to help.103. Put the Story Pack source alongside its matching shipped `.meta` files from 0.1.1. Change its packer to carry those metadata files through. Preserve the current GUID derivation for new files if the packer still generates metadata. Compare both initial release payloads to their verified baselines before rebranding or feature changes.
- [ ] **2.3 Remove active dependencies on the old workspace.** Update the relocated `Tools/RunValidation.ps1` to resolve its source from the new root and accept explicit G: host, output, and verification-tool paths. Keep the host and output relationship consistent with the existing [validation scope check](G:/LapArt/Projects/PortalFlow/Xerox/Tools/StoryPackValidation.cs:364), or update both in the same change and rerun the scope check. Copy the [legacy importer fixture](G:/LapArt/Projects/PortalFlow/Hosts/VNUdonHost/Assets/PortalFlowVNQualification/OperatedSample.graph.asset) into `Fixtures/LegacyStory/` with its `.meta` and provenance. Confirm the legacy import test passes with the fixture alone. Route live outputs and disposable hosts under `G:/LapArt/output/Xerox/`.
- [ ] **2.4 Keep the verified storage rules.** Run through the [G-only launcher](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/storage-g-only-audit/Invoke-G-Only.ps1) with the same verified junctions, scoped resource lease, and cache redirects. Accept a configuration parameter for the shared launcher and guard instead of copying stateful audit and lease files. Update the new root’s instructions with the G-only rules. Do not transfer live application-data stores.

## Phase 3. Separate the Unity projects and release paths

- [ ] **3.1 Open a Xerox-owned demo project.** Create `Hosts/VRChatDemo` on G: from a clean compatible VRChat Worlds project. Pin Unity 2022.3.22f1 and Worlds 3.10.6. Import the current demo archive and keep its scene, source assets, models, selected compiled programs, and metadata. Keep generated caches and runtime witnesses out of the tracked demo. Register the new project path in Creator Companion only after the new folder opens. [Creator Companion project management](https://vcc.docs.vrchat.com/vpm/)
- [ ] **3.2 Point development manifests to the intended package roots.** In the new demo `Packages/manifest.json`, use `file:../../../Packages/com.portalflow.xerox` and `file:../../../Packages/com.portalflow.xerox.story` for the editable package folders. Let Unity resolve and regenerate its project lockfile. Keep the SDK controlled by the new host’s VPM configuration. For release verification, create disposable projects referencing the newly built tarballs on G:. Unity resolves local relative package paths from the project’s `Packages` directory. [Unity local package paths](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-localpath.html) · [VPM Resolver](https://vcc.docs.vrchat.com/vpm/resolver/)
- [ ] **3.3 Make the release self-contained.** Build Xerox base and Story Pack separately from the new root. Place both archives, the optional demo `.unitypackage`, exact version and hash records, and setup instructions under `G:/LapArt/output/Xerox/releases/<release-id>/`. Keep the demo scene content out of both required packages. After source parity, set the base package’s display name to **Xerox** and issue a new version for changed package bytes. Update Story Pack’s dependency and version in the same release test. If adding VCC distribution, verify the separate Xerox listing locally before any public release. [VPM package format](https://vcc.docs.vrchat.com/vpm/packages/)

## Phase 4. Prove independence and compatibility

| Install or upgrade case | Expected result |
| --- | --- |
| Clean Xerox base project | No Core or legacy Visual Novel packages resolve. Open the official Udon Graph, verify Finder and a Blueprint-style workflow, and save and reopen a stock caller. |
| Clean Xerox base plus Story Pack | Open and bake a story. Import and reopen Three Ways to Talk. Verify Bex’s two stock routes, Tero’s conditional candle response, and all 17 of Lock’s room actions in a local or private VRChat test. |
| Copy of an existing Xerox world using the earlier tarballs | Replace the tarball references using the same package IDs. Scene, prefab, script and Udon graph references still resolve after reopening. Compare the expected events and serialized data. |
| Existing PortalFlow TestHost and VRChatHost | The manifests resolve their existing Core path independently of the new Xerox repository. Run their established smoke checks on their own recorded Unity versions. |
| Optional legacy import fixture | The Story Pack importer opens and converts the frozen legacy graph in a Xerox-only host, and the host remains free of the legacy Visual Novel runtime packages. |

- [ ] **4.1 Inspect direct and resolved dependencies.** Run the check below after the clean install matrix. Validate VPM and embedded manifests as well as the UPM lock. The same prefix in a package ID carries no dependency by itself.
- [ ] **4.2 Run the existing test witnesses.** Use the relocated Story Pack validation entry points and the `TestNpcDemo.ReopenAndLocalTest` witness. Record the editor build, SDK, archive hashes, reference check, package closure, and markers. Compare qualification evidence without reopening past owner sign-offs or granting new platform test credit. Keep VRChat testing local or private. [Demo runtime baseline](G:/LapArt/output/PortalFlow/verification/PF-XEROX-NPC-DEMO-20261201/bex-sticky-notes/client-proof/BEX-TOPICS-RUNTIME-PASS.json)
- [ ] **4.3 Review the clean checkout test.** A clone of the new Xerox root plus its released archives must recreate the demo and tests using G: resources. Verify that the build can proceed with the old PortalFlow source directory unavailable to the build environment. Resolve any tool-path and runtime-package leakage before cutover.

[PowerShell] Check the relocated demo’s resolved package closure after Unity imports it.

~~~powershell
$hostPackages = 'G:/LapArt/Projects/Xerox/Hosts/VRChatDemo/Packages'
$ids = foreach ($name in 'manifest.json','packages-lock.json','vpm-manifest.json') {
    $path = Join-Path $hostPackages $name
    if (Test-Path -LiteralPath $path) {
        $doc = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        foreach ($section in 'dependencies','locked') {
            if ($doc.$section) { $doc.$section.PSObject.Properties.Name }
        }
    }
}
$ids += Get-ChildItem -LiteralPath $hostPackages -Directory | ForEach-Object {
    $path = Join-Path $_.FullName 'package.json'
    if (Test-Path -LiteralPath $path) {
        (Get-Content -LiteralPath $path -Raw | ConvertFrom-Json).name
    }
}
$forbidden = @($ids | Where-Object {
    $_ -eq 'com.portalflow.core' -or $_ -like 'com.portalflow.visualnovel*' -or
    $_ -eq 'com.portalflow.crosspublishing'
})
if ($forbidden.Count) { throw "PortalFlow packages resolved: $($forbidden -join ', ')" }
foreach ($required in 'com.portalflow.xerox','com.portalflow.xerox.story','com.vrchat.worlds') {
    if ($ids -notcontains $required) { throw "Missing dependency: $required" }
}
'PASS Xerox demo package closure'
~~~

## Phase 5. Cut over and preserve rollback

- [ ] **5.1 Update active references.** Point launchers, setup guides, test commands, and future evidence records at `G:/LapArt/Projects/Xerox` and `G:/LapArt/output/Xerox`. Update the old PortalFlow Xerox README or plan entry with the new owner path and links to historical receipts. Keep the previous source as a recovery snapshot during cutover. Update the registry and handoff when ownership actually changes.
- [ ] **5.2 Record what was verified.** Save source paths and Git revisions, the independently resolved package lists, release and asset checksums, and the test receipts together. The split passes when both products resolve and run independently, and an existing Xerox world copy opens using the new release.
- [ ] **5.3 Restore if a phase fails.** Restore the previous manifest and lockfile together from the recorded preimage and reinstall the exact prior tarballs. Reopen the original Unity project at its prior path using its recorded SDK and editor. Keep the failed result in the new verification folder so the retry has evidence. Retire the historical source copy only after the rollback path and cutover are verified.

**Scope of this document.** The owner approved the local migration. The release uses the existing package identifiers and the recorded recovery inputs.
