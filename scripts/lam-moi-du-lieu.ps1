# Làm mới dữ liệu mô phỏng đến thời điểm hiện tại rồi xóa CSDL để lần chạy web tiếp theo nạp lại.
#   - Lead / ChiTietLead / LichSuChamSoc của file Excel (chốt 03/11/2026 06:00) giữ nguyên.
#   - Từ 03/11/2026 đến bây giờ: mô phỏng tư vấn viên chăm sóc lead hằng ngày, lead mới, lead chốt kết quả...
#   - Điểm dự đoán chấm bằng mô hình đã huấn luyện (ml-service/models).
# Dừng ứng dụng web trước khi chạy. Cách dùng:  .\scripts\lam-moi-du-lieu.ps1  [-Den "2026-11-20T09:00:00"]
param([string]$Den)
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Parent $PSScriptRoot)
$py = "ml-service\.venv\Scripts\python.exe"
if (-not (Test-Path $py)) { throw "Chưa có môi trường Python. Chạy .\scripts\chay-local.ps1 một lần trước." }
$env:PYTHONIOENCODING = "utf-8"
if ($Den) { & $py tools\seed\generate_seed.py --den $Den } else { & $py tools\seed\generate_seed.py }
if ($LASTEXITCODE -ne 0) { throw "Sinh dữ liệu thất bại." }
dotnet tool restore | Out-Null
dotnet ef database drop --force --project src\TIW.Crm.Data --startup-project src\TIW.Crm.Web
Write-Host "Đã làm mới dữ liệu và xóa CSDL. Chạy .\scripts\chay-local.ps1 để nạp lại." -ForegroundColor Green
