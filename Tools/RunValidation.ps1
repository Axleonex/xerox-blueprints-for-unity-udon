param(
    [Parameter(Mandatory)][ValidateSet('Package','Prepare','Reopen','LocalTest','Simulate')][string]$Phase,
    [Parameter(Mandatory)][string]$ReleasePath,
    [string]$OutputPath,
    [string]$HostPath,
    [string]$StorageAuditPath,
    [string]$ResourceGuardPath,
    [switch]$LocalBatch
)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$xerox=Split-Path $PSScriptRoot -Parent
if($Phase -eq 'Package'){
    & python -B (Join-Path $PSScriptRoot 'BuildPackages.py') --output $ReleasePath
    exit $LASTEXITCODE
}
foreach($value in @($OutputPath,$HostPath,$StorageAuditPath,$ResourceGuardPath)){
    if([string]::IsNullOrWhiteSpace($value)){throw 'Specify output, host, storage audit, and resource guard paths.'}
}
$out=[IO.Path]::GetFullPath($OutputPath)
$hostPath=[IO.Path]::GetFullPath($HostPath)
$audit=[IO.Path]::GetFullPath($StorageAuditPath)
$editor='G:/Tools/Unity/Hub/Editor/2022.3.22f1/Editor/Unity.exe'
$source=Join-Path $xerox 'Packages/com.portalflow.xerox.story'
$released=Get-Content -LiteralPath (Join-Path $ReleasePath 'PACKAGES.json') -Raw | ConvertFrom-Json
$story=$released.'com.portalflow.xerox.story'
$base=$released.'com.portalflow.xerox'
$archive=Join-Path $ReleasePath $story.archive
foreach($path in @($source,$out,$hostPath,$audit,$ReleasePath,$ResourceGuardPath,$env:TEMP,$env:TMPDIR,$env:UPM_CACHE_ROOT,$env:DOTNET_CLI_HOME,$env:NUGET_PACKAGES,$env:PYTHONPYCACHEPREFIX)){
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
    if($Phase -in @('Prepare','Reopen')){
        if(Get-QualificationBlockingWorkload -HostPath $hostPath -EditorOnly){throw 'The story validation project is already open.'}
    } elseif(Get-Process -Name Unity,VRChat -ErrorAction SilentlyContinue) {
        throw 'Another Unity or VRChat process is active.'
    }
}

. "$PSScriptRoot/WaitOwnedUnityExit.ps1"
. $ResourceGuardPath
RequireIdle
if ((Digest $archive) -cne $story.sha256 -or (Digest (Join-Path $ReleasePath $base.archive)) -cne $base.sha256) {
    throw 'Release archive checksums differ from the release manifest.'
}
if (!(Test-Path -LiteralPath (Join-Path $hostPath 'Assets/Editor'))) {throw 'Prepare a disposable Unity host first.'}
if (!(Test-Path -LiteralPath $out)) {New-Item -ItemType Directory -Path $out | Out-Null}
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
$legacy=Join-Path $xerox "Fixtures/LegacyStory/OperatedSample.graph.asset"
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
$env:XEROX_STORY_VALIDATION_OUTPUT=$out
$env:XEROX_STORY_VALIDATION_HOST=$hostPath
$env:XEROX_STORY_VERSION=$story.version
$env:XEROX_BASE_VERSION=$base.version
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
    if($Phase -in @('Prepare','Reopen')){$arguments+=@('--burst-disable-compilation')}
    $proc=Start-Process -FilePath $editor -ArgumentList $arguments -WorkingDirectory $hostPath -WindowStyle Hidden -PassThru
    $null=$proc.Handle
    $birth=$proc.StartTime.ToUniversalTime().Ticks
    Receipt "$Phase-$runId-PROCESS.json" @{pid=$proc.Id;birth_ticks=$birth;phase=$Phase;log=$editorLog;archive_sha256=(Digest $archive)}
    $shutdownForced=Wait-OwnedUnityExit $proc $editorLog
    Receipt "$Phase-$runId-EXIT.json" @{pid=$proc.Id;birth_ticks=$birth;phase=$Phase;exit_code=$proc.ExitCode;forced_shutdown=$shutdownForced;log=$editorLog}
    Write-Output "$Phase exit $($proc.ExitCode) $editorLog"
    exit $proc.ExitCode
} finally {
    if($proc){$proc.Dispose()}
    Exit-QualificationHostLease $lease
}
