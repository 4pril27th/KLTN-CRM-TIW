# Chạy TIW CRM trên máy local: dịch vụ dự đoán (FastAPI, cổng 8000) + ứng dụng web (ASP.NET Core, cổng 5080).
# Cách dùng: nháy đúp file Mo-TIW-CRM.cmd ở thư mục gốc dự án, hoặc trong PowerShell (ở bất kỳ thư mục nào):
#     <thư mục repo>\scripts\chay-local.ps1
# - Lần đầu chạy trên máy vừa clone: tự chạy scripts\cai-dat.ps1 -CaiThieu (cài .NET SDK 9, Python 3.12, SQL Server Express
#   bằng winget nếu còn thiếu; tạo cấu hình; cài gói .NET + Python).
# - App đang chạy sẵn thì script chỉ mở trình duyệt, không chạy bản thứ hai.
# - Trình duyệt tự mở http://localhost:5080 khi web sẵn sàng. Mỗi lần mở app đều phải đăng nhập lại.
# - Dừng app: Ctrl+C trong cửa sổ này; dịch vụ dự đoán chạy ở cửa sổ riêng, đóng cửa sổ đó để dừng.
# Tham số: -BoQuaML (không chạy dịch vụ dự đoán), -CaiLaiPython (tạo lại môi trường Python)
param([switch]$BoQuaML, [switch]$CaiLaiPython)
$ErrorActionPreference = "Stop"
$goc = Split-Path -Parent $PSScriptRoot
Set-Location $goc
$url = "http://localhost:5080"
# Mỗi lần mở app đều bắt đăng nhập lại: trang đăng nhập với moLai=1 bỏ phiên cũ còn sót trong trình duyệt
$urlMo = "$url/TaiKhoan/DangNhap?moLai=1"

function Test-CongDangMo([int]$cong) {
    try { return [bool](Get-NetTCPConnection -LocalPort $cong -State Listen -ErrorAction Stop) } catch { return $false }
}

# Lần đầu chạy trên máy mới (vừa clone): cài công cụ còn thiếu, dò SQL Server, tạo cấu hình riêng, cài gói .NET + Python
if (-not (Test-Path (Join-Path $goc "src\TIW.Crm.Web\appsettings.Local.json"))) {
    Write-Host "==> Lần đầu chạy trên máy này: cài đặt môi trường (scripts\cai-dat.ps1 -CaiThieu)" -ForegroundColor Cyan
    & (Join-Path $PSScriptRoot "cai-dat.ps1") -CaiThieu
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw "Chưa cài .NET SDK 9 (không tìm thấy lệnh dotnet). Chạy .\scripts\cai-dat.ps1 -CaiThieu để cài." }

if (-not $BoQuaML) {
    if (Test-CongDangMo 8000) {
        Write-Host "==> Dịch vụ dự đoán đã chạy sẵn tại http://127.0.0.1:8000" -ForegroundColor Green
    } else {
        $venv = Join-Path $goc "ml-service\.venv"
        if ($CaiLaiPython -or -not (Test-Path "$venv\Scripts\python.exe")) {
            if (-not (Get-Command python -ErrorAction SilentlyContinue)) { throw "Chưa cài Python 3.12+ (không tìm thấy lệnh python). Chạy .\scripts\cai-dat.ps1 -CaiThieu để cài." }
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
}

if (Test-CongDangMo 5080) {
    Write-Host "==> Ứng dụng web đã chạy sẵn, mở $url" -ForegroundColor Green
    Start-Process $urlMo
    return
}

# Chạy ngầm một tiến trình nhỏ: chờ web trả lời (tối đa 3 phút) rồi mở trình duyệt, không chặn cửa sổ này.
$cho = "for (`$i = 0; `$i -lt 180; `$i++) { try { Invoke-WebRequest '$url/TaiKhoan/DangNhap' -UseBasicParsing -TimeoutSec 2 | Out-Null; Start-Process '$urlMo'; break } catch { Start-Sleep -Seconds 1 } }"
$choMaHoa = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($cho))
Start-Process powershell -WindowStyle Hidden -ArgumentList "-NoProfile", "-EncodedCommand", $choMaHoa

Write-Host "==> Khởi động ứng dụng web tại $url (trình duyệt tự mở khi sẵn sàng; lần đầu sẽ tạo CSDL TIW_CRM và nạp dữ liệu mô phỏng, ~1 phút)" -ForegroundColor Cyan
dotnet run --project src\TIW.Crm.Web --launch-profile http
