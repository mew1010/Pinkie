# Limitleri okuyup JSON olarak yazar; Widgy.exe (Limitler.cs) çağırır. -Hesaplar: virgülle ayrılmış adlar.
param([string]$Hesaplar)
# Bir Claude oturumundan başlatılırsa o oturumun kimlik ayarları alt süreçlere geçmesin.
Get-ChildItem env: | Where-Object Name -match '^(CLAUDE|ANTHROPIC)' | ForEach-Object { Remove-Item "env:$($_.Name)" -ErrorAction Ignore }
. "$PSScriptRoot\oku.ps1"
Remove-TypeData System.Array -ErrorAction Ignore # PowerShell 5.1 kimi diziyi {value, Count} diye yazar.
$names = @($Hesaplar -split ',' | Where-Object { $_ -in $accounts })
$json = Read-Limits $(if ($names) { $names } else { $accounts }) | ConvertTo-Json -Depth 6 -Compress
$bytes = [Text.Encoding]::UTF8.GetBytes($json) # Konsolun kod sayfasına takılmadan.
$out = [Console]::OpenStandardOutput()
$out.Write($bytes, 0, $bytes.Length)
$out.Flush()
