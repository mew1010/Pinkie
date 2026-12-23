# Widget'ı tek dosyalık kuruluma çevirir: LimitWidget-Kur.cmd. Ayarlar ve geçmiş pakete girmez.
$ErrorActionPreference = 'Stop'
$setup = @'
@echo off
chcp 65001 >nul
title LimitWidget kurulumu
set "KUR=%~f0"
set "HEDEF=%~1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$p = [IO.File]::ReadAllText($env:KUR) -split '(?m)^#### (\S+)\r?\n'; & ([scriptblock]::Create($p[2])) $p"
if errorlevel 1 pause
exit /b
#### kur
param($parts)
$ErrorActionPreference = 'Stop'
try {
  # Kuruluysa olduğu yerde güncelle; ayarlar ve geçmiş kalır.
  $dir = $env:HEDEF
  $shortcut = "$([Environment]::GetFolderPath('Startup'))\Limitler.lnk"
  if (-not $dir -and (Test-Path $shortcut)) {
    $dir = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcut).WorkingDirectory
    if (-not (Test-Path "$dir\tepsi.ps1")) { $dir = $null }
  }
  if (-not $dir) { $dir = "$env:LOCALAPPDATA\LimitWidget" }
  [void][IO.Directory]::CreateDirectory($dir)
  Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
    Where-Object { $_.CommandLine -and $_.CommandLine.Contains("`"$dir\tepsi.ps1`"") } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
  for ($i = 3; $i -lt $parts.Count; $i += 2) {
    $text = $parts[$i + 1]
    # PowerShell 5.1 Türkçe harfleri ancak BOM ile doğru okur; .cmd dosyasını ise BOM bozar.
    [IO.File]::WriteAllText("$dir\$($parts[$i])", $text, (New-Object Text.UTF8Encoding ($parts[$i] -like '*.ps1')))
  }
  # Başka klasörden çalışan kopya yenisinin açılmasını engeller.
  Start-Sleep 1
  $other = $null
  if ([Threading.Mutex]::TryOpenExisting('Local\LimitlerTepsi', [ref]$other)) {
    $other.Dispose()
    throw "dosyalar yazıldı ama başka bir klasörden açılmış widget çalışıyor. Ona sağ tıklayıp Çıkış de, sonra $dir\baslat.cmd dosyasını aç."
  }
  & "$dir\baslat.cmd"
  Write-Host "Kuruldu: $dir"
  Write-Host 'Widget birkaç saniyede açılır. Ayarlar: widget''a sağ tıkla.'
  Start-Sleep 4
} catch { Write-Host "Kurulum tamamlanamadı: $_" -ForegroundColor Red; exit 1 }
'@
$text = $setup.TrimEnd() + "`n"
foreach ($name in 'oku.ps1', 'giris.ps1', 'tepsi.ps1', 'baslat.cmd') {
  $text += "#### $name`n" + [IO.File]::ReadAllText("$PSScriptRoot\$name").TrimEnd() + "`n"
}
$text = $text -replace "`r?`n", "`r`n"
[IO.File]::WriteAllText("$PSScriptRoot\LimitWidget-Kur.cmd", $text, (New-Object Text.UTF8Encoding $false))
