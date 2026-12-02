param(
  [Parameter(Mandatory)][string]$HostPath,
  [Parameter(Mandatory)][string]$OutputPath,
  [Parameter(Mandatory)][string]$ResourceGuardPath,
  [Parameter(Mandatory)][ValidateSet('2022.3.22f1','2022.3.62f3')][string]$Version,
  [Parameter(Mandatory)][string]$Method,
  [Parameter(Mandatory)][string]$Run,
  [string]$ExpectedPackages = ''
)
$ErrorActionPreference='Stop'
$hostResolved=(Resolve-Path -LiteralPath $HostPath).ProviderPath
$outFull=[IO.Path]::GetFullPath($OutputPath)
foreach($p in @($hostResolved,$outFull,$ResourceGuardPath,$env:TEMP,$env:UPM_CACHE_ROOT)){
    if([string]::IsNullOrEmpty($p) -or [IO.Path]::GetPathRoot([IO.Path]::GetFullPath($p)) -cne 'G:\'){throw 'Run only through the G-only launcher.'}
}
New-Item -ItemType Directory -Path $outFull -Force | Out-Null
. "$PSScriptRoot/WaitOwnedUnityExit.ps1"
. $ResourceGuardPath
if(Get-QualificationBlockingWorkload -HostPath $hostResolved -EditorOnly){throw 'Another Unity workload owns the editor slot.'}
$lease=Enter-QualificationHostLease -HostPath $hostResolved -BudgetGB 4
try{
    $env:XEROX_VERIFY_OUTPUT=$outFull
    $env:XEROX_NPC_OUTPUT=$outFull
    $env:XEROX_EXPECTED_EDITOR=$Version
    $env:XEROX_EXPECTED_PACKAGES=$ExpectedPackages
    $sdkClient=Get-Item -LiteralPath (Join-Path $env:USERPROFILE 'AppData/LocalLow/VRChat/VRChat') -Force
    $env:XEROX_STORY_CLIENT_LOGICAL=$sdkClient.FullName
    $env:XEROX_STORY_CLIENT_PHYSICAL=[string]$sdkClient.Target[0]
    $exe="G:/Tools/Unity/Hub/Editor/$Version/Editor/Unity.exe"
    $log=Join-Path $outFull "$Run-unity.log"
    $arguments=@('-batchmode','-force-d3d12','-buildTarget','Win64','-job-worker-count','2','-projectPath',('"{0}"' -f $hostResolved),'-executeMethod',$Method,'-logFile',('"{0}"' -f $log))
    $process=Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $hostResolved -WindowStyle Hidden -PassThru
    @{pid=$process.Id; birth_utc=$process.StartTime.ToUniversalTime().ToString('o'); log=$log; method=$Method} | ConvertTo-Json | Set-Content (Join-Path $outFull "$Run-PROCESS.json")
    $shutdownForced=Wait-OwnedUnityExit $process $log
    @{pid=$process.Id; result=$process.ExitCode; forced_shutdown=$shutdownForced; end_utc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json | Set-Content (Join-Path $outFull "$Run-EXIT.json")
    exit $process.ExitCode
} finally {
    Exit-QualificationHostLease $lease
}
