using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using WF = System.Windows.Forms;

[DataContract]
public class KopyaSayfa
{
    [DataMember] public int No, Resim;
    [DataMember] public string Ayrac, Metin;
    [DataMember] public bool Yirtik;
}

[DataContract]
public class KopyaDefter
{
    [DataMember] public string Ad, SonTarih, Hatirlatma;
    [DataMember] public List<KopyaSayfa> Sayfalar;
}

[DataContract]
public class Giden
{
    [DataMember] public List<KopyaDefter> Notlar;
    [DataMember] public List<string> Alinan;
}

[DataContract]
public class GelenNot
{
    [DataMember] public string Id, Baslik, Metin, Defter;
}

// Claude'un okuyabilmesi için notların yazısını ev sunucusuna yollar, Claude'un eklediği notları alır.
public static class Esitleme
{
    // Çöptekiler gitmez. Yırtık sayfalar defterinin içinde, işaretli gider.
    public static List<KopyaDefter> Kopya(List<Not> notlar)
    {
        var canli = notlar.Where(n => n.Silindi == null).ToList();
        var defterler = canli.Where(n => n.Iz == 0).ToList();
        var sahipsiz = canli.Where(k => k.Iz != 0 && !defterler.Any(d => Sahibi(d, k)));
        return defterler.Concat(sahipsiz).Select(d => new KopyaDefter
        {
            Ad = d.Ad(), SonTarih = d.SonTarih, Hatirlatma = d.Hatirlatma,
            Sayfalar = d.Tumu().Select(s => Sayfa(s, d.Iz != 0))
                .Concat(canli.Where(k => k.Iz != 0 && k != d && Sahibi(d, k)).Select(k => Sayfa(k, true))).OrderBy(s => s.No).ToList()
        }).ToList();
    }

    static bool Sahibi(Not d, Not k) { return d.Artiklar != null && d.Artiklar.Contains(k.Iz); }

    static KopyaSayfa Sayfa(Sayfa s, bool yirtik)
    {
        return new KopyaSayfa { No = s.Numara, Ayrac = s.Ayrac, Metin = s.Metin, Resim = s.Resimler == null ? 0 : s.Resimler.Count, Yirtik = yirtik };
    }

    public static byte[] Paketle(Giden g)
    {
        var m = new MemoryStream();
        new DataContractJsonSerializer(typeof(Giden)).WriteObject(m, g);
        return m.ToArray();
    }

    // Ağ işi: arayüz iş parçacığında çağrılmaz.
    public static List<GelenNot> Gonder(string hedef, byte[] veri)
    {
        var bilgi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"OpenSSH\ssh.exe"),
            "-T -o BatchMode=yes -o ConnectTimeout=5 -o ServerAliveInterval=5 " + hedef + " python3 EvPaneliMCP/pinkie.py")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true };
        using (var p = Process.Start(bilgi))
        {
            var m = new MemoryStream();
            // Yanıt vermeyen ssh eşitlemeyi sonsuza dek tutmasın.
            using (new System.Threading.Timer(_ => { try { p.Kill(); } catch (Exception) { } }, null, 60000, -1))
            {
                using (var g = p.StandardInput.BaseStream) g.Write(veri, 0, veri.Length);
                p.StandardOutput.BaseStream.CopyTo(m);
                p.WaitForExit();
            }
            if (p.ExitCode != 0) throw new IOException("ssh " + p.ExitCode);
            m.Position = 0;
            return (List<GelenNot>)new DataContractJsonSerializer(typeof(List<GelenNot>)).ReadObject(m);
        }
    }
}

public partial class Uygulama
{
    bool esitleniyor, esitlenecek = true;
    DateTime sonEsitleme;
    // Deftere eklenmiş ama sunucunun sırasından daha düşmemiş notlar. Açılışta kayıttaki bütün GelenId'lerle başlar.
    readonly HashSet<string> eklenen = new HashSet<string>();

    // Not klasöründeki claude-esitleme.txt sunucuyu verir (kullanici@adres). Dosya yoksa hiçbir şey gönderilmez.
    string EsitlemeHedefi()
    {
        try
        {
            string s = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(yol)), "claude-esitleme.txt")).Trim();
            return Regex.IsMatch(s, @"^\w[\w.-]*@\w[\w.-]*$") ? s : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    void EsitlemeZamani()
    {
        if (esitlenecek || DateTime.Now - sonEsitleme > TimeSpan.FromMinutes(1)) Esitle();
    }

    void Esitle()
    {
        if (esitleniyor || Kapaniyor) return;
        string hedef = EsitlemeHedefi();
        // Eklenen not diske yazılmadan sunucunun sırasından düşürülmez.
        if (hedef == null || eklenen.Count > 0 && !Kaydet()) return;
        esitleniyor = true;
        esitlenecek = false;
        sonEsitleme = DateTime.Now;
        var onay = eklenen.ToList();
        byte[] veri = Esitleme.Paketle(new Giden { Notlar = Esitleme.Kopya(notlar), Alinan = onay });
        Task.Run(() => Esitleme.Gonder(hedef, veri)).ContinueWith(t =>
        {
            // Sunucu geceleri kapalıdır; hata gösterilmez, bir dakika sonra yeniden denenir.
            var hata = t.Exception;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                esitleniyor = false;
                if (hata != null || Kapaniyor || !PinkieAcik) return;
                eklenen.ExceptWith(onay);
                tepsi.Text = "Widgy\nClaude kopyası: " + DateTime.Now.ToString("HH:mm");
                var yeni = t.Result.Where(g => eklenen.Add(g.Id)).ToList();
                foreach (var g in yeni) GelenEkle(g);
                if (yeni.Count > 0) Esitle();
            }));
        });
    }

    void GelenEkle(GelenNot g)
    {
        var d = string.IsNullOrEmpty(g.Defter) ? null : notlar.FirstOrDefault(n => n.Silindi == null && n.Iz == 0 && n.Ad() == g.Defter);
        if (d != null)
        {
            d.SonaEkle(g.Metin, g.Id);
            foreach (var p in Windows.OfType<NotPenceresi>().Where(p => p.not == d)) { p.SayfaNoYaz(); p.YaprakYenile(); }
            Degisti();
        }
        // Defter bu arada silinmiş ya da adı değişmiş olabilir; not kaybolmasın diye yeni defter olur.
        else YeniNot(null, g.Metin, false, string.IsNullOrEmpty(g.Baslik) ? g.Defter ?? "" : g.Baslik, true).not.GelenId = g.Id;
        tepsi.ShowBalloonTip(5000, "Claude not ekledi", d != null ? d.Ozet() : string.IsNullOrEmpty(g.Baslik) ? g.Metin.Substring(0, Math.Min(60, g.Metin.Length)) : g.Baslik, WF.ToolTipIcon.Info);
    }
}
