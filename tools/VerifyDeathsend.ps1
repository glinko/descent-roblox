# Run from a checkout with LFS objects present. Uses the signed-in owner's existing license.
[CmdletBinding()]
param(
    [string] $Editor = $env:UNITY_EDITOR,
    [switch] $SimulationOnly,
    [int] $TimeoutSeconds = 1200
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'Unity'
$buildDir = Join-Path $root 'Builds'
$logs = Join-Path $buildDir ('Checks\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$player = Join-Path $buildDir 'Windows\DEATHSEND.exe'
$version = (Select-String -LiteralPath "$project\ProjectSettings\ProjectVersion.txt" -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value

function Invoke-UnityCheck {
    param([string]$Stage,[string]$Executable,[string[]]$Options,[string]$Marker)
    $log = Join-Path $logs "$Stage.log"
    $arguments = $Options + @('-logFile', $log)
    $quoted = ($arguments | ForEach-Object { '"' + $_ + '"' }) -join ' '
    Write-Output "Starting $Stage. Log in $log"
    $process = Start-Process -FilePath $Executable -ArgumentList $quoted -PassThru -WindowStyle Hidden
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        # Only the unattended process started here. Never touch an interactive Editor session.
        $process.Kill()
        throw "$Stage timed out. Inspect $log"
    }
    if ($process.ExitCode -eq 198) { throw "Unity requires an active Editor license. See $log" }
    if ($process.ExitCode -ne 0) { throw "$Stage failed with exit code $($process.ExitCode). See $log" }
    if (-not (Test-Path -LiteralPath $log) -or
        -not (Select-String -LiteralPath $log -SimpleMatch -Pattern $Marker -Quiet)) {
        throw "Missing $Stage success marker. Inspect $log"
    }
    if (Select-String -LiteralPath $log -Pattern 'error CS[0-9]+|Shader error in|^Unhandled [Ee]xception|^[A-Za-z.]+Exception:|^Assertion failed' -Quiet) {
        throw "Error in $log"
    }
    Write-Output "$Stage passed"
}

Push-Location -LiteralPath $root
try {
    New-Item -Path $logs -ItemType Directory -Force | Out-Null
    if (-not $SimulationOnly) {
        if (-not $Editor) {
            $Editor = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
            $local = Join-Path (Split-Path $root -Parent) "Tools\EditorPortable\$version\Editor\Unity.exe"
            if (-not (Test-Path -LiteralPath $Editor) -and (Test-Path -LiteralPath $local)) { $Editor = $local }
        }
        if (-not (Test-Path -LiteralPath $Editor -PathType Leaf)) { throw "Provide -Editor with the full path to Unity $version" }
        $Editor = (Resolve-Path -LiteralPath $Editor).Path
        $editorVersion = (Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion
        if (-not $editorVersion.StartsWith($version)) { throw "Expected $version, got $editorVersion" }
        $lock = Join-Path $project 'Temp\UnityLockfile'
        if (Test-Path -LiteralPath $lock) {
            # A failed launch can leave a file behind. Unity itself handles stale files.
            try { $handle = [IO.File]::Open($lock,'Open','Read','None'); $handle.Dispose() }
            catch [IO.IOException] { throw 'Close the open project before running verification.' }
        }
    }
    & python -B tools/StageFlight.py | Tee-Object -FilePath "$logs\Assets.log"
    if ($LASTEXITCODE -ne 0) { throw 'Asset staging failed. Verify git lfs pull.' }
    & dotnet run --project Checks -c Release | Tee-Object -FilePath "$logs\Simulation.log"
    if ($LASTEXITCODE -ne 0 -or -not (Select-String -LiteralPath "$logs\Simulation.log" -Pattern '^PASS: \d+ checks$' -Quiet)) {
        throw 'Simulation failed.'
    }
    if ($SimulationOnly) { Write-Output 'Simulation only. Editor Play and Windows Player have not run.'; return }
    $base = @('-batchmode','-projectPath',$project,'-force-d3d11')
    Invoke-UnityCheck 'Play' $Editor ($base + @('-dsVerify','-executeMethod','Deathsend.EditorTools.BuildFlight.PlayTest')) 'DEATHSEND VERIFY PASS'
    Invoke-UnityCheck 'Build' $Editor ($base + @('-quit','-executeMethod','Deathsend.EditorTools.BuildFlight.Windows')) 'DEATHSEND: '
    if (-not (Test-Path -LiteralPath $player)) { throw "Missing $player" }
    Invoke-UnityCheck 'Player' $player @('-dsVerify','-screen-width','1280','-screen-height','720','-screen-fullscreen','0') 'DEATHSEND VERIFY PASS'
    Write-Output "Windows Player verified. Check captures and audio before distribution. Logs in $logs"
}
finally { Pop-Location }
