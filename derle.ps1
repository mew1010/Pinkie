# Builds Pinkie.exe with the compiler that ships with Windows, then checks saving and loading.
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
# A running exe cannot be overwritten, but it can be renamed.
$old = "eski-{0:yyyyMMddHHmmss}.exe" -f (Get-Date)
if (Test-Path Pinkie.exe) { Move-Item Pinkie.exe $old }
& "$net\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:pinkie.ico /resource:pinkie.ico /out:Pinkie.exe "/lib:$net\WPF" `
    /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll `
    /r:System.Runtime.Serialization.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.VisualBasic.dll Notlar.cs Sahne.cs Yazi.cs Simge.cs Aktar.cs Ekler.cs Esitle.cs
if ($LASTEXITCODE) {
    if (Test-Path $old) { Move-Item -Force $old Pinkie.exe }
    throw 'Build failed'
}
Get-ChildItem eski-*.exe | ForEach-Object { try { [IO.File]::Delete($_.FullName) } catch {} }

# Load from bytes so the exe is not locked for the next build.
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$PSScriptRoot\Pinkie.exe"))
$depo = $asm.GetType('Depo')
$dir = Join-Path $env:TEMP ('notlar-test-' + [guid]::NewGuid())
New-Item -ItemType Directory $dir | Out-Null
try {
    $f = "$dir\notlar.json"
    $list = $depo.GetMethod('Oku').Invoke($null, @($f))
    if ($list.Count -ne 0) { throw 'Missing file should give no notes' }
    $n = [Activator]::CreateInstance($asm.GetType('Not'))
    $n.Metin = [string][char]0x131 + [char]0x15F + "`r`n" + [char]11 + '"x"'
    $n.X = -12.5
    $list.Add($n)
    1..2 | ForEach-Object { $depo.GetMethod('Yaz').Invoke($null, @($f, $list)) }
    $back = $depo.GetMethod('Oku').Invoke($null, @($f))
    if ($back.Count -ne 1 -or $back[0].Metin -cne $n.Metin -or $back[0].X -ne -12.5) { throw 'Round trip failed' }
    [IO.File]::WriteAllText($f, '[{"Metin":"yar')
    $back = $depo.GetMethod('Oku').Invoke($null, @($f))
    if ($back.Count -ne 0 -or @(Get-ChildItem $dir -Filter *.bozuk).Count -ne 1) { throw 'Corrupt file was not kept' }
    [IO.File]::WriteAllText($f, '[{"Boy":220,"En":240,"Metin":"a","Renk":1,"X":1,"Y":2}]')
    $old = $depo.GetMethod('Oku').Invoke($null, @($f))[0]
    if ($old.Metin -ne 'a' -or $old.Liste -or $old.SonTarih -or $old.Silindi) { throw 'Old file format failed' }
    $gun = $asm.GetType('Gun')
    if ($gun::Kalan(12) -notlike '12 g?n kald?' -or $gun::Kalan(-2) -notlike '2 g?n ge?ti') { throw 'Day text failed' }
    foreach ($c in @(29, $false), @(30, $true)) {
        $old.Silindi = $gun::Yaz([DateTime]::Today.AddDays(-$c[0]))
        if ($gun::CopSuresiDoldu($old) -ne $c[1]) { throw "Trash age $($c[0]) failed" }
    }
    $old.Silindi = $null
    if ($gun::CopSuresiDoldu($old)) { throw 'Live note treated as trash' }
    $old.Metin = 'ISPARTA ' + [char]0xD6 + 'zet'
    if (-not $old.Eslesir('ozet') -or -not $old.Eslesir(([char]0x131) + 'sparta') -or $old.Eslesir('yok')) { throw 'Search failed' }
    $old.Baslik = 'Kongre'
    if (-not $old.Eslesir('kongre') -or $old.Ozet() -ne 'Kongre') { throw 'Title failed' }
    $old = [Activator]::CreateInstance($asm.GetType('Not'))
    foreach ($c in @(-1, $true), @(5, $false)) {
        $old.Hatirlatma = $gun::SaatliYaz([DateTime]::Now.AddMinutes($c[0]))
        if ($gun::HatirlatmaGeldi($old) -ne $c[1]) { throw "Reminder $($c[0]) failed" }
    }
    # Daily reminder missed for three days: one alert, at the latest time, then quiet until tomorrow.
    $past = [DateTime]::Now.AddDays(-3).AddMinutes(-5)
    $old.Hatirlatma = $gun::SaatliYaz($past); $old.Tekrar = 1; $old.Hatirlatildi = $true
    if (-not $gun::HatirlatmaGeldi($old) -or $old.Hatirlatma -ne $gun::SaatliYaz($past.AddDays(3))) { throw 'Repeat failed' }
    $old.Hatirlatildi = $true
    if ($gun::HatirlatmaGeldi($old) -or $gun::SaatliYaz($gun::Sonraki($old)) -ne $gun::SaatliYaz($past.AddDays(4))) { throw 'Repeat next failed' }
    $old.Hatirlatildi = $false; $old.Ertelendi = $gun::SaatliYaz([DateTime]::Now.AddMinutes(10))
    if ($gun::HatirlatmaGeldi($old)) { throw 'Snooze failed' }
    $links = @($asm.GetType('Baglantilar')::Bul('bak (https://a.com/x_(y)), www.b.org. http://c.d/?q=1! file:///c:/x https://') | ForEach-Object { $_.Value })
    if (($links -join ' ') -ne 'https://a.com/x_(y) www.b.org http://c.d/?q=1') { throw "Links failed: $links" }
    # Formatted text: round trip, erasing a word; tearing keeps the format. (WPF undo works only in a shown window.)
    $y = [Activator]::CreateInstance($asm.GetType('Yazi'), @("bir iki uc`r`nson", '00001110', 'x', [double]24))
    if ($y.Text -cne "bir iki uc`nson" -or $y.Bicim -ne '00001110000000') { throw "Format failed: $($y.Bicim)" }
    $y.Cikar([int[]](4, 5, 6))
    if ($y.Text -cne "bir uc`nson" -or $y.Bicim -ne '0000000000') { throw "Erase failed: $($y.Text)" }
    $n = [Activator]::CreateInstance($asm.GetType('Not')); $n.Metin = 'a'; $n.Bicim = '1'; $n.YaziTipi = 2; $n.Punto = 9; $n.Git(1)
    $k = $n.Kopar(1)
    if ($k.Bicim -ne '1' -or $k.YaziTipi -ne 2 -or $k.Punto -ne 9 -or $n.Bicim) { throw 'Tear lost the format' }
    # Page tabs and paper type: saved, torn off and put back with the page; a tabbed blank page is kept.
    $n = [Activator]::CreateInstance($asm.GetType('Not')); $n.Metin = 'a'; $n.Kagit = 2; $n.Git(1); $n.Ayrac = 'x'; $n.AyracRenk = 3; $n.Git(0)
    $list = $depo.GetMethod('Oku').Invoke($null, @("$dir\yok.json")); $list.Add($n)
    $depo.GetMethod('Yaz').Invoke($null, @($f, $list)); $n = $depo.GetMethod('Oku').Invoke($null, @($f))[0]
    if ($n.Tumu().Count -ne 2 -or $n.Ayrac -ne $null) { throw 'Tabbed page was dropped' }
    $n.Git(2); $k = $n.Kopar(1)
    if ($k.Ayrac -ne 'x' -or $k.AyracRenk -ne 3 -or $k.Kagit -ne 2) { throw 'Tear lost the tab' }
    $n.Tak($k)
    if (@($n.Tumu() | Where-Object { $_.Ayrac -eq 'x' }).Count -ne 1) { throw 'Putting back lost the tab' }
    # Pages: turn, tear, put back. Trailing blank pages vanish; no text may be lost.
    $n = [Activator]::CreateInstance($asm.GetType('Not'))
    $n.Metin = 'bir'; $n.Git(1); $n.Metin = 'iki'; $n.Git(2); $n.Metin = 'uc'; $n.Git(1)
    $all = { ($n.Tumu() | ForEach-Object { $_.Metin }) -join ',' }
    if ((& $all) -ne 'bir,iki,uc' -or $n.Numara -ne 2 -or -not $n.Eslesir('uc')) { throw 'Pages failed' }
    $n.Git(2); $n.Git(3); $n.Git(2)
    if ((& $all) -ne 'bir,iki,uc') { throw 'Blank page was kept' }
    $k = $n.Kopar(77)
    if ($k.Metin -ne 'iki' -or $k.Numara -ne 2 -or (& $all) -ne 'bir,uc' -or $n.Metin -ne 'uc' -or -not $n.Artiklar.Contains(77)) { throw 'Tear failed' }
    $list = $depo.GetMethod('Oku').Invoke($null, @("$dir\yok.json")); $list.Add($n); $list.Add($k)
    $depo.GetMethod('Yaz').Invoke($null, @($f, $list))
    $back = $depo.GetMethod('Oku').Invoke($null, @($f)); $n = $back[0]; $k = $back[1]
    $n.Tak($k)
    if ((& $all) -ne 'bir,iki,uc' -or $n.Metin -ne 'iki' -or $n.Artiklar.Count) { throw 'Put back failed' }
    $n = [Activator]::CreateInstance($asm.GetType('Not')); $n.Metin = 'tek'; $n.Git(1); $k = $n.Kopar(5)
    if ((& $all) -ne '' -or $n.Numara -ne 2 -or $k.Numara -ne 1) { throw 'Only page tear failed' }
    $n.Tak($k)
    if ((& $all) -ne 'tek') { throw 'Only page put back failed' }
    if ($n.Numara -ne 1 -or $n.SonNumara -ne 1) { throw 'Page number was not released' }
    # Always tearing the first page: numbers go on, and any put-back order restores the notebook.
    $torn = foreach ($i in 1..3) { $n.Metin = "s$i"; $n.Git($n.Sira + 1); $n.Kopar(100 + $i) }
    if (($torn.Numara -join ',') -ne '1,2,3' -or $n.Numara -ne 4) { throw "Torn numbers failed: $($torn.Numara)" }
    $n.Metin = 's4'
    foreach ($i in 1, 2, 0) { $n.Tak($torn[$i]) }
    if ((& $all) -ne 's1,s2,s3,s4' -or (($n.Tumu() | ForEach-Object { $_.Numara }) -join ',') -ne '1,2,3,4') { throw 'Put back order failed' }
    # Files saved before pages had numbers.
    [IO.File]::WriteAllText($f, '[{"Metin":"d","Artiklar":[7,8,9],"Onceki":[{"Metin":"a"}],"Sonraki":[]},{"Iz":7,"Yer":1,"Metin":"b"},{"Iz":8,"Yer":1,"Metin":"c"},{"Iz":5,"Yer":2}]')
    $back = $depo.GetMethod('Oku').Invoke($null, @($f))
    if (($back.Numara -join ',') -ne '4,2,3,3' -or $back[0].Onceki[0].Numara -ne 1 -or $back[0].SonNumara -ne 4) { throw "Old page numbers failed: $($back.Numara)" }
    # Claude copy: trash stays out, a torn page goes inside its notebook, an added page goes last.
    [IO.File]::WriteAllText($f, '[{"Baslik":"D","Metin":"b","Numara":2,"SonNumara":3,"Artiklar":[7],"Onceki":[{"Metin":"a","Numara":1}]},{"Iz":7,"Metin":"c","Numara":3},{"Metin":"cop","Silindi":"2026-01-01"}]')
    $back = $depo.GetMethod('Oku').Invoke($null, @($f))
    $back[0].SonaEkle('yeni', 'id1')
    $c = $asm.GetType('Esitleme').GetMethod('Kopya').Invoke($null, @(, $back))
    $got = ($c | ForEach-Object { $_.Ad + ':' + (($_.Sayfalar | ForEach-Object { "$($_.No)$($_.Metin)$($_.Yirtik)" }) -join ',') }) -join ' '
    if ($got -ne 'D:1aFalse,2bFalse,3cTrue,4yeniFalse' -or $back[0].Metin -ne 'b') { throw "Claude copy failed: $got" }
    # The id of an added page survives saving and turning pages, and the name does not change with the open page.
    $back[0].Git(2); $back[0].Baslik = ''
    $depo.GetMethod('Yaz').Invoke($null, @($f, $back))
    $n = $depo.GetMethod('Oku').Invoke($null, @($f))[0]
    if ($n.GelenId -ne 'id1' -or $n.Ozet() -ne 'yeni' -or $n.Ad() -ne 'a') { throw "Page id or name failed: $($n.GelenId) $($n.Ad())" }
    $n.Baslik = ('x' * 39) + [char]::ConvertFromUtf32(0x1F600)
    if ($n.Ozet() -ne (('x' * 39) + [char]0x2026)) { throw 'Summary cut an emoji in half' }
    'OK'
} finally { [IO.Directory]::Delete($dir, $true) }
