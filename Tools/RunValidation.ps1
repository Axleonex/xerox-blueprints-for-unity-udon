param(
    [Parameter(Mandatory)][ValidateSet('Package','Prepare','Reopen','LocalTest','Simulate')][string]$Phase,
    [switch]$LocalBatch
)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$xerox=Split-Path $PSScriptRoot -Parent
$project=Split-Path $xerox -Parent
$out='G:/LapArt/output/PortalFlow/verification/PF-XEROX-STORY-20261201'
$hostPath=Join-Path $out 'Host'
$source=Join-Path $xerox 'com.portalflow.xerox.story'
$version='0.1.1'
$archive=Join-Path $out "com.portalflow.xerox.story-$version.tgz"
$editor='G:/Tools/Unity/Hub/Editor/2022.3.22f1/Editor/Unity.exe'
$audit='G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/storage-g-only-audit'
foreach($path in @($source,$out,$hostPath,$env:TEMP,$env:TMPDIR,$env:UPM_CACHE_ROOT,$env:DOTNET_CLI_HOME,$env:NUGET_PACKAGES,$env:PYTHONPYCACHEPREFIX)){
    if([string]::IsNullOrWhiteSpace($path) -or [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($path)) -cne 'G:\'){
        throw 'Run through the verified G-only launcher.'
    }
}
$migration=Get-Content -LiteralPath "$audit/MIGRATION-VERIFIED.json" -Raw | ConvertFrom-Json
if($migration.status -cne 'PASS' -or $migration.moves.Count -ne 4){throw 'G stores are unavailable.'}
foreach($move in $migration.moves){
    $junction=Get-Item -LiteralPath $move.source -Force
    if($junction.LinkType -cne 'Junction' -or [IO.Path]::GetFullPath($junction.Target[0]) -cne [IO.Path]::GetFullPath($move.physical_target)){
        throw 'A required app-data junction changed.'
    }
}
$vrchatStore=$migration.moves | Where-Object {$_.physical_target -ieq 'G:\LapArt\app-data\vrchat-client'}
if(!$vrchatStore){throw 'VRChat client data redirect was not recorded.'}
$env:XEROX_STORY_CLIENT_LOGICAL=$vrchatStore.source
$env:XEROX_STORY_CLIENT_PHYSICAL=$vrchatStore.physical_target
$gi=Get-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AppData/LocalLow/Unity/Caches/GiCache') -Force
if($gi.LinkType -cne 'Junction' -or [IO.Path]::GetPathRoot([string]$gi.Target[0]) -cne 'G:\'){
    throw 'The Unity GI cache must resolve physically to G.'
}
$utf8=[Text.UTF8Encoding]::new($false)
function Digest($path){(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()}
function Receipt($name,$payload){[IO.File]::WriteAllText((Join-Path $out $name),($payload|ConvertTo-Json -Depth 7)+[Environment]::NewLine,$utf8)}
function RequireIdle {
    if(Get-Process -Name Unity,VRChat -ErrorAction SilentlyContinue){ throw 'Another Unity or VRChat process is active.' }
}

RequireIdle
if($Phase -eq 'Package'){
    $model=Get-Content -LiteralPath "$source/package.json" -Raw | ConvertFrom-Json
    if($model.name -cne 'com.portalflow.xerox.story' -or $model.version -cne $version){throw 'Unrecognized story package.'}
    $inputs=Get-ChildItem -LiteralPath $source -Recurse -File | Where-Object {$_.Name -notlike '*.meta'}
    if($inputs.Count -lt 13){throw 'The story package source is incomplete.'}
    $stage=Join-Path $out ('package-stage-'+[Guid]::NewGuid().ToString('N'))
    $stagedPackage=Join-Path $stage 'package'
    New-Item -ItemType Directory -Path $stagedPackage | Out-Null
    $digest=[Security.Cryptography.SHA256]::Create()
    try{
        function Add-Meta($relative,$destination,$importer){
            $bytes=$utf8.GetBytes("com.portalflow.xerox.story/$relative")
            $guid=([BitConverter]::ToString($digest.ComputeHash($bytes))).Replace('-','').ToLowerInvariant().Substring(0,32)
            $lines=@('fileFormatVersion: 2',"guid: $guid")
            if($importer -eq 'Folder'){
                $lines+=@('folderAsset: yes','DefaultImporter:','  externalObjects: {}')
            } elseif($importer -eq 'MonoImporter'){
                $lines+=@('MonoImporter:','  externalObjects: {}','  serializedVersion: 2','  defaultReferences: []','  executionOrder: 0','  icon: {instanceID: 0}')
            } else {
                $lines+=@(($importer+':'),'  externalObjects: {}')
            }
            $lines+=@('  userData:','  assetBundleName:','  assetBundleVariant:')
            [IO.File]::WriteAllLines("$destination.meta",$lines,$utf8)
        }
        $files=[ordered]@{}
        foreach($folder in @('Editor','Runtime')){
            $dest=Join-Path $stagedPackage $folder
            New-Item -ItemType Directory -Path $dest | Out-Null
            Add-Meta $folder $dest 'Folder'
        }
        foreach($item in $inputs | Sort-Object FullName){
            $relative=$item.FullName.Substring($source.Length+1).Replace('\','/')
            $dest=Join-Path $stagedPackage $relative
            Copy-Item -LiteralPath $item.FullName -Destination $dest
            $files[$relative]=Digest $dest
            $importer=switch($item.Extension){'.cs'{'MonoImporter'} '.asmdef'{'AssemblyDefinitionImporter'} default{'DefaultImporter'}}
            Add-Meta $relative $dest $importer
        }
        $next=Join-Path $stage 'story-pack.tgz'
        & 'C:/Windows/System32/tar.exe' -czf $next -C $stage package
        if($LASTEXITCODE -ne 0){throw 'Story pack archive failed.'}
        if(Test-Path -LiteralPath $archive){
            $prior=Digest $archive
            $backup=Join-Path $out "com.portalflow.xerox.story-$version.$prior.tgz"
            if(!(Test-Path -LiteralPath $backup)){Copy-Item -LiteralPath $archive -Destination $backup}
            [IO.File]::Replace($next,$archive,(Join-Path $stage 'previous.tgz'))
        }else{[IO.File]::Move($next,$archive)}
        Receipt 'PACKAGE.json' @{path=$archive;sha256=(Digest $archive);files=$files;status='PACKAGED_ON_G'}
        Write-Output "PACKAGED $(Digest $archive)"
    } finally {$digest.Dispose()}
    exit 0
}

if (!(Test-Path -LiteralPath $archive)) {throw 'Build the local package archive first.'}
$playerSettings=Join-Path $hostPath 'ProjectSettings/ProjectSettings.asset'
if (Test-Path -LiteralPath $playerSettings) {
    $oldSettings=[IO.File]::ReadAllText($playerSettings)
    if ($oldSettings -match '(?m)^  scriptingDefineSymbols: \{\}\r?$') {
        $newSettings=$oldSettings -replace '(?m)^  scriptingDefineSymbols: \{\}\r?$',
            ('  scriptingDefineSymbols:'+[Environment]::NewLine+'    Standalone: UNITY_POST_PROCESSING_STACK_V2;UDONSHARP;UDON;VRC_SDK_VRCSDK3;VRC_ENABLE_PLAYER_PERSISTENCE')
        Copy-Item -LiteralPath $playerSettings -Destination (Join-Path $out 'PlayerSettings-before-SDK-defines.asset')
        [IO.File]::WriteAllText($playerSettings,$newSettings,$utf8)
    }
}
Copy-Item -LiteralPath "$PSScriptRoot/StoryPackValidation.cs" -Destination "$hostPath/Assets/Editor/StoryPackValidation.cs" -Force
$legacy="$project/Hosts/VNUdonHost/Assets/PortalFlowVNQualification/OperatedSample.graph.asset"
Copy-Item -LiteralPath $legacy -Destination (Join-Path $out 'OperatedSample.graph.asset') -Force
$driver=@'
using UdonSharp;
using UnityEngine;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class StoryProofDriver : UdonSharpBehaviour
{
    public UdonBehaviour CallerA, CallerB, StoryA, StoryB;

    private void Start() { SendCustomEventDelayedSeconds(nameof(Begin), 2f); }

    public void Begin()
    {
        CallerA.SendCustomEvent("_interact");
        if ((int)StoryA.GetProgramVariable("Phase") != 2 || (int)StoryB.GetProgramVariable("Phase") != 0)
        {
            Debug.LogError("XEROX_STORY_PROOF unexpected A/B entry");
            return;
        }

        CallerB.SendCustomEvent("_interact");
        if ((int)StoryB.GetProgramVariable("Phase") != 2)
        {
            Debug.LogError("XEROX_STORY_PROOF unexpected B entry");
            return;
        }

        Debug.Log("XEROX_STORY_PROOF two stock callers isolated");
        SendCustomEventDelayedSeconds(nameof(Options), .35f);
    }

    public void Options()
    {
        StoryA.SendCustomEvent("Advance");
        StoryB.SendCustomEvent("Advance");
        if ((int)StoryA.GetProgramVariable("Phase") != 3 || (int)StoryB.GetProgramVariable("Phase") != 3)
        {
            Debug.LogError("XEROX_STORY_PROOF choices unavailable");
            return;
        }

        SendCustomEventDelayedSeconds(nameof(Choose), .35f);
    }

    public void Choose()
    {
        StoryA.SendCustomEvent("Choice0");
        StoryB.SendCustomEvent("Choice1");
        SendCustomEventDelayedSeconds(nameof(Finish), .35f);
    }

    public void Finish()
    {
        StoryA.SendCustomEvent("Advance");
        StoryB.SendCustomEvent("Advance");
        if ((int)StoryA.GetProgramVariable("Phase") == 5 && (int)StoryB.GetProgramVariable("Phase") == 5)
            Debug.Log("XEROX_STORY_PROOF two local stories completed");
        else
            Debug.LogError("XEROX_STORY_PROOF missing completion");
    }
}
'@
[IO.File]::WriteAllText("$hostPath/Assets/StoryProofDriver.cs",$driver,$utf8)
$env:XEROX_STORY_VALIDATION_OUTPUT=$out.Replace('/','\')
. 'G:/LapArt/output/PortalFlow/verification/PF-XEROX-NATIVE-UDON-20261110/xdi21-runtime-batches/qualification-lanes/ResourceGuard.ps1'
$lease=Enter-QualificationHostLease -HostPath $hostPath -BudgetGB 4
$proc=$null
$started=[DateTime]::UtcNow
$runId=$started.ToString('yyyyMMdd-HHmmss')
$editorLog=Join-Path $out "$Phase-$runId-unity.log"
try {
    RequireIdle
    $arguments=@('-projectPath',('"'+$hostPath+'"'),'-buildTarget','Win64','-job-worker-count','2',
        '-executeMethod',"StoryPackValidation.$Phase",'-logFile',('"'+$editorLog+'"'))
    if($Phase -ne 'LocalTest' -or $LocalBatch){$arguments=@('-batchmode','-force-d3d12')+$arguments}
    else{$arguments=@('-force-d3d11')+$arguments}
    $proc=Start-Process -FilePath $editor -ArgumentList $arguments -WorkingDirectory $hostPath -WindowStyle Hidden -PassThru
    $null=$proc.Handle
    $birth=$proc.StartTime.ToUniversalTime().Ticks
    Receipt "$Phase-$runId-PROCESS.json" @{pid=$proc.Id;birth_ticks=$birth;phase=$Phase;log=$editorLog;archive_sha256=(Digest $archive)}
    if(!$proc.WaitForExit(1200000)){throw "Owned editor did not finish: $($proc.Id)"}
    Receipt "$Phase-$runId-EXIT.json" @{pid=$proc.Id;birth_ticks=$birth;phase=$Phase;exit_code=$proc.ExitCode;log=$editorLog}
    Write-Output "$Phase exit $($proc.ExitCode) $editorLog"
    exit $proc.ExitCode
} finally {
    if($proc){$proc.Dispose()}
    Exit-QualificationHostLease $lease
}
