# Pinkie'yi kurar, günceller ya da kaldırır; yönetici yetkisi gerekmez. Notlara (Belgeler\Yapışkan Notlar) dokunmaz.
#   Pinkie-Setup.exe bunu indirip çalıştırır; elle: powershell -ExecutionPolicy Bypass -File kurulum\install.ps1
#   -Uninstall  kaldırır (Ayarlar > Uygulamalar'daki "Kaldır" bunu çağırır)
# Kaynak GitHub'dan iner, Windows'un içindeki derleyiciyle derlenir, %LOCALAPPDATA%\Programs\Pinkie içine konur.
param([switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'   # Windows PowerShell 5.1'de ilerleme çubuğu indirmeyi çok yavaşlatır
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$local = [Environment]::GetFolderPath('LocalApplicationData')
$dir = Join-Path $local 'Programs\Pinkie'
$exe = Join-Path $dir 'Pinkie.exe'
$startMenu = Join-Path ([Environment]::GetFolderPath('Programs')) 'Pinkie.lnk'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$uninstallKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Pinkie'
$repo = 'https://github.com/mew1010/Pinkie'
$branch = if ($env:PINKIE_BRANCH) { $env:PINKIE_BRANCH } else { 'main' }   # yalnız deneme için

# Zorla kapatılmaz: yazılmakta olan not kaybolmasın. Başka klasörden açılmış kopya da kapanır, çünkü aynı anda tek Pinkie çalışır.
function Stop-Pinkie {
    $session = (Get-Process -Id $PID).SessionId
    $running = @(Get-Process Pinkie -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $session })
    if (-not $running) { return }
    $closed = $false
    try {
        $signal = [Threading.EventWaitHandle]::OpenExisting('Local\YapiskanNotlarKapat')
        [void]$signal.Set(); $signal.Dispose(); $closed = $true
    } catch { }   # eski sürüm bu işareti bilmez
    foreach ($p in $running) { if (-not $closed -or -not $p.WaitForExit(15000)) { throw 'Pinkie açık ve kapatılamadı. Saatin yanındaki simgesine sağ tıklayıp Çıkış de (açık bir Pinkie uyarısı varsa onu da kapat), sonra yeniden dene.' } }
}

$work = $null
try {
    Set-Location -LiteralPath $env:SystemRoot   # silinecek klasörde durulmasın
    if ($Uninstall) {
        Write-Host 'Pinkie kaldırılıyor...'
        Stop-Pinkie
        # Önce exe: silinemezse bu betik yerinde kalsın ki "Kaldır" yeniden denenebilsin.
        Remove-Item -LiteralPath $exe -Force -ErrorAction SilentlyContinue
        if (Test-Path -LiteralPath $exe) { throw "$exe silinemedi" }
        Remove-Item -LiteralPath $startMenu, (Join-Path $dir 'install.ps1'), (Join-Path $local 'Pinkie\setup.log') -Force -ErrorAction SilentlyContinue
        foreach ($d in $dir, (Join-Path $local 'Pinkie')) { try { [IO.Directory]::Delete($d) } catch { } }   # yalnız boşsa silinir
        if ((Get-ItemProperty -Path $runKey -ErrorAction SilentlyContinue).Pinkie -eq "`"$exe`"") { Remove-ItemProperty -Path $runKey -Name Pinkie }
        Remove-Item -LiteralPath $uninstallKey -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host 'Kaldırıldı. Notların Belgeler klasöründeki "Yapışkan Notlar" içinde duruyor.'
        Start-Sleep -Seconds 4
        exit 0
    }

    if (-not [Environment]::Is64BitOperatingSystem) { throw 'Pinkie 64 bit Windows 10/11 ister.' }
    # TEMP değil: kullanıcı adında Türkçe harf olunca kısa (8.3) yol olur, Windows PowerShell 5.1 bazen bulamaz
    $work = Join-Path $local ('Temp\pinkie-kurulum-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force $work | Out-Null

    Write-Host 'Pinkie indiriliyor...'
    Invoke-WebRequest "$repo/archive/refs/heads/$branch.zip" -OutFile "$work\kaynak.zip" -UseBasicParsing
    Expand-Archive -LiteralPath "$work\kaynak.zip" -DestinationPath "$work\kaynak"
    $source = (Get-ChildItem -LiteralPath "$work\kaynak" -Directory | Select-Object -First 1).FullName

    Write-Host 'Derleniyor...'
    & (Join-Path $source 'derle.ps1') -BuildOnly | Where-Object { $_ -match '\berror\b' }
    Set-Location -LiteralPath $env:SystemRoot   # derle.ps1 kendi klasörüne geçer

    # Eski sürüm, yenisi hazır olunca kapanır.
    $first = -not (Test-Path -LiteralPath $uninstallKey)
    New-Item -ItemType Directory -Force $dir | Out-Null
    Copy-Item -LiteralPath (Join-Path $source 'Pinkie.exe') -Destination "$exe.yeni" -Force
    Copy-Item -LiteralPath (Join-Path $source 'kurulum\install.ps1') -Destination $dir -Force
    Stop-Pinkie
    for ($i = 1; ; $i++) {   # kapanan exe'yi virüs tarayıcısı kısa süre tutabilir
        try { Move-Item -LiteralPath "$exe.yeni" -Destination $exe -Force; break }
        catch {
            if ($i -lt 10) { Start-Sleep -Seconds 1; continue }
            if (Test-Path -LiteralPath $exe) { Start-Process $exe -WorkingDirectory $dir }   # eskisi yeniden açılsın
            throw
        }
    }

    $l = (New-Object -ComObject WScript.Shell).CreateShortcut($startMenu)
    $l.TargetPath = $exe; $l.WorkingDirectory = $dir; $l.IconLocation = "$exe,0"; $l.Description = 'Pinkie'; $l.Save()
    # İlk kurulumda Windows ile açılır; sonradan çark menüsünden kapatıldıysa güncelleme geri açmaz.
    if ($first -or (Get-ItemProperty -Path $runKey -ErrorAction SilentlyContinue).Pinkie) {
        if (-not (Test-Path $runKey)) { New-Item -Path $runKey | Out-Null }
        Set-ItemProperty -Path $runKey -Name Pinkie -Value "`"$exe`""
    }

    $version = ([Diagnostics.FileVersionInfo]::GetVersionInfo($exe).FileVersion -split '\.')[0..2] -join '.'
    New-Item -Path $uninstallKey -Force | Out-Null
    $values = @{ DisplayName = 'Pinkie'; DisplayVersion = $version; Publisher = 'mew1010'; DisplayIcon = $exe
        InstallLocation = $dir; URLInfoAbout = $repo
        UninstallString = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$dir\install.ps1`" -Uninstall" }
    foreach ($k in $values.Keys) { Set-ItemProperty -Path $uninstallKey -Name $k -Value $values[$k] }
    foreach ($k in 'NoModify', 'NoRepair') { Set-ItemProperty -Path $uninstallKey -Name $k -Value 1 -Type DWord }

    Start-Process $exe -WorkingDirectory $dir
    Write-Host "Pinkie $version kuruldu ve açılıyor. Başlat menüsünde de var."
    if (-not [Console]::IsOutputRedirected) { Start-Sleep -Seconds 4 }   # pencere kapanmadan okunsun; Pinkie-Setup.exe kendisi gösterir
}
catch {
    Write-Host "HATA: $_"
    # Pinkie-Setup.exe çıktıyı okur; Enter beklenmez
    if (-not [Console]::IsOutputRedirected) { Read-Host 'Kapatmak için Enter' | Out-Null }
    exit 1
}
finally {
    Remove-Item -LiteralPath "$exe.yeni" -Force -ErrorAction SilentlyContinue
    if ($work) { Set-Location -LiteralPath $env:SystemRoot; Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}
