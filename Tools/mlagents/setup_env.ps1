$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$VenvDir = Join-Path $ScriptDir ".venv"

Write-Host "[1/2] Membuat virtual environment Python 3.10 di $VenvDir..." -ForegroundColor Cyan
uv venv --python 3.10 $VenvDir

Write-Host "[2/2] Memasang mlagents==1.1.0 dan tensorboard..." -ForegroundColor Cyan
uv pip install --python (Join-Path $VenvDir "Scripts\python.exe") mlagents==1.1.0 tensorboard "setuptools<81"

Write-Host "[SELESAI] Jalankan training dengan: .\Tools\mlagents\train.ps1 -Force" -ForegroundColor Green
