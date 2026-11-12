# Xóa CSDL TIW_CRM để lần chạy ứng dụng tiếp theo tạo lại và nạp lại dữ liệu mô phỏng ban đầu.
# Dừng ứng dụng web trước khi chạy script này.
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Parent $PSScriptRoot)
dotnet tool restore | Out-Null
dotnet ef database drop --force --project src\TIW.Crm.Data --startup-project src\TIW.Crm.Web
Write-Host "Đã xóa CSDL. Chạy lại .\scripts\chay-local.ps1 để tạo mới." -ForegroundColor Green
