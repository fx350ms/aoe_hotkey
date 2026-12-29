# Cài đặt / gỡ bỏ AoE Hotkey Mod vào thư mục game AoE HD
#   Cài: powershell -ExecutionPolicy Bypass -File scripts\install.ps1 [-GameDir "D:\...\game_files"]
#   Gỡ : powershell -ExecutionPolicy Bypass -File scripts\install.ps1 -Uninstall [-GameDir "..."]
param([switch]$Uninstall, [string]$GameDir = "")
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$modDll = Join-Path $root 'build\dsound.dll'
$sampleIni = Join-Path $root 'aoe_hotkey.ini'

function Test-GameDir($d) {
    $d -and ((Test-Path (Join-Path $d 'empires.exe')) -or (Test-Path (Join-Path $d 'EMPIRESX.EXE')))
}

function Pick-GameDir {
    Add-Type -AssemblyName System.Windows.Forms
    $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
    $dlg.Description = 'Chọn thư mục game AoE HD (chứa empires.exe hoặc EMPIRESX.EXE)'
    $dlg.ShowNewFolderButton = $false
    if ($dlg.ShowDialog() -ne 'OK') { return $null }
    return $dlg.SelectedPath
}

if (-not $GameDir) { $GameDir = Pick-GameDir }
if (-not (Test-GameDir $GameDir)) { throw "Thư mục không hợp lệ (không thấy empires.exe hoặc EMPIRESX.EXE): $GameDir" }

# Một số bản (XArena) đặt dsound.dll trong data\, bản khác đặt ở thư mục gốc
$dllDir = if (Test-Path (Join-Path $GameDir 'data\dsound.dll')) { Join-Path $GameDir 'data' } else { $GameDir }
$target = Join-Path $dllDir 'dsound.dll'
$backup = Join-Path $dllDir 'dsound_o.dll'

if ($Uninstall) {
    if (Get-Process -Name 'empires*' -ErrorAction SilentlyContinue) {
        throw "Hãy thoát game trước khi gỡ mod."
    }
    if (Test-Path $backup) {
        Copy-Item $backup $target -Force
        Remove-Item $backup -Force
        Write-Host "Đã khôi phục dsound.dll gốc."
    } elseif (Test-Path $target) {
        Remove-Item $target -Force
        Write-Host "Đã xóa dsound.dll của mod."
    }
    Remove-Item (Join-Path $dllDir 'dsound_mod_cu.dll') -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path $GameDir 'aoe_hotkey.log') -Force -ErrorAction SilentlyContinue
    Write-Host "Đã gỡ AoE Hotkey Mod (giữ lại aoe_hotkey.ini nếu bạn muốn dùng lại)."
} else {
    if (-not (Test-Path $modDll)) {
        Write-Host "Chưa có build\dsound.dll, tự động biên dịch..."
        & (Join-Path $PSScriptRoot 'build.ps1')
    }
    if ((Test-Path $target) -and -not (Test-Path $backup)) {
        # Chỉ sao lưu nếu chưa có bản gốc (tránh sao lưu đè mod cũ)
        Copy-Item $target $backup
    }
    $old = Join-Path $dllDir 'dsound_mod_cu.dll'
    Remove-Item $old -Force -ErrorAction SilentlyContinue
    try {
        Copy-Item $modDll $target -Force -ErrorAction Stop
    } catch {
        Rename-Item $target 'dsound_mod_cu.dll'
        Copy-Item $modDll $target -Force
    }
    $dstIni = Join-Path $GameDir 'aoe_hotkey.ini'
    if (-not (Test-Path $dstIni)) {
        Copy-Item $sampleIni $dstIni
    }
    Write-Host "Đã cài AoE Hotkey Mod vào: $GameDir"
}
