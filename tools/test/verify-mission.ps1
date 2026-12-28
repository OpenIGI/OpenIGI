# Run one campaign scenario in a fresh test process for each selected mission.
# Build Release first. Set IGI_GAME_PATH or IGI2_GAME_PATH to the corresponding installation.
# Example from PowerShell: ./tools/test/verify-mission.ps1 -Title igi1 -Mission 1,3 -Check Replay
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('igi1','igi2')][string] $Title,
    [Parameter(Mandatory)][int[]] $Mission,
    [ValidateSet('Simulate','Outcome','Replay','ClientOutcome','ClientReplay','Verify','Trace','Determinism')][string] $Check = 'Simulate',
    [string] $ArtifactsPath,
    [string] $ResultsDirectory
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$ResultsDirectory) {
    $ResultsDirectory = Join-Path $root "artifacts/mission-checks/$([datetime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff'))"
}
$ResultsDirectory = (New-Item -ItemType Directory -Force -Path $ResultsDirectory).FullName
$first = $Title -eq 'igi1'
$campaign = if ($first) { 1..14 } else { (11..17) + (21..26) + (31..36) }
$project = 'Simulation'
$theory = $true
switch ($Check) {
    'Simulate' {
        $test = "CampaignSimulationTests.$($Title)_advances_without_a_client"
    }
    'Verify' {
        $theory = $false
        $verification = if ($first) {
            @{ 1 = @('Simulation', 'InputVerificationTests.The_depot_run_finishes_and_verifies_without_any_console_commands') }
        } else {
            @{
                15 = @('Parity', 'ReplayTests.Ambush_earns_a_rank_from_keyboard_and_mouse_input_alone')
                31 = @('Parity', 'SequelVerificationTests.The_checker_reproduces_island_assault_and_refuses_assistance_on_public_runs')
            }
        }
        $campaign = @($verification.Keys | Sort-Object)
    }
    'Trace' {
        $project = 'Parity'
        $campaign = if ($first) { 1,3,5,8,14 } else { 21,31 }
        $test = "SimulationTraceTests.$($Title)_mission_draws_as_it_did"
    }
    'Determinism' {
        $project = 'Parity'
        $campaign = if ($first) { 1,3,14 } else { 11,21,31 }
        $test = "DeterminismTests.$($Title)_mission_plays_the_same_drawn_or_only_simulated"
    }
    'Outcome' {
        if ($first) {
            $test = 'MissionOutcomeTests.First_game_completes_the_level_and_reports_the_result_once'
        } else {
            $test = 'MissionOutcomeTests.Second_game_completes_the_level_and_reports_the_result_once'
        }
    }
    'ClientOutcome' {
        if ($first) {
            $project = 'Desktop'
            $test = 'MissionCompletionTests.Mission_can_be_completed'
        } else {
            $project = 'Parity'
            $test = 'Igi2CampaignTests.Second_game_completes_the_level_in_the_client'
        }
    }
    default {
        if ($first) {
            $project = 'Desktop'
            $test = 'ReplayRoundTripTests.A_completed_mission_plays_the_same_from_its_replay'
            if ($Check -eq 'Replay') {
                $test += '_only_simulated'
            } else {
                $test += '&FullyQualifiedName!~only_simulated'
            }
        } else {
            # Each sequel fixture compares both the viewer and the standalone runner.
            $project = 'Parity'
            $campaign = @(21,31)
            $test = 'ReplayTests.Igi2_minute_at_the_controls_plays_the_same_from_its_replay'
        }
    }
}
foreach ($id in $Mission) {
    if ($id -notin $campaign) {
        throw "$Title $Check has fixtures for missions $($campaign -join ', ')."
    }
}

$environment = @{
    DOTNET_GCHeapHardLimit = '100000000' # 4 GiB, hexadecimal as required by the runtime.
    DOTNET_PROCESSOR_COUNT = '3'
    ALSOFT_DRIVERS = 'null'
    OPENIGI_PARITY_UPDATE = $null
    OPENIGI_RATCHET_UPDATE = $null
}
$previous = @{}
try {
    foreach ($key in $environment.Keys) {
        $previous[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key, $environment[$key])
    }

    foreach ($id in $Mission | Select-Object -Unique) {
        if ($Check -eq 'Verify') {
            $project, $test = $verification[$id]
        }
        $name = "OpenIGI.$project.Tests"
        $dll = if ($ArtifactsPath) {
            Join-Path $ArtifactsPath "bin/$name/release/$name.dll"
        } else {
            Join-Path $root "tests/$name/bin/Release/net10.0/$name.dll"
        }
        if (!(Test-Path -LiteralPath $dll)) { throw "Build $name in Release first. Missing $dll" }

        $label = "$Title-m$id-$Check"
        $filter = "FullyQualifiedName~$test"
        if ($theory) {
            $filter += "&DisplayName~mission: $id"
            # VSTest substring matching for 1 must exclude 10 through 14.
            foreach ($other in $campaign) {
                if ($other -ne $id -and "$other".StartsWith("$id")) {
                    $filter += "&DisplayName!~mission: $other"
                }
            }
        }
        Write-Host "Running $label"
        $report = Join-Path $ResultsDirectory "$label.trx"
        if (Test-Path -LiteralPath $report) { throw "Choose a fresh results directory to preserve $report" }
        dotnet vstest $dll "--TestCaseFilter:$filter" "--ResultsDirectory:$ResultsDirectory" "--logger:trx;LogFileName=$label.trx" *> (Join-Path $ResultsDirectory "$label.log")
        $code = $LASTEXITCODE
        if ($code -ne 0 -or !(Test-Path -LiteralPath $report)) {
            Get-Content -LiteralPath (Join-Path $ResultsDirectory "$label.log") -Tail 25
            throw "$label failed with exit code $code. See $ResultsDirectory"
        }

        $counts = ([xml](Get-Content -Raw -LiteralPath $report)).TestRun.ResultSummary.Counters
        if ($counts.total -ne '1' -or $counts.passed -ne '1') {
            throw "$label expected exactly one passing test. Check the game data and $report"
        }
        Write-Host "Passed $label"
    }
} finally {
    foreach ($key in $previous.Keys) {
        [Environment]::SetEnvironmentVariable($key, $previous[$key])
    }
}
