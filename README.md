# Pinkie

Windows masaüstü için spiralli not defteri. C# ve WPF ile yazıldı; ek paket istemez, tek bir `Pinkie.exe` dosyasıdır.

Sürüm: 0.1.0

## Neler yapar

- Her not sayfaları olan bir defterdir. Sayfa sol alt köşesinden çekilerek çevrilir ya da yırtılır; yırtılan kağıt ayrı bir not olur ve deftere geri takılabilir.
- Dört yazı tipi, dört kalem rengi, fosforlu kalem, kalın, italik, altı çizili ve silgi.
- Yapılacaklar listesi, son tarih, hatırlatıcı.
- Sayfa ayraçları, kağıt türleri, defter renkleri.
- `Ctrl+V` ile resim yapıştırma; resimler sayfada bantlı durur. Sekiz çeşit çıkartma.
- Sayfa şablonları: alışveriş, haftalık plan, toplantı notu ve kendi sayfaların.
- `=` ile biten satırda hesap, yazıdaki tarihten hatırlatıcı kurma.
- İçindekiler, ay yaprağı, yırtılan kağıtlar için kapak cebi, isteğe bağlı kağıt sesleri.
- Ekran kenarına yapışma, başlığa çift tıklayınca katlanma, üstte tutma.
- Sayfayı PNG, defteri PDF olarak kaydetme.
- Bütün notlarda arama ve çöp kutusu.
- İsteğe bağlı: her programda sağ tıkla seçili yazıyı nota ekleme (çark menüsünden kapatılır).

| Kısayol | İş |
|---|---|
| `Ctrl+Alt+N` | Her yerden yeni defter |
| `Ctrl+N` | Pinkie açıkken yeni defter |
| `Ctrl+F` | Notlarda ara |
| `Ctrl+PageUp` / `Ctrl+PageDown` | Önceki / sonraki sayfa |

## Kurulum

64 bit Windows 10/11 ve internet bağlantısı yeter. Yönetici yetkisi gerekmez.

1. [Pinkie-Setup.exe](https://github.com/mew1010/Pinkie/releases/latest/download/Pinkie-Setup.exe) dosyasını indirip açın.
2. **Kur**'a basın. Windows uyarı verirse **Ek bilgi › Yine de çalıştır**'ı seçin.

Kurucu kaynağı bu depodan indirir, bilgisayarda derler, `%LOCALAPPDATA%\Programs\Pinkie` içine kurar, Başlat menüsüne ekler ve Windows ile başlatır (çark menüsünden kapatılır). Güncellemek için kurucuyu yeniden çalıştırın. Kaldırmak için **Ayarlar › Uygulamalar › Pinkie › Kaldır**. Güncelleme de kaldırma da notlara dokunmaz.

## Derleme

Windows 10 ya da 11 yeter. Derleyici Windows'un içindeki .NET Framework 4 ile gelir, bir şey kurmak gerekmez.

```powershell
powershell -NoProfile -STA -ExecutionPolicy Bypass -File derle.ps1
```

Betik `Pinkie.exe` dosyasını üretir, ardından kayıt ve yükleme testlerini çalıştırır. Sonunda `OK` yazar.

## Notlar nerede

Belgeler klasöründeki `Yapışkan Notlar` klasöründe: yazılar `notlar.json`, kendi şablonların `sablonlar.json`, resimler `Resimler`. Notlar bilgisayardan çıkmaz; aşağıdaki eşitleme ayarlanırsa yazılar (resimler hariç) kendi sunucuna gider.

## Claude'a okutma (isteğe bağlı)

Pinkie, notların salt okunur bir kopyasını SSH ile kendi Linux sunucuna gönderebilir. Sunucudaki bir MCP köprüsü bu kopyayı Claude'a okutur, Claude'un eklediği notları da sıraya koyar.

1. `sunucu/pinkie.py` dosyasını sunucuda `~/EvPaneliMCP/pinkie.py` yoluna koy.
2. Sunucuya parolasız SSH anahtarıyla bağlanabildiğini dene.
3. Not klasöründe `claude-esitleme.txt` dosyası oluştur, içine `kullanici@adres` yaz.

Dosya yoksa hiçbir şey gönderilmez. MCP köprüsü bu depoda yok; `pinkie.py` içindeki `oku` ve `ekle` işlevlerini kendi köpründen çağırabilirsin.

## LimitWidget

Claude, Gemini ve ChatGPT (Codex) plan limitlerini masaüstünde gösteren ayrı bir widget: [LimitWidget](LimitWidget/README.md). Pinkie ile birlikte kurulmaz, kendi kurulum dosyası vardır.

## Lisans

MIT
