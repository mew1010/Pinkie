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

## Lisans

MIT
