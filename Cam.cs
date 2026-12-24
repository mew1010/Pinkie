using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D = System.Drawing;
using WF = System.Windows.Forms;

// Limitler'in cam zemini: duvar kâğıdının bulanık ve koyu hali, Windows 11'deki Mica gibi.
// Windows'un hazır bulanıklığı pencereyi hep dikdörtgen doldurur, yuvarlak şekle uymaz; bu yüzden kullanılmaz.
public partial class LimitWidget
{
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDuvarKagidi
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string ekran, [MarshalAs(UnmanagedType.LPWStr)] string dosya);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string ekran);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint no);
        uint GetMonitorDevicePathCount();
        Kutu GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string ekran);
        void SetBackgroundColor(uint renk);
        uint GetBackgroundColor();
        void SetPosition(int yer);
        int GetPosition();
    }
    [StructLayout(LayoutKind.Sequential)] struct Kutu { public int Sol, Ust, Sag, Alt; }

    static readonly Pen camKenari = KalemYap();
    static Pen KalemYap() { var p = new Pen(new SolidColorBrush(Color.FromArgb(34, 255, 255, 255)), 1); p.Freeze(); return p; }

    ImageBrush cam;
    D.Rectangle camAlani; // camın kapladığı ekran, piksel
    string camAnahtari;

    bool Camli { get { return ayar.Zemin == "glass" && cam != null; } }

    // Duvar kâğıdı okunamazsa düz siyah.
    Brush ZeminFirca(byte koyu)
    {
        if (Camli) return cam;
        return new SolidColorBrush(Color.FromArgb((byte)(ayar.Zemin == "clear" ? 255 * (ayar.Opaklik < 1 ? ayar.Opaklik.Value : 0.75) : 255), koyu, koyu, koyu));
    }

    // Duvar kâğıdı ya da ekran değiştiyse camı yeniden hazırlar.
    async void CamBak()
    {
        if (ayar.Zemin != "glass" || PresentationSource.FromVisual(this) == null) return;
        string dosya = null, yedek = null, anahtar;
        uint renk = 0;
        bool yayili = false;
        D.Rectangle alan;
        try
        {
            var ekran = Klasik ? WF.Screen.FromHandle(new WindowInteropHelper(this).Handle) : WF.Screen.AllScreens.FirstOrDefault(x => x.DeviceName == ayar.Ekran) ?? WF.Screen.PrimaryScreen;
            alan = ekran.Bounds;
            var d = (IDuvarKagidi)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")));
            for (uint i = 0; i < d.GetMonitorDevicePathCount(); i++)
            {
                string yol = d.GetMonitorDevicePathAt(i);
                Kutu k;
                try { k = d.GetMonitorRECT(yol); } catch (COMException) { continue; } // Çıkarılmış ekran da sayılır.
                if (k.Sag <= k.Sol) continue;
                string resmi = d.GetWallpaper(yol);
                if (k.Sol == alan.Left && k.Ust == alan.Top) { dosya = resmi; yedek = null; break; }
                if (string.IsNullOrEmpty(yedek)) yedek = resmi;
            }
            dosya = dosya ?? yedek; // Ekranların ölçeği farklıysa koordinatlar tutmayabilir.
            renk = d.GetBackgroundColor();
            yayili = d.GetPosition() == 5;
            // Resim silinmiş olsa da Windows'un kopyası durur.
            if (!string.IsNullOrEmpty(dosya) && !File.Exists(dosya)) dosya = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
            if (string.IsNullOrEmpty(dosya) || !File.Exists(dosya)) dosya = null;
            if (yayili) alan = WF.SystemInformation.VirtualScreen;
            anahtar = dosya + "|" + (dosya == null ? 0 : File.GetLastWriteTimeUtc(dosya).Ticks) + "|" + renk + "|" + alan;
        }
        catch (Exception) { return; } // Bir sonraki dakikada yine denenir; o zamana kadar eldeki zemin.
        if (anahtar == camAnahtari) return;
        camAnahtari = anahtar;
        BitmapSource resim = null;
        try { resim = await Task.Run(() => CamYap(dosya, renk, alan.Width / (double)alan.Height)); }
        catch (Exception) { }
        if (kapandi || anahtar != camAnahtari) return;
        if (resim == null) { camAnahtari = null; return; } // Dosya o an yazılıyor olabilir; bir dakika sonra yine denenir.
        cam = new ImageBrush(resim) { ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.Fill };
        camAlani = alan;
        Yenile();
        CamYerlestir();
    }

    // Cam ekranda sabittir; widget üstünde kayar.
    void CamYerlestir()
    {
        var kaynak = PresentationSource.FromVisual(this);
        if (!Camli || kaynak == null || double.IsNaN(Left) || double.IsNaN(Top)) return;
        double dip = kaynak.CompositionTarget.TransformFromDevice.M11, o = ayar.Olcek.Value;
        var k = Klasik ? kKart.TranslatePoint(new Point(), kKok) : new Point();
        var yer = new Rect((camAlani.X * dip - Left) / o - k.X, (camAlani.Y * dip - Top) / o - k.Y, camAlani.Width * dip / o, camAlani.Height * dip / o);
        if (yer != cam.Viewport) cam.Viewport = yer;
    }

    // Küçültülmüş kopyada bulanıklaştırır; en parlak yeri bile beyaz ve gri yazı okunacak kadar koyudur.
    static BitmapSource CamYap(string dosya, uint arkaRenk, double oran)
    {
        const int en = 192;
        int boy = Math.Max(1, (int)(en / oran));
        var cizim = new DrawingVisual();
        using (var c = cizim.RenderOpen())
        {
            c.DrawRectangle(new SolidColorBrush(Color.FromRgb((byte)arkaRenk, (byte)(arkaRenk >> 8), (byte)(arkaRenk >> 16))), null, new Rect(0, 0, en, boy));
            if (dosya != null)
            {
                var b = new BitmapImage();
                using (var s = File.Open(dosya, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    b.BeginInit();
                    b.CacheOption = BitmapCacheOption.OnLoad;
                    b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    b.DecodePixelWidth = 2 * en;
                    b.StreamSource = s;
                    b.EndInit();
                }
                double kat = Math.Max(en / (double)b.PixelWidth, boy / (double)b.PixelHeight), w = b.PixelWidth * kat, h = b.PixelHeight * kat;
                c.DrawImage(b, new Rect((en - w) / 2, (boy - h) / 2, w, h));
            }
        }
        var r = new RenderTargetBitmap(en, boy, 96, 96, PixelFormats.Pbgra32);
        r.Render(cizim);
        var ham = new byte[en * boy * 4];
        r.CopyPixels(ham, en * 4, 0);
        var x = new double[en * boy * 3];
        for (int i = 0; i < en * boy; i++) for (int k = 0; k < 3; k++) x[i * 3 + k] = ham[i * 4 + k];
        for (int tur = 0; tur < 3; tur++) { x = Bulandir(x, en, boy, 7, true); x = Bulandir(x, en, boy, 7, false); }

        double enParlak = 1;
        for (int i = 0; i < en * boy; i++) enParlak = Math.Max(enParlak, Parlaklik(x, i * 3));
        double koyult = Math.Min(0.45, 46 / enParlak);
        for (int i = 0; i < en * boy; i++)
        {
            double p = Parlaklik(x, i * 3);
            for (int k = 0; k < 3; k++) ham[i * 4 + k] = (byte)Math.Max(0, Math.Min(255, 8 + koyult * (p + 1.35 * (x[i * 3 + k] - p))));
            ham[i * 4 + 3] = 255;
        }
        var sonuc = BitmapSource.Create(en, boy, 96, 96, PixelFormats.Bgra32, null, ham, en * 4);
        sonuc.Freeze();
        return sonuc;
    }

    static double Parlaklik(double[] x, int i) { return 0.07 * x[i] + 0.72 * x[i + 1] + 0.21 * x[i + 2]; }

    static double[] Bulandir(double[] x, int en, int boy, int r, bool yatay)
    {
        var y = new double[x.Length];
        for (int s = 0; s < boy; s++)
            for (int c = 0; c < en; c++)
                for (int k = 0; k < 3; k++)
                {
                    double t = 0;
                    for (int d = -r; d <= r; d++)
                    {
                        int c2 = yatay ? Math.Max(0, Math.Min(en - 1, c + d)) : c, s2 = yatay ? s : Math.Max(0, Math.Min(boy - 1, s + d));
                        t += x[(s2 * en + c2) * 3 + k];
                    }
                    y[(s * en + c) * 3 + k] = t / (2 * r + 1);
                }
        return y;
    }
}
