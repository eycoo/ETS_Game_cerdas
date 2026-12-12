param(
    [string]$RunId = "capy_collector_v1",
    [switch]$Force,
    [switch]$Resume
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$VenvLearn = Join-Path $ScriptDir ".venv\Scripts\mlagents-learn.exe"
$ConfigPath = Join-Path $ScriptDir "capy_mlagent.yaml"

if (-not (Test-Path $VenvLearn)) {
    Write-Host "[ERROR] mlagents-learn tidak ditemukan di $VenvLearn" -ForegroundColor Red
    Write-Host "Jalankan setup terlebih dahulu: .\Tools\mlagents\setup_env.ps1" -ForegroundColor Yellow
    exit 1
}

$ArgsList = @($ConfigPath, "--run-id=$RunId")
if ($Force) { $ArgsList += "--force" }
if ($Resume) { $ArgsList += "--resume" }

Write-Host "=========================================================" -ForegroundColor Cyan
Write-Host "  Unity ML-Agents Training — CapyCollector (PPO)" -ForegroundColor Cyan
Write-Host "  Config : $ConfigPath" -ForegroundColor White
Write-Host "  Run ID : $RunId" -ForegroundColor White
Write-Host "  Setelah muncul 'Listening on port 5004', tekan PLAY di Unity!" -ForegroundColor Green
Write-Host "=========================================================" -ForegroundColor Cyan

& $VenvLearn @ArgsList
