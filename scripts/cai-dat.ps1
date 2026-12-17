# Cài đặt môi trường để chạy TIW CRM trên một máy mới (chạy một lần sau khi clone repo).
# Cách dùng (PowerShell, tại thư mục gốc repo):
#     .\scripts\cai-dat.ps1              # kiểm tra công cụ, dò SQL Server, tạo cấu hình, cài gói .NET + Python
#     .\scripts\cai-dat.ps1 -CaiThieu    # như trên, tự cài bằng winget những gì còn thiếu (.NET SDK 9, Python 3.12, SQL Server Express)
#     .\scripts\cai-dat.ps1 -Docker      # dùng SQL Server chạy trong Docker (docker-compose.yml) thay cho SQL Server cài trên máy
#     .\scripts\cai-dat.ps1 -GhiDe       # tạo lại appsettings.Local.json kể cả khi đã có
#     .\scripts\cai-dat.ps1 -Notebook    # cài thêm gói để mở notebook mô hình (matplotlib, seaborn, Jupyter)
# Xong thì nháy đúp Mo-TIW-CRM.cmd (hoặc chạy .\scripts\chay-local.ps1) để mở ứng dụng.
# Mo-TIW-CRM.cmd chạy lần đầu trên máy vừa clone (chưa có appsettings.Local.json) sẽ tự gọi script này với -CaiThieu.
param([switch]$CaiThieu, [switch]$Docker, [switch]$GhiDe, [switch]$Notebook)
$ErrorActionPreference = "Stop"
$goc = Split-Path -Parent $PSScriptRoot
Set-Location $goc
$cauHinh = Join-Path $goc "src\TIW.Crm.Web\appsettings.Local.json"

function Viet([string]$s, [string]$mau = "Cyan") { Write-Host "==> $s" -ForegroundColor $mau }
function Co-Lenh([string]$ten) { return [bool](Get-Command $ten -ErrorAction SilentlyContinue) }
function Lam-MoiPath {
    $env:Path = [Environment]::GetEnvironmentVariable("Path", "Machine") + ";" + [Environment]::GetEnvironmentVariable("Path", "User")
}
function Cai-Winget([string]$id, [string]$ten) {
    if (-not (Co-Lenh winget)) { throw "Không có winget để tự cài $ten. Hãy cài thủ công rồi chạy lại script." }
    Viet "Cài $ten bằng winget ($id)..."
    winget install --id $id -e --silent --accept-package-agreements --accept-source-agreements
    Lam-MoiPath
}

# ---------------------------------------------------------------- .NET SDK 9
function Sdk9 { if (Co-Lenh dotnet) { @(dotnet --list-sdks) | Where-Object { $_ -match "^9\." } | Select-Object -Last 1 } }
if (-not (Sdk9)) {
    if ($CaiThieu) { Cai-Winget "Microsoft.DotNet.SDK.9" ".NET SDK 9" }
    if (-not (Sdk9)) { throw "Chưa có .NET SDK 9. Cài tại https://dotnet.microsoft.com/download/dotnet/9.0 hoặc chạy lại với -CaiThieu." }
}
Viet ".NET SDK: $(Sdk9)" "Green"

# ---------------------------------------------------------------- Python 3.12+ (gói ghim trong requirements.txt cần >= 3.12)
function Tim-Python {
    foreach ($lenh in @("python", "py")) {
        if (Co-Lenh $lenh) {
            $ban = & $lenh --version 2>&1
            if ($ban -match "Python 3\.(\d+)" -and [int]$Matches[1] -ge 12) { return $lenh }
        }
    }
    return $null
}
$py = Tim-Python
if (-not $py) {
    if ($CaiThieu) { Cai-Winget "Python.Python.3.12" "Python 3.12"; $py = Tim-Python }
    if (-not $py) { throw "Chưa có Python 3.12 trở lên. Cài tại https://www.python.org/downloads/ (tick 'Add python.exe to PATH') hoặc chạy lại với -CaiThieu." }
}
Viet "Python: $(& $py --version 2>&1)" "Green"

# ---------------------------------------------------------------- SQL Server -> appsettings.Local.json
function Chuoi([string]$server) { return "Server=$server;Database=TIW_CRM;Trusted_Connection=True;TrustServerCertificate=True" }
$chuoiKetNoi = $null
if ($Docker) {
    if (-not (Co-Lenh docker)) { throw "Chưa cài Docker Desktop (https://www.docker.com/products/docker-desktop)." }
    Viet "Khởi động SQL Server trong Docker (docker compose up -d)..."
    docker compose up -d
    for ($i = 0; $i -lt 60; $i++) {
        $tt = docker inspect -f "{{.State.Health.Status}}" tiw-crm-sql 2>$null
        if ($tt -eq "healthy") { break }
        Start-Sleep -Seconds 3
    }
    $chuoiKetNoi = "Server=localhost,1433;Database=TIW_CRM;User Id=sa;Password=TiwCrm@2026;TrustServerCertificate=True"
} else {
    $dichVu = Get-Service -ErrorAction SilentlyContinue | Where-Object { $_.Name -eq "MSSQLSERVER" -or $_.Name -like 'MSSQL$*' }
    $macDinh = $dichVu | Where-Object Name -eq "MSSQLSERVER" | Select-Object -First 1
    $express = $dichVu | Where-Object Name -eq 'MSSQL$SQLEXPRESS' | Select-Object -First 1
    $khac = $dichVu | Where-Object { $_.Name -like 'MSSQL$*' } | Select-Object -First 1
    if ($macDinh) { $chuoiKetNoi = Chuoi "localhost" }
    elseif ($express) { $chuoiKetNoi = Chuoi "localhost\SQLEXPRESS" }
    elseif ($khac) { $chuoiKetNoi = Chuoi ("localhost\" + $khac.Name.Substring(6)) }
    elseif ((Co-Lenh sqllocaldb) -and ((sqllocaldb info) -match "MSSQLLocalDB")) {
        sqllocaldb start MSSQLLocalDB | Out-Null
        $chuoiKetNoi = Chuoi "(localdb)\MSSQLLocalDB"
    } elseif ($CaiThieu) {
        Cai-Winget "Microsoft.SQLServer.2022.Express" "SQL Server 2022 Express"
        $chuoiKetNoi = Chuoi "localhost\SQLEXPRESS"
    } else {
        throw "Không tìm thấy SQL Server trên máy. Cài SQL Server (bản Express miễn phí), chạy lại với -CaiThieu, hoặc dùng -Docker."
    }
    $chay = $dichVu | Where-Object Status -ne "Running"
    foreach ($d in $chay) { Viet "Dịch vụ $($d.Name) đang dừng, thử khởi động..." "Yellow"; try { Start-Service $d.Name } catch { Write-Warning "Không khởi động được $($d.Name): $_" } }
}
if ((Test-Path $cauHinh) -and -not $GhiDe) {
    Viet "Giữ nguyên cấu hình đã có: src\TIW.Crm.Web\appsettings.Local.json (chạy lại với -GhiDe để tạo mới)" "Green"
} else {
    $json = @{ ConnectionStrings = @{ CrmDb = $chuoiKetNoi } } | ConvertTo-Json -Depth 3
    [IO.File]::WriteAllText($cauHinh, $json, (New-Object Text.UTF8Encoding($false)))
    Viet "Đã tạo src\TIW.Crm.Web\appsettings.Local.json: $chuoiKetNoi" "Green"
}

# ---------------------------------------------------------------- gói .NET + công cụ EF
Viet "Khôi phục công cụ và gói .NET, build solution..."
dotnet tool restore
dotnet build TIW.Crm.sln -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "Build không thành công." }

# ---------------------------------------------------------------- môi trường Python cho dịch vụ dự đoán
$venv = Join-Path $goc "ml-service\.venv"
if (-not (Test-Path "$venv\Scripts\python.exe")) {
    Viet "Tạo môi trường Python ml-service\.venv..."
    & $py -m venv $venv
}
Viet "Cài gói Python (ml-service\requirements.txt)..."
& "$venv\Scripts\python.exe" -m pip install --disable-pip-version-check -q -r ml-service\requirements.txt
if ($LASTEXITCODE -ne 0) { throw "Cài gói Python không thành công (xem lỗi pip ở trên)." }
if ($Notebook) {
    Viet "Cài gói cho notebook (ml-service\requirements-notebook.txt)..."
    & "$venv\Scripts\python.exe" -m pip install --disable-pip-version-check -q -r ml-service\requirements-notebook.txt
    if ($LASTEXITCODE -ne 0) { throw "Cài gói notebook không thành công." }
    Viet "Mở notebook: ml-service\.venv\Scripts\jupyter lab ml-service\notebooks\KLTN_mo_hinh_du_doan_chuyen_doi.ipynb (VS Code: chọn kernel ml-service\.venv)" "Green"
}
if (-not (Test-Path "ml-service\models\mo_hinh_chuyen_doi.joblib")) {
    Viet "Chưa có file mô hình, huấn luyện lại từ dữ liệu..."
    Push-Location ml-service; & "$venv\Scripts\python.exe" train.py; Pop-Location
}

Viet "Cài đặt xong. Nháy đúp Mo-TIW-CRM.cmd (hoặc chạy .\scripts\chay-local.ps1) để mở http://localhost:5080. Tài khoản dùng thử: thuha / Tiw@2026" "Green"
