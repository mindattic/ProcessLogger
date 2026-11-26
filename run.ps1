#Requires -Version 5.1
<#
.SYNOPSIS
    ProcessLogger's run menu: 1) Redeploy  2) Run Debug  3) Run Release  (the MindAttic standard, MAT-T279).

.DESCRIPTION
    A thin wrapper over the shared deploy-lib.ps1 (Invoke-AppRun). run.bat beside it (written by deploy-lib.ps1's
    Write-RunBat) opens the same menu on a double-click.
      1) Redeploy     builds both apps to R:\MindAttic\Apps\ProcessLogger\{Debug,Release}
                      Debug   framework-dependent (fast rebuilds, the dev/test copy)
                      Release self-contained single-file win-x64 (no .NET runtime needed)
      2) Run Debug    R:\...\Debug\ProcessLogger.Frontend.exe (the viewer); extra arguments pass through
      3) Run Release  R:\...\Release\ProcessLogger.Frontend.exe, started the way a double-click would start it
    Picks combine: 13 is Deploy & Run.

    ProcessLogger's own differences, in the override block below:
      - Plan publishes both projects into each deploy folder: ProcessLogger.Cli.exe (the background logger,
        requireAdministrator) and ProcessLogger.Frontend.exe (the WPF viewer).
      - Exe is the viewer, so Run Debug / Run Release open it. Start the logger from the same folder
        (ProcessLogger.Cli.exe; Windows shows a UAC prompt).

    Callers from before the shared menu: the old C:\Apps\ProcessLogger\run.bat passes -Force; -Force means -Redeploy
    and -Launch means -RunRelease, so it still deploys and opens the viewer.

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
    [switch]$Force,
    [switch]$Launch,
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$AppArgs = @()
)
$ErrorActionPreference = 'Stop'

$Override = @{
    Exe  = 'ProcessLogger.Frontend.exe'
    Plan = @{ Kind = 'dotnet'; Projects = @(
        "$PSScriptRoot\ProcessLogger.Cli\ProcessLogger.Cli.csproj",
        "$PSScriptRoot\ProcessLogger.Frontend\ProcessLogger.Frontend.csproj") }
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
Invoke-AppRun -Repo $PSScriptRoot -Redeploy:($Redeploy -or $Force) -RunDebug:$RunDebug -RunRelease:($RunRelease -or $Launch) `
    -DryRun:$DryRun -AppArgs $AppArgs -Override $Override
