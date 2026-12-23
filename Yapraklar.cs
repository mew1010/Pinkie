using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

// Defterin yazılmayan yaprakları: içindekiler, ay yaprağı ve kapak cebi. Açıkken sayfanın üstünü örter, sayfa değişmez.
public partial class NotPenceresi
{
    enum Yaprak { Yok, Icindekiler, Ay, Cep }

    static readonly string[] yaprakAdlari = { "", "İçindekiler", "Ay yaprağı", "Kapak cebi" };
    readonly Border yaprak = new Border { Visibility = Visibility.Collapsed, Focusable = true, FocusVisualStyle = null };
    // Yazı, ayar sütunu ve resimler: yaprak açıkken gizlenir ki klavye görünmeyen sayfaya yazmasın.
    readonly DockPanel sayfaYuzu = new DockPanel();
    Yaprak acikYaprak;
    DateTime ay, seciliGun;

    public bool CepAcik { get { return acikYaprak == Yaprak.Cep && IsVisible && !not.Katli && not.Kenarda == 0; } }
    public void CepAc() { YaprakAc(Yaprak.Cep); }

    void YaprakAc(Yaprak hangi)
    {
        if (YirtikSayfa || cekiliyor || acikYaprak == hangi) return;
        if (not.Katli) Katla();
        AramaKapat();
        SahneKapat();
        silgi.Acik = false;
        if (hangi == Yaprak.Ay) { seciliGun = DateTime.Today; ay = seciliGun.AddDays(1 - seciliGun.Day); }
        bool oynat = Sahne.Acik && IsVisible;
        var eski = oynat ? Fotograf() : null;
        acikYaprak = hangi;
        yaprak.Visibility = Visibility.Visible;
        sayfaYuzu.Visibility = sayfaKosesi.Visibility = Visibility.Hidden;
        YaprakYenile();
        SayfaNoYaz();
        yaprak.Focus();
        Ses.Cal(Ses.Tur.Cevir);
        if (!oynat) return;
        SahneAc(Fotograf(), eski, 0);
        sahne.GeriGetir();
        SahneGoster(eski);
    }

    void YaprakKaldir()
    {
        if (acikYaprak == Yaprak.Yok) return;
        acikYaprak = Yaprak.Yok;
        yaprak.Visibility = Visibility.Collapsed;
        yaprak.Child = null;
        sayfaYuzu.Visibility = Visibility.Visible;
        sayfaKosesi.Visibility = not.Katli ? Visibility.Collapsed : Visibility.Visible;
        SayfaNoYaz();
    }

    // Tarih, cep ya da sayfa değişince açık yaprak yeniden çizilir.
    public void YaprakYenile()
    {
        if (acikYaprak == Yaprak.Yok) return;
        bool odak = yaprak.IsKeyboardFocusWithin;
        yaprak.Background = acikYaprak == Yaprak.Cep ? new SolidColorBrush(Kapak.Ic) : acikYaprak == Yaprak.Ay ? (Brush)Brushes.Transparent : cizgiler;
        yaprak.Child = acikYaprak == Yaprak.Cep ? CepYapragi() : acikYaprak == Yaprak.Ay ? AyYapragi() : Icindekiler();
        if (odak) yaprak.Focus();
    }

    // ---- Ortak parçalar ----

    TextBlock Yazi_(string metin, double boy = 14, Brush renk = null)
    {
        return new TextBlock
        {
            Text = metin, FontFamily = yaziTipi, FontSize = boy, Foreground = renk ?? koyu, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    DockPanel YaprakBasligi(Brush renk, params UIElement[] sagda)
    {
        var p = new DockPanel { Height = 32, Margin = new Thickness(6, 0, 8, 0) };
        var geri = Dugme(Simge.Sol(), "Sayfaya dön (Esc)", Dock.Left, () => SayfaCevir(true, true));
        geri.Foreground = renk;
        p.Children.Add(geri);
        foreach (var x in sagda) { DockPanel.SetDock(x, Dock.Right); p.Children.Add(x); }
        var ad = Yazi_(yaprakAdlari[(int)acikYaprak], 15, renk);
        ad.FontWeight = FontWeights.SemiBold;
        p.Children.Add(ad);
        return p;
    }

    // Tıklanan satır; klavyeden Enter ile de çalışır.
    static Border Satir(UIElement icerik, string ad, Action is_)
    {
        var b = new Border { Child = icerik, Background = Brushes.Transparent, CornerRadius = new CornerRadius(4), Cursor = Cursors.Hand, Focusable = true, FocusVisualStyle = null };
        AutomationProperties.SetName(b, ad);
        var koyulas = new SolidColorBrush(Color.FromArgb(24, 0, 0, 0));
        DependencyPropertyChangedEventHandler boya = (s, e) => b.Background = b.IsMouseOver || b.IsKeyboardFocused ? koyulas : Brushes.Transparent;
        b.IsMouseDirectlyOverChanged += boya;
        b.IsKeyboardFocusedChanged += boya;
        b.MouseEnter += (s, e) => b.Background = koyulas;
        b.MouseLeave += (s, e) => b.Background = b.IsKeyboardFocused ? koyulas : Brushes.Transparent;
        b.MouseLeftButtonDown += (s, e) => e.Handled = true;
        b.MouseLeftButtonUp += (s, e) => { e.Handled = true; is_(); };
        b.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; is_(); } };
        return b;
    }

    static ScrollViewer Kayan(UIElement icerik)
    {
        return new ScrollViewer { Content = icerik, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    }

    static UIElement Nokta(Brush renk, double boy)
    {
        return new System.Windows.Shapes.Ellipse { Width = boy, Height = boy, Fill = renk, VerticalAlignment = VerticalAlignment.Center };
    }

    // ---- İçindekiler ----

    UIElement Icindekiler()
    {
        var kutu = new StackPanel { Margin = new Thickness(6, 0, 12, 0) };
        var sayfalar = not.Tumu();
        for (int i = 0; i < sayfalar.Count; i++)
        {
            int no = i;
            var s = sayfalar[i];
            if (s.BosSayfa && i != not.Sira) continue;
            var satir = new DockPanel { Height = SatirBoyu };
            var numara = Yazi_(s.Numara.ToString());
            numara.Margin = new Thickness(4, 0, 4, 0);
            DockPanel.SetDock(numara, Dock.Right);
            satir.Children.Add(numara);
            var isaret = new Border { Width = 18, Child = s.Ayrac == null ? null : Nokta(ayracRenkleri[(s.AyracRenk & int.MaxValue) % ayracRenkleri.Length], 10) };
            satir.Children.Add(isaret);
            string ad = s.SayfaAdi();
            var yazi = Yazi_(ad);
            // Açık olan sayfa kalın durur.
            if (i == not.Sira) yazi.FontWeight = numara.FontWeight = FontWeights.Bold;
            satir.Children.Add(yazi);
            satir.Children.Add(new System.Windows.Shapes.Line
            {
                X2 = 1, Stretch = Stretch.Fill, Stroke = koyu, StrokeThickness = 1.2, StrokeDashArray = new DoubleCollection { 1, 3 }, Opacity = 0.5,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 2, 7)
            });
            kutu.Children.Add(Satir(satir, ad + ", sayfa " + s.Numara, () => { SahneKapat(); SayfayaGit(no); }));
        }
        var dip = new UniformGrid { Columns = 2, Margin = new Thickness(8, 4, 8, 4) };
        foreach (var y in new[] { Yaprak.Ay, Yaprak.Cep })
        {
            var hangi = y;
            dip.Children.Add(new Button { Content = YaprakAdi(y), Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(3, 0, 3, 0) });
            ((Button)dip.Children[dip.Children.Count - 1]).Click += (s, e) => YaprakAc(hangi);
        }
        return Dizili(YaprakBasligi(koyu), dip, Kayan(kutu));
    }

    string YaprakAdi(Yaprak y)
    {
        int n = y == Yaprak.Cep ? app.Cepteki.Count : 0;
        return yaprakAdlari[(int)y] + (n > 0 ? " (" + n + ")" : "");
    }

    static UIElement Dizili(UIElement ust, UIElement alt, UIElement orta)
    {
        var p = new DockPanel();
        DockPanel.SetDock(ust, Dock.Top);
        DockPanel.SetDock(alt, Dock.Bottom);
        p.Children.Add(ust);
        p.Children.Add(alt);
        p.Children.Add(orta);
        return p;
    }

    // ---- Ay yaprağı ----

    static readonly Brush sonTarihRengi = new SolidColorBrush(Color.FromRgb(214, 40, 62)), hatirlatmaRengi = new SolidColorBrush(Color.FromRgb(29, 78, 216));

    UIElement AyYapragi()
    {
        Func<UIElement, string, int, Button> gez = (simge, ad, yon) =>
        {
            var d = Dugme(simge, ad, Dock.Right, () => { ay = ay.AddMonths(yon); seciliGun = ay.Month == DateTime.Today.Month && ay.Year == DateTime.Today.Year ? DateTime.Today : ay; YaprakYenile(); });
            // Uç tarihlerde DateTime taşmasın.
            d.IsEnabled = yon < 0 ? ay.Year > 1900 : ay.Year < 2200;
            return d;
        };
        var ayAdi = Yazi_(ay.ToString("MMMM yyyy", tr), 14);
        ayAdi.FontWeight = FontWeights.SemiBold;
        var ust = new StackPanel();
        ust.Children.Add(YaprakBasligi(koyu, gez(Simge.Sag(), "Sonraki ay", 1), ayAdi, gez(Simge.Sol(), "Önceki ay", -1)));

        var izgara = new UniformGrid { Columns = 7, Margin = new Thickness(8, 0, 8, 0) };
        foreach (string g in new[] { "Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz" })
        {
            var x = Yazi_(g, 11.5);
            x.HorizontalAlignment = HorizontalAlignment.Center;
            x.Opacity = 0.65;
            izgara.Children.Add(x);
        }
        for (int i = ((int)ay.DayOfWeek + 6) % 7; i > 0; i--) izgara.Children.Add(new Border());
        for (var g = ay; g.Month == ay.Month; g = g.AddDays(1))
        {
            var gun = g;
            var olaylar = Gun.Olaylar(app.Notlar, g);
            var hucre = new StackPanel { Height = 29 };
            var no = Yazi_(g.Day.ToString(), 13.5, g == DateTime.Today ? kirmiziCarpi : null);
            no.HorizontalAlignment = HorizontalAlignment.Center;
            if (g == DateTime.Today) no.FontWeight = FontWeights.Bold;
            hucre.Children.Add(no);
            var noktalar = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var o in olaylar.Take(3))
            {
                var n = (FrameworkElement)Nokta(o.Son ? sonTarihRengi : hatirlatmaRengi, 5);
                n.Margin = new Thickness(1, 1, 1, 0);
                noktalar.Children.Add(n);
            }
            hucre.Children.Add(noktalar);
            var s = Satir(hucre, g.ToString("d MMMM dddd", tr) + (olaylar.Count > 0 ? ", " + olaylar.Count + " kayıt" : ""), () => { seciliGun = gun; YaprakYenile(); });
            if (g == seciliGun) { s.BorderBrush = koyu; s.BorderThickness = new Thickness(1.2); } else s.Padding = new Thickness(1.2);
            izgara.Children.Add(s);
        }
        ust.Children.Add(izgara);

        var baslik = Yazi_(seciliGun.ToString("d MMMM dddd", tr) + " · " + Gun.Kalan((seciliGun - DateTime.Today).Days), 13);
        baslik.FontWeight = FontWeights.SemiBold;
        baslik.Margin = new Thickness(12, 6, 12, 2);
        ust.Children.Add(baslik);
        foreach (var o in Gun.Olaylar(app.Notlar, seciliGun))
        {
            var d = o.Not;
            var satir = new DockPanel { Height = SatirBoyu };
            satir.Children.Add(new Border { Width = 18, Child = Nokta(o.Son ? sonTarihRengi : hatirlatmaRengi, 8) });
            var ne = Yazi_(o.Son ? "Son tarih" : o.An.ToString("HH:mm", CultureInfo.InvariantCulture), 13);
            ne.Margin = new Thickness(0, 0, 8, 0);
            satir.Children.Add(ne);
            satir.Children.Add(Yazi_(d.Ad()));
            var s = Satir(satir, ne.Text + ", " + d.Ad(), () => app.DefteriAc(d));
            s.Margin = new Thickness(8, 0, 8, 0);
            ust.Children.Add(s);
        }
        if (ust.Children.Count == 3)
        {
            var bos = Yazi_("Bu günde son tarih ya da hatırlatıcı yok.", 13);
            bos.Opacity = 0.65;
            bos.Margin = new Thickness(12, 0, 12, 0);
            ust.Children.Add(bos);
        }
        return Kayan(ust);
    }

    // ---- Kapak cebi ----

    UIElement CepYapragi()
    {
        var acikRenk = new SolidColorBrush(Color.FromRgb(236, 232, 226));
        var kagitlar = app.Cepteki;
        var kutu = new StackPanel { Margin = new Thickness(18, 2, 18, 0) };
        foreach (var x in kagitlar)
        {
            var k = x;
            string ad = k.SayfaAdi();
            var d = app.Defteri(k);
            var satir = new DockPanel { Margin = new Thickness(10, 4, 4, 4) };
            Action<UIElement, string, Action> dugme = (simge, yazi, is_) =>
            {
                var b = Dugme(simge, yazi, Dock.Right, is_);
                b.Width = b.Height = 28;
                satir.Children.Add(b);
            };
            dugme(Simge.Carpi(16), "Çöpe at", () => app.Sil(null, k));
            dugme(Simge.Disari(), "Cepten çıkar, masaüstüne koy", () => app.CeptenAl(k, this));
            dugme(Simge.Arti(17), d == this ? "Yerine tak" : "Bu deftere tak", () => app.CeptenTak(k, this));
            var yazilar = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var ust = Yazi_(ad);
            ust.FontWeight = FontWeights.SemiBold;
            yazilar.Children.Add(ust);
            var alt = Yazi_((d == null ? "Defteri yok" : d.not.Ad()) + " · sayfa " + k.Numara, 11.5);
            alt.Opacity = 0.7;
            yazilar.Children.Add(alt);
            satir.Children.Add(yazilar);
            kutu.Children.Add(new Border
            {
                Child = satir, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 0, 5), Height = 46,
                Background = new SolidColorBrush(renkler[(k.Renk & int.MaxValue) % renkler.Length])
            });
        }
        if (kagitlar.Count == 0)
        {
            var bos = Yazi_("Cep boş. Yırttığın kağıdı buraya sürükle ya da kağıdın çarkından \"Cebe koy\" de.", 13, acikRenk);
            bos.TextWrapping = TextWrapping.Wrap;
            bos.TextTrimming = TextTrimming.None;
            kutu.Children.Add(bos);
        }
        // Cep: ağzı ortada hafif oyuk kraft kağıt.
        var cep = new Grid { Height = 74, Margin = new Thickness(10, 0, 10, 10) };
        cep.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M0,0 L38,0 Q50,14 62,0 L100,0 L100,60 L0,60 Z"), Stretch = Stretch.Fill,
            Fill = new SolidColorBrush(Color.FromRgb(201, 169, 124)), Stroke = new SolidColorBrush(Color.FromRgb(150, 119, 78)), StrokeThickness = 1
        });
        var etiket = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(8, 0, 8, 9) };
        var sayi = Yazi_(kagitlar.Count == 0 ? "Boş" : kagitlar.Count + " kağıt", 15);
        sayi.FontWeight = FontWeights.Bold;
        sayi.HorizontalAlignment = HorizontalAlignment.Center;
        etiket.Children.Add(sayi);
        etiket.Children.Add(Yazi_("Bütün defterlerde ortak. Kendiliğinden silinmez.", 11.5));
        cep.Children.Add(etiket);
        return Dizili(YaprakBasligi(acikRenk), cep, Kayan(kutu));
    }

    // Yırtık kağıt, cebi açık bir defterin üstüne bırakıldıysa cebe girer.
    bool CebeBirak()
    {
        if (!YirtikSayfa || !app.CepUstunde(this)) return false;
        app.CebeKoy(this);
        return true;
    }

    public bool ImlecKagitta() { return new Rect(kagit.RenderSize).Contains(Imlec()); }
}

public partial class Uygulama
{
    string SeslerAcik { get { return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(yol)), "sesler-acik"); } }

    public List<Not> Notlar { get { return notlar; } }
    public List<Not> Cepteki { get { return notlar.Where(n => n.Cepte && n.Silindi == null).ToList(); } }

    void SesleriYaz(bool acik)
    {
        try
        {
            if (acik) System.IO.File.WriteAllText(SeslerAcik, ""); else System.IO.File.Delete(SeslerAcik);
            Ses.Acik = acik;
            Ses.Cal(Ses.Tur.Cevir);
        }
        catch (Exception h) { MessageBox.Show(h.Message, "Ses ayarı değiştirilemedi", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    public void YapraklariYenile() { foreach (var p in Windows.OfType<NotPenceresi>().ToList()) p.YaprakYenile(); }

    public void DefteriAc(Not n)
    {
        var p = Windows.OfType<NotPenceresi>().FirstOrDefault(x => x.not == n);
        if (p != null) p.OneGetir();
    }

    public bool CepUstunde(NotPenceresi k) { return Windows.OfType<NotPenceresi>().Any(p => p != k && p.CepAcik && p.ImlecKagitta()); }

    public void CebeKoy(NotPenceresi p)
    {
        p.not.Cepte = true;
        p.Tag = "cepte"; // Closing gizlemek yerine kapatsın
        p.Close();
        Degisti();
        YapraklariYenile();
    }

    public void CeptenAl(Not k, NotPenceresi yanindaki)
    {
        k.Cepte = false;
        // Eski yerinde açılsaydı defterinin dibindeyse kendiliğinden takılırdı.
        if (yanindaki != null)
        {
            var yer = BosYer(yanindaki, k.En, k.Boy);
            k.X = yer.X;
            k.Y = yer.Y;
        }
        KagitAc(k);
        YapraklariYenile();
    }

    // Kendi defterinde eski yerine, başka defterde sona takılır; defter o sayfada açılır.
    public void CeptenTak(Not k, NotPenceresi d)
    {
        if (d.not.Silindi != null || !notlar.Contains(d.not) || !notlar.Remove(k)) return;
        if (d.not.Artiklar != null && d.not.Artiklar.Contains(k.Iz)) d.not.Tak(k); else d.not.SonaTak(k);
        Degisti();
        d.Takildi();
        YapraklariYenile();
    }
}
