using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;

// Sayfaya yapıştırılmış çıkartma. X ve Y yazı alanının başına göredir; yazıyla birlikte kayar.
[DataContract]
public class Cikartma
{
    [DataMember] public int Tur;
    [DataMember] public double X, Y, Aci;

    public const double Boy = 52;
    // Sıra kayıtta durur: yenisi sona eklenir.
    public static readonly string[] Adlar = { "Kalp", "Yıldız", "Çiçek", "Gülen yüz", "Güneş", "Kedi", "Tamam", "Önemli" };
    static readonly ImageSource[] cizimler = new ImageSource[Adlar.Length];

    public static Image Resim(int tur, double boy = Boy)
    {
        // Yeni sürümün çıkartması eskisinde açılırsa kalp görünür.
        if (tur < 0 || tur >= Adlar.Length) tur = 0;
        var r = new Image { Source = cizimler[tur] ?? (cizimler[tur] = Ciz(tur)), Width = boy, Height = boy };
        AutomationProperties.SetName(r, "Çıkartma: " + Adlar[tur]);
        return r;
    }

    static ImageSource Ciz(int tur)
    {
        const string koyu = "#4A3040";
        switch (tur)
        {
            case 0: return Bas("M24,41C12,32 7,25.5 7,18.5A8.7,8.7 0 0 1 24,15.5A8.7,8.7 0 0 1 41,18.5C41,25.5 36,32 24,41Z", "#F0587E", Cizgi("M13,18.5A4,4 0 0 1 16.5,14.5", "#FFFFFF", 2.4));
            case 1: return Bas(Yildiz(5, 19, 9.5), "#FFC93C", Cizgi("M20,24V25 M28,24V25", koyu, 3), Cizgi("M21,29.5Q24,32 27,29.5", koyu, 1.8));
            case 2: return Bas(string.Concat(Enumerable.Range(0, 6).Select(i => Daire(24 + 10.5 * Math.Sin(i * Math.PI / 3), 24 - 10.5 * Math.Cos(i * Math.PI / 3), 7))), "#B48CF2", Dolu(Daire(24, 24, 6.5), "#FFD34E"));
            case 3: return Bas(Daire(24, 24, 17.5), "#FFD34E", Cizgi("M18,19V21.5 M30,19V21.5", koyu, 3.4), Cizgi("M15.5,28Q24,38 32.5,28", koyu, 2.6));
            case 4: return Bas(Yildiz(10, 19.5, 13.5), "#FF9F43", Dolu(Daire(24, 24, 10.5), "#FFD34E"));
            case 5: return Bas("M9,9L18,14.5Q24,13 30,14.5L39,9Q42,19 41,27Q39,40 24,40Q9,40 7,27Q6,19 9,9Z", "#F7A8C4", Cizgi("M17,25V27 M31,25V27", koyu, 3.4),
                Cizgi("M20.5,32.5Q22.4,34.5 24,32Q25.6,34.5 27.5,32.5", koyu, 1.6), Cizgi("M12.5,30L6.5,29 M12.5,33L7.5,34.5 M35.5,30L41.5,29 M35.5,33L40.5,34.5", koyu, 1.2), Dolu(Daire(24, 30.6, 1.6), koyu));
            case 6: return Bas(Daire(24, 24, 17.5), "#3DBE7B", Cizgi("M15.5,25L21.5,31L33,18.5", "#FFFFFF", 4.4));
            default: return Bas(Daire(24, 24, 17.5), "#F2545B", Cizgi("M24,14V26 M24,33.6V33.7", "#FFFFFF", 5));
        }
    }

    // Biçimin çevresine beyaz kesim payı ve ince gölge koyar. Saydam kare, bütün çıkartmaları aynı boyda tutar.
    static ImageSource Bas(string bicim, string renk, params Drawing[] ic)
    {
        var g = new DrawingGroup();
        g.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 48, 48))));
        var golge = Cizgi(bicim, "#38000000", 6);
        golge.Geometry.Transform = new TranslateTransform(0, 1.2);
        g.Children.Add(golge);
        g.Children.Add(Cizgi(bicim, "#FFFFFF", 5.4));
        g.Children.Add(Dolu(bicim, renk));
        foreach (var x in ic) g.Children.Add(x);
        var r = new DrawingImage(g);
        r.Freeze();
        return r;
    }

    static Brush Firca(string renk) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(renk)); }

    // F1: üst üste binen parçalar delik açmasın.
    static Geometry Sekil(string veri) { return Geometry.Parse("F1 " + veri).Clone(); }

    static GeometryDrawing Dolu(string veri, string renk) { return new GeometryDrawing(Firca(renk), null, Sekil(veri)); }

    static GeometryDrawing Cizgi(string veri, string renk, double kalin)
    {
        return new GeometryDrawing(null, new Pen(Firca(renk), kalin) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, Sekil(veri));
    }

    static string Daire(double x, double y, double r) { return Yaz("M{0},{1}A{2},{2} 0 1 1 {3},{1}A{2},{2} 0 1 1 {0},{1}Z", x - r, y, r, x + r); }

    static string Yildiz(int uc, double dis, double ic)
    {
        return "M" + string.Join("L", Enumerable.Range(0, uc * 2).Select(i =>
        {
            double a = i * Math.PI / uc, r = i % 2 == 0 ? dis : ic;
            return Yaz("{0},{1}", 24 + r * Math.Sin(a), 24 - r * Math.Cos(a));
        })) + "Z";
    }

    // Türkçe ondalık virgülü çizim yazısını bozar.
    static string Yaz(string bicim, params object[] x) { return string.Format(System.Globalization.CultureInfo.InvariantCulture, bicim, x); }
}

public partial class NotPenceresi
{
    // Boş yeri fareyi geçirir: yalnızca çıkartmanın kendisi tutulur.
    readonly Canvas cikartmalar = new Canvas { ClipToBounds = true };

    void CikartmaKur()
    {
        WindowChrome.SetIsHitTestVisibleInChrome(cikartmalar, true);
        cikartmalar.SizeChanged += (s, e) => CikartmaYerlestir();
        // Tekerlek çıkartmanın üstünde de sayfayı kaydırır.
        cikartmalar.MouseWheel += (s, e) =>
        {
            e.Handled = true;
            if (not.Liste) kaydirma.ScrollToVerticalOffset(kaydirma.VerticalOffset - e.Delta * 0.4);
            else ((TextBoxBase)alan.Child).ScrollToVerticalOffset(Kayma - e.Delta * 0.4);
        };
    }

    double Kayma { get { return not.Liste ? kaydirma.VerticalOffset : ((TextBoxBase)alan.Child).VerticalOffset; } }

    void CikartmalariYaz()
    {
        cikartmalar.Children.Clear();
        foreach (var x in not.Cikartmalar ?? new List<Cikartma>())
        {
            var c = x;
            var r = Cikartma.Resim(c.Tur);
            r.Tag = c;
            r.RenderTransform = new RotateTransform(c.Aci, Cikartma.Boy / 2, Cikartma.Boy / 2);
            r.Cursor = Cursors.SizeAll;
            r.Focusable = true;
            Action sok = () =>
            {
                not.Cikartmalar.Remove(c);
                CikartmalariYaz();
                Kutular().First().Focus();
                app.Degisti();
            };
            var tut = new Point();
            r.MouseLeftButtonDown += (s, e) => { e.Handled = true; r.Focus(); if (r.CaptureMouse()) tut = e.GetPosition(cikartmalar) - new Vector(Canvas.GetLeft(r), Canvas.GetTop(r)); };
            r.MouseMove += (s, e) =>
            {
                if (!r.IsMouseCaptured) return;
                var yer = e.GetPosition(cikartmalar) - new Vector(tut.X, tut.Y);
                c.X = Math.Max(0, Math.Min(yer.X, cikartmalar.ActualWidth - Cikartma.Boy));
                c.Y = Math.Max(0, Math.Min(yer.Y, cikartmalar.ActualHeight - Cikartma.Boy)) + Kayma;
                CikartmaYerlestir();
            };
            r.MouseLeftButtonUp += (s, e) => { e.Handled = true; r.ReleaseMouseCapture(); };
            r.LostMouseCapture += (s, e) => app.Degisti();
            r.KeyDown += (s, e) => { if (e.Key == Key.Delete) { e.Handled = true; sok(); } };
            var menu = new ContextMenu();
            menu.Items.Add(Oge("Çıkartmayı sök", sok));
            r.ContextMenu = menu;
            cikartmalar.Children.Add(r);
        }
        CikartmaYerlestir();
    }

    // Pencere daralınca ya da yazı kısalınca çıkartma kenarda görünür kalır; kayıtlı yeri değişmez.
    void CikartmaYerlestir()
    {
        if (cikartmalar.Children.Count == 0) return;
        double ic = Math.Max(cikartmalar.ActualHeight, not.Liste ? kaydirma.ExtentHeight : ((TextBoxBase)alan.Child).ExtentHeight);
        foreach (Image r in cikartmalar.Children) CikartmaYeri(r, (Cikartma)r.Tag, cikartmalar.ActualWidth, ic, Kayma);
    }

    static void CikartmaYeri(Image r, Cikartma c, double en, double boy, double kayma)
    {
        Canvas.SetLeft(r, Math.Max(0, Math.Min(c.X, en - Cikartma.Boy)));
        Canvas.SetTop(r, Math.Max(0, Math.Min(c.Y, boy - Cikartma.Boy)) - kayma);
    }

    void CikartmaSec()
    {
        var kutu = new UniformGrid { Columns = 4, Margin = new Thickness(4) };
        Popup p = null;
        for (int i = 0; i < Cikartma.Adlar.Length; i++)
        {
            int tur = i;
            var d = Dugme(Cikartma.Resim(i, 40), Cikartma.Adlar[i], Dock.Left, () => { p.IsOpen = false; CikartmaKoy(tur); });
            d.Width = d.Height = 52;
            kutu.Children.Add(d);
        }
        p = Acilan(kutu);
        p.IsOpen = true;
    }

    static readonly Random zar = new Random();

    // Görünen alanın sağ üstüne, her seferinde biraz başka yere ve açıyla yapışır; sonra sürüklenir.
    void CikartmaKoy(int tur)
    {
        if (not.Katli) Katla();
        YaprakKaldir();
        UpdateLayout();
        if (not.Cikartmalar == null) not.Cikartmalar = new List<Cikartma>();
        not.Cikartmalar.Add(new Cikartma
        {
            Tur = tur, Aci = zar.Next(-14, 15),
            X = Math.Max(0, cikartmalar.ActualWidth - Cikartma.Boy - 10 - zar.Next(70)), Y = Kayma + 10 + zar.Next(50)
        });
        CikartmalariYaz();
        app.Degisti();
    }

    // Resmi üst kenarından bantlar ve hafif eğer. Açı dosya adından gelir ki her açılışta aynı kalsın.
    static FrameworkElement Bantla(ImageSource kaynak, string ad)
    {
        int n = ad.Sum(x => x);
        double aci = (n % 2 == 0 ? 1 : -1) * (0.8 + n / 2 % 8 * 0.2);
        var resim = new Image { Source = kaynak, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(0, 9, 0, 0) };
        RenderOptions.SetBitmapScalingMode(resim, BitmapScalingMode.HighQuality);
        AutomationProperties.SetName(resim, "Nottaki resim");
        // Uçları tırtıklı yarı saydam kağıt bant.
        var bant = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M0,0L70,0L68,3L70,6L68,9L70,12L68,15L70,18L0,18L2,15L0,12L2,9L0,6L2,3Z"),
            Fill = new SolidColorBrush(Color.FromArgb(185, 255, 232, 150)), Stroke = new SolidColorBrush(Color.FromArgb(40, 120, 90, 20)), StrokeThickness = 0.6,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false,
            RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-2.5 * aci)
        };
        return new Grid { Children = { resim, bant }, HorizontalAlignment = HorizontalAlignment.Left, LayoutTransform = new RotateTransform(aci) };
    }
}
