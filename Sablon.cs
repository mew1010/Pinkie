using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// Şablon da bir Not'tur: Baslik şablonun adı, Metin, Bicim, Liste ve Cikartmalar sayfanın kendisidir.
public static class Sablon
{
    static readonly CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");

    public static List<Not> Hazir(DateTime bugun)
    {
        // Hafta sonu açılan plan gelecek haftanındır.
        var pzt = bugun.AddDays(bugun.DayOfWeek == DayOfWeek.Sunday ? 1 : bugun.DayOfWeek == DayOfWeek.Saturday ? 2 : 1 - (int)bugun.DayOfWeek);
        var pazar = pzt.AddDays(6);
        string hafta = pzt.ToString(pzt.Month == pazar.Month ? "%d" : "d MMMM", tr) + " – " + pazar.ToString("d MMMM", tr);
        return new List<Not>
        {
            Yeni("Alışveriş", "Ekmek\nSüt\nYumurta\nPeynir\nMeyve\nSebze\nDeterjan\n", true),
            Yeni("Haftalık plan", "*" + hafta + "\n\n*Pazartesi\n\n*Salı\n\n*Çarşamba\n\n*Perşembe\n\n*Cuma\n\n*Cumartesi\n\n*Pazar\n"),
            Yeni("Toplantı notu", "*Toplantı, " + bugun.ToString("d MMMM yyyy", tr) + "\nKonu: \nKatılanlar: \n\n*Konuşulanlar\n- \n\n*Kararlar\n- \n\n*Yapılacaklar\n- \n")
        };
    }

    // "*" ile başlayan satır kalın yazılır.
    static Not Yeni(string ad, string metin, bool liste = false)
    {
        var satirlar = metin.Split('\n');
        return new Not
        {
            Baslik = ad, Liste = liste, Metin = metin.Replace("*", ""),
            Bicim = string.Join("0", satirlar.Select(x => x.StartsWith("*") ? new string((char)('0' + Yazi.Kalin), x.Length - 1) : new string('0', x.Length)))
        };
    }

    // Sayfanın şablonu: biten işler yeniden açılır. Resim dosyası tek sayfanın olduğu için alınmaz.
    public static Not Yap(Sayfa s, string ad)
    {
        string metin = Yazi.Duz(s.Metin), bicim = Yazi.Uydur(s.Bicim, metin.Length);
        for (int i; (i = Isaret(metin)) >= 0; bicim = bicim.Remove(i, NotPenceresi.Bitti.Length)) metin = metin.Remove(i, NotPenceresi.Bitti.Length);
        return new Not { Baslik = ad, Metin = metin, Bicim = bicim, Liste = s.Liste, Cikartmalar = s.Cikartmalar };
    }

    static int Isaret(string metin)
    {
        if (metin.StartsWith(NotPenceresi.Bitti, StringComparison.Ordinal)) return 0;
        int i = metin.IndexOf("\n" + NotPenceresi.Bitti, StringComparison.Ordinal);
        return i < 0 ? -1 : i + 1;
    }
}

public partial class Uygulama
{
    string SablonYolu { get { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(yol)), "sablonlar.json"); } }

    public List<Not> Sablonlar()
    {
        Depo.BozukDosya = null;
        var l = Depo.Oku(SablonYolu);
        if (Depo.BozukDosya != null)
            MessageBox.Show("Şablon dosyası okunamadı. Silinmedi, şurada duruyor:\n" + Depo.BozukDosya, "Pinkie", MessageBoxButton.OK, MessageBoxImage.Warning);
        return l;
    }

    // Aynı addaki şablonun yerine geçer; yeni null ise yalnızca siler.
    public void SablonYaz(string ad, Not yeni)
    {
        try
        {
            var l = Sablonlar();
            int i = l.FindIndex(x => x.Baslik == ad);
            if (i >= 0) l.RemoveAt(i);
            if (yeni != null) l.Insert(i < 0 ? l.Count : i, yeni);
            Depo.Yaz(SablonYolu, l);
        }
        catch (Exception h) { MessageBox.Show(h.Message, "Şablon kaydedilemedi", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}

public partial class NotPenceresi
{
    bool YaziVar { get { return !string.IsNullOrWhiteSpace(not.Metin); } }
    bool ResimVar { get { return not.Resimler != null && not.Resimler.Count > 0; } }
    bool CikartmaVar { get { return not.Cikartmalar != null && not.Cikartmalar.Count > 0; } }

    MenuItem SablonMenusu()
    {
        var kendi = new List<Not>();
        try { kendi = app.Sablonlar(); } catch (Exception) { }
        var m = Oge("Sayfa şablonları", null);
        foreach (var x in Sablon.Hazir(DateTime.Today).Concat(kendi))
        {
            var s = x;
            var o = Oge(s.Baslik, () => Sonra(() => SablonUygula(s)));
            // Yırtık kağıdın yeni sayfası olmaz; dolu olanın üstüne yazılmasın.
            o.IsEnabled = !YirtikSayfa || !YaziVar && !ResimVar;
            m.Items.Add(o);
        }
        m.Items.Add(new Separator());
        var yap = Oge("Bu sayfayı şablon yap…", () => Sonra(SablonYap));
        yap.IsEnabled = YaziVar || CikartmaVar;
        m.Items.Add(yap);
        if (kendi.Count == 0) return m;
        var sil = Oge("Şablon sil", null);
        foreach (var x in kendi)
        {
            string ad = x.Baslik;
            sil.Items.Add(Oge(ad, () => Sonra(() =>
            {
                if (MessageBox.Show(this, "“" + ad + "” şablonu silinsin mi? Geri alınamaz.\nBu şablondan açılmış sayfalar kalır.", "Şablon sil", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK) app.SablonYaz(ad, null);
            })));
        }
        m.Items.Add(sil);
        return m;
    }

    // Boş sayfayı doldurur; sayfa doluysa defterin sonunda yeni sayfa açar.
    void SablonUygula(Not s)
    {
        if (cekiliyor) return;
        if (not.Katli) Katla();
        SahneKapat();
        if (YaziVar || ResimVar) { if (!YirtikSayfa) Cevir(true, () => not.SonaTak(s)); return; }
        not.Metin = s.Metin;
        not.Bicim = s.Bicim;
        not.Liste = s.Liste;
        if (s.Cikartmalar != null) not.Cikartmalar = (not.Cikartmalar ?? new List<Cikartma>()).Concat(s.Cikartmalar).ToList();
        SayfaYenile();
    }

    void SablonYap()
    {
        var ad = new TextBox
        {
            Text = not.SayfaAdi(), MaxLength = 40, MinWidth = 200, FontSize = 15, Margin = new Thickness(6), Padding = new Thickness(3),
            Background = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), BorderBrush = new SolidColorBrush(Color.FromArgb(95, 70, 80, 125))
        };
        if (ad.Text.Length > 40) ad.Text = ad.Text.Substring(0, 40);
        AutomationProperties.SetName(ad, "Şablonun adı");
        var kaydet = new Button { Padding = new Thickness(6) };
        var olan = new List<string>();
        try { olan = app.Sablonlar().Select(x => x.Baslik).ToList(); } catch (Exception) { }
        Action yaz = () =>
        {
            kaydet.IsEnabled = ad.Text.Trim() != "";
            kaydet.Content = olan.Contains(ad.Text.Trim()) ? "Eskisinin yerine kaydet" : "Kaydet";
        };
        yaz();
        ad.TextChanged += (s, e) => yaz();
        var ogeler = new List<UIElement> { new TextBlock { Text = "Şablonun adı", FontSize = 13, Foreground = koyu, Margin = new Thickness(7, 4, 6, 0) }, ad };
        if (ResimVar) ogeler.Add(new TextBlock { Text = "Resimler şablona girmez.", FontSize = 12, Foreground = koyu, Margin = new Thickness(7, 0, 6, 2) });
        ogeler.Add(kaydet);
        var p = Acilan(ogeler.ToArray());
        kaydet.Click += (s, e) => { p.IsOpen = false; app.SablonYaz(ad.Text.Trim(), Sablon.Yap(not, ad.Text.Trim())); };
        ad.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter && kaydet.IsEnabled) { e.Handled = true; kaydet.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); } };
        p.Opened += (s, e) => Sonra(ad.SelectAll);
        p.IsOpen = true;
    }
}
