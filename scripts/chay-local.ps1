# Chạy TIW CRM trên máy local: dịch vụ dự đoán (FastAPI, cổng 8000) + ứng dụng web (ASP.NET Core, cổng 5080).
# Cách dùng (PowerShell, tại thư mục gốc dự án):   .\scripts\chay-local.ps1
# Tham số: -BoQuaML (không chạy dịch vụ dự đoán), -CaiLaiPython (tạo lại môi trường Python)
param([switch]$BoQuaML, [switch]$CaiLaiPython)
$ErrorActionPreference = "Stop"
$goc = Split-Path -Parent $PSScriptRoot
Set-Location $goc

if (-not $BoQuaML) {
    $venv = Join-Path $goc "ml-service\.venv"
    if ($CaiLaiPython -or -not (Test-Path "$venv\Scripts\python.exe")) {
        Write-Host "==> Tạo môi trường Python cho dịch vụ dự đoán..." -ForegroundColor Cyan
        python -m venv $venv
        & "$venv\Scripts\python.exe" -m pip install --disable-pip-version-check -q -r ml-service\requirements.txt
    }
    if (-not (Test-Path "ml-service\models\mo_hinh_chuyen_doi.joblib")) {
        Write-Host "==> Chưa có mô hình, huấn luyện lại từ dữ liệu..." -ForegroundColor Cyan
        Push-Location ml-service; & "$venv\Scripts\python.exe" train.py; Pop-Location
    }
    Write-Host "==> Khởi động dịch vụ dự đoán tại http://127.0.0.1:8000 (cửa sổ riêng)" -ForegroundColor Cyan
    Start-Process -FilePath "$venv\Scripts\python.exe" -ArgumentList "-m", "uvicorn", "app.main:app", "--port", "8000" -WorkingDirectory (Join-Path $goc "ml-service")
}

Write-Host "==> Khởi động ứng dụng web tại http://localhost:5080 (lần đầu sẽ tạo CSDL TIW_CRM và nạp dữ liệu mô phỏng, ~1 phút)" -ForegroundColor Cyan
dotnet run --project src\TIW.Crm.Web --launch-profile http
