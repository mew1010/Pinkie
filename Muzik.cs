using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using D = System.Drawing;
using WF = System.Windows.Forms;
using Oturum = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Yonetici = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Tekrar = Windows.Media.MediaPlaybackAutoRepeatMode;
using Calma = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

// Müzik: çalan parçanın kapağı, adı ve düğmeleri. Bilgi Windows'un medya denetiminden gelir;
// Spotify, tarayıcı ya da oraya bildiren başka bir oynatıcı olabilir. Hesap ve internet gerekmez.
public class MuzikWidget : Window, IMiknatisli
{
    static readonly double[] boylar = { 0.85, 1, 1.25 };
    static readonly Brush yesil = new SolidColorBrush(Color.FromRgb(30, 215, 96));

    readonly Uygulama app;
    readonly string ayarDosyasi;
    readonly FrameworkElement kok;
    readonly Border taban, zemin, perde, kapak;
    readonly UIElement nota;
    readonly TextBlock parca, sanatci;
    readonly Button geri, cal, ileri, karistir, tekrar, hoparlor, disli, sanatciAc;
    readonly Slider ses, sure;
    readonly TextBlock gecen, toplam;
    readonly FrameworkElement sesYeri, sesIci;
    readonly Popup sesKutusu;
    readonly DispatcherTimer sesKapat = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
    readonly DispatcherTimer saat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
    // Ayarlar. Yer boşsa sol alt köşe. Arka: 0 kapak, 1 siyah, 2 saydam.
    double? sol, ust;
    int boy = 1, arka;
    bool ustte;
    SesDuzeyi duzey;
    Tekrar tekrarlama;
    bool karisik, sesYaziliyor, sureYaziliyor;
    double hiz = 1;
    DateTime sarildi;
    Yonetici yonetici;
    Oturum oturum;
    bool caliyor, kapandi;
    int sira; // en son okuma; eskisi geç biterse yazılmaz

    public MuzikWidget(Uygulama app, string ayarDosyasi)
    {
        this.app = app;
        this.ayarDosyasi = ayarDosyasi;
        AyarOku();
        Title = "Müzik";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        // Sahibi masaüstü olunca "Masaüstünü göster" (Win+D) widget'ı gizlemez.
        var masa = LimitWidget.Masaustu();
        if (masa != IntPtr.Zero) new WindowInteropHelper(this).Owner = masa;

        kok = (FrameworkElement)XamlReader.Parse(govde);
        taban = (Border)kok.FindName("taban");
        zemin = (Border)kok.FindName("zemin");
        perde = (Border)kok.FindName("perde");
        kapak = (Border)kok.FindName("kapak");
        nota = (UIElement)kok.FindName("nota");
        parca = (TextBlock)kok.FindName("parca");
        sanatci = (TextBlock)kok.FindName("sanatci");
        sanatciAc = (Button)kok.FindName("sanatciAc");
        sanatciAc.Click += (s, e) => UygulamaAc();
        geri = (Button)kok.FindName("geri");
        cal = (Button)kok.FindName("cal");
        ileri = (Button)kok.FindName("ileri");
        karistir = (Button)kok.FindName("karistir");
        tekrar = (Button)kok.FindName("tekrar");
        hoparlor = (Button)kok.FindName("hoparlor");
        disli = (Button)kok.FindName("disli");
        ses = (Slider)kok.FindName("ses");
        karistir.Content = Simge.Karistir();
        disli.Content = Simge.Cark(14);
        karistir.Click += (s, e) => Komut(o => o.TryChangeShuffleActiveAsync(!karisik));
        // Kapalı, liste, tek parça sırasıyla döner.
        tekrar.Click += (s, e) => Komut(o => o.TryChangeAutoRepeatModeAsync(tekrarlama == Tekrar.None ? Tekrar.List : tekrarlama == Tekrar.List ? Tekrar.Track : Tekrar.None));
        hoparlor.Click += (s, e) => SesYaz(ses.Value, duzey != null && !SessizMi());
        ses.ValueChanged += (s, e) => { if (!sesYaziliyor) SesYaz(ses.Value, false); };
        // Ses kutusu fare hoparlöre gelince açılır, ikisinden de çıkınca kapanır.
        sesYeri = (FrameworkElement)kok.FindName("sesYeri");
        sesIci = (FrameworkElement)kok.FindName("sesIci");
        sesKutusu = (Popup)kok.FindName("sesKutusu");
        sesYeri.MouseEnter += (s, e) => { sesKutusu.IsOpen = true; sesKapat.Start(); };
        sesKapat.Tick += (s, e) =>
        {
            if (sesYeri.IsMouseOver || sesIci.IsMouseOver || ses.IsMouseCaptureWithin) return;
            sesKapat.Stop();
            sesKutusu.IsOpen = false;
        };
        sesIci.MouseLeftButtonDown += (s, e) => e.Handled = true; // kutudan kart sürüklenmesin
        sure = (Slider)kok.FindName("sure");
        gecen = (TextBlock)kok.FindName("gecen");
        toplam = (TextBlock)kok.FindName("toplam");
        sure.ValueChanged += (s, e) =>
        {
            gecen.Text = SureYazisi(sure.Value);
            if (!sureYaziliyor && !sure.IsMouseCaptureWithin) Sar();
        };
        sure.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((s, e) => { if (!e.Canceled) Sar(); }));
        disli.Click += (s, e) => MenuAc();
        MouseRightButtonUp += (s, e) => MenuAc();
        MouseWheel += (s, e) => { if (ses.IsEnabled) ses.Value += e.Delta > 0 ? 0.05 : -0.05; };
        geri.Content = Simge.Onceki();
        ileri.Content = Simge.Sonraki();
        geri.Click += (s, e) => Komut(o => o.TrySkipPreviousAsync());
        ileri.Click += (s, e) => Komut(o => o.TrySkipNextAsync());
        cal.Click += (s, e) => Komut(o => caliyor ? o.TryPauseAsync() : o.TryPlayAsync());
        Content = kok;
        Yaz(null, null, null, null);
        DurumYaz();
        GorunumYaz();

        MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) Miknatis.Surukle(this); };
        ContentRendered += (s, e) => Yerlestir();
        SystemParameters.StaticPropertyChanged += EkranDegisti;
        saat.Tick += (s, e) => Saat();
        saat.Start();
        Closed += (s, e) => { kapandi = true; saat.Stop(); sesKapat.Stop(); sesKutusu.IsOpen = false; SystemParameters.StaticPropertyChanged -= EkranDegisti; Birak(); if (yonetici != null) yonetici.CurrentSessionChanged -= OturumDegisti; };
        Baglan();
    }

    // ---- Yer ----

    public Rect Cerceve { get { return new Rect(Left, Top, ActualWidth, ActualHeight); } }
    public bool Tasinir { get { return true; } }
    public void Tasindi() { sol = Left; ust = Top; AyarYaz(); }

    void EkranDegisti(object s, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == "WorkArea") Yerlestir(); }

    // Bırakıldığı yer; ekran çıkarıldıysa kalan ekranın içi.
    void Yerlestir()
    {
        var kaynak = PresentationSource.FromVisual(this);
        if (kaynak == null) return;
        var ana = SystemParameters.WorkArea;
        double x = sol ?? ana.Left + 24, y = ust ?? ana.Bottom - ActualHeight - 24, dip = kaynak.CompositionTarget.TransformFromDevice.M11;
        var e = WF.Screen.FromRectangle(new D.Rectangle((int)(x / dip), (int)(y / dip), (int)(ActualWidth / dip), (int)(ActualHeight / dip))).WorkingArea;
        Left = Math.Max(e.Left * dip, Math.Min(x, e.Right * dip - ActualWidth));
        Top = Math.Max(e.Top * dip, Math.Min(y, e.Bottom * dip - ActualHeight));
    }

    // ---- Ayarlar ----

    // Satırlar: sol, üst, boy, zemin, hep üstte. 0.7.0 yalnız ilk ikisini yazardı.
    void AyarOku()
    {
        string[] satir = { };
        try { satir = File.ReadAllLines(ayarDosyasi); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        double a, b;
        int n;
        if (satir.Length >= 2 && double.TryParse(satir[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && double.TryParse(satir[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { sol = a; ust = b; }
        if (satir.Length < 5) return;
        if (int.TryParse(satir[2], out n) && n >= 0 && n < boylar.Length) boy = n;
        if (int.TryParse(satir[3], out n) && n >= 0 && n <= 2) arka = n;
        ustte = satir[4] == "1";
    }

    void AyarYaz()
    {
        try
        {
            File.WriteAllLines(ayarDosyasi, new[] { sol == null ? "" : sol.Value.ToString(CultureInfo.InvariantCulture), ust == null ? "" : ust.Value.ToString(CultureInfo.InvariantCulture),
                boy.ToString(), arka.ToString(), ustte ? "1" : "0" });
        }
        catch (Exception) { } // Yazılamazsa ayar bu açılışta yine geçerlidir.
    }

    void GorunumYaz()
    {
        kok.LayoutTransform = new ScaleTransform(boylar[boy], boylar[boy]);
        taban.Visibility = arka == 2 ? Visibility.Hidden : Visibility.Visible;
        zemin.Visibility = arka == 0 ? Visibility.Visible : Visibility.Hidden;
        perde.Background = new SolidColorBrush(Color.FromArgb((byte)(arka == 1 ? 255 : 166), 0, 0, 0));
        Topmost = ustte;
        UpdateLayout();
        Yerlestir();
    }

    void MenuAc()
    {
        var menu = new ContextMenu { PlacementTarget = disli, Placement = PlacementMode.Bottom };
        Action<string, string[], int, Action<int>> secenek = (ad, adlar, secili, sec) =>
        {
            var m = NotPenceresi.Oge(ad, null);
            for (int i = 0; i < adlar.Length; i++) { int no = i; m.Items.Add(NotPenceresi.Oge(adlar[i], () => { sec(no); AyarYaz(); GorunumYaz(); }, i == secili)); }
            menu.Items.Add(m);
        };
        secenek("Boyut", new[] { "Küçük", "Normal", "Büyük" }, boy, i => boy = i);
        secenek("Zemin", new[] { "Kapak", "Siyah", "Saydam" }, arka, i => arka = i);
        menu.Items.Add(NotPenceresi.Oge("Hep üstte", () => { ustte = !ustte; AyarYaz(); GorunumYaz(); }, ustte));
        menu.Items.Add(new Separator());
        menu.Items.Add(NotPenceresi.Oge("Widget seç…", app.SecimAc));
        menu.Items.Add(NotPenceresi.Oge("Müzik'i kapat", () => app.Sec(app.Widgetlar.First(w => w.Kod == "muzik"), false)));
        menu.IsOpen = true;
    }

    void Saat()
    {
        // Hep üstteyken oyun ve videonun üstünde durmasın.
        bool gizle = ustte && SagTik.OndekiTamEkran(this);
        if (gizle == IsVisible) { if (gizle) Hide(); else Show(); }
        if (!IsVisible) return;
        if (!ses.IsMouseCaptureWithin) SesOku();
        SureOku();
    }

    // ---- İlerleme ----

    // Oynatıcı yerini arada bir bildirir; arası saatten hesaplanır.
    void SureOku()
    {
        if (kapandi) return;
        // Sarınca oynatıcı yeni yeri bildirene dek çubuk geri sıçramasın.
        if (sure.IsMouseCaptureWithin || DateTime.UtcNow - sarildi < TimeSpan.FromSeconds(1.5)) return;
        double uzun = 0, yer = 0;
        bool sarilir = false;
        try
        {
            var z = oturum == null ? null : oturum.GetTimelineProperties();
            if (z != null)
            {
                uzun = Math.Max(0, (z.EndTime - z.StartTime).TotalSeconds);
                yer = (z.Position - z.StartTime).TotalSeconds;
                if (caliyor && z.LastUpdatedTime.Year > 2000) yer += Math.Max(0, (DateTimeOffset.Now - z.LastUpdatedTime).TotalSeconds) * hiz;
                sarilir = uzun > 0 && oturum.GetPlaybackInfo().Controls.IsPlaybackPositionEnabled;
            }
        }
        catch (Exception) { uzun = 0; } // Oynatıcı kapanıyor.
        if (uzun > 360000) uzun = 0; // Kimi canlı yayın bitişi sonsuz bildirir; TimeSpan'e sığmaz.
        sureYaziliyor = true;
        sure.Maximum = Math.Max(1, uzun);
        sure.Value = Math.Max(0, Math.Min(yer, uzun));
        sureYaziliyor = false;
        sure.IsEnabled = sarilir;
        sure.Opacity = uzun > 0 ? 1 : 0.35;
        // Süre bildirmeyen oynatıcı ve canlı yayın.
        gecen.Visibility = toplam.Visibility = uzun > 0 ? Visibility.Visible : Visibility.Hidden;
        gecen.Text = SureYazisi(sure.Value); // değer değişmediyse ValueChanged gelmez
        toplam.Text = SureYazisi(uzun);
    }

    void Sar()
    {
        double yer = sure.Value;
        sarildi = DateTime.UtcNow;
        Komut(o => o.TryChangePlaybackPositionAsync(o.GetTimelineProperties().StartTime.Ticks + TimeSpan.FromSeconds(yer).Ticks));
    }

    static string SureYazisi(double saniye)
    {
        var t = TimeSpan.FromSeconds(saniye);
        return t.ToString(t.TotalHours >= 1 ? "h\\:mm\\:ss" : "m\\:ss");
    }

    // ---- Ses ----

    // Her seferinde yeniden bulunur: ses aygıtı değişmiş ya da oynatıcı sese yeni başlamış olabilir.
    void SesOku()
    {
        duzey = null;
        double d = 0;
        bool sessiz = false;
        try
        {
            var y = SesDuzeyi.Bul(oturum == null ? null : oturum.SourceAppUserModelId);
            d = y.Duzey;
            sessiz = y.Sessiz;
            duzey = y;
        }
        catch (Exception) { } // Ses aygıtı yok.
        ses.IsEnabled = hoparlor.IsEnabled = duzey != null;
        ses.ToolTip = duzey == null ? null : (duzey.Programin ? "Oynatıcının sesi" : "Bilgisayarın sesi") + " · %" + Math.Round(d * 100);
        SesGoster(d, sessiz);
    }

    void SesGoster(double d, bool sessiz)
    {
        sesYaziliyor = true;
        ses.Value = d;
        sesYaziliyor = false;
        ses.Opacity = duzey == null ? 0.35 : sessiz ? 0.5 : 1;
        hoparlor.Content = Simge.Hoparlor(sessiz || d == 0);
        System.Windows.Automation.AutomationProperties.SetName(hoparlor, sessiz ? "Sesi aç" : "Sessize al");
    }

    bool SessizMi() { try { return duzey.Sessiz; } catch (Exception) { return false; } }

    void SesYaz(double d, bool sessiz)
    {
        if (duzey == null) return;
        try { duzey.Yaz(d, sessiz); }
        catch (Exception) { return; } // Aygıt çıkarıldı; bir saniye sonra yeniden bakılır.
        SesGoster(d, sessiz);
    }

    // ---- Oynatıcı ----

    async void Baglan()
    {
        Yonetici y;
        try { y = await Bekle(Yonetici.RequestAsync()); }
        catch (Exception) { Yaz("Müzik bilgisi okunamadı", "Windows'un medya denetimi yanıt vermiyor", null, null); return; }
        if (kapandi) return;
        yonetici = y;
        yonetici.CurrentSessionChanged += OturumDegisti;
        OturumAl();
    }

    // Olaylar başka iş parçacığından gelir.
    void OturumDegisti(Yonetici s, object e) { Dispatcher.BeginInvoke(new Action(OturumAl)); }
    void ParcaDegisti(Oturum s, object e) { Dispatcher.BeginInvoke(new Action(Oku)); }
    void SureDegisti(Oturum s, object e) { Dispatcher.BeginInvoke(new Action(SureOku)); }
    void DurumDegisti(Oturum s, object e) { Dispatcher.BeginInvoke(new Action(DurumYaz)); }

    void OturumAl()
    {
        if (kapandi) return;
        Birak();
        sarildi = DateTime.MinValue;
        if (sure.IsMouseCaptureWithin) Mouse.Capture(null); // Eski parçada süren sarma yenisine uygulanmasın.
        try
        {
            oturum = yonetici.GetCurrentSession();
            if (oturum != null)
            {
                oturum.MediaPropertiesChanged += ParcaDegisti;
                oturum.PlaybackInfoChanged += DurumDegisti;
                oturum.TimelinePropertiesChanged += SureDegisti;
            }
        }
        catch (Exception) { oturum = null; } // Oynatıcı tam o an kapandı; yenisi yeniden haber verir.
        Oku();
        DurumYaz();
        SesOku();
    }

    void Birak()
    {
        if (oturum == null) return;
        try { oturum.MediaPropertiesChanged -= ParcaDegisti; oturum.PlaybackInfoChanged -= DurumDegisti; oturum.TimelinePropertiesChanged -= SureDegisti; }
        catch (Exception) { } // Kapanmış oynatıcı.
        oturum = null;
    }

    async void Oku()
    {
        int no = ++sira;
        var o = oturum;
        string ad = null, kim = null;
        MemoryStream resim = null;
        try
        {
            if (o != null)
            {
                var b = await Bekle(o.TryGetMediaPropertiesAsync());
                ad = string.IsNullOrWhiteSpace(b.Title) ? "Adı bilinmeyen parça" : b.Title;
                kim = b.Artist;
                if (b.Thumbnail != null)
                    using (var akis = await Bekle(b.Thumbnail.OpenReadAsync()))
                    using (var okuyucu = new Windows.Storage.Streams.DataReader(akis))
                    {
                        var ham = new byte[await Bekle(okuyucu.LoadAsync((uint)akis.Size))];
                        okuyucu.ReadBytes(ham);
                        resim = new MemoryStream(ham);
                    }
            }
        }
        catch (Exception) { resim = null; } // Kapak okunamadıysa ad yine yazılır.
        if (kapandi || no != sira) return;
        BitmapSource buyuk = null, bulanik = null;
        try { if (resim != null) { buyuk = Coz(resim, 192); bulanik = Coz(resim, 8); } }
        catch (Exception) { buyuk = null; } // Bozuk ya da tanınmayan resim.
        Yaz(ad, kim, buyuk, bulanik);
    }

    static BitmapSource Coz(MemoryStream resim, int en)
    {
        resim.Position = 0;
        var b = new BitmapImage();
        b.BeginInit();
        b.CacheOption = BitmapCacheOption.OnLoad;
        b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        b.DecodePixelWidth = en;
        b.StreamSource = resim;
        b.EndInit();
        b.Freeze();
        return b;
    }

    // Zemin kapağın 8 piksellik hali: büyütülünce kendiliğinden bulanık olur.
    void Yaz(string ad, string kim, BitmapSource buyuk, BitmapSource bulanik)
    {
        parca.Text = ad ?? "Çalan bir şey yok";
        parca.ToolTip = ad;
        sanatci.Text = ad == null ? "Bir şarkı aç" : kim ?? "";
        sanatciAc.IsEnabled = oturum != null && !string.IsNullOrEmpty(kim);
        sanatciAc.ToolTip = sanatciAc.IsEnabled ? kim + "\nOynatıcıda aç" : null;
        System.Windows.Automation.AutomationProperties.SetName(sanatciAc, sanatci.Text);
        kapak.Background = buyuk == null ? null : new ImageBrush(buyuk) { Stretch = Stretch.UniformToFill };
        nota.Visibility = buyuk == null ? Visibility.Visible : Visibility.Hidden;
        zemin.Background = buyuk == null ? null : new ImageBrush(bulanik) { Stretch = Stretch.UniformToFill };
    }

    void DurumYaz()
    {
        if (kapandi) return;
        bool g = false, c = false, i = false, k = false, t = false;
        caliyor = karisik = false;
        tekrarlama = Tekrar.None;
        try
        {
            var d = oturum == null ? null : oturum.GetPlaybackInfo();
            if (d != null)
            {
                hiz = d.PlaybackRate ?? 1;
                caliyor = d.PlaybackStatus == Calma.Playing;
                g = d.Controls.IsPreviousEnabled;
                i = d.Controls.IsNextEnabled;
                c = caliyor ? d.Controls.IsPauseEnabled : d.Controls.IsPlayEnabled;
                k = d.Controls.IsShuffleEnabled;
                t = d.Controls.IsRepeatEnabled;
                karisik = d.IsShuffleActive == true;
                tekrarlama = d.AutoRepeatMode ?? Tekrar.None;
            }
        }
        catch (Exception) { } // Oynatıcı kapanıyor; düğmeler kapalı kalır.
        geri.IsEnabled = g;
        ileri.IsEnabled = i;
        cal.IsEnabled = c;
        karistir.IsEnabled = k;
        tekrar.IsEnabled = t;
        // Açık olan yeşildir ve altında nokta vardır (Tag).
        karistir.Foreground = karisik ? yesil : Brushes.White;
        karistir.Tag = karisik ? "acik" : null;
        tekrar.Foreground = tekrarlama != Tekrar.None ? yesil : Brushes.White;
        tekrar.Tag = tekrarlama != Tekrar.None ? "acik" : null;
        tekrar.Content = Simge.Tekrar(tekrarlama == Tekrar.Track);
        Adlandir(karistir, karisik ? "Karışık çalıyor" : "Sırayla çalıyor");
        Adlandir(tekrar, tekrarlama == Tekrar.Track ? "Tekrar: bu parça" : tekrarlama == Tekrar.List ? "Tekrar: liste" : "Tekrar: kapalı");
        cal.Content = caliyor ? Simge.Duraklat() : Simge.Cal();
        System.Windows.Automation.AutomationProperties.SetName(cal, caliyor ? "Duraklat" : "Çal");
        SureOku();
    }

    static void Adlandir(Button d, string ad) { d.ToolTip = ad; System.Windows.Automation.AutomationProperties.SetName(d, ad); }

    async void Komut(Func<Oturum, Windows.Foundation.IAsyncOperation<bool>> is_)
    {
        if (oturum == null) return;
        try { await Bekle(is_(oturum)); }
        catch (Exception) { } // Oynatıcı kapandı; oturum olayı kartı yeniler.
    }

    // ---- Oynatıcıyı açma ----

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr p);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr p);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr p, int nasil);

    // shortcut: Windows sanatçının Spotify kimliğini vermez, arama açılır; hesap bağlanırsa doğrudan sanatçı sayfası.
    public static string SpotifyAdresi(string uygulama, string kim)
    {
        return SesDuzeyi.AyniProgram(uygulama, "Spotify") ? "spotify:search:" + Uri.EscapeDataString(kim) : null;
    }

    // Spotify'da sanatçı aranır; başka oynatıcının açık penceresi öne gelir, penceresi yoksa uygulama başlatılır.
    void UygulamaAc()
    {
        try
        {
            string uygulama = oturum.SourceAppUserModelId, adres = SpotifyAdresi(uygulama, sanatci.Text);
            if (adres == null)
            {
                var p = Process.GetProcesses().FirstOrDefault(x => SesDuzeyi.AyniProgram(uygulama, x.ProcessName) && x.MainWindowHandle != IntPtr.Zero);
                if (p != null)
                {
                    if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9); // küçültülmüşse geri getir
                    SetForegroundWindow(p.MainWindowHandle);
                    return;
                }
                adres = "shell:AppsFolder\\" + uygulama;
            }
            using (Process.Start(adres)) { }
        }
        catch (Exception) { } // Oynatıcı o an kapandı ya da Windows onu başlatamıyor.
    }

    // Windows'un içindeki derleyici, Windows işlemlerini doğrudan await edemiyor.
    public static Task<T> Bekle<T>(Windows.Foundation.IAsyncOperation<T> islem)
    {
        var t = new TaskCompletionSource<T>();
        islem.Completed = (i, durum) => { try { t.SetResult(i.GetResults()); } catch (Exception h) { t.SetException(h); } };
        return t.Task;
    }

    const string govde = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Width='280' TextElement.FontFamily='Segoe UI Variable Text, Segoe UI' TextElement.Foreground='White'>
  <Grid.Resources>
    <Style x:Key='dugme' TargetType='Button'>
      <Setter Property='Width' Value='32'/><Setter Property='Height' Value='32'/>
      <Setter Property='Foreground' Value='White'/><Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Background' Value='#01000000'/>
      <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Grid x:Name='tum'>
            <Border CornerRadius='20' Background='{TemplateBinding Background}'/>
            <Border x:Name='k' CornerRadius='20' BorderThickness='2' BorderBrush='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
            <Ellipse x:Name='nokta' Width='4' Height='4' Fill='{TemplateBinding Foreground}' VerticalAlignment='Bottom' Visibility='Hidden'/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='Tag' Value='acik'><Setter TargetName='nokta' Property='Visibility' Value='Visible'/></Trigger>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='k' Property='Background' Value='#30A0A0A0'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='k' Property='Background' Value='#60A0A0A0'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='k' Property='BorderBrush' Value='#80A0A0A0'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='tum' Property='Opacity' Value='0.35'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
    <Style x:Key='bos' TargetType='RepeatButton'>
      <Setter Property='Focusable' Value='False'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'><Border Height='4' CornerRadius='2' Background='{TemplateBinding Background}'/></Border></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key='cubuk' TargetType='Slider'>
      <Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
        <Grid Height='20' Background='Transparent'>
          <Track x:Name='PART_Track'>
            <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Style='{StaticResource bos}' Background='White'/></Track.DecreaseRepeatButton>
            <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Style='{StaticResource bos}' Background='#50FFFFFF'/></Track.IncreaseRepeatButton>
            <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Width='12' Height='12' Fill='White'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
          </Track>
        </Grid>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
  </Grid.Resources>
  <Border x:Name='taban' CornerRadius='18' Background='#1C1C20'/>
  <Border x:Name='zemin' CornerRadius='18'/>
  <Border x:Name='perde' CornerRadius='18' BorderBrush='#22FFFFFF' BorderThickness='1'>
    <StackPanel Margin='12,12,12,10'>
      <DockPanel>
        <Grid DockPanel.Dock='Left' Width='64' Height='64' Margin='0,0,12,0'>
          <Border CornerRadius='8' Background='#24FFFFFF'/>
          <Viewbox x:Name='nota' Width='30' Height='30'><Canvas Width='24' Height='24'><Path Data='M9,18V5.5L19,3.5V16' Stroke='#B2B2B8' StrokeThickness='2' StrokeLineJoin='Round'/><Ellipse Canvas.Left='3.5' Canvas.Top='15.2' Width='6.4' Height='5.4' Fill='#B2B2B8'/><Ellipse Canvas.Left='13.5' Canvas.Top='13.2' Width='6.4' Height='5.4' Fill='#B2B2B8'/></Canvas></Viewbox>
          <Border x:Name='kapak' CornerRadius='8'/>
        </Grid>
        <Button x:Name='disli' DockPanel.Dock='Right' Style='{StaticResource dugme}' Width='26' Height='26' Foreground='#C8C8CE' VerticalAlignment='Top' Margin='6,-3,-3,0' ToolTip='Ayarlar' AutomationProperties.Name='Ayarlar'/>
        <StackPanel VerticalAlignment='Center'>
          <TextBlock x:Name='parca' FontSize='16' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/>
          <Button x:Name='sanatciAc' HorizontalAlignment='Left' Margin='0,2,0,0' Cursor='Hand' FocusVisualStyle='{x:Null}'>
            <Button.Template><ControlTemplate TargetType='Button'><Border Background='#01000000'><ContentPresenter/></Border></ControlTemplate></Button.Template>
            <TextBlock x:Name='sanatci' FontSize='13' Foreground='#D6D6DB' TextTrimming='CharacterEllipsis'>
              <TextBlock.Style><Style TargetType='TextBlock'><Style.Triggers>
                <DataTrigger Binding='{Binding IsMouseOver, RelativeSource={RelativeSource AncestorType=Button}}' Value='True'><Setter Property='TextDecorations' Value='Underline'/></DataTrigger>
                <DataTrigger Binding='{Binding IsKeyboardFocused, RelativeSource={RelativeSource AncestorType=Button}}' Value='True'><Setter Property='TextDecorations' Value='Underline'/></DataTrigger>
              </Style.Triggers></Style></TextBlock.Style>
            </TextBlock>
          </Button>
        </StackPanel>
      </DockPanel>
      <DockPanel Margin='0,8,0,0'>
        <TextBlock x:Name='gecen' MinWidth='30' FontSize='11' Foreground='#D6D6DB' VerticalAlignment='Center'/>
        <TextBlock x:Name='toplam' DockPanel.Dock='Right' MinWidth='30' FontSize='11' Foreground='#D6D6DB' TextAlignment='Right' VerticalAlignment='Center'/>
        <Slider x:Name='sure' Style='{StaticResource cubuk}' SmallChange='5' LargeChange='15' AutomationProperties.Name='İlerleme'/>
      </DockPanel>
      <StackPanel Orientation='Horizontal' HorizontalAlignment='Center' Margin='0,4,0,0'>
        <Button x:Name='karistir' Style='{StaticResource dugme}'/>
        <Button x:Name='geri' Style='{StaticResource dugme}' AutomationProperties.Name='Önceki'/>
        <Button x:Name='cal' Style='{StaticResource dugme}' Width='40' Height='40' Background='White' Foreground='#141416' Margin='5,0'/>
        <Button x:Name='ileri' Style='{StaticResource dugme}' AutomationProperties.Name='Sonraki'/>
        <Button x:Name='tekrar' Style='{StaticResource dugme}'/>
        <Grid x:Name='sesYeri' Background='#01000000'>
          <Button x:Name='hoparlor' Style='{StaticResource dugme}'/>
          <Popup x:Name='sesKutusu' PlacementTarget='{Binding ElementName=hoparlor}' Placement='Top' HorizontalOffset='-54' AllowsTransparency='True' PopupAnimation='Fade'>
            <Border x:Name='sesIci' Width='140' Padding='0,0,0,4' Background='#01000000'>
              <Border CornerRadius='14' Background='#F01C1C20' BorderBrush='#33FFFFFF' BorderThickness='1' Padding='12,4'>
                <Slider x:Name='ses' Style='{StaticResource cubuk}' Maximum='1' SmallChange='0.05' LargeChange='0.1' AutomationProperties.Name='Ses'/>
              </Border>
            </Border>
          </Popup>
        </Grid>
      </StackPanel>
    </StackPanel>
  </Border>
</Grid>";
}
