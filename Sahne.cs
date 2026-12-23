using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

// Yırtık kenar ve telde kalan parçalar. Aynı iz (tohum) hem kağıdın kenarını hem de telde kalanları belirler.
public static class Yirtik
{
    // Parça bırakan halkalar: tek tük, ama en az iki tane.
    static HashSet<int> Kopan(int halka, Random r)
    {
        var k = new HashSet<int>();
        int sayi = Math.Min(halka, Math.Max(2, halka / 4));
        while (k.Count < sayi) k.Add(r.Next(halka));
        return k;
    }

    static List<Point> Kenar(double en, int iz)
    {
        var r = new Random(iz);
        var halka = Spiral.Halkalar(en);
        var kopan = Kopan(halka.Count, r);
        var p = new List<Point>();
        for (double x = 0; x < en; x += 1.5 + r.NextDouble() * 2)
        {
            int i = 0;
            for (int j = 1; j < halka.Count; j++) if (Math.Abs(halka[j] - x) < Math.Abs(halka[i] - x)) i = j;
            double uzak = Math.Abs(halka[i] - x);
            double y = kopan.Contains(i) && uzak < 10 ? Spiral.Delik + r.NextDouble() * 4
                : uzak < 4.5 ? Spiral.Delik + r.NextDouble() : 1 + r.NextDouble() * 3;
            p.Add(new Point(x, y));
        }
        p.Add(new Point(en, 2));
        return p;
    }

    static Geometry Cokgen(IEnumerable<Point> p)
    {
        var g = new StreamGeometry();
        using (var c = g.Open()) { c.BeginFigure(p.First(), true, true); c.PolyLineTo(p.Skip(1).ToList(), true, true); }
        g.Freeze();
        return g;
    }

    public static Geometry Kagit(Size b, int iz)
    {
        return Cokgen(Kenar(b.Width, iz).Concat(new[] { new Point(b.Width, b.Height), new Point(0, b.Height) }));
    }

    // Yırtılan kağıdın kenarında açığa çıkan beyaz lif.
    public static Geometry Lif(double en, int iz)
    {
        var k = Kenar(en, iz);
        var r = new Random(iz + 1);
        return Cokgen(k.Concat(k.AsEnumerable().Reverse().Select(p => new Point(p.X, p.Y + 0.8 + r.NextDouble() * 1.8))));
    }

    public static readonly Brush LifRengi = DonukRenk(Color.FromArgb(215, 255, 255, 255));
    // Donuk fırça başka iş parçacığında da kullanılabilir.
    static Brush DonukRenk(Color r) { var b = new SolidColorBrush(r); b.Freeze(); return b; }

    public static void ParcaCiz(DrawingContext dc, double en, int iz, Color renk)
    {
        var halka = Spiral.Halkalar(en);
        var acik = new SolidColorBrush(Color.Add(Color.Multiply(renk, 0.6f), Color.Multiply(Colors.White, 0.4f)));
        var kenar = new Pen(new SolidColorBrush(Color.FromArgb(90, 60, 50, 50)), 0.5);
        foreach (int i in Kopan(halka.Count, new Random(iz)))
        {
            var r = new Random(iz ^ (i * 7919));
            var alt = new List<Point>();
            double sol = -6 - r.NextDouble() * 4, sag = 6 + r.NextDouble() * 4;
            for (double x = sag; x > sol; x -= 1.5 + r.NextDouble() * 1.5) alt.Add(new Point(x, 13 + r.NextDouble() * 5));
            var p = new[] { new Point(sol, 7), new Point(sol + 1.5, 1.5), new Point(sag - 1, 0.5), new Point(sag, 8) }.Concat(alt).ToList();
            var g = Cokgen(p);
            dc.PushTransform(new TranslateTransform(halka[i], Spiral.Tasma));
            dc.PushTransform(new RotateTransform(r.NextDouble() * 24 - 12, 0, 6));
            dc.PushTransform(new TranslateTransform(1, 1.6));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), null, g);
            dc.Pop();
            dc.DrawGeometry(acik, kenar, g);
            dc.DrawGeometry(LifRengi, null, Cokgen(alt.Concat(alt.AsEnumerable().Reverse().Select(a => new Point(a.X, a.Y - 1.5)))));
            dc.Pop();
            dc.Pop();
        }
    }
}

// Telde kalan kağıt parçaları.
public class Parcalar : FrameworkElement
{
    readonly Not not;
    readonly Func<Color> renk;
    public Parcalar(Not n, Func<Color> renk) { not = n; this.renk = renk; IsHitTestVisible = false; }

    protected override void OnRender(DrawingContext dc)
    {
        // Çok sayfa yırtılınca tel kağıtla dolmasın: yalnızca son üçünün izi görünür.
        var iz = not.Artiklar ?? new List<int>();
        foreach (int i in iz.Skip(iz.Count - 3)) Yirtik.ParcaCiz(dc, ActualWidth, i, renk());
    }
}

public static class Kapak
{
    public static readonly Color Ic = Color.FromRgb(44, 45, 48);

    // Keten dokusu: seyrek ilmekler ve hafif benek.
    static Brush Keten()
    {
        const int n = 96;
        var r = new Random(5);
        var veri = new byte[n * n * 4];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int v = 21 + (x % 3 == 0 ? 7 : 0) + (y % 3 == 0 ? 7 : 0) + r.Next(7), i = (y * n + x) * 4;
                veri[i] = (byte)(v + 2); veri[i + 1] = veri[i + 2] = (byte)v; veri[i + 3] = 255;
            }
        return new ImageBrush(BitmapSource.Create(n, n, 96, 96, PixelFormats.Bgra32, null, veri, n * 4))
        {
            TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, n * 0.75, n * 0.75)
        };
    }

    public static BitmapSource Ciz(double en, double boy, double olcek)
    {
        return Sahne.Resim(en, boy, olcek, dc =>
        {
            var tum = new Rect(0, 0, en, boy);
            dc.PushClip(new RectangleGeometry(tum, 9, 9));
            dc.DrawRectangle(Keten(), null, tum);
            dc.DrawRectangle(new LinearGradientBrush(Color.FromArgb(34, 255, 255, 255), Color.FromArgb(40, 0, 0, 0), 60), null, tum);
            dc.Pop();
            dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)), 1), new Rect(0.5, 0.5, en - 1, boy - 1), 9, 9);

            var altin = new LinearGradientBrush(new GradientStopCollection {
                new GradientStop(Color.FromRgb(150, 112, 52), 0), new GradientStop(Color.FromRgb(240, 216, 150), 0.45),
                new GradientStop(Color.FromRgb(176, 134, 66), 1) }, 35);
            double punto = Math.Max(12, Math.Min(30, en / 13)), ara = punto * 0.32;
            var harf = "NOTEBOOK".Select(c => new FormattedText(c.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Georgia"), punto, altin)).ToList();
            double x = (en - harf.Sum(h => h.Width) - ara * (harf.Count - 1)) / 2, y = boy * 0.46;
            foreach (var h in harf) { dc.DrawText(h, new Point(x, y)); x += h.Width + ara; }

            double b = punto * 0.42;
            dc.PushTransform(new TranslateTransform(en / 2, y + punto * 2.3));
            dc.PushTransform(new ScaleTransform(b, b));
            dc.DrawGeometry(altin, null, Geometry.Parse("M 0,-1 Q 0.12,-0.12 1,0 Q 0.12,0.12 0,1 Q -0.12,0.12 -1,0 Q -0.12,-0.12 0,-1 Z"));
            dc.Pop();
            dc.Pop();
        });
    }
}

// Defterin üstünde duran, tıklamayı geçiren saydam pencere. Dönen sayfayı ve kapağı 3B kağıt olarak çizer.
// Ölçüler sayfaya göredir: (0,0) telin altındaki sol üst köşe, y aşağı doğru.
public class Sahne : Window
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr p, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr p, int i, int d);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr p, uint renk, byte saydam, uint bayrak);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr p, IntPtr arka, int x, int y, int en, int boy, uint bayrak);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr p, int[] pay);

    const int Yatay = 40, Dikey = 50;
    const double Yaricap = 22, SonAci = 268, EnCokAcilma = 0.14;
    // esik: gerilen sayfa bu kadar daha çekilince baştan başa yırtılır.
    // gergin: köşe telin bu kadar üstüne çıkınca yırtılma başlar.
    readonly double en, boy, yan, ust, esik, gergin;
    // Aynı kağıdın iki parçası: solu telden kopmuş, sağı hâlâ takılı.
    readonly MeshGeometry3D ag = new MeshGeometry3D(), kopukAg = new MeshGeometry3D();
    readonly GeometryModel3D model, kopukModel;
    readonly Viewport3D gorus = new Viewport3D();
    readonly Grid hepsi = new Grid();
    readonly Grid tel;
    readonly Parcalar parca;
    readonly Color arka;
    readonly BitmapSource[] duz;
    // Yırtık görünüm arka planda çizilir ki sayfa kalkarken takılmasın.
    readonly Task<BitmapSource[]> kopuk;
    readonly double olcek;
    readonly Window defter;
    readonly Point defterYeri;
    IntPtr pencere;
    Action durdur;
    bool bitti;

    public static bool Acik { get { return SystemParameters.ClientAreaAnimation; } }
    public Point Kose { get { return new Point(0, boy); } }

    public static BitmapSource Resim(double en, double boy, double olcek, Action<DrawingContext> ciz)
    {
        var v = new DrawingVisual();
        using (var dc = v.RenderOpen()) ciz(dc);
        var r = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(en * olcek)), Math.Max(1, (int)Math.Ceiling(boy * olcek)),
            96 * olcek, 96 * olcek, PixelFormats.Pbgra32);
        r.Render(v);
        r.Freeze();
        return r;
    }

    // Her karede 0-1 arası ilerlemeyi verir. Süre ilk kareden başlar: pencere geç açılsa da hareket atlamaz.
    public static Action Oynat(double sn, Action<double> kare, Action sonra)
    {
        Stopwatch w = null;
        EventHandler h = null;
        h = (s, e) =>
        {
            if (w == null) w = Stopwatch.StartNew();
            double t = Math.Min(1, w.Elapsed.TotalSeconds / sn);
            if (t >= 1) CompositionTarget.Rendering -= h;
            kare(t);
            if (t >= 1) sonra();
        };
        CompositionTarget.Rendering += h;
        return () => CompositionTarget.Rendering -= h;
    }

    static double Yumusat(double t) { return t * t * (3 - 2 * t); }

    // x, y: sayfanın masaüstündeki yeri. alttaki: varsa dönen sayfanın altında sabit duran resim. iz 0 ise yırtılamaz.
    public Sahne(Window defter, double x, double y, double en, double boy, double olcek, BitmapSource resim, Color arka, double saydam, BitmapSource alttaki, int iz, Color renk = default(Color))
    {
        this.defter = defter;
        this.en = en;
        this.boy = boy;
        this.arka = arka;
        this.olcek = olcek;
        this.saydam = saydam;
        // Elde sallanan kağıt alt köşesinden döner; uzun ya da geniş sayfada da pencereden taşmasın.
        yan = Math.Max(160, Math.Max(en / 5, boy * 0.27)) + EnCokAcilma * boy;
        ust = boy * (1.01 + EnCokAcilma);
        // Defter ekranın tepesine yakınsa yukarıda çekecek yer azdır; sayfa yine de yırtılabilsin.
        double yer = Math.Max(0, y - SystemParameters.VirtualScreenTop);
        gergin = Math.Min(boy * 0.35, yer * 0.4);
        esik = Math.Max(70, Math.Min(130, yer * 0.4));
        duz = Yuzler(resim);
        if (iz != 0) kopuk = Arkada(() => Yuzler(Resim(en, boy, olcek, dc =>
        {
            dc.PushClip(Yirtik.Kagit(new Size(en, boy), iz));
            dc.DrawImage(resim, new Rect(0, 0, en, boy));
            dc.DrawGeometry(Yirtik.LifRengi, null, Yirtik.Lif(en, iz));
        })));

        Hazirla(this);
        Owner = defter;
        Topmost = defter.Topmost;
        Width = en + 2 * yan;
        Height = ust + boy + Math.Max(60, en * 0.27);
        double tamEn = Width, tamBoy = Height;
        defterYeri = new Point(x, y);
        Left = x - yan;
        Top = y - ust;
        SourceInitialized += (s, e) => pencere = Katman(this, tamEn, tamBoy, olcek);

        for (int j = 0; j <= Dikey; j++)
            for (int i = 0; i <= Yatay; i++) ag.TextureCoordinates.Add(new Point((double)i / Yatay, (double)j / Dikey));
        ag.TextureCoordinates.Freeze();
        kopukAg.TextureCoordinates = ag.TextureCoordinates;
        model = new GeometryModel3D { Geometry = ag };
        kopukModel = new GeometryModel3D { Geometry = kopukAg };
        Giydir(model, duz);

        // Düz duran sayfa tam kendi renginde görünsün diye iki ışığın toplamı beyazdır.
        var grup = new Model3DGroup();
        grup.Children.Add(new AmbientLight(Color.FromRgb(165, 165, 165)));
        grup.Children.Add(new DirectionalLight(Color.FromRgb(90, 90, 90), new Vector3D(0, 0, -1)));
        grup.Children.Add(model);
        grup.Children.Add(kopukModel);
        gorus.Children.Add(new ModelVisual3D { Content = grup });
        double uzaklik = 4 * boy;
        gorus.Camera = new PerspectiveCamera(new Point3D(en / 2, ust - Height / 2, uzaklik), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0),
            2 * Math.Atan(Width / 2 / uzaklik) * 180 / Math.PI) { NearPlaneDistance = 1 };


        if (alttaki != null) hepsi.Children.Add(new Image
        {
            Source = alttaki, Width = en, Height = boy, Margin = new Thickness(yan, ust, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        });
        hepsi.Children.Add(new Border { Child = gorus, Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 3, Opacity = 0.4 } });
        tel = new Grid
        {
            Width = en, Height = Spiral.Tasma + Spiral.Delik, Margin = new Thickness(yan, ust - Spiral.Tasma, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        };
        parca = new Parcalar(new Not { Artiklar = new List<int> { iz } }, () => renk);
        if (iz != 0) tel.Children.Add(parca);
        tel.Children.Add(new Spiral());
        hepsi.Children.Add(tel);
        Yirt(0);
        Content = hepsi;

        defter.LocationChanged += DefterOynadi;
        defter.SizeChanged += DefterOynadi;
        Closed += (s, e) =>
        {
            bitti = true;
            if (durdur != null) durdur();
            Tamamla();
            defter.LocationChanged -= DefterOynadi;
            defter.SizeChanged -= DefterOynadi;
        };
    }

    readonly double saydam;

    static void Hazirla(Window w)
    {
        w.WindowStyle = WindowStyle.None;
        w.ResizeMode = ResizeMode.NoResize;
        w.Background = Brushes.Transparent;
        w.ShowInTaskbar = w.ShowActivated = w.IsHitTestVisible = w.Focusable = false;
    }

    static IntPtr Katman(Window w, double en, double boy, double olcek)
    {
        // AllowsTransparency her kareyi ekran kartından geri okur; saydamlığı masaüstü yöneticisine bırakmak akıcıdır.
        var p = new WindowInteropHelper(w).Handle;
        HwndSource.FromHwnd(p).CompositionTarget.BackgroundColor = Colors.Transparent;
        DwmExtendFrameIntoClientArea(p, new[] { -1, -1, -1, -1 });
        // Tıklama alttaki deftere geçsin; Alt+Tab'da görünmesin.
        SetWindowSubclass(p, katmanKalsin, (IntPtr)1, IntPtr.Zero);
        SetWindowLong(p, -20, GetWindowLong(p, -20) | 0x80000 | 0x20 | 0x80 | 0x8000000);
        SetLayeredWindowAttributes(p, 0, 255, 2);
        // Windows pencereyi açarken ekran boyuna kırpar; uzun notta kağıt kaymasın.
        SetWindowPos(p, IntPtr.Zero, 0, 0, (int)Math.Ceiling(en * olcek), (int)Math.Ceiling(boy * olcek), 0x2 | 0x4 | 0x10);
        return p;
    }

    public class Ucan { public BitmapSource Resim; public Rect Bas; public Point Son; }

    // Masaüstündeki sayfalar uçup defterlerinin üstüne konar. basla: resimleri ekrana geldi, asılları gizlenebilir.
    public static void Topla(Window sahip, double olcek, List<Ucan> sayfalar, Action basla, Action bitince)
    {
        const double ara = 0.035, yol = 0.36;
        var alan = sayfalar.Select(u => Rect.Union(u.Bas, new Rect(u.Son, u.Bas.Size))).Aggregate(Rect.Union);
        alan.Inflate(70, 70);
        var tuval = new Canvas();
        var hareket = sayfalar.Select(u =>
        {
            var don = new RotateTransform(0, u.Bas.Width / 2, u.Bas.Height / 2);
            var git = new TranslateTransform(u.Bas.X - alan.X, u.Bas.Y - alan.Y);
            var resim = new Image { Source = u.Resim, Width = u.Bas.Width, Height = u.Bas.Height, RenderTransform = new TransformGroup { Children = { don, git } } };
            tuval.Children.Add(resim);
            return new { don, git, resim, u };
        }).ToList();
        var w = new Window { Content = tuval, Left = alan.X, Top = alan.Y, Width = alan.Width, Height = alan.Height, Topmost = true, Owner = sahip };
        Hazirla(w);
        w.SourceInitialized += (s, e) => Katman(w, alan.Width, alan.Height, olcek);
        bool oldu = false;
        w.Closed += (s, e) => { if (!oldu) { oldu = true; bitince(); } };
        // Çok sayfada bile toplam süre uzamasın.
        double gecikme = Math.Min(ara, 0.12 / Math.Max(1, sayfalar.Count - 1)), sure = yol + gecikme * (sayfalar.Count - 1);
        w.ContentRendered += (s, e) =>
        {
            basla();
            Oynat(sure, t =>
            {
                for (int i = 0; i < hareket.Count; i++)
                {
                    var h = hareket[i];
                    double q = Yumusat(Math.Max(0, Math.Min(1, (t * sure - i * gecikme) / yol))), yay = Math.Sin(Math.PI * q);
                    var v = h.u.Son - h.u.Bas.TopLeft;
                    h.git.X = h.u.Bas.X - alan.X + v.X * q;
                    h.git.Y = h.u.Bas.Y - alan.Y + v.Y * q - 36 * yay;
                    h.don.Angle = (v.X < 0 ? -7 : 7) * yay;
                    h.resim.Opacity = Math.Min(1, (1 - q) / 0.15);
                }
            }, w.Close);
        };
        w.Show();
    }

    // WPF, AllowsTransparency olmayan pencereden WS_EX_LAYERED'ı siler; o olmadan tıklama başka programlara geçmez.
    // AddHook WPF'ten önce çalıştığı için yetmez; bu sarmal WPF'in işi bitince bayrağı geri koyar.
    delegate IntPtr Sarmal(IntPtr p, int mesaj, IntPtr w, IntPtr l, IntPtr no, IntPtr veri);
    [DllImport("comctl32.dll")] static extern bool SetWindowSubclass(IntPtr p, Sarmal s, IntPtr no, IntPtr veri);
    [DllImport("comctl32.dll")] static extern bool RemoveWindowSubclass(IntPtr p, Sarmal s, IntPtr no);
    [DllImport("comctl32.dll")] static extern IntPtr DefSubclassProc(IntPtr p, int mesaj, IntPtr w, IntPtr l);
    static readonly Sarmal katmanKalsin = (p, mesaj, w, l, no, veri) =>
    {
        const int GETMINMAXINFO = 0x24, STYLECHANGING = 0x7C, NCDESTROY = 0x82;
        // ptMaxTrackSize: ekrandan büyük pencereye izin verir.
        if (mesaj == GETMINMAXINFO) { Marshal.WriteInt32(l, 32, 32000); Marshal.WriteInt32(l, 36, 32000); }
        if (mesaj == NCDESTROY) RemoveWindowSubclass(p, katmanKalsin, no);
        var sonuc = DefSubclassProc(p, mesaj, w, l);
        if (mesaj == STYLECHANGING && (int)w.ToInt64() == -20) Marshal.WriteInt32(l, 4, Marshal.ReadInt32(l, 4) | 0x80000);
        return sonuc;
    };

    // WPF çizim yapan her iş parçacığında gizli bir pencere açar; iş bitince o da kapansın diye havuz kullanılmaz.
    static Task<T> Arkada<T>(Func<T> f)
    {
        return Task.Factory.StartNew(() => { try { return f(); } finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); } },
            CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    void DefterOynadi(object s, EventArgs e) { Kapat(); }

    public void Kapat() { if (!bitti) { bitti = true; Close(); } }

    // Hareketin sonunda yapılacak iş; pencere hareket bitmeden kapansa da bir kez yapılır.
    Action sonIs;
    void Tamamla()
    {
        var i = sonIs;
        sonIs = null;
        if (i != null) i();
    }

    // Alttaki defter çizilmeden kapanırsa göz kırpar gibi olur.
    void Bitir()
    {
        if (bitti) return;
        Tamamla();
        Oynat(0.05, t => { }, Kapat);
    }

    static void Giydir(GeometryModel3D m, BitmapSource[] yuz)
    {
        m.Material = new DiffuseMaterial(new ImageBrush(yuz[0]));
        m.BackMaterial = new DiffuseMaterial(new ImageBrush(yuz[1]));
    }

    int kopukSutun = -1;
    // Üst kenarın telden ayrılmış uzunluğu. sagdan: sola çekilen sayfa sağ uçtan yırtılır; yön ilk yırtılmada seçilir.
    double yirtik;
    bool sagdan;
    // Telde kalan kısmın iki ucu.
    double BagliSol { get { return sagdan ? 0 : yirtik; } }
    double BagliSag { get { return sagdan ? en - yirtik : en; } }
    // Ayrılan kenarın elin çektiği yöne açılması; yırtığın ucuna doğru azalır.
    Vector acilma;

    // Üst kenarın x kadarını yırtar.
    void Yirt(double x)
    {
        int n = (int)Math.Round(Math.Max(0, Math.Min(1, x / en)) * Yatay);
        if (n == kopukSutun) return;
        kopukSutun = n;
        yirtik = en * n / Yatay;
        if (n > 0 && kopukModel.Material == null) Giydir(kopukModel, kopuk.Result);
        ag.TriangleIndices = sagdan ? Ucgenler(0, Yatay - n) : Ucgenler(n, Yatay);
        kopukAg.TriangleIndices = sagdan ? Ucgenler(Yatay - n, Yatay) : Ucgenler(0, n);
        parca.Clip = new RectangleGeometry(new Rect(sagdan ? en - yirtik : -20, -20, yirtik + 20, 80));
    }

    static Int32Collection Ucgenler(int bas, int son)
    {
        // Boş üçgen listesi "hiçbiri" değil "köşeleri sırayla birleştir" demektir.
        if (bas == son) return new Int32Collection { 0, 0, 0 };
        var u = new Int32Collection((son - bas) * Dikey * 6);
        for (int j = 0; j < Dikey; j++)
            for (int i = bas; i < son; i++)
            {
                int a = j * (Yatay + 1) + i, c = a + Yatay + 1;
                u.Add(a); u.Add(c); u.Add(a + 1); u.Add(a + 1); u.Add(c); u.Add(c + 1);
            }
        u.Freeze();
        return u;
    }

    Vector Acilan(double x)
    {
        if (sagdan) x = en - x;
        return x < yirtik ? acilma * (1 - x / yirtik) : new Vector();
    }

    BitmapSource[] Yuzler(BitmapSource on)
    {
        // Kağıdın arkasında ön yüzün yazısı belli belirsiz görünür.
        var ters = Resim(en, boy, olcek, dc =>
        {
            var tum = new Rect(0, 0, en, boy);
            dc.PushOpacityMask(new ImageBrush(on));
            dc.DrawRectangle(new SolidColorBrush(arka), null, tum);
            dc.Pop();
            dc.PushOpacity(saydam);
            dc.DrawImage(on, tum);
        });
        return new[] { on, ters };
    }

    void Bicimle(Func<double, double, Point3D> f)
    {
        var p = new Point3DCollection((Yatay + 1) * (Dikey + 1));
        for (int j = 0; j <= Dikey; j++)
            for (int i = 0; i <= Yatay; i++)
            {
                var a = f(en * i / Yatay, boy * j / Dikey);
                p.Add(new Point3D(a.X, -a.Y, a.Z));
            }
        p.Freeze();
        ag.Positions = kopukAg.Positions = p;
    }

    // Tel çevresinde dönüş: 0 kapalı, 180 yukarıda açık, 268 defterin arkasında yandan, 360 arkasında yatık.
    // esneme: serbest ucun telin gerisinde kaldığı açı.
    void Don(double aci, double esneme = 0)
    {
        double a = aci * Math.PI / 180, b = Math.Max(1e-4, esneme * Math.PI / 180);
        Func<double, double, Point3D> yer = (x, y) =>
        {
            double u = a - b * y / boy;
            return new Point3D(x, boy / b * (Math.Sin(a) - Math.Sin(u)), boy / b * (Math.Cos(u) - Math.Cos(a)));
        };
        gorus.Clip = aci > 180 ? new RectangleGeometry(new Rect(0, 0, Width, ust)) : null;
        Bicimle(yer);
        tel.Clip = null;
        if (aci >= 180) return;
        // Bize doğru dikilen kağıt telin önünden geçer. Deliklerin üstündeki şerit sayılmaz, tel onun içinden geçer.
        double goz = Height / 2 - ust, uzaklik = 4 * boy;
        var ekranda = Enumerable.Range(0, Dikey + 1).Select(j => yer(0, Spiral.Delik + (boy - Spiral.Delik) * j / Dikey))
            .Select(p => goz + (p.Y - goz) * uzaklik / (uzaklik - p.Z) + Spiral.Tasma).ToList();
        var ortu = new Rect(new Point(-20, ekranda.Min()), new Point(en + 20, ekranda.Max()));
        tel.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-20, -20, en + 40, 80)), new RectangleGeometry(ortu));
    }

    // Köşenin gidebileceği yer: kağıt uzamaz, üst kenarı da sol-sağ arasında telde bağlıdır.
    Point Sinir(Point p, double sol, double sag)
    {
        for (int i = 0; i < 3; i++)
        {
            p.X = Math.Max(20 + EnCokAcilma * boy - yan, Math.Min(en + yan - 20 - EnCokAcilma * boy, p.X));
            p = Cember(p, new Point(sol, 0), Math.Sqrt(sol * sol + boy * boy));
            p = Cember(p, new Point(sag, 0), Math.Sqrt(sag * sag + boy * boy));
        }
        return p;
    }

    static Point Cember(Point p, Point orta, double r)
    {
        var v = p - orta;
        return v.Length <= r ? p : orta + v * (r / v.Length);
    }

    Point Dondur(Point p, double aci)
    {
        double a = aci * Math.PI / 180, x = p.X - en;
        return new Point(en + x * Math.Cos(a) - p.Y * Math.Sin(a), x * Math.Sin(a) + p.Y * Math.Cos(a));
    }

    // Sol alt köşesi m noktasına gelecek biçimde sayfayı bir silindire sararak kıvırır.
    // elde: kağıt kopmuştur; köşe pencerede hep aynı yere oturur, kağıdı pencere taşır.
    void Kivir(Point m, double aci, bool elde = false)
    {
        // Köşe yerinden yeni kalkarken sola çekiş yavaş başlar; kağıt bir anda dik kıvrılmaz.
        if (!elde && m.X < Kose.X) m.X = Kose.X + (m.X - Kose.X) * Math.Min(1, (m - Kose).Length / 60);
        var kay = elde ? Kose + sapma - Dondur(m, aci) : new Vector();
        gorus.Clip = null;
        var v = m - Kose;
        double boyu = v.Length;
        var n = boyu < 0.5 ? new Vector(0, -1) : v / boyu;
        double yer = 2 * Math.Min(-boy * n.Y + BagliSol * n.X, -boy * n.Y + BagliSag * n.X);
        double r = Math.Max(0.5, Math.Min(Math.Min(Yaricap, boyu / 4), (yer - boyu) / Math.PI));
        double kat = boyu < 0.5 ? 0 : (boyu + Math.PI * r) / 2;
        Bicimle((x, y) =>
        {
            double s = kat - (x * n.X + (y - boy) * n.Y), z = 0;
            var p = new Point(x, y);
            if (s > Math.PI * r) { p += n * (2 * s - Math.PI * r); z = 2 * r; }
            else if (s > 0) { p += n * (s - r * Math.Sin(s / r)); z = r * (1 - Math.Cos(s / r)); }
            if (aci != 0) p = Dondur(p, aci);
            p += kay + Acilan(x);
            return new Point3D(p.X, p.Y, z);
        });
        TeliOrt(n, kat, r, aci);
    }

    // Kıvrılıp öne gelen kağıt telin önünden geçer: telin o kısmı görünmez.
    void TeliOrt(Vector n, double kat, double r, double aci)
    {
        // Deliklerin üstündeki şerit sayılmaz, tel onun içinden geçer.
        double uc = sagdan ? BagliSag : BagliSol;
        var k = new[] { new Point(0, Spiral.Delik), new Point(uc, Spiral.Delik), new Point(en, Spiral.Delik),
            new Point(en, boy), new Point(uc, boy), new Point(0, boy) };
        // Kağıdın, kıvrımın dış kenarından öteye geçmiş miktarı; artıysa öndedir.
        Func<Point, double> gecen = p => kat - (p.X * n.X + (p.Y - boy) * n.Y) - (Math.PI - 1) * r;
        var on = new List<Point>();
        for (int i = 0; i < k.Length; i++)
        {
            Point a = k[i], b = k[(i + 1) % k.Length];
            double ga = gecen(a), gb = gecen(b);
            if (ga > 0) on.Add(a);
            if (ga > 0 != gb > 0) on.Add(a + (b - a) * (ga / (ga - gb)));
        }
        if (on.Count < 3) { tel.Clip = null; return; }
        var ortu = new StreamGeometry();
        using (var c = ortu.Open())
        {
            var q = on.Select(p => Dondur(p + n * (2 * gecen(p) + (Math.PI - 2) * r), aci) + Acilan(p.X) + new Vector(0, Spiral.Tasma)).ToList();
            c.BeginFigure(q[0], true, true);
            c.PolyLineTo(q.Skip(1).ToList(), true, false);
        }
        tel.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-20, -20, en + 40, 80)), ortu);
    }

    // Köşe m0'dan başlayıp telin üstünden aşar, sonra sayfa arkaya döner.
    void Cevirme(Point m0, double t)
    {
        const double pay = 0.72;
        if (t > pay) { Don(180 + (SonAci - 180) * (t - pay) / (1 - pay)); return; }
        double q = Yumusat(t / pay);
        var m = m0 + (new Point(0, -boy) - m0) * q;
        m.X += en * 0.3 * Math.Sin(Math.PI * q) * (m0.Y + boy) / (2 * boy);
        Kivir(Sinir(m, BagliSol, BagliSag), 0);
    }

    // Yarım kalmış yırtığı kapatır; verilen işlev 0'dan 1'e giderken yırtık sıfırlanır.
    Action<double> Kapanan()
    {
        double y0 = yirtik;
        var a0 = acilma;
        return q => { Yirt(y0 * (1 - q)); acilma = a0 * (1 - q); };
    }

    public void Cevir(Point m0)
    {
        if (bitti) return;
        Durdur();
        var kapan = Kapanan();
        durdur = Oynat(Acik ? 0.7 : 0.001, t => { kapan(Math.Min(1, t / 0.3)); Cevirme(m0, t); }, Bitir);
    }

    public void GeriGetir() { Cevirme(Kose, 1); durdur = Oynat(0.7, t => Cevirme(Kose, 1 - t), Bitir); }

    public void Vazgec(Action once)
    {
        if (bitti) { once(); return; }
        Durdur();
        sonIs = once;
        var m0 = son;
        var kapan = Kapanan();
        durdur = Oynat(Acik ? 0.28 : 0.001, t => { double q = Yumusat(t); kapan(q); Kivir(m0 + (Kose - m0) * q, 0); }, Bitir);
    }

    // Kapalı defter geriden öne gelip büyür, kapağı yukarı açılıp arkasına yatar. kapan: aynı hareket tersine ve hızlı oynar.
    // acik: defterin açık halinin resmi, yeri: sayfaya göre konumu, tas: kapağın sayfadan taşması.
    public void KapagiAc(double bekle, BitmapSource acik, Rect yeri, double tas, bool kapan, Action sonra)
    {
        const double uzak = 0.78, yakin = 1.04;
        double sure = kapan ? 0.8 : 1.7;
        sonIs = sonra;
        // Açılan kapağın sayfaya düşen gölgesi.
        var golge = new Border
        {
            Width = en - 2 * tas, Height = boy - tas, Margin = new Thickness(yan + tas, ust, 0, 0), CornerRadius = new CornerRadius(0, 0, 8, 8),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Background = new LinearGradientBrush(Color.FromArgb(170, 0, 0, 0), Color.FromArgb(60, 0, 0, 0), 90)
        };
        hepsi.Children.Insert(0, golge);
        hepsi.Children.Insert(0, new Image
        {
            Source = acik, Width = yeri.Width, Height = yeri.Height, Margin = new Thickness(yan + yeri.X, ust + yeri.Y, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        });
        var boyut = new ScaleTransform(kapan ? 1 : uzak, kapan ? 1 : uzak, yan + en / 2, ust + boy / 2);
        hepsi.RenderTransform = boyut;
        hepsi.Opacity = kapan ? 1 : 0;
        Don(kapan ? 360 : 0);
        durdur = Oynat(bekle + sure, t =>
        {
            double sn = t * (bekle + sure), q = Math.Max(0, (sn - bekle) / sure);
            if (kapan) q = 1 - q;
            double aci = 360 * Yumusat(q);
            hepsi.Opacity = kapan ? Math.Min(1, (sure - sn) / 0.14) : Math.Min(1, sn / 0.25);
            // Öne gelir, kapak arkaya yatarken yerine oturur.
            boyut.ScaleX = boyut.ScaleY = q < 0.65 ? uzak + (yakin - uzak) * Yumusat(q / 0.65) : yakin + (1 - yakin) * Yumusat((q - 0.65) / 0.35);
            golge.Opacity = Math.Max(0, 1 - aci / 130);
            // Karton kapak hızlanınca hafifçe esner; durunca düzelir.
            Don(aci, 16 * Math.Pow(Math.Sin(Math.PI * q), 2));
            // Asıl defter, üstündeki resim kalkmadan görünür ki geçişte göz kırpmasın.
            if (!kapan && q > 0.95) Tamamla();
        }, Bitir);
    }

    void Durdur() { if (durdur != null) durdur(); durdur = null; }

    Point son;
    public Point Son { get { return son; } }

    // Köşe fareye yapışıktır. Gerilen ya da telin epey üstüne çekilen sayfa, çekildiği yönün tersindeki uçtan başlayarak
    // kademeli yırtılır; tümü koptuysa true döner.
    public bool Cek(Point p)
    {
        if (bitti) return false;
        double zor = Math.Max((p - Sinir(p, 0, en)).Length - 6, -gergin - p.Y) / esik;
        if (yirtik == 0) sagdan = p.X < -0.05 * en;
        // Yırtık, el gevşeyince kapanmaz.
        if (zor * en > yirtik) Yirt(zor * en);
        double enCok = Math.Min(0.2 * yirtik, EnCokAcilma * boy);
        var yon = p - Kose;
        acilma = yon.Length < 1 ? new Vector() : yon * (enCok / yon.Length);
        // Soldan yırtılınca tutulan köşe de açılmayla birlikte gider; yine fareye denk gelsin.
        son = Sinir(sagdan ? p : p - acilma, BagliSol, BagliSag);
        if (!sagdan)
        {
            acilma = p - son;
            if (acilma.Length > enCok) acilma *= enCok / acilma.Length;
        }
        if (zor >= 1) { Kopar(p); return true; }
        Kivir(son, 0);
        return false;
    }

    Point hedef;
    double aci;
    // sapma: köşenin penceredeki yerinden, fark: köşenin fareden uzaklığı. Kopunca ikisi de yumuşakça sıfırlanır.
    Vector sapma, fark;

    void Kopar(Point p)
    {
        tel.Visibility = Visibility.Collapsed;
        hedef = p;
        aci = 0;
        sapma = son - Kose;
        fark = son + Acilan(0) - p;
        double onceki = p.X;
        var saat = Stopwatch.StartNew();
        EventHandler h = (s, e) =>
        {
            // Kağıt elde hafifçe kıvrık durur ve hareketle sallanır. Sallanma kare sayısına değil geçen süreye bağlıdır.
            double sn = saat.Elapsed.TotalSeconds;
            if (sn < 0.001) return;
            saat.Restart();
            double kalan = Math.Exp(-9 * sn);
            son += (Kose + new Vector(26, -38) - son) * (1 - kalan);
            sapma *= kalan;
            fark *= Math.Exp(-30 * sn);
            acilma *= kalan;
            aci += (Math.Max(-14, Math.Min(14, (hedef.X - onceki) / sn * 0.012)) - aci) * (1 - Math.Exp(-7.5 * sn));
            onceki = hedef.X;
            Elde(son, aci);
        };
        CompositionTarget.Rendering += h;
        durdur = () => CompositionTarget.Rendering -= h;
    }

    void Elde(Point m, double aci)
    {
        Kivir(m, aci, true);
        var yer = defterYeri + (hedef - Kose) + fark - sapma;
        // Left ve Top ayrı ayrı yazılınca pencere her karede iki kez taşınır.
        SetWindowPos(pencere, IntPtr.Zero, (int)Math.Round((yer.X - yan) * olcek), (int)Math.Round((yer.Y - ust) * olcek), 0, 0, 0x1 | 0x4 | 0x10);
    }

    public void Tasi(Point p) { hedef = p; }

    public void Birak(Action once)
    {
        if (bitti) { once(); return; }
        Durdur();
        sonIs = once;
        var m0 = son;
        double a0 = aci;
        Vector s0 = sapma, f0 = fark, c0 = acilma;
        durdur = Oynat(Acik ? 0.2 : 0.001, t =>
        {
            double q = Yumusat(t);
            sapma = s0 * (1 - q); fark = f0 * (1 - q); acilma = c0 * (1 - q);
            Elde(m0 + (Kose - m0) * q, a0 * (1 - q));
        }, Bitir);
    }
}
