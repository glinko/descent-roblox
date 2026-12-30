# Native end-to-end check. Use only the build-under-test, not a regular user profile.
[CmdletBinding()]
param(
    [switch] $Duel,
    [switch] $Rift,
    [string] $Player = (Join-Path $PSScriptRoot '..\Builds\Windows\DEATHSEND.exe'),
    [string] $Logs = (Join-Path $PSScriptRoot ('..\Builds\Checks\Pair-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff')))
)
$ErrorActionPreference = 'Stop'
$Player = (Resolve-Path -LiteralPath $Player).Path
if (Test-Path -LiteralPath $Logs) { throw 'Use a new report folder' }
$folder = (New-Item -ItemType Directory -Path $Logs).FullName
$children = @()
function Start-RacePilot([string] $role) {
    $log = Join-Path $folder "$role.log"
    $options = @("-dsRace$role",'-force-d3d11','-screen-width','960','-screen-height','540',
        '-screen-fullscreen','0','-logFile',$log)
    if ($Duel) { $options += '-dsDuel' }
    if ($Rift) { $options += '-dsRift' }
    $arguments = ($options | ForEach-Object { '"' + $_ + '"' }) -join ' '
    # Like the normal Player checks, use live surfaces for end-of-frame capture.
    Start-Process -FilePath $Player -WorkingDirectory (Split-Path -Parent $Player) -ArgumentList $arguments -PassThru
}
try {
    Write-Output "Pair logs $folder"
    $children += Start-RacePilot 'Host'
    $hostLog = Join-Path $folder 'Host.log'
    $until = (Get-Date).AddSeconds(55)
    while (!(Test-Path -LiteralPath $hostLog) -or !(Select-String -LiteralPath $hostLog -SimpleMatch 'DEATHSEND LOOPBACK READY' -Quiet)) {
        if ($children[0].HasExited -or (Get-Date) -gt $until) { throw "No loopback listener. See $hostLog" }
        Start-Sleep -Milliseconds 250
    }
    $children += Start-RacePilot 'Guest'
    foreach ($child in $children) {
        if (!$child.WaitForExit(170000) -or $child.ExitCode -ne 0) { throw "Player failed. Inspect $folder" }
    }
    $ticks = foreach ($role in 'Host','Guest') {
        $log = Join-Path $folder "$role.log"
        $marker = Select-String -LiteralPath $log -Pattern '^DEATHSEND PAIR PASS winner=2 tick=(\d+) '
        if (!$marker -or (Select-String -LiteralPath $log -Pattern 'Exception:|^ReadPixels was called|^Assertion failed|Shader error' -Quiet)) {
            throw "Check $log"
        }
        Write-Host $marker.Line
        if ($Duel -and $marker.Line -notmatch 'duel=True') { throw 'Duel check did not run' }
        if ($Rift -and $marker.Line -notmatch 'rift=True') { throw 'Rift check did not run' }
        $marker.Matches[0].Groups[1].Value
    }
    if ($ticks.Count -ne 2 -or $ticks[0] -ne $ticks[1]) { throw "Finish mismatch $ticks" }
    Write-Output "PASS both Windows players confirmed the same finish at tick $($ticks[0])"
}
finally {
    foreach ($child in $children) {
        if (!$child.HasExited) { $child.Kill() }
        $child.Dispose()
    }
}
