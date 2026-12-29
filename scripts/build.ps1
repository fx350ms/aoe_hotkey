# Biên dịch AoE Hotkey Mod ra build\dsound.dll (32-bit) và build\AoE-Hotkey-Config.exe (UI cấu hình)
# Cách dùng:
#   powershell -ExecutionPolicy Bypass -File scripts\build.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\build.ps1 -DeployTo "D:\repos\AOE\game_files"
param([string]$DeployTo = "")
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$venvPy = Join-Path $root '.venv\Scripts\python.exe'
$parentVenvPy = Join-Path (Split-Path -Parent $root) '.venv\Scripts\python.exe'

if (Test-Path $venvPy) {
    $py = $venvPy
} elseif (Test-Path $parentVenvPy) {
    $py = $parentVenvPy
} else {
    Write-Host "Tạo môi trường ảo .venv và cài đặt dependencies (ziglang, pefile, capstone)..."
    python -m venv (Join-Path $root '.venv')
    & (Join-Path $root '.venv\Scripts\pip.exe') install -r (Join-Path $root 'requirements.txt')
    $py = $venvPy
}

$buildDir = Join-Path $root 'build'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null

# 1. Biên dịch DLL (dsound.dll 32-bit)
$outDll = Join-Path $buildDir 'dsound.dll'
$srcC   = Join-Path $root 'src\aoe_hotkey.c'
$srcDef = Join-Path $root 'src\dsound.def'

Write-Host "1/2 Đang biên dịch $outDll bằng Zig..."
& $py -m ziglang cc -target x86-windows-gnu -shared -O2 -s -Wall -Wextra `
    -o $outDll $srcC $srcDef -luser32 -lkernel32
if ($LASTEXITCODE -ne 0) { throw "Biên dịch dsound.dll thất bại (exit code $LASTEXITCODE)" }
Write-Host "    OK: $outDll ($((Get-Item $outDll).Length) bytes)"

# 2. Biên dịch ứng dụng giao diện cấu hình (AoE-Hotkey-Config.exe)
$outExe = Join-Path $buildDir 'AoE-Hotkey-Config.exe'
$srcCs  = Join-Path $root 'app\AoEHotkeyConfig.cs'
$csc    = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'

if (Test-Path $csc) {
    Write-Host "2/2 Đang biên dịch $outExe bằng .NET csc.exe..."
    & $csc /nologo /target:winexe /optimize+ /codepage:65001 `
        /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$outExe" $srcCs
    if ($LASTEXITCODE -ne 0) { throw "Biên dịch AoE-Hotkey-Config.exe thất bại (exit code $LASTEXITCODE)" }
    Write-Host "    OK: $outExe ($((Get-Item $outExe).Length) bytes)"
} else {
    Write-Warning "Không tìm thấy $csc — bỏ qua bước biên dịch AoE-Hotkey-Config.exe"
}

if ($DeployTo) {
    if (-not (Test-Path $DeployTo)) { throw "Không tìm thấy thư mục đích: $DeployTo" }
    $dstDll = Join-Path $DeployTo 'dsound.dll'
    $oldDll = Join-Path $DeployTo 'dsound_mod_cu.dll'
    Remove-Item $oldDll -Force -ErrorAction SilentlyContinue
    try {
        Copy-Item $outDll $dstDll -Force -ErrorAction Stop
    } catch {
        Rename-Item $dstDll 'dsound_mod_cu.dll'
        Copy-Item $outDll $dstDll -Force
    }
    $dstIni = Join-Path $DeployTo 'aoe_hotkey.ini'
    if (-not (Test-Path $dstIni)) {
        Copy-Item (Join-Path $root 'aoe_hotkey.ini') $dstIni
    }
    Write-Host "Đã chép dsound.dll vào: $DeployTo"
}
