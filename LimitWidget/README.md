# LimitWidget

Claude, Gemini ve ChatGPT (Codex) plan limitlerini masaüstünde gösteren küçük Windows widget'ı. PowerShell ve WPF ile yazıldı.

## Neler yapar

- 5 saatlik ve haftalık limitin yüzdesi, sıfırlanma saati ya da geri sayım, haftalıktan bugün harcanan.
- Tempo çizgisi: limit süresine eşit yayılsa doluluğun şu an olacağı yer.
- Son 7 günün grafiği.
- Küçük mod: tek satır durur, fare üstüne gelince büyür.
- %70, %90 ve sıfırlanma bildirimleri; saatin yanındaki simgede yüzde.
- Kenarından çekerek boyutlandırma, saydamlık, hesap gizleme, otomatik yenileme aralığı (sağ tık menüsü).

ChatGPT bölümü Codex limitini gösterir, sohbetteki mesaj limitini değil.

## Kurulum

1. [LimitWidget-Kur.cmd](https://github.com/mew1010/Pinkie/releases/latest/download/LimitWidget-Kur.cmd) dosyasını indirip açın. Windows uyarı verirse **Ek bilgi › Yine de çalıştır**'ı seçin.
2. Widget'ta **hesabı ekle** satırına tıklayın. Gereken resmi komut satırı aracı (Claude Code, Antigravity CLI ya da Codex CLI) yoksa kendi sitesinden kurulur, sonra tarayıcıda giriş açılır.

Yönetici yetkisi gerekmez. `%LOCALAPPDATA%\LimitWidget` içine kurulur. Güncellemek için kurulum dosyasını yeniden açın; ayarlar ve geçmiş kalır. Bilgisayarla birlikte başlaması için sağ tık menüsünden **Windows ile başlat**'ı seçin.

Kaldırmak için menüden **Windows ile başlat**'ı kapatın, **Çıkış** deyin ve klasörü silin.

## Veriler

Şifre ve token widget'tan geçmez; limitleri resmi araçlar okur. Ayarlar (`widget.json`) ve son 7 günün yüzdeleri (`gecmis.jsonl`) yalnızca kurulum klasöründe durur.

## Geliştirme

`test.ps1` testleri çalıştırır, `paketle.ps1` kurulum dosyasını üretir.
