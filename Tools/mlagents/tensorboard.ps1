$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$TbExe = Join-Path $ScriptDir ".venv\Scripts\tensorboard.exe"

if (-not (Test-Path $TbExe)) {
    Write-Host "[ERROR] tensorboard tidak ditemukan di $TbExe" -ForegroundColor Red
    exit 1
}

Write-Host "Membuka TensorBoard di http://localhost:6006 (logdir: results)" -ForegroundColor Cyan
& $TbExe --logdir results --port 6006
