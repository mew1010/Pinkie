# Program yoksa resmi kurucusuyla kurar, sonra programın kendi girişini açar. Şifre ya da token bu uygulamadan geçmez.
param([ValidateSet('Claude', 'Gemini', 'ChatGPT')][string]$Name)
. "$PSScriptRoot\oku.ps1"
$Host.UI.RawUI.WindowTitle = "$Name hesabı ekle"
$installer = @{ Claude = 'https://claude.ai/install.ps1'; Gemini = 'https://antigravity.google/cli/install.ps1'; ChatGPT = 'https://chatgpt.com/codex/install.ps1' }[$Name]
try {
  $exe = Find-App $Name
  if (-not $exe) {
    Write-Host "Gerekli araç indiriliyor, birkaç dakika sürebilir. Bu pencereyi kapatma.`n"
    $env:CODEX_NON_INTERACTIVE = '1' # Codex kurucusu sonda soru sormasın.
    # Ayrı süreçte: kurucu hata olunca 'exit' der, bu pencereyi de kapatırdı.
    powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol = 'Tls12'; Invoke-RestMethod '$installer' | Invoke-Expression"
    $exe = Find-App $Name
    if (-not $exe) { throw 'Kurulum tamamlanamadı. İnternet bağlantını kontrol edip yeniden dene.' }
  }
  Write-Host "`nTarayıcı açılıyor, girişi orada tamamla.`n"
  if ($Name -eq 'Claude') { & $exe auth login } else { & $exe login }
  if ($LASTEXITCODE) { throw 'Giriş tamamlanmadı.' }
} catch {
  Write-Host "`n$_" -ForegroundColor Yellow
  [void](Read-Host 'Kapatmak için Enter''a bas')
}
