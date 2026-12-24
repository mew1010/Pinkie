using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using D = System.Drawing;
using WF = System.Windows.Forms;
using Oturum = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Yonetici = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Calma = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

// Müzik: çalan parçanın kapağı, adı ve düğmeleri. Bilgi Windows'un medya denetiminden gelir;
// Spotify, tarayıcı ya da oraya bildiren başka bir oynatıcı olabilir. Hesap ve internet gerekmez.
public class MuzikWidget : Window
{
    readonly string yerDosyasi;
    readonly Border zemin, kapak;
    readonly UIElement nota;
    readonly TextBlock parca, sanatci;
    readonly Button geri, cal, ileri;
    Yonetici yonetici;
    Oturum oturum;
    bool caliyor, kapandi;
    int sira; // en son okuma; eskisi geç biterse yazılmaz

    public MuzikWidget(string yerDosyasi)
    {
        this.yerDosyasi = yerDosyasi;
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

        var kok = (FrameworkElement)XamlReader.Parse(govde);
        zemin = (Border)kok.FindName("zemin");
        kapak = (Border)kok.FindName("kapak");
        nota = (UIElement)kok.FindName("nota");
        parca = (TextBlock)kok.FindName("parca");
        sanatci = (TextBlock)kok.FindName("sanatci");
        geri = (Button)kok.FindName("geri");
        cal = (Button)kok.FindName("cal");
        ileri = (Button)kok.FindName("ileri");
        geri.Content = Simge.Onceki();
        ileri.Content = Simge.Sonraki();
        geri.Click += (s, e) => Komut(o => o.TrySkipPreviousAsync());
        ileri.Click += (s, e) => Komut(o => o.TrySkipNextAsync());
        cal.Click += (s, e) => Komut(o => caliyor ? o.TryPauseAsync() : o.TryPlayAsync());
        Content = kok;
        Yaz(null, null, null, null);
        DurumYaz();

        MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) { DragMove(); YerYaz(); } };
        ContentRendered += (s, e) => Yerlestir();
        SystemParameters.StaticPropertyChanged += EkranDegisti;
        Closed += (s, e) => { kapandi = true; SystemParameters.StaticPropertyChanged -= EkranDegisti; Birak(); if (yonetici != null) yonetici.CurrentSessionChanged -= OturumDegisti; };
        Baglan();
    }

    // ---- Yer ----

    void EkranDegisti(object s, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == "WorkArea") Yerlestir(); }

    // Bırakıldığı yer; ekran çıkarıldıysa kalan ekranın içi. İlk açılışta sol alt köşe.
    void Yerlestir()
    {
        var kaynak = PresentationSource.FromVisual(this);
        if (kaynak == null) return;
        var ana = SystemParameters.WorkArea;
        double sol = ana.Left + 24, ust = ana.Bottom - ActualHeight - 24, dip = kaynak.CompositionTarget.TransformFromDevice.M11, a, b;
        try
        {
            var satir = File.ReadAllLines(yerDosyasi);
            if (satir.Length == 2 && double.TryParse(satir[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && double.TryParse(satir[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { sol = a; ust = b; }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        var e = WF.Screen.FromRectangle(new D.Rectangle((int)(sol / dip), (int)(ust / dip), (int)(ActualWidth / dip), (int)(ActualHeight / dip))).WorkingArea;
        Left = Math.Max(e.Left * dip, Math.Min(sol, e.Right * dip - ActualWidth));
        Top = Math.Max(e.Top * dip, Math.Min(ust, e.Bottom * dip - ActualHeight));
    }

    void YerYaz()
    {
        try { File.WriteAllLines(yerDosyasi, new[] { Left.ToString(CultureInfo.InvariantCulture), Top.ToString(CultureInfo.InvariantCulture) }); }
        catch (Exception) { } // Yazılamazsa yer bu açılışta yine geçerlidir.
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
    void DurumDegisti(Oturum s, object e) { Dispatcher.BeginInvoke(new Action(DurumYaz)); }

    void OturumAl()
    {
        if (kapandi) return;
        Birak();
        try
        {
            oturum = yonetici.GetCurrentSession();
            if (oturum != null)
            {
                oturum.MediaPropertiesChanged += ParcaDegisti;
                oturum.PlaybackInfoChanged += DurumDegisti;
            }
        }
        catch (Exception) { oturum = null; } // Oynatıcı tam o an kapandı; yenisi yeniden haber verir.
        Oku();
        DurumYaz();
    }

    void Birak()
    {
        if (oturum == null) return;
        try { oturum.MediaPropertiesChanged -= ParcaDegisti; oturum.PlaybackInfoChanged -= DurumDegisti; }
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
        sanatci.Text = ad == null ? "Spotify'da ya da tarayıcıda bir şey aç" : kim ?? "";
        sanatci.ToolTip = string.IsNullOrEmpty(kim) ? null : kim;
        kapak.Background = buyuk == null ? null : new ImageBrush(buyuk) { Stretch = Stretch.UniformToFill };
        nota.Visibility = buyuk == null ? Visibility.Visible : Visibility.Hidden;
        zemin.Background = buyuk == null ? null : new ImageBrush(bulanik) { Stretch = Stretch.UniformToFill };
    }

    void DurumYaz()
    {
        if (kapandi) return;
        bool g = false, c = false, i = false;
        caliyor = false;
        try
        {
            var d = oturum == null ? null : oturum.GetPlaybackInfo();
            if (d != null)
            {
                caliyor = d.PlaybackStatus == Calma.Playing;
                g = d.Controls.IsPreviousEnabled;
                i = d.Controls.IsNextEnabled;
                c = caliyor ? d.Controls.IsPauseEnabled : d.Controls.IsPlayEnabled;
            }
        }
        catch (Exception) { } // Oynatıcı kapanıyor; düğmeler kapalı kalır.
        geri.IsEnabled = g;
        ileri.IsEnabled = i;
        cal.IsEnabled = c;
        cal.Content = caliyor ? Simge.Duraklat() : Simge.Cal();
        System.Windows.Automation.AutomationProperties.SetName(cal, caliyor ? "Duraklat" : "Çal");
    }

    async void Komut(Func<Oturum, Windows.Foundation.IAsyncOperation<bool>> is_)
    {
        if (oturum == null) return;
        try { await Bekle(is_(oturum)); }
        catch (Exception) { } // Oynatıcı kapandı; oturum olayı kartı yeniler.
    }

    // Windows'un içindeki derleyici, Windows işlemlerini doğrudan await edemiyor.
    static Task<T> Bekle<T>(Windows.Foundation.IAsyncOperation<T> islem)
    {
        var t = new TaskCompletionSource<T>();
        islem.Completed = (i, durum) => { try { t.SetResult(i.GetResults()); } catch (Exception h) { t.SetException(h); } };
        return t.Task;
    }

    const string govde = @"
<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Width='320' TextElement.FontFamily='Segoe UI Variable Text, Segoe UI' TextElement.Foreground='White'>
  <Grid.Resources>
    <Style x:Key='dugme' TargetType='Button'>
      <Setter Property='Width' Value='34'/><Setter Property='Height' Value='34'/>
      <Setter Property='Foreground' Value='White'/><Setter Property='Cursor' Value='Hand'/>
      <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='k' CornerRadius='17' Background='#01000000' BorderThickness='2' BorderBrush='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='k' Property='Background' Value='#30FFFFFF'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='k' Property='Background' Value='#50FFFFFF'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='k' Property='BorderBrush' Value='#80FFFFFF'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='k' Property='Opacity' Value='0.35'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
  </Grid.Resources>
  <Border CornerRadius='18' Background='#1C1C20'/>
  <Border x:Name='zemin' CornerRadius='18'/>
  <Border CornerRadius='18' Background='#A6000000' BorderBrush='#22FFFFFF' BorderThickness='1'>
    <DockPanel Margin='12'>
      <Grid DockPanel.Dock='Left' Width='88' Height='88' Margin='0,0,14,0'>
        <Border CornerRadius='10' Background='#24FFFFFF'/>
        <Viewbox x:Name='nota' Width='38' Height='38'><Canvas Width='24' Height='24'><Path Data='M9,18V5.5L19,3.5V16' Stroke='#B2B2B8' StrokeThickness='2' StrokeLineJoin='Round'/><Ellipse Canvas.Left='3.5' Canvas.Top='15.2' Width='6.4' Height='5.4' Fill='#B2B2B8'/><Ellipse Canvas.Left='13.5' Canvas.Top='13.2' Width='6.4' Height='5.4' Fill='#B2B2B8'/></Canvas></Viewbox>
        <Border x:Name='kapak' CornerRadius='10'/>
      </Grid>
      <DockPanel>
        <StackPanel DockPanel.Dock='Bottom' Orientation='Horizontal' Margin='-8,0,0,0'>
          <Button x:Name='geri' Style='{StaticResource dugme}' AutomationProperties.Name='Önceki'/>
          <Button x:Name='cal' Style='{StaticResource dugme}' Margin='6,0'/>
          <Button x:Name='ileri' Style='{StaticResource dugme}' AutomationProperties.Name='Sonraki'/>
        </StackPanel>
        <StackPanel VerticalAlignment='Center'>
          <TextBlock x:Name='parca' FontSize='15' FontWeight='SemiBold' TextTrimming='CharacterEllipsis'/>
          <TextBlock x:Name='sanatci' FontSize='12.5' Foreground='#D6D6DB' TextTrimming='CharacterEllipsis' Margin='0,1,0,0'/>
        </StackPanel>
      </DockPanel>
    </DockPanel>
  </Border>
</Grid>";
}
