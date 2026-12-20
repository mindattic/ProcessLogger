#Requires -Version 5.1
<#
.SYNOPSIS
    Starts the deployed logger at every logon, elevated and windowless, and restarts it if it dies (PL-T119).

.DESCRIPTION
    ProcessLogger.Cli.exe needs administrator rights (ETW), so MindAttic.Scheduler's limited-rights tasks cannot
    start it. This registers one task, \MindAttic\ProcessLogger\Logger, for the current user: at logon, highest
    privileges, no time limit, restarted every minute if it fails, never a second copy. It runs the deployed copy
    in <Release folder>\ProcessLogger (deploy it first with .\run.ps1 -Redeploy). Registering an elevated task
    needs administrator rights; from an unelevated shell the script relaunches itself through a UAC prompt.

.EXAMPLE
    .\register-logon.ps1            register (or update) the task
    .\register-logon.ps1 -Start     register it and start the logger now
    .\register-logon.ps1 -Remove    remove the task
#>
param(
    [switch]$Start,
    [switch]$Remove
)
$ErrorActionPreference = 'Stop'

$TaskPath = '\MindAttic\ProcessLogger\'
$TaskName = 'Logger'

function Find-PathsLib {
    $d = $PSScriptRoot
    while ($d) {
        foreach ($rel in 'MindAttic.Agency\shared\paths.ps1', 'mindattic-agent-standard\shared\paths.ps1') {
            $p = Join-Path $d $rel
            if (Test-Path -LiteralPath $p) { return $p }
        }
        $d = Split-Path -Parent $d
    }
    throw 'paths.ps1 not found: clone MindAttic.Agency beside this repo.'
}

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    $argList = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"")
    if ($Start) { $argList += '-Start' }
    if ($Remove) { $argList += '-Remove' }
    $p = Start-Process powershell.exe -Verb RunAs -ArgumentList $argList -Wait -PassThru
    exit $p.ExitCode
}

if ($Remove) {
    Unregister-ScheduledTask -TaskPath $TaskPath -TaskName $TaskName -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "Removed $TaskPath$TaskName."
    return
}

. (Find-PathsLib)
$folder = Join-Path (Get-MindAtticRelease) 'ProcessLogger'
$exe = Join-Path $folder 'ProcessLogger.Cli.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "$exe not found: deploy it first with .\run.ps1 -Redeploy." }

$user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$action = New-ScheduledTaskAction -Execute 'conhost.exe' -Argument "--headless `"$exe`"" -WorkingDirectory $folder
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $user
$taskPrincipal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -RestartCount 999 `
    -RestartInterval (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
Register-ScheduledTask -TaskPath $TaskPath -TaskName $TaskName -Action $action -Trigger $trigger `
    -Principal $taskPrincipal -Settings $settings -Description 'ProcessLogger: records every process start, exit and focus change (PL-T119).' -Force | Out-Null
Write-Host "Registered $TaskPath$TaskName at logon for $user -> $exe"

if ($Start) {
    Start-ScheduledTask -TaskPath $TaskPath -TaskName $TaskName
    Write-Host 'Started the logger.'
}
