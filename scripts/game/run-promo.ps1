<#
.SYNOPSIS
    Promotion run: takes the Steam Workshop / Ko-fi pictures of the Dao of Creation mod (3844723387/ModProject/SteamImg) in a
    run of their own, instead of picking them from the test runs.
.DESCRIPTION
    Runs (run-autotest.ps1 -Promo) the scenarios with "promo" pictures in 3844723387/tests/scenarios.json (test scenarios,
    or tool scenarios TR-xx written only for pictures), with no check panel over the screenshots, in a 1600x900 window by
    default. A promotion run only starts once confirmed: at the prompt, or -ConfirmTools. collect-promo.ps1 then copies the
    marked screenshots (without the window frame) to SteamImg/promo-<version>/promo_<scenario>_<name>.jpg (one folder per
    version of the mod, "promoVersion" of the scenario; under 2 MB, the Steam limit); the captions stay in scenarios.json,
    read by the promo viewer (promo-viewer/index.html).
    The test runs no longer write SteamImg, and a promotion run does not write scenario-status.json (not a test run).

    To add a picture: a "promo" entry on the scenario ({ "step", "nth", "name", "caption" }, docs/DaoOfCreation/04-Autotest.md)
    and its "promoVersion".

.PARAMETER Version
    Only the pictures of these versions ("promoVersion" of scenarios.json, e.g. 0.0.1: SteamImg/promo-0.0.1).
.PARAMETER Scenario
    Only the pictures of these scenarios (e.g. TT-01).
.PARAMETER Name
    Only the scenarios having one of these promo names (e.g. title-screen).
.PARAMETER Window
    Game window size (default 1600x900, as every autotest run: 16:9 for the Workshop pictures).
.PARAMETER PassThru
    Other parameters of run-autotest.ps1 (e.g. @{ Save = 'AutoTest'; Deploy = $true }).

.EXAMPLE
    .\scripts\game\run-promo.ps1 -Deploy
.EXAMPLE
    .\scripts\game\run-promo.ps1 -Version 0.0.1 -Save AutoTest -Deploy -ConfirmTools
    # every picture of the 0.0.1 folder
.EXAMPLE
    .\scripts\game\run-promo.ps1 -Scenario TT-01 -ConfirmTools
    # the pictures of TT-01 only: SteamImg/promo-0.0.1/promo_TT-01_*.jpg
.EXAMPLE
    .\scripts\game\run-promo.ps1 -Name title-screen -Save AutoTest
.EXAMPLE
    .\scripts\game\run-promo.ps1 -List
    # the promo pictures, their scenario and whether SteamImg has them
#>
param(
    [string[]]$Version,
    [string[]]$Scenario,
    [string[]]$Name,
    [string]$Window = '1600x900',
    [string]$Save,
    [switch]$Deploy,
    [switch]$List,
    [int]$Timeout = 3600,
    [switch]$ConfirmTools,
    [hashtable]$PassThru = @{}
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$defs = (Get-Content (Join-Path $repo '3844723387\tests\scenarios.json') -Raw -Encoding UTF8 | ConvertFrom-Json).scenarios
$names = @($Name | Where-Object { $_ } | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$scenarioIds = @($Scenario | Where-Object { $_ } | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToUpper() } | Where-Object { $_ })
$versions = @($Version | Where-Object { $_ } | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$steamImg = Join-Path $repo '3844723387\ModProject\SteamImg'

$pictures = foreach ($d in $defs | Where-Object { $_.PSObject.Properties['promo'] }) {
    if ($scenarioIds.Count -gt 0 -and $scenarioIds -notcontains $d.id) { continue }
    foreach ($p in $d.promo) {
        if ($names.Count -gt 0 -and $names -notcontains $p.name) { continue }
        # promo-<version>/promo_<scenario>_<name>.jpg: one folder per version of the mod (collect-promo.ps1)
        $ver = if ($d.PSObject.Properties['promoVersion'] -and $d.promoVersion) { $d.promoVersion } else { 'other' }
        if ($versions.Count -gt 0 -and $versions -notcontains $ver) { continue }
        $file = "promo-$ver\promo_$($d.id)_$($p.name).jpg"
        [pscustomobject]@{ Scenario = $d.id; Version = $ver; Kind = $d.kind; Name = $p.name; File = $file; Step = $p.step; Nth = $p.nth
            InSteamImg = Test-Path (Join-Path $steamImg $file); Caption = $p.caption }
    }
}
if (-not $pictures) { throw "No promo picture$(if ($versions) { " of version $($versions -join ', ')" })$(if ($scenarioIds) { " of $($scenarioIds -join ', ')" })$(if ($names) { " named $($names -join ', ')" }) in scenarios.json" }
if ($List) { $pictures | Format-Table Scenario, Version, File, Step, Nth, InSteamImg, Caption -AutoSize; return }

$ids = @($pictures | Select-Object -ExpandProperty Scenario -Unique)
Write-Host "Promotion run: $($pictures.Count) picture(s) from $($ids.Count) scenario(s): $($ids -join ', ')" -ForegroundColor Cyan

# a promotion run (long, records the game) starts only once the user confirmed it, as the tool scenarios: at the
# prompt in an interactive terminal, -ConfirmTools otherwise (the test scenarios with promo pictures included)
if (-not $ConfirmTools) {
    $interactive = [Environment]::UserInteractive -and -not [Console]::IsInputRedirected -and $Host.Name -eq 'ConsoleHost'
    if (-not $interactive) { Write-Host "Promotion run: not run without the user's confirmation (add -ConfirmTools)." -ForegroundColor Yellow; exit 0 }
    if ((Read-Host "Run the promotion scenario(s) $($ids -join ', ') (long, records the game)? [y/N]") -notmatch '^(y|yes)$') { exit 0 }
}

$args2 = @{ Promo = $true; Scenario = $ids; Window = $Window; Timeout = $Timeout }
if ($Save) { $args2.Save = $Save }
if ($Deploy) { $args2.Deploy = $true }
$args2.ConfirmTools = $true   # confirmed above
# a picture of the pre-test TP-01 (character creation) needs a new character: run-autotest skips TP-01 otherwise
if ($ids -contains 'TP-01' -and -not $Save) { $args2.NewCharacter = $true }
foreach ($k in $PassThru.Keys) { $args2[$k] = $PassThru[$k] }
& (Join-Path $PSScriptRoot 'run-autotest.ps1') @args2
$code = $LASTEXITCODE

$missing = @($pictures | Where-Object { -not (Test-Path (Join-Path $steamImg $_.File)) })
if ($missing) { Write-Host "Not taken: $(($missing | ForEach-Object File) -join ', ')" -ForegroundColor Yellow }
Write-Host "SteamImg: $steamImg (promo viewer: promo-viewer/index.html)"
exit $code
