using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

// Arayüz simgeleri: 24x24 ızgarada çizilir. Rengi verilmeyen çizgi, içinde durduğu düğmenin yazı rengini alır.
public static class Simge
{
    const double Kalin = 2.667;

    public static UIElement Arti(double boy = 18) { return Kur(boy, Cizgi("M12,4.8V19.2 M4.8,12H19.2", 3.2)); }
    public static UIElement Carpi(double boy = 18) { return Kur(boy, Cizgi("M6.3,6.3L17.7,17.7 M17.7,6.3L6.3,17.7", 3.2)); }
    public static UIElement Sol() { return Kur(14.667, Cizgi("M14.6,6L8.6,12L14.6,18", 3)); }
    public static UIElement Disari() { return Kur(17, Cizgi("M10,6H6V18H18V14 M12.4,11.6L19,5 M13.4,5H19V10.6", Kalin)); }
    public static UIElement Sag() { return Kur(14.667, Cizgi("M9.4,6L15.4,12L9.4,18", 3)); }
    public static UIElement Buyut() { return Kur(18, Cizgi("M2.4,19.4L8.2,4.8L14,19.4 M4.6,14.667H11.8 M19.6,3.4V9.8 M16.4,6.6H22.8", Kalin)); }
    public static UIElement Kucult() { return Kur(18, Cizgi("M3.6,19.4L8.2,8.4L12.8,19.4 M5.4,15.6H11 M16.4,9.2H22.8", Kalin)); }
    public static UIElement KalinYazi() { return Kur(18, Cizgi("M7.6,5H12.6A3.4,3.4 0 0 1 12.6,11.8H7.6Z M7.6,11.8H13.4A3.6,3.6 0 0 1 13.4,19H7.6Z", 3.2)); }
    public static UIElement Egik() { return Kur(18, Cizgi("M10.4,5H17.4 M6.6,19H13.6 M14,5L10,19", Kalin)); }
    public static UIElement Alti() { return Kur(18, Cizgi("M7,3.8V10A5,5 0 0 0 17,10V3.8 M5.6,20H18.4", Kalin)); }

    public static UIElement Cal() { return Kur(18, Dolu("M7.6,5V19L19,12Z", 2)); }
    public static UIElement Duraklat() { return Kur(18, Cizgi("M8,5.6V18.4 M16,5.6V18.4", 4.4)); }
    public static UIElement Onceki() { return Kur(18, Dolu("M18.4,6V18L9.4,12Z", 2), Cizgi("M5.4,6V18", Kalin)); }
    public static UIElement Sonraki() { return Kur(18, Dolu("M5.6,6V18L14.6,12Z", 2), Cizgi("M18.6,6V18", Kalin)); }

    public static UIElement Karistir() { return Kur(18, Cizgi("M3,7H6.6C11.6,7 12.4,17 17.4,17H20.4 M3,17H6.6C8.4,17 9.6,15.7 10.6,14.2 M13.4,9.8C14.4,8.3 15.6,7 17.4,7H20.4 M17.8,4L21,7L17.8,10 M17.8,14L21,17L17.8,20", 2)); }
    public static UIElement Tekrar(bool tekParca)
    {
        const string ok = "M4,13V10A4,4 0 0 1 8,6H19 M16,3L19.2,6L16,9 M20,11V14A4,4 0 0 1 16,18H5 M8,15L4.8,18L8,21";
        return Kur(18, Cizgi(tekParca ? ok + " M10.8,10.6L12.4,9.6V14.6" : ok, 2));
    }
    public static UIElement Hoparlor(bool sessiz) { return Kur(18, Dolu("M3.5,9.5H7L11.5,5.5V18.5L7,14.5H3.5Z", 1.6), Cizgi(sessiz ? "M15.5,9.5L20.5,14.5 M20.5,9.5L15.5,14.5" : "M15,9.2A4,4 0 0 1 15,14.8 M17.8,6.6A7.6,7.6 0 0 1 17.8,17.4", 2)); }

    public static UIElement Aktar(double boy) { return Kur(boy, Cizgi("M12,14.6V3.8 M7.6,8L12,3.6L16.4,8 M4.6,13.6V18A2.2,2.2 0 0 0 6.8,20.2H17.2A2.2,2.2 0 0 0 19.4,18V13.6", Kalin)); }

    public static UIElement Fosfor()
    {
        return Kur(18, Cizgi("M4,20.6H20", 3.6, new SolidColorBrush(Color.FromRgb(255, 200, 20))),
            Dondur(40, 11.3, 10, Dolu("M8.3,1.6H14.3V9.4H8.3Z", 2), Dolu("M8.9,12.4H13.7L12.7,16L9.9,17.4Z", 1.6)));
    }

    public static UIElement Silgi(double boy)
    {
        var uc = Cizgi("M10,6H5.4A2.2,2.2 0 0 0 3.2,8.2V13A2.2,2.2 0 0 0 5.4,15.2H10Z", 2);
        uc.Fill = new SolidColorBrush(Color.FromRgb(255, 143, 171));
        return Kur(boy, Dondur(-45, 12, 10.6, Dolu("M10,6H18.6A2.2,2.2 0 0 1 20.8,8.2V13A2.2,2.2 0 0 1 18.6,15.2H10Z", 2), uc),
            Cizgi("M13.6,21.333H20.6", Kalin));
    }

    public static UIElement Cark(double boy)
    {
        return Kur(boy, Dolu("F0 M8.40,3.32 Q9.02,3.09 8.98,2.50 L8.96,1.42 Q9.00,0.38 10.12,0.15 A12,12 0 0 1 13.88,0.15 Q15.00,0.38 15.04,1.42 L15.02,2.50 Q14.98,3.09 15.60,3.32 " +
            "A9.4,9.4 0 0 1 17.72,4.54 Q18.23,4.96 18.72,4.63 L19.65,4.08 Q20.56,3.59 21.33,4.45 A12,12 0 0 1 23.20,7.70 Q23.56,8.79 22.69,9.34 L21.74,9.86 Q21.21,10.13 21.32,10.77 " +
            "A9.4,9.4 0 0 1 21.32,13.23 Q21.21,13.87 21.74,14.14 L22.69,14.66 Q23.56,15.21 23.20,16.30 A12,12 0 0 1 21.33,19.55 Q20.56,20.41 19.65,19.92 L18.72,19.37 Q18.23,19.04 17.72,19.46 " +
            "A9.4,9.4 0 0 1 15.60,20.68 Q14.98,20.91 15.02,21.50 L15.04,22.58 Q15.00,23.62 13.88,23.85 A12,12 0 0 1 10.12,23.85 Q9.00,23.62 8.96,22.58 L8.98,21.50 Q9.02,20.91 8.40,20.68 " +
            "A9.4,9.4 0 0 1 6.28,19.46 Q5.77,19.04 5.28,19.37 L4.35,19.92 Q3.44,20.41 2.67,19.55 A12,12 0 0 1 0.80,16.30 Q0.44,15.21 1.31,14.66 L2.26,14.14 Q2.79,13.87 2.68,13.23 " +
            "A9.4,9.4 0 0 1 2.68,10.77 Q2.79,10.13 2.26,9.86 L1.31,9.34 Q0.44,8.79 0.80,7.70 A12,12 0 0 1 2.67,4.45 Q3.44,3.59 4.35,4.08 L5.28,4.63 Q5.77,4.96 6.28,4.54 " +
            "A9.4,9.4 0 0 1 8.40,3.32Z M7.8,12 A4.2,4.2 0 1 0 16.2,12 A4.2,4.2 0 1 0 7.8,12Z", 0));
    }

    static UIElement Kur(double boy, params UIElement[] cizimler) { return new Viewbox { Width = boy, Height = boy, Child = Tuval(cizimler) }; }

    static Canvas Tuval(UIElement[] cizimler)
    {
        var t = new Canvas { Width = 24, Height = 24 };
        foreach (var c in cizimler) t.Children.Add(c);
        return t;
    }

    static UIElement Dondur(double aci, double x, double y, params UIElement[] cizimler)
    {
        var t = Tuval(cizimler);
        t.RenderTransform = new RotateTransform(aci, x, y);
        return t;
    }

    static Path Cizgi(string veri, double kalin, Brush renk = null)
    {
        var p = new Path
        {
            Data = Geometry.Parse(veri), StrokeThickness = kalin, Stroke = renk,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
        };
        if (renk == null) p.SetBinding(Shape.StrokeProperty, DugmeRengi());
        return p;
    }

    static Path Dolu(string veri, double kalin)
    {
        var p = Cizgi(veri, kalin);
        p.SetBinding(Shape.FillProperty, DugmeRengi());
        return p;
    }

    static Binding DugmeRengi()
    {
        return new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) };
    }
}
