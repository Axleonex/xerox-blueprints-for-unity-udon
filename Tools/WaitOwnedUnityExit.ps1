
function Wait-OwnedUnityExit([Diagnostics.Process]$Process,[string]$LogPath) {
    $deadline=[DateTime]::UtcNow.AddMinutes(20)
    while(!$Process.WaitForExit(5000)){
        if([DateTime]::UtcNow -ge $deadline){throw "Owned Unity process $($Process.Id) still running. Log $LogPath"}
        $log=Get-Item -LiteralPath $LogPath -ErrorAction SilentlyContinue
        if(!$log -or $log.LastWriteTimeUtc -gt [DateTime]::UtcNow.AddMinutes(-2)){continue}
        $last=Get-Content -LiteralPath $LogPath -Tail 6
        if($last -match 'Application\.Shutdown\.DevConnections'){
            if(!$Process.HasExited){$Process.Kill()}
            if(!$Process.WaitForExit(15000)){throw "Owned Unity process $($Process.Id) did not exit after shutdown."}
            return $true
        }
    }
    return $false
}
