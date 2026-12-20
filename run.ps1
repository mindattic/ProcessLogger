#Requires -Version 5.1
<#
.SYNOPSIS
    ProcessLogger's run menu: 1) Redeploy  2) Run Debug  3) Run Release  (the MindAttic standard, MAT-T279).

.DESCRIPTION
    A thin wrapper over the shared deploy-lib.ps1 (Invoke-AppRun). run.bat beside it (written by deploy-lib.ps1's
    Write-RunBat) opens the same menu on a double-click.
      1) Redeploy     builds the Electron viewer (ProcessLogger.Electron.exe with its UiHost), the background logger
                      (ProcessLogger.Cli.exe) and the WPF viewer (ProcessLogger.Frontend.exe, until parity) in Release
                      and deploys them to <Release folder>\ProcessLogger (what /release does)
      2) Run Debug    npm run dev in src\ProcessLogger.Electron (the viewer against a Debug UiHost); extra arguments
                      pass through. Debug is never deployed.
      3) Run Release  <Release folder>\ProcessLogger\ProcessLogger.Electron.exe, started the way a double-click would
                      start it
    Picks combine: 13 is Deploy & Run.

    .agent\publish.json makes this an electron plan with the logger and the WPF viewer beside it. The override block
    below only names the viewer. Start the logger from the same folder (ProcessLogger.Cli.exe; Windows shows a UAC
    prompt).

.EXAMPLE
    .\run.ps1                    the menu
    .\run.ps1 -Redeploy -RunRelease
    .\run.ps1 -Redeploy -DryRun  print what would be built and launched, do nothing
#>
param(
    [switch]$Redeploy,
    [switch]$RunDebug,
    [switch]$RunRelease,
    [switch]$DryRun,
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$AppArgs = @()
)
$ErrorActionPreference = 'Stop'

$Override = @{
    Exe = 'ProcessLogger.Electron.exe'
}

function Find-DeployLib {
    if ($env:MINDATTIC_DEPLOY_LIB -and (Test-Path -LiteralPath $env:MINDATTIC_DEPLOY_LIB)) { return $env:MINDATTIC_DEPLOY_LIB }
    $roots = @()
    $d = $PSScriptRoot
    while ($d) { $roots += $d; $d = Split-Path -Parent $d }
    $roots += 'D:\Projects\MindAttic'
    foreach ($r in $roots) {
        foreach ($rel in 'MindAttic.Agency\shared\deploy-lib.ps1', 'mindattic-agent-standard\shared\deploy-lib.ps1') {
            $p = Join-Path $r $rel
            if (Test-Path -LiteralPath $p) { return $p }
        }
    }
    throw 'deploy-lib.ps1 not found: clone MindAttic.Agency beside this repo, or set MINDATTIC_DEPLOY_LIB to its path.'
}

. (Find-DeployLib)
Invoke-AppRun -Repo $PSScriptRoot -Redeploy:$Redeploy -RunDebug:$RunDebug -RunRelease:$RunRelease `
    -DryRun:$DryRun -AppArgs $AppArgs -Override $Override
