using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF = System.Windows.Forms;

// Seçim penceresindeki bir kart. Yeni widget eklemek için Uygulama.Widgetlar'a bir satır yeter.
public class Widget
{
    public string Kod, Ad, Aciklama, Resim;   // Resim: 200x120 önizleme (XAML)
    public Func<bool> Acik;
    public Action Ac, Kapat;
}

// Hangi widget'ların masaüstünde olduğu: açma, kapama, hatırlama.
public partial class Uygulama
{
    readonly string secimYolu;
    SecimPenceresi secim;
    bool okundu;
    public bool PinkieAcik;

    List<Widget> widgetlar;
    public List<Widget> Widgetlar
    {
        get
        {
            return widgetlar ?? (widgetlar = new List<Widget> {
                new Widget { Kod = "pinkie", Ad = "Pinkie", Aciklama = "Spiralli not defteri", Resim = SecimPenceresi.DefterResmi, Acik = () => PinkieAcik, Ac = PinkieAc, Kapat = PinkieKapat },
                new Widget { Kod = "limitler", Ad = "Limitler", Aciklama = "Claude, Gemini ve ChatGPT limitlerin", Resim = SecimPenceresi.LimitResmi, Acik = () => limitAcik, Ac = LimitAc, Kapat = LimitKapat }
            });
        }
    }

    public void Basla(bool sessiz)
    {
        string[] secili = { };
        try { secili = File.ReadAllLines(secimYolu); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        var acilacak = Widgetlar.Where(w => secili.Contains(w.Kod)).ToList();
        if (sessiz && acilacak.Count == 0) { Cik(); return; }
        // Pencere önce açılır ki defter onun yanına yerleşsin.
        if (!sessiz) SecimAc();
        foreach (var w in acilacak) Dene(w.Ac);
        if (secim != null) { secim.Yenile(); secim.Activate(); }
    }

    // Program açıkken yeniden başlatıldı.
    public void YenidenAcildi()
    {
        if (PinkieAcik) Goster(true);
        SecimAc();
    }

    public void SecimAc()
    {
        if (secim == null)
        {
            secim = new SecimPenceresi(this);
            secim.Closed += (s, e) =>
            {
                secim = null;
                // Masaüstünde hiçbir şey yoksa arka planda durmanın anlamı yok.
                if (!Kapaniyor && Widgetlar.All(w => !w.Acik())) Cik();
            };
        }
        secim.Yenile();
        secim.Show();
        secim.WindowState = WindowState.Normal;
        // Arka plandaki program odağı alamaz; bir an üstte tutmak pencereyi yine de öne getirir.
        secim.Topmost = true;
        secim.Topmost = false;
        secim.Activate();
    }

    // Karta tıklandı: widget hemen gelir ya da gider, seçim bir sonraki açılış için yazılır.
    public void Sec(Widget w, bool acik)
    {
        if (w.Acik() != acik) Dene(acik ? w.Ac : w.Kapat);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(secimYolu)));
            File.WriteAllLines(secimYolu, Widgetlar.Where(x => x.Acik()).Select(x => x.Kod));
        }
        catch (Exception h) { MessageBox.Show(h.Message, "Seçim kaydedilemedi", MessageBoxButton.OK, MessageBoxImage.Error); }
        if (secim != null) { secim.Yenile(); secim.Activate(); }
    }

    static void Dene(Action is_)
    {
        try { is_(); }
        catch (Exception h) { MessageBox.Show(h.Message, "Widget açılamadı", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    Rect SecimdenKalan(Rect alan)
    {
        if (secim == null || !secim.IsVisible) return alan;
        double sol = secim.Left + secim.ActualWidth;
        return sol < alan.Left || alan.Right - sol < Not.OlaganEn ? alan : new Rect(sol, alan.Top, alan.Right - sol, alan.Height);
    }

    public bool BaslangicAcik { get { return BaslangictaAcik(); } set { BaslangicYaz(value); } }

    // ---- Pinkie ----

    void PinkieAc()
    {
        if (!okundu)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(yol)));
            notlar = Depo.Oku(yol);
            okundu = true;
            eklenen.UnionWith(notlar.SelectMany(n => n.Tumu()).Select(s => s.GelenId).Where(i => i != null));
            if (Depo.BozukDosya != null)
                MessageBox.Show("Not dosyası okunamadı. Silinmedi, şurada duruyor:\n" + Depo.BozukDosya, "Pinkie",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        PinkieAcik = true;
        DefterleriAc();
    }

    // Notlar bellekte kalır: kaydedilemediyse zamanlayıcı yeniden dener, Pinkie yeniden seçilince oradan sürer.
    void PinkieKapat()
    {
        PinkieAcik = false;
        saat.Stop();
        UnregisterHotKey(kisayol.Handle, 1);
        sagTik.Ac(false);
        var acik = Windows.OfType<NotPenceresi>().ToList();
        // Süren kapak hareketi önce biter: kapanmakta olan pencere gizlenemez, hata verir.
        foreach (var p in acik) p.HareketiBitir();
        toplanan.Clear();
        foreach (var p in acik)
        {
            p.Tag = "kapandi"; // Closing gizlemek yerine kapatsın
            p.Close();
        }
        tepsi.Text = "Widgy";
        Kaydet();
    }

    // ---- Limitler: LimitWidget\tepsi.ps1 ayrı bir PowerShell sürecinde çalışır ----

    // limitAcik: istenen durum. Kapanmakta olan süreç bitmeden yeniden istenirse yenisi onun ardından başlar.
    bool limitAcik, limitKapaniyor;
    Process limit;
    readonly EventWaitHandle limitIsareti = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\WidgyLimitKapat");

    void LimitAc()
    {
        if (limit == null)
        {
            string betik = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LimitWidget", "tepsi.ps1");
            if (!File.Exists(betik)) throw new FileNotFoundException("Limitler widget'ının dosyası eksik:\n" + betik + "\n\nWidgy'yi yeniden kur.");
            limitIsareti.Reset();
            limitKapaniyor = false;
            var p = new Process { EnableRaisingEvents = true, StartInfo = new ProcessStartInfo("powershell.exe",
                "-NoProfile -STA -ExecutionPolicy Bypass -File \"" + betik + "\" -Widgy " + Process.GetCurrentProcess().Id)
                { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory } };
            p.Exited += (s, e) => Dispatcher.BeginInvoke(new Action(LimitBitti));
            p.Start();
            limit = p;
        }
        limitAcik = true;
    }

    void LimitKapat()
    {
        limitAcik = false;
        limitKapaniyor = true;
        limitIsareti.Set();
    }

    void LimitBitti()
    {
        if (limit != null) limit.Dispose();
        limit = null;
        if (Kapaniyor || !limitAcik) return;
        if (limitKapaniyor) { Dene(LimitAc); return; }
        // Seçim dosyasına dokunulmaz: Windows kapanırken de buraya gelinir.
        limitAcik = false;
        if (secim != null) secim.Yenile();
        tepsi.ShowBalloonTip(10000, "Limitler widget'ı kapandı", "Yeniden açmak için Widget seç penceresinden seç.", WF.ToolTipIcon.Warning);
    }
}

// Kartlar: tıklanan widget masaüstüne gelir, yeniden tıklanınca gider.
public class SecimPenceresi : Window
{
    const double En = 520;
    readonly Uygulama app;
    readonly List<ToggleButton> kartlar = new List<ToggleButton>();
    readonly CheckBox baslangic;
    bool yazilan;

    public SecimPenceresi(Uygulama app)
    {
        this.app = app;
        Title = "Widgy";
        Width = En;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.CanMinimize;
        using (var s = typeof(Uygulama).Assembly.GetManifestResourceStream("widgy.ico"))
            Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        // Yanında bir defterlik yer kalacak kadar solda.
        var alan = SystemParameters.WorkArea;
        Left = alan.Left + Math.Max(8, (alan.Width - En - Not.OlaganEn - 40) / 2);
        Loaded += (s, e) => Top = alan.Top + Math.Max(0, (alan.Height - ActualHeight) / 2);

        var kok = (FrameworkElement)XamlReader.Parse(govde);
        var yer = (Panel)kok.FindName("kartlar");
        foreach (var w in app.Widgetlar)
        {
            var bu = w;
            var icerik = (FrameworkElement)XamlReader.Parse("<StackPanel " + Ad + "><Viewbox Height='132'>" + w.Resim + "</Viewbox>" +
                "<TextBlock x:Name='ad' FontSize='17' FontWeight='SemiBold' Margin='0,12,0,2'/><TextBlock x:Name='aciklama' FontSize='12.5' Opacity='0.7' TextWrapping='Wrap'/></StackPanel>");
            ((TextBlock)icerik.FindName("ad")).Text = w.Ad;
            ((TextBlock)icerik.FindName("aciklama")).Text = w.Aciklama;
            var kart = new ToggleButton { Content = icerik, Style = (Style)kok.FindResource("kart") };
            AutomationProperties.SetName(kart, w.Ad);
            AutomationProperties.SetHelpText(kart, w.Aciklama);
            RoutedEventHandler degisti = (s, e) => { if (!yazilan) app.Sec(bu, kart.IsChecked == true); };
            kart.Checked += degisti;
            kart.Unchecked += degisti;
            kartlar.Add(kart);
            yer.Children.Add(kart);
        }
        baslangic = (CheckBox)kok.FindName("baslangic");
        baslangic.Click += (s, e) => { app.BaslangicAcik = baslangic.IsChecked == true; Yenile(); };
        Content = kok;
    }

    public void Yenile()
    {
        yazilan = true;
        for (int i = 0; i < kartlar.Count; i++) kartlar[i].IsChecked = app.Widgetlar[i].Acik();
        baslangic.IsChecked = app.BaslangicAcik;
        yazilan = false;
    }

    const string Ad = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

    const string govde = @"
<StackPanel " + Ad + @" Background='#FBF7F9' TextElement.FontFamily='Segoe UI Variable Text, Segoe UI' TextElement.Foreground='#2D2433'>
  <StackPanel.Resources>
    <Style x:Key='kart' TargetType='ToggleButton'>
      <Setter Property='Margin' Value='8'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Foreground' Value='#2D2433'/>
      <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='ToggleButton'>
          <Grid>
            <Border x:Name='kutu' Background='White' BorderBrush='#E4DAE0' BorderThickness='2' CornerRadius='14' Padding='14,14,14,16'><ContentPresenter/></Border>
            <Grid x:Name='tik' Width='26' Height='26' HorizontalAlignment='Right' VerticalAlignment='Top' Margin='0,10,10,0' Visibility='Hidden'>
              <Ellipse Fill='#D6336C'/><Path Data='M7.5,13.5L11.5,17.5L18.5,9.5' Stroke='White' StrokeThickness='2.4' StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round'/>
            </Grid>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='kutu' Property='BorderBrush' Value='#D9A3BC'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='kutu' Property='BorderBrush' Value='#2D2433'/></Trigger>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='kutu' Property='BorderBrush' Value='#D6336C'/>
              <Setter TargetName='kutu' Property='Background' Value='#FFF1F6'/>
              <Setter TargetName='tik' Property='Visibility' Value='Visible'/>
            </Trigger>
            <MultiTrigger>
              <MultiTrigger.Conditions><Condition Property='IsChecked' Value='True'/><Condition Property='IsKeyboardFocused' Value='True'/></MultiTrigger.Conditions>
              <Setter TargetName='kutu' Property='BorderBrush' Value='#8E1845'/>
            </MultiTrigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
  </StackPanel.Resources>
  <TextBlock Text='Masaüstünde ne olsun?' FontSize='22' FontWeight='SemiBold' Margin='24,20,24,2'/>
  <TextBlock Text='Tıkla, hemen gelsin. Birden fazla seçebilirsin.' FontSize='13.5' Opacity='0.7' Margin='24,0,24,8'/>
  <UniformGrid x:Name='kartlar' Columns='2' Margin='14,0'/>
  <CheckBox x:Name='baslangic' Content='Windows ile başlat' Margin='24,10,24,20' FontSize='13' HorizontalAlignment='Left' VerticalContentAlignment='Center'/>
</StackPanel>";

    public const string DefterResmi = @"
<Canvas Width='200' Height='120'>
  <Border Canvas.Left='54' Canvas.Top='16' Width='96' Height='102' CornerRadius='8' Background='#C98DB0'/>
  <Border Canvas.Left='50' Canvas.Top='12' Width='96' Height='102' CornerRadius='8' Background='#F6C3DD'/>
  <Path Data='M50,32H146' Stroke='#D6283E' StrokeThickness='2'/>
  <Path Data='M60,48H134 M60,62H126 M60,76H134 M60,90H108' Stroke='#8A86B8' StrokeThickness='3' StrokeStartLineCap='Round' StrokeEndLineCap='Round'/>
  <Path Data='M62,20V8A3.5,3.5 0 0 1 69,8V20 M79,20V8A3.5,3.5 0 0 1 86,8V20 M96,20V8A3.5,3.5 0 0 1 103,8V20 M113,20V8A3.5,3.5 0 0 1 120,8V20 M130,20V8A3.5,3.5 0 0 1 137,8V20' Stroke='#2B2A30' StrokeThickness='3'/>
</Canvas>";

    public const string LimitResmi = @"
<Canvas Width='200' Height='120'>
  <Border Canvas.Left='24' Canvas.Top='8' Width='152' Height='104' CornerRadius='12' Background='#0E0E0E'/>
  <Ellipse Canvas.Left='38' Canvas.Top='22' Width='10' Height='10' Fill='#D97757'/>
  <Border Canvas.Left='56' Canvas.Top='23' Width='106' Height='8' CornerRadius='4' Background='#3A3A3A'/>
  <Border Canvas.Left='56' Canvas.Top='23' Width='66' Height='8' CornerRadius='4' Background='White'/>
  <Ellipse Canvas.Left='38' Canvas.Top='54' Width='10' Height='10' Fill='#6EA8FF'/>
  <Border Canvas.Left='56' Canvas.Top='55' Width='106' Height='8' CornerRadius='4' Background='#3A3A3A'/>
  <Border Canvas.Left='56' Canvas.Top='55' Width='30' Height='8' CornerRadius='4' Background='White'/>
  <Ellipse Canvas.Left='38' Canvas.Top='86' Width='10' Height='10' Fill='#2FBF94'/>
  <Border Canvas.Left='56' Canvas.Top='87' Width='106' Height='8' CornerRadius='4' Background='#3A3A3A'/>
  <Border Canvas.Left='56' Canvas.Top='87' Width='84' Height='8' CornerRadius='4' Background='#F5A13B'/>
</Canvas>";
}
