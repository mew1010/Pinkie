using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using D = System.Drawing;
using WF = System.Windows.Forms;

// Limitler'in eski görünümü: masaüstünde serbest duran kart. Fare yokken tek satıra küçülür, fare gelince büyür.
// Veri, ayarlar, okuma ve tepsi Limitler.cs ile ortaktır.
public partial class LimitWidget
{
    const double KartEn = 270;
    enum Sayfa { Limitler, Gunler, Ayarlar }

    // Pencere hep büyük halin boyundadır; kart içinde, ekran kenarına yakın köşeden büyüyüp küçülür.
    readonly Grid kKok = new Grid();
    readonly Border kKart = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14) };
    static readonly Brush kenarlik = Firca("#6A6A6A");
    readonly Canvas kIc = new Canvas { ClipToBounds = true };
    FrameworkElement kTam, kMini;
    Size kHedef;
    bool? kBuyuktu; // geçişte soldurma yalnız büyüyüp küçülürken yapılır, boy değişince değil
    bool kAcik, kOnde; // kOnde: tepsiden açıldı, toplanana kadar pencerelerin önünde
    Sayfa kSayfa;
    Point klasikBas;
    DateTime gecisSonu; // görünüm yeni değişti: pencere farenin altından kaysa da ayar sayfası biraz açık kalsın

    bool Klasik { get { return ayar.Gorunum == "classic"; } }

    // İki görünüm aynı pencerededir; ayar değişince içerik değişir.
    void KlasikKur()
    {
        if (kKart.Child == null) { kKart.Child = kIc; kKok.Children.Add(kKart); }
        Content = Klasik ? (object)kKok : tuval;
        Cursor = Cursors.Arrow;
    }

    void GorunumDegis(bool klasik)
    {
        ayar.Gorunum = klasik ? "classic" : "modern";
        kHedef = new Size();
        // Ayar sayfası yeni görünümde de açık kalsın.
        kSayfa = Sayfa.Ayarlar;
        kAcik = true;
        sekme = 1;
        durum = klasik ? Durum.Cubuk : Durum.Panel;
        uzerinde = igne = -1;
        gecisSonu = DateTime.Now.AddSeconds(1);
        KlasikKur();
        ayrilma.Stop();
        ayrilma.Interval = TimeSpan.FromSeconds(4);
        ayrilma.Start(); // Yeni içerik farenin altında değilse kendiliğinden toplansın.
    }

    void KlasikAc(bool ac)
    {
        if (kAcik == ac) return;
        kAcik = ac;
        if (!ac) { kSayfa = Sayfa.Limitler; kOnde = false; }
        KlasikDoldur();
    }

    void KlasikSayfaAc(Sayfa sayfa)
    {
        kSayfa = sayfa;
        kAcik = kOnde = true;
        Seviye();
        KlasikDoldur();
        if (IsMouseOver) return;
        ayrilma.Stop();
        ayrilma.Interval = TimeSpan.FromSeconds(8);
        ayrilma.Start();
    }

    void KlasikTasi(D.Point imlec)
    {
        double dip = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.M11;
        Left = klasikBas.X + (imlec.X - tutulan.Value.X) * dip;
        Top = klasikBas.Y + (imlec.Y - tutulan.Value.Y) * dip;
    }

    static Size Olc(FrameworkElement x) { x.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return x.DesiredSize; }

    void KlasikDoldur()
    {
        kKart.Background = ZeminFirca(14);
        kKart.BorderBrush = Camli ? secili : kenarlik;
        kIc.Children.Clear();
        kartCizim.Clear();
        kTam = KartKur();
        kMini = MiniKur();
        kIc.Children.Add(kTam);
        kIc.Children.Add(kMini);
        KlasikYerlestir();
        Canlandir();
        if (!kAcik) Seviye();
    }

    void KlasikYerlestir()
    {
        var kaynak = PresentationSource.FromVisual(this);
        if (kaynak == null || kTam == null) return;
        double dip = kaynak.CompositionTarget.TransformFromDevice.M11, o = ayar.Olcek.Value;
        Size tam = Olc(kTam), mini = Olc(kMini);
        // Kenarlık içeriğin dışında kalır.
        tam = new Size(tam.Width + 2, tam.Height + 2);
        mini = new Size(mini.Width + 2, mini.Height + 2);
        kKok.LayoutTransform = new ScaleTransform(o, o);
        kKok.Width = Math.Max(tam.Width, mini.Width);
        kKok.Height = tam.Height;
        Width = kKok.Width * o;
        Height = kKok.Height * o;

        var ana = SystemParameters.WorkArea;
        double sol = ayar.Sol ?? ana.Right - 320, ust = ayar.Ust ?? ana.Top + 24;
        var e = WF.Screen.FromRectangle(new D.Rectangle((int)(sol / dip), (int)(ust / dip), (int)(Width / dip), (int)(Height / dip))).WorkingArea;
        sol = Math.Max(e.Left * dip, Math.Min(sol, e.Right * dip - Width));
        ust = Math.Max(e.Top * dip, Math.Min(ust, e.Bottom * dip - Height));
        if (tutulan == null || !tasindi) { Left = sol; Top = ust; }

        // Ekran kenarına yakın köşede durur: büyüyünce fare hep içeride kalır.
        bool sagda = sol + Width / 2 > (e.Left + e.Right) / 2.0 * dip, altta = ust + Height / 2 > (e.Top + e.Bottom) / 2.0 * dip;
        kKart.HorizontalAlignment = sagda ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        kKart.VerticalAlignment = altta ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        foreach (var x in new[] { kTam, kMini })
        {
            if (sagda) Canvas.SetRight(x, 0); else Canvas.SetLeft(x, 0);
            if (altta) Canvas.SetBottom(x, 0); else Canvas.SetTop(x, 0);
        }

        bool buyuk = kAcik || ayar.Kucuk != true;
        var hedef = buyuk ? tam : mini;
        bool ilk = kHedef.Width == 0, ayni = kHedef == hedef;
        kHedef = hedef;
        bool donustu = kBuyuktu != buyuk;
        kBuyuktu = buyuk;
        kTam.IsHitTestVisible = buyuk;
        kMini.IsHitTestVisible = !buyuk; // Görünmezken de üstte durur, düğmeleri örtmesin.
        if (ilk || !SystemParameters.ClientAreaAnimation)
        {
            foreach (var d in new[] { WidthProperty, HeightProperty }) kKart.BeginAnimation(d, null);
            kKart.Width = hedef.Width;
            kKart.Height = hedef.Height;
            ayni = true;
        }
        if (ayni || !donustu) { kTam.Opacity = buyuk ? 1 : 0; kMini.Opacity = buyuk ? 0 : 1; }
        if (ayni) return;
        kKart.BeginAnimation(WidthProperty, Gecis(kKart.ActualWidth, hedef.Width, 280));
        kKart.BeginAnimation(HeightProperty, Gecis(kKart.ActualHeight, hedef.Height, 280));
        if (!donustu) return;
        kTam.BeginAnimation(OpacityProperty, Gecis(buyuk ? 0 : 1, buyuk ? 1 : 0, buyuk ? 280 : 140));
        kMini.BeginAnimation(OpacityProperty, Gecis(buyuk ? 1 : 0, buyuk ? 0 : 1, buyuk ? 100 : 280));
    }

    static DoubleAnimation Gecis(double bas, double son, int ms)
    {
        return new DoubleAnimation(bas, son, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } };
    }

    // Küçük hal: hesap başına logo, kalın 5 saatlik, soluk haftalık yüzde.
    FrameworkElement MiniKur()
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 5, 12, 6) };
        foreach (string ad in gosterilen)
        {
            var h = veri.Al(ad);
            if (h != null && h.Eklenmemis) continue;
            p.Children.Add(new Border { Child = Logo(ad, 15, renkler[ad]), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(p.Children.Count == 0 ? 0 : 14, 0, 6, 0) });
            var t = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var limitler = Pencereler.Select(w => h == null ? null : h.Genel(w.Kod)).Where(l => l != null).ToList();
            if (limitler.Count == 0) t.Inlines.Add(new Run("%?") { FontSize = 15, FontWeight = FontWeights.Bold, Foreground = soluk });
            string az = AzKaldi(h);
            for (int i = 0; i < (az == null ? limitler.Count : 1); i++)
                t.Inlines.Add(i == 0 ? new Run("%" + Tam(limitler[0].Dolu)) { FontSize = 15, FontWeight = FontWeights.Bold, Foreground = Uyari(limitler[0].Dolu, beyaz) }
                    : new Run(" %" + Tam(limitler[i].Dolu)) { FontSize = 13, Foreground = Uyari(limitler[i].Dolu, soluk) });
            if (az != null) t.Inlines.Add(new Run(" " + az) { FontSize = 13, Foreground = yesil });
            p.Children.Add(t);
        }
        if (p.Children.Count == 0) p.Children.Add(Yazi("＋ Hesap ekle", 15, beyaz, true));
        return p;
    }

    Button KartDugmesi(string yazi, string ipucu, bool basili, Action is_)
    {
        var d = Dugme(yazi, basili ? Firca("#50FFFFFF") : Firca("#24FFFFFF"), is_);
        d.FontSize = 12;
        d.Padding = new Thickness(7, 2, 7, 3);
        d.Margin = new Thickness(6, 0, 0, 0);
        d.ToolTip = ipucu;
        DockPanel.SetDock(d, Dock.Right);
        return d;
    }

    void SayfaSec(Sayfa s) { kSayfa = kSayfa == s ? Sayfa.Limitler : s; KlasikDoldur(); }

    FrameworkElement KartKur()
    {
        var kart = new DockPanel { Margin = new Thickness(18, 12, 18, 16), Width = KartEn };
        var ust = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        ust.Children.Add(KartDugmesi("↻", "Şimdi yenile", false, ElleYenile));
        ust.Children.Add(KartDugmesi("⚙", "Ayarlar", kSayfa == Sayfa.Ayarlar, () => SayfaSec(Sayfa.Ayarlar)));
        ust.Children.Add(KartDugmesi("Son 7 gün", "Hangi gün ne kadar kullandın", kSayfa == Sayfa.Gunler, () => SayfaSec(Sayfa.Gunler)));
        var son = Yazi(okunuyor || yenileniyor ? "Okunuyor…" : SonOkuma == null ? "" : SonOkuma.Value.ToString("HH:mm"), 12, soluk);
        son.VerticalAlignment = VerticalAlignment.Center;
        son.ToolTip = "Son okuma";
        ust.Children.Add(son);
        DockPanel.SetDock(ust, Dock.Top);
        kart.Children.Add(ust);
        var ic = new StackPanel();
        if (kSayfa == Sayfa.Gunler) GunleriDoldur(ic); else if (kSayfa == Sayfa.Ayarlar) AyarlariDoldur(ic); else LimitleriDoldur(ic);
        var kaydir = Kaydirici(ic, 10 + (int)kSayfa, true);
        kaydir.MaxHeight = Math.Max(200, SystemParameters.WorkArea.Height / ayar.Olcek.Value - 90);
        kart.Children.Add(kaydir);
        return kart;
    }

    void LimitleriDoldur(Panel p)
    {
        // Ekli hesaplar üstte.
        foreach (string ad in gosterilen.OrderBy(a => veri.Al(a) != null && veri.Al(a).Eklenmemis))
        {
            var h = veri.Al(ad);
            string not = Durumu(ad), hesap = ad;
            if (h != null && h.Eklenmemis)
            {
                var ekle = Dugme(not.StartsWith("＋") ? "＋ " + ad + " hesabı ekle" : ad + ": " + not, Brushes.Transparent, () => HesapEkle(hesap));
                ekle.Foreground = soluk;
                ekle.HorizontalAlignment = HorizontalAlignment.Left;
                ekle.Padding = new Thickness(0, 4, 8, 4);
                ekle.Margin = new Thickness(0, 6, 0, 0);
                p.Children.Add(ekle);
                continue;
            }
            var baslik = new TextBlock { FontSize = 15, FontWeight = FontWeights.Bold, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, p.Children.Count == 0 ? 0 : 16, 0, 0) };
            baslik.Inlines.Add(new Run("● ") { Foreground = renkler[ad] });
            baslik.Inlines.Add(new Run(Baslik(ad) + Eskilik(ad)));
            p.Children.Add(baslik);
            if (not != null)
            {
                string neden = Neden(ad);
                p.Children.Add(new TextBlock { Text = neden == null ? not : not + ": " + neden, Foreground = soluk, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
                continue;
            }
            foreach (var a in Pencereler)
                foreach (var l in h.Limitler.Where(x => x.Pencere == a.Kod && (!x.ModeleOzel || x.Dolu >= 0.5)).OrderBy(x => x.ModeleOzel)) // Modele özel limit kullanılmadıysa yer tutmaz.
                    CubukEkle(p, a, l, Gorunen(ad, l));
        }
    }

    void CubukEkle(Panel p, Aralik a, LimitSatiri l, Yay dolu)
    {
        bool model = l.ModeleOzel;
        var satir = new DockPanel { Margin = new Thickness(0, 6, 0, 4) };
        if (!model && l.Biter != null)
        {
            var saat = Dugme("↻ " + Zaman(l), Brushes.Transparent, () => Degistir(() => ayar.GeriSayim = ayar.GeriSayim != true));
            saat.Foreground = soluk;
            saat.Padding = new Thickness(6, 0, 0, 0);
            saat.ToolTip = Zaman(l, true) + " (değiştirmek için tıkla)";
            DockPanel.SetDock(saat, Dock.Right);
            satir.Children.Add(saat);
        }
        var yuzde = YuzdeYazi(dolu, model ? 12 : 16, beyaz, true, kartCizim);
        yuzde.FontWeight = FontWeights.Bold;
        var ad = new TextBlock { Text = model ? "yalnızca " + l.Model : a.Ad, FontSize = model ? 12 : 13, Foreground = model ? soluk : beyaz, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        if (model) { DockPanel.SetDock(yuzde, Dock.Right); satir.Children.Add(yuzde); satir.Children.Add(ad); }
        else
        {
            ad.Width = 68;
            satir.Children.Add(ad);
            satir.Children.Add(yuzde);
            satir.Children.Add(new TextBlock { Text = l.Bugun == null ? "" : "(bugün %" + Yuzde(l.Bugun.Value) + ")", FontSize = 11, Foreground = soluk, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
        }
        p.Children.Add(satir);

        double boy = model ? 4 : 8;
        var g = new Grid { Height = boy };
        g.Children.Add(new Border { Background = l.Dolu >= 90 ? taraliKirmizi : tarali, CornerRadius = new CornerRadius(boy / 2) });
        var cubuk = new Border { CornerRadius = new CornerRadius(boy / 2), HorizontalAlignment = HorizontalAlignment.Left };
        g.Children.Add(cubuk);
        Bagla(kartCizim, () => { cubuk.Width = KartEn * dolu.Deger / 100; cubuk.Background = Uyari(dolu.Deger, beyaz); });
        if (a.Saat > 0 && l.Biter != null && !model)
        {
            // Tempo çizgisi: limit süresine eşit yayılsaydı doluluğun şu an olacağı yer.
            double tempo = Math.Max(0, Math.Min(100, 100 - (l.Biter.Value - DateTime.Now).TotalHours / a.Saat * 100));
            g.Children.Add(new Border { Background = beyaz, BorderBrush = Firca("#0E0E0E"), BorderThickness = new Thickness(1, 0, 1, 0), Width = 4, Height = 16, Margin = new Thickness(Math.Max(0, Math.Min(KartEn - 4, KartEn * tempo / 100 - 2)), -4, 0, -4), HorizontalAlignment = HorizontalAlignment.Left });
            g.ToolTip = "Çizgi: " + (a.Saat == 5 ? "5 saate" : "haftaya") + " eşit yayılsa şu an %" + Math.Round(tempo) + " olurdu";
        }
        p.Children.Add(g);
    }

    static readonly Brush tarali = Tara("#333333", "#6A6A6A"), taraliKirmizi = Tara("#4A2320", "#A04A42");

    static Brush Tara(string zemin, string cizgi)
    {
        var b = (Brush)XamlReader.Parse(@"<DrawingBrush xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TileMode='Tile' Viewport='0,0,6,6' ViewportUnits='Absolute' Viewbox='0,0,6,6' ViewboxUnits='Absolute'><DrawingBrush.Drawing><DrawingGroup>
  <GeometryDrawing Brush='" + zemin + @"' Geometry='M0,0 H6 V6 H0 Z'/>
  <GeometryDrawing Geometry='M-1,1 L1,-1 M-1,7 L7,-1 M5,7 L7,5'><GeometryDrawing.Pen><Pen Brush='" + cizgi + @"' Thickness='1.2'/></GeometryDrawing.Pen></GeometryDrawing>
</DrawingGroup></DrawingBrush.Drawing></DrawingBrush>");
        b.Freeze();
        return b;
    }
}
