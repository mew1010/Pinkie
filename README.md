# Widgy

Windows için masaüstü widget'ları. Program açılınca seçim penceresi gelir: istediğin karta tıkla, widget hemen masaüstüne gelsin. Birden fazla seçebilirsin; yeniden tıklayınca gider. Seçimin hatırlanır.

| Widget | Ne yapar |
|---|---|
| **Pinkie** | Spiralli not defteri |
| **Limitler** | Claude, Gemini ve ChatGPT (Codex) plan limitlerin |

Sürüm: 0.3.0

Seçim penceresi sonradan Başlat menüsündeki Widgy'den ya da saatin yanındaki simgeye sağ tıklayıp **Widget seç…** ile açılır.

## Kurulum

64 bit Windows 10/11 ve internet bağlantısı yeter. Yönetici yetkisi gerekmez.

1. [Widgy-Setup.exe](https://github.com/mew1010/Widgy/releases/latest/download/Widgy-Setup.exe) dosyasını indirip açın.
2. **Kur**'a basın. Windows uyarı verirse **Ek bilgi › Yine de çalıştır**'ı seçin.

Kurucu kaynağı bu depodan indirir, bilgisayarda derler, `%LOCALAPPDATA%\Programs\Widgy` içine kurar, Başlat menüsüne ekler ve Windows ile başlatır (seçim penceresinden kapatılır). Güncellemek için kurucuyu yeniden çalıştırın. Kaldırmak için **Ayarlar › Uygulamalar › Widgy › Kaldır**. Güncelleme de kaldırma da notlara dokunmaz.

Eskiden ayrı kurduğun Pinkie ya da LimitWidget varsa Widgy onların yerine geçer: notların ve limit ayarların kalır, ikisi de seçili gelir. Eski `%LOCALAPPDATA%\LimitWidget` klasörü artık kullanılmaz, silebilirsin.

## Pinkie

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
| `Ctrl+N` | Defter öndeyken yeni defter |
| `Ctrl+F` | Notlarda ara |
| `Ctrl+PageUp` / `Ctrl+PageDown` | Önceki / sonraki sayfa |

## Limitler

- Ekranın kenarına yapışık küçük bir siyah nokta olarak durur; fare gelince açılır, gidince toplanır.
- Hesap başına bir halka: en kısa limitin (5 saatlik) yüzdesi. Halkanın üstüne gelince 5 saatlik ve haftalık yüzde ile sıfırlanma saati yana açılır; halkaya tıklayınca açık kalır.
- Alttaki dişli paneli açar: bütün limitler, son 7 gün, ayarlar.
- Sürükleyince ekranın sağ ya da sol kenarına, istediğin yüksekliğe yapışır.
- Tempo çizgisi: limit süresine eşit yayılsa doluluğun şu an olacağı yer.
- %70, %90 ve sıfırlanma bildirimleri; saatin yanındaki simgede yüzde.
- Ayarlar: boş dururken nokta ya da halkalar, yenileme aralığı, saat ya da geri sayım, boyut, saydamlık, hesap gizleme, bildirimler, hep üstte. Tam ekran oyun ve videoda gizlenir.

Hesap eklemek için widget'ta **＋** yazan halkaya tıkla. Gereken resmi komut satırı aracı (Claude Code, Antigravity CLI ya da Codex CLI) yoksa kendi sitesinden kurulur, sonra tarayıcıda giriş açılır. ChatGPT bölümü Codex limitini gösterir, sohbetteki mesaj limitini değil.

Şifre ve token widget'tan geçmez; limitleri resmi araçlar okur. Ayarlar (`widget.json`) ve son 7 günün yüzdeleri (`gecmis.jsonl`) yalnızca kurulum klasöründeki `LimitWidget` içinde durur; Widgy kaldırılınca silinir.

## Derleme

Windows 10 ya da 11 yeter. Derleyici Windows'un içindeki .NET Framework 4 ile gelir, bir şey kurmak gerekmez.

```powershell
powershell -NoProfile -STA -ExecutionPolicy Bypass -File derle.ps1
```

Betik `Widgy.exe` dosyasını üretir, ardından kayıt ve yükleme testlerini çalıştırır. Sonunda `OK` yazar.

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
