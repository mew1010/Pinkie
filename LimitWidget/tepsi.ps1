# Tepsi simgesi: sayı = gizlenmemiş ilk hesabın (Claude) 5 saatlik doluluğu. Tek tık widget'ı gösterir ya da gizler, sağ tık menü.
# Masaüstü widget'ı: sürüklenir, kenarından çekince boyutu değişir, ayarları widget.json'da.
# Küçük modda tek satırdır; fare üstüne gelince büyür, ayrılınca 1 saniye sonra küçülür.
# Limit %70 ve %90'ı geçince, dolu limit sıfırlanınca bildirim gösterir.
# Widgy.exe açar ve kapatır (-Widgy: onun süreç numarası); Widgy kapanınca bu da kapanır.
# -Deneme: hiçbir şey göstermeden bir kez okur, ipucunu yazar, widget'ı PNG olarak kaydeder.
param([string]$Deneme, [int]$Widgy)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, PresentationFramework, PresentationCore, WindowsBase
Add-Type -Namespace Win -Name Api -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string name);
[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, uint flags);
'@
# İlk pencereden önce olmalı: yoksa ölçekli ekranda menü %100 boyutunda, küçücük çıkar.
[void][Win.Api]::SetProcessDPIAware()
# Bir Claude oturumundan başlatılırsa o oturumun kimlik ayarları alt süreçlere geçmesin.
Get-ChildItem env: | Where-Object Name -match '^(CLAUDE|ANTHROPIC)' | ForEach-Object { Remove-Item "env:$($_.Name)" -ErrorAction Ignore }

$accounts = 'Claude', 'Gemini', 'ChatGPT'
$colors = @{ Claude = '#d97757'; Gemini = '#6ea8ff'; ChatGPT = '#2fbf94' }
$windows = @('5h', '5 saatlik', '5 saat'), @('weekly', 'Haftalık', 'hafta'), @('monthly', 'Aylık', 'ay')

function Get-Accounts { $accounts | Where-Object { $_ -notin $settings.hidden } }

function Get-Window($account, $window) {
  $account.limits | Where-Object { $_.window -eq $window -and -not $_.model } | Select-Object -First 1
}

# -Day yalnızca widget'ta: tepsi ipucu 127 karaktere sığmalı.
function Format-Time($time, [switch]$Day) {
  $d = ([datetimeoffset]$time).LocalDateTime
  $format = if ($d.Date -eq (Get-Date).Date) { 'HH:mm' } elseif ($Day) { 'ddd HH:mm' } else { 'd MMM HH:mm' }
  $d.ToString($format, [cultureinfo]'tr-TR')
}

# Sıfırlanmaya kalan süre.
function Format-Left($time) {
  $m = [math]::Max(0.0, [math]::Ceiling(([datetimeoffset]$time - [datetimeoffset]::Now).TotalMinutes))
  $h = [math]::Floor($m / 60)
  if ($m -lt 60) { "$m dk" } elseif ($h -lt 24) { "$h sa $($m % 60) dk" } else { "$([math]::Floor($h / 24)) gün $($h % 24) sa" }
}

function Format-Percent($n) { ([double]$n).ToString($(if ($n -lt 9.95) { '0.#' } else { '0' }), [cultureinfo]'tr-TR') }

function Get-Color($used, $normal) {
  if ($used -ge 90) { '#ff5a4f' } elseif ($used -ge 70) { '#f5a13b' } else { $normal }
}

function Format-Tip($data) {
  $lines = foreach ($name in Get-Accounts | Where-Object { -not $data.$_.login }) {
    $parts = foreach ($w in $windows) {
      $limit = Get-Window $data.$name $w[0]
      if ($limit) { "$($w[2]) %$([math]::Round($limit.used))$(if ($w[0] -eq '5h' -and $limit.reset) { " ($(Format-Time $limit.reset))" })" }
    }
    "${name}: $(if ($parts) { $parts -join ', ' } else { 'okunamadı' })"
  }
  if ($lines) { $lines -join "`n" } else { 'Hesap ekli değil' }
}

# Önceki okumayla karşılaştırır; ilk okuma yalnızca başlangıç değeridir.
$seen = @{}
function Get-Alerts($data) {
  foreach ($name in Get-Accounts) {
    foreach ($w in $windows) {
      $limit = Get-Window $data.$name $w[0]
      if (-not $limit) { continue }
      $key = "$name $($w[0])"
      $old = $script:seen[$key]
      $n = $script:seen[$key] = [math]::Round($limit.used)
      if ($null -eq $old) { continue }
      if ($old -ge 100 -and $n -lt 100) { "$name $($w[1].ToLowerInvariant()) limit sıfırlandı" }
      elseif (90, 70 | Where-Object { $old -lt $_ -and $n -ge $_ }) {
        $reset = if ($limit.reset) { ", sıfırlanma: $(Format-Time $limit.reset -Day)" }
        "$name $($w[1].ToLowerInvariant()) limit %$n doldu$reset"
      }
    }
  }
}

function New-Picture($used) {
  $light = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction SilentlyContinue).SystemUsesLightTheme
  $color = Get-Color $used $(if ($light) { '#000000' } else { '#ffffff' })
  $text = if ($null -eq $used) { '?' } else { "$([math]::Round($used))" }
  $bmp = New-Object Drawing.Bitmap 32, 32
  $g = [Drawing.Graphics]::FromImage($bmp)
  $g.TextRenderingHint = 'AntiAliasGridFit'
  $size = if ($text.Length -gt 2) { 17 } else { 25 }
  $font = New-Object Drawing.Font 'Segoe UI Semibold', $size, ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel)
  $brush = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($color))
  $format = New-Object Drawing.StringFormat ([Drawing.StringFormat]::GenericTypographic)
  $format.Alignment = $format.LineAlignment = 'Center'
  $format.FormatFlags = 'NoWrap, NoClip'
  $g.DrawString($text, $font, $brush, (New-Object Drawing.RectangleF 0, 0, 32, 32), $format)
  $g.Dispose(); $font.Dispose(); $brush.Dispose()
  $bmp
}

function Set-Tray($used, $tip) {
  $bmp = New-Picture $used
  $handle = $bmp.GetHicon()
  $tray.Icon = [Drawing.Icon]::FromHandle($handle)
  if ($script:handle) { [void][Win.Api]::DestroyIcon($script:handle) }
  $script:handle = $handle
  $bmp.Dispose()
  # NotifyIcon.Text 63 karakterle sınırlı; Windows 127'ye izin veriyor, alanı doğrudan yaz.
  $flags = [Reflection.BindingFlags]'NonPublic, Instance'
  $type = [Windows.Forms.NotifyIcon]
  $type.GetField('text', $flags).SetValue($tray, $tip.Substring(0, [math]::Min(127, $tip.Length)))
  $type.GetMethod('UpdateIcon', $flags).Invoke($tray, @($true))
}

function New-WidgetButton($name, $text, $tip) {
  "<Button Name='$name' DockPanel.Dock='Right' ToolTip='$tip' Cursor='Hand' Focusable='False' Foreground='#ffffff' FontSize='12' Margin='6,0,0,0'>
    <Button.Template><ControlTemplate TargetType='Button'>
      <Border Name='back' Background='#2b2b2b' CornerRadius='6' MinWidth='26' Height='22' Padding='7,0'>
        <TextBlock Text='$text' HorizontalAlignment='Center' VerticalAlignment='Center'/>
      </Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='back' Property='Background' Value='#4d4d4d'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Button.Template>
  </Button>"
}

# Yazı gibi duran, üstüne gelince altı çizilen düğme.
function New-WidgetLink($name, $text, $tip, $place, $font) {
  "<Button Name='$name' ToolTip='$tip' Cursor='Hand' Focusable='False' $place>
    <Button.Template><ControlTemplate TargetType='Button'>
      <Border Background='Transparent'><TextBlock Name='text' Text='$text' Foreground='#c8c8c8' $font/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='text' Property='Foreground' Value='#ffffff'/><Setter TargetName='text' Property='TextDecorations' Value='Underline'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Button.Template>
  </Button>"
}

# Boş kısmı taralı doluluk çubuğu; %90'dan sonra tarama da kızarır.
function New-Bar($n, $height, $line, $tip) {
  $back, $stripe = if ($n -ge 90) { '#4a2320', '#a04a42' } else { '#333333', '#6a6a6a' }
  "<Grid Height='$height'$(if ($tip) { " ToolTip='$tip'" })>
    <Border CornerRadius='$($height / 2)'><Border.Background>
      <DrawingBrush TileMode='Tile' Viewport='0,0,6,6' ViewportUnits='Absolute' Viewbox='0,0,6,6' ViewboxUnits='Absolute'><DrawingBrush.Drawing><DrawingGroup>
        <GeometryDrawing Brush='$back' Geometry='M0,0 H6 V6 H0 Z'/>
        <GeometryDrawing Geometry='M-1,1 L1,-1 M-1,7 L7,-1 M5,7 L7,5'><GeometryDrawing.Pen><Pen Brush='$stripe' Thickness='1.2'/></GeometryDrawing.Pen></GeometryDrawing>
      </DrawingGroup></DrawingBrush.Drawing></DrawingBrush>
    </Border.Background></Border>
    <Border HorizontalAlignment='Left' Width='$(2.6 * $n)' CornerRadius='$($height / 2)' Background='$(Get-Color $n '#ffffff')'/>
    $line
  </Grid>"
}

function New-WidgetFrame($padding, $inner) {
  [Windows.Markup.XamlReader]::Parse("<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
    Background='#$('{0:X2}' -f [int](255 * $settings.opacity))0E0E0E' BorderBrush='#6a6a6a' BorderThickness='1' CornerRadius='14' Padding='$padding'
    TextElement.Foreground='#ffffff' TextElement.FontFamily='Segoe UI' TextElement.FontSize='13'>
    <Border.LayoutTransform><ScaleTransform ScaleX='$($settings.scale)' ScaleY='$($settings.scale)'/></Border.LayoutTransform>
    $inner</Border>")
}

# Logolar: Simple Icons (CC0), 24x24.
$logos = @{
  Claude = 'm4.7144 15.9555 4.7174-2.6471.079-.2307-.079-.1275h-.2307l-.7893-.0486-2.6956-.0729-2.3375-.0971-2.2646-.1214-.5707-.1215-.5343-.7042.0546-.3522.4797-.3218.686.0608 1.5179.1032 2.2767.1578 1.6514.0972 2.4468.255h.3886l.0546-.1579-.1336-.0971-.1032-.0972L6.973 9.8356l-2.55-1.6879-1.3356-.9714-.7225-.4918-.3643-.4614-.1578-1.0078.6557-.7225.8803.0607.2246.0607.8925.686 1.9064 1.4754 2.4893 1.8336.3643.3035.1457-.1032.0182-.0728-.164-.2733-1.3539-2.4467-1.445-2.4893-.6435-1.032-.17-.6194c-.0607-.255-.1032-.4674-.1032-.7285L6.287.1335 6.6997 0l.9957.1336.419.3642.6192 1.4147 1.0018 2.2282 1.5543 3.0296.4553.8985.2429.8318.091.255h.1579v-.1457l.1275-1.706.2368-2.0947.2307-2.6957.0789-.7589.3764-.9107.7468-.4918.5828.2793.4797.686-.0668.4433-.2853 1.8517-.5586 2.9021-.3643 1.9429h.2125l.2429-.2429.9835-1.3053 1.6514-2.0643.7286-.8196.85-.9046.5464-.4311h1.0321l.759 1.1293-.34 1.1657-1.0625 1.3478-.8804 1.1414-1.2628 1.7-.7893 1.36.0729.1093.1882-.0183 2.8535-.607 1.5421-.2794 1.8396-.3157.8318.3886.091.3946-.3278.8075-1.967.4857-2.3072.4614-3.4364.8136-.0425.0304.0486.0607 1.5482.1457.6618.0364h1.621l3.0175.2247.7892.522.4736.6376-.079.4857-1.2142.6193-1.6393-.3886-3.825-.9107-1.3113-.3279h-.1822v.1093l1.0929 1.0686 2.0035 1.8092 2.5075 2.3314.1275.5768-.3218.4554-.34-.0486-2.2039-1.6575-.85-.7468-1.9246-1.621h-.1275v.17l.4432.6496 2.3436 3.5214.1214 1.0807-.17.3521-.6071.2125-.6679-.1214-1.3721-1.9246L14.38 17.959l-1.1414-1.9428-.1397.079-.674 7.2552-.3156.3703-.7286.2793-.6071-.4614-.3218-.7468.3218-1.4753.3886-1.9246.3157-1.53.2853-1.9004.17-.6314-.0121-.0425-.1397.0182-1.4328 1.9672-2.1796 2.9446-1.7243 1.8456-.4128.164-.7164-.3704.0667-.6618.4008-.5889 2.386-3.0357 1.4389-1.882.929-1.0868-.0062-.1579h-.0546l-6.3385 4.1164-1.1293.1457-.4857-.4554.0608-.7467.2307-.2429 1.9064-1.3114Z'
  Gemini = 'M11.04 19.32Q12 21.51 12 24q0-2.49.93-4.68.96-2.19 2.58-3.81t3.81-2.55Q21.51 12 24 12q-2.49 0-4.68-.93a12.3 12.3 0 0 1-3.81-2.58 12.3 12.3 0 0 1-2.58-3.81Q12 2.49 12 0q0 2.49-.96 4.68-.93 2.19-2.55 3.81a12.3 12.3 0 0 1-3.81 2.58Q2.49 12 0 12q2.49 0 4.68.96 2.19.93 3.81 2.55t2.55 3.81'
  ChatGPT = 'M22.2819 9.8211a5.9847 5.9847 0 0 0-.5157-4.9108 6.0462 6.0462 0 0 0-6.5098-2.9A6.0651 6.0651 0 0 0 4.9807 4.1818a5.9847 5.9847 0 0 0-3.9977 2.9 6.0462 6.0462 0 0 0 .7427 7.0966 5.98 5.98 0 0 0 .511 4.9107 6.051 6.051 0 0 0 6.5146 2.9001A5.9847 5.9847 0 0 0 13.2599 24a6.0557 6.0557 0 0 0 5.7718-4.2058 5.9894 5.9894 0 0 0 3.9977-2.9001 6.0557 6.0557 0 0 0-.7475-7.0729zm-9.022 12.6081a4.4755 4.4755 0 0 1-2.8764-1.0408l.1419-.0804 4.7783-2.7582a.7948.7948 0 0 0 .3927-.6813v-6.7369l2.02 1.1686a.071.071 0 0 1 .038.052v5.5826a4.504 4.504 0 0 1-4.4945 4.4944zm-9.6607-4.1254a4.4708 4.4708 0 0 1-.5346-3.0137l.142.0852 4.783 2.7582a.7712.7712 0 0 0 .7806 0l5.8428-3.3685v2.3324a.0804.0804 0 0 1-.0332.0615L9.74 19.9502a4.4992 4.4992 0 0 1-6.1408-1.6464zM2.3408 7.8956a4.485 4.485 0 0 1 2.3655-1.9728V11.6a.7664.7664 0 0 0 .3879.6765l5.8144 3.3543-2.0201 1.1685a.0757.0757 0 0 1-.071 0l-4.8303-2.7865A4.504 4.504 0 0 1 2.3408 7.872zm16.5963 3.8558L13.1038 8.364 15.1192 7.2a.0757.0757 0 0 1 .071 0l4.8303 2.7913a4.4944 4.4944 0 0 1-.6765 8.1042v-5.6772a.79.79 0 0 0-.407-.667zm2.0107-3.0231l-.142-.0852-4.7735-2.7818a.7759.7759 0 0 0-.7854 0L9.409 9.2297V6.8974a.0662.0662 0 0 1 .0284-.0615l4.8303-2.7866a4.4992 4.4992 0 0 1 6.6802 4.66zM8.3065 12.863l-2.02-1.1638a.0804.0804 0 0 1-.038-.0567V6.0742a4.4992 4.4992 0 0 1 7.3757-3.4537l-.142.0805L8.704 5.459a.7948.7948 0 0 0-.3927.6813zm1.0976-2.3654l2.602-1.4998 2.6069 1.4998v2.9994l-2.5974 1.4997-2.6067-1.4997Z'
}

# Küçük mod: hesap başına logo, kalın 5 saatlik, soluk haftalık yüzde.
function New-MiniContent($data) {
  $shown = @(Get-Accounts | Where-Object { -not $data.$_.login })
  $cells = foreach ($name in $shown) {
    $main, $rest = @(foreach ($w in $windows) {
      $limit = Get-Window $data.$name $w[0]
      if ($limit) { [math]::Min(100, [math]::Round($limit.used)) }
    })
    "<Path Data='$($logos[$name])' Fill='$($colors[$name])' Width='15' Height='15' Stretch='Uniform' VerticalAlignment='Center' Margin='$(if ($name -eq $shown[0]) { 0 } else { 14 }),0,6,0'/>
    <TextBlock VerticalAlignment='Center'><Run FontSize='15' FontWeight='Bold' Foreground='$(if ($null -eq $main) { '#c8c8c8' } else { Get-Color $main '#ffffff' })'>%$(if ($null -eq $main) { '?' } else { $main })</Run>$(foreach ($n in $rest) { " <Run Foreground='$(Get-Color $n '#c8c8c8')'>%$n</Run>" })</TextBlock>"
  }
  if (-not $shown) { $cells = "<TextBlock FontSize='15' FontWeight='Bold'>＋ Hesap ekle</TextBlock>" }
  New-WidgetFrame '12,5,12,6' "<StackPanel Orientation='Horizontal'>$cells</StackPanel>"
}

$tools = @{ Claude = 'Anthropic''in resmi aracı (Claude Code)'; Gemini = 'Google''ın resmi aracı (Antigravity CLI)'; ChatGPT = 'OpenAI''ın resmi aracı (Codex CLI)' }
$signin = @{} # Hesap adı -> açık giriş penceresi

# Eklenmemiş hesabın yerinde duran tıklanabilir ince satır.
function New-AddRow($name) {
  $text = if ($signin[$name]) { "${name}: açılan pencerede girişi tamamla…" } elseif ($name -in $script:fresh) { "${name}: limitler okunuyor…" } else { "＋ $name hesabı ekle" }
  $tip = if ($name -eq 'ChatGPT') { 'Codex limitini gösterir' } else { 'Tıkla, tarayıcıda giriş yap' }
  New-WidgetLink "add$name" $text $tip "HorizontalAlignment='Left' Margin='0,8,0,0'" "FontSize='12' FontStyle='Italic' FontWeight='Light'"
}

# Program yoksa bir kez onay alır; kurulum ve giriş giris.ps1'de.
function Add-Account($name) {
  if ($signin[$name] -or $name -in $script:fresh) { return }
  if ($script:data.$name.missing) {
    $text = "$name limitini okumak için $($tools[$name]) bu bilgisayara kurulacak. Ardından tarayıcı açılacak, hesabınla giriş yapacaksın.`n`nDevam edilsin mi?"
    if ([Windows.MessageBox]::Show($script:widget, $text, "$name hesabı ekle", 'YesNo', 'Question') -ne 'Yes') { return }
  }
  $signin[$name] = Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\giris.ps1`" $name" -PassThru
  Update-Widget
}

# Son 7 gün: hesap başına bir sıra çubuk, hepsi aynı ölçekte.
function New-Chart($data) {
  $culture = [cultureinfo]'tr-TR'
  $spent = [ordered]@{}
  foreach ($name in Get-Accounts) {
    $days = (Get-Window $data.$name 'weekly').days
    if ($days) { $spent[$name] = $days }
  }
  "<TextBlock Margin='0,18,0,0' FontSize='12' Foreground='#c8c8c8'>Son 7 gün, haftalık limitten harcanan (%)</TextBlock>"
  if (-not $spent.Count) { "<TextBlock Margin='0,4,0,0'>Henüz kayıt yok</TextBlock>"; return }
  $max = [math]::Max(5.0, ($spent.Values | ForEach-Object { $_ } | Measure-Object -Maximum).Maximum)
  foreach ($name in $spent.Keys) {
    $cells = foreach ($n in $spent[$name]) {
      if ($null -eq $n) { "<TextBlock VerticalAlignment='Bottom' HorizontalAlignment='Center' FontSize='10' Foreground='#8a8a8a'>–</TextBlock>"; continue }
      "<StackPanel VerticalAlignment='Bottom'>
        <TextBlock HorizontalAlignment='Center' FontSize='10'>$(Format-Percent $n)</TextBlock>
        <Border Width='22' Height='$([math]::Max(1.0, 28 * $n / $max))' CornerRadius='3,3,0,0' Background='$($colors[$name])'/>
      </StackPanel>"
    }
    "<TextBlock Margin='0,8,0,0' FontSize='12'><Run Foreground='$($colors[$name])'>●</Run> $name</TextBlock>
    <UniformGrid Columns='7' Height='43'>$cells</UniformGrid>"
  }
  $labels = foreach ($back in 6..0) { "<TextBlock HorizontalAlignment='Center' FontSize='10' Foreground='#c8c8c8'>$(if ($back) { (Get-Date).AddDays(-$back).ToString('ddd', $culture) } else { 'bugün' })</TextBlock>" }
  "<UniformGrid Columns='7' Margin='0,3,0,0'>$labels</UniformGrid>"
}

function New-WidgetContent($data) {
  $status = if ($script:task) { '…' } elseif ($data.at) { ([datetimeoffset]$data.at).LocalDateTime.ToString('HH:mm') }
  $bar = "$(New-WidgetButton 'again' '↻' 'Şimdi yenile')
    $(New-WidgetButton 'every' "$($settings.refresh) dk" 'Otomatik yenileme aralığı (değiştirmek için tıkla)')
    $(New-WidgetButton 'chart' '7 gün' 'Son 7 günün grafiği')
    <TextBlock DockPanel.Dock='Right' VerticalAlignment='Center' Foreground='#c8c8c8' FontSize='12' ToolTip='Son okuma'>$status</TextBlock>"
  # Ekli hesaplar üstte: saat ve düğmeler ilk başlığın satırında durur, ayrı satır tutmaz.
  $names = @(Get-Accounts | Where-Object { -not $data.$_.login }) + @(Get-Accounts | Where-Object { $data.$_.login })
  $rows = foreach ($name in $names) {
    $account = $data.$name
    if ($account.login) { New-AddRow $name; continue }
    # agy paketi bildirmiyor: Gemini'nin adı widget.json'daki "gemini" değeri.
    $title = if ($name -eq 'Gemini') { [Security.SecurityElement]::Escape($settings.gemini) } elseif ($account.plan) { $account.plan } else { $name }
    $first = $name -eq $names[0]
    "<DockPanel Margin='0,$(if ($first) { 0 } else { 16 }),0,0'>$(if ($first) { $bar })
      <TextBlock FontSize='15' FontWeight='Bold' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'><Run Foreground='$($colors[$name])'>●</Run> $title</TextBlock></DockPanel>"
    if (-not $account.limits) {
      "<TextBlock Foreground='#c8c8c8' Margin='0,4,0,0'>$(if ($null -eq $account) { 'Okunuyor…' } else { 'Okunamadı' })</TextBlock>"
      continue
    }
    foreach ($w in $windows) {
      $limit = Get-Window $account $w[0]
      if (-not $limit) { continue }
      $n = [math]::Min(100, [math]::Round($limit.used))
      $reset = if ($limit.reset) {
        $clock = Format-Time $limit.reset -Day; $left = Format-Left $limit.reset
        $text, $tip = if ($settings.countdown) { $left, "$clock sıfırlanır" } else { $clock, "$left kaldı" }
        New-WidgetLink "reset$name$($w[0])" "↻ $text" "$tip (değiştirmek için tıkla)" "DockPanel.Dock='Right' VerticalAlignment='Center'"
      }
      # Tempo çizgisi: limit süresine eşit yayılsaydı doluluğun şu an olacağı yer.
      $tip = $line = $null
      $hours = @{ '5h' = 5; weekly = 168 }[$w[0]]
      if ($hours -and $limit.reset) {
        $pace = [math]::Max(0.0, [math]::Min(100.0, 100 - ([datetimeoffset]$limit.reset - [datetimeoffset]::Now).TotalHours / $hours * 100))
        $tip = "Çizgi: $(if ($hours -eq 5) { '5 saate' } else { 'haftaya' }) eşit yayılsa şu an %$([math]::Round($pace)) olurdu"
        $line = "<Border HorizontalAlignment='Left' Width='4' Height='16' Margin='$([math]::Max(0.0, [math]::Min(256.0, 2.6 * $pace - 2))),-4,0,-4' Background='#ffffff' BorderBrush='#0E0E0E' BorderThickness='1,0'/>"
      }
      $today = if ($null -ne $limit.today) { "(bugün %$(Format-Percent $limit.today))" }
      "<DockPanel Margin='0,6,0,4'>
        $reset
        <TextBlock Width='68' VerticalAlignment='Center'>$($w[1])</TextBlock>
        <TextBlock FontSize='16' FontWeight='Bold' Foreground='$(Get-Color $n '#ffffff')'>%$n</TextBlock>
        <TextBlock VerticalAlignment='Center' Margin='6,0,0,0' FontSize='11' Foreground='#c8c8c8'>$today</TextBlock>
      </DockPanel>
      $(New-Bar $n 8 $line $tip)"
      # Modele özel limitler (ör. yalnızca Fable) kendi penceresinin altında ince çubuk; hiç kullanılmadıysa yer tutmaz.
      foreach ($part in $account.limits | Where-Object { $_.window -eq $w[0] -and $_.model -and $_.used -ge 0.5 }) {
        $n = [math]::Min(100, [math]::Round($part.used))
        $tip = if ($part.reset) { "$(Format-Time $part.reset -Day) sıfırlanır" }
        "<DockPanel Margin='0,6,0,3'>
          <TextBlock DockPanel.Dock='Right' FontSize='12' FontWeight='Bold' Foreground='$(Get-Color $n '#ffffff')'>%$n</TextBlock>
          <TextBlock FontSize='12' Foreground='#c8c8c8' TextTrimming='CharacterEllipsis'>yalnızca $([Security.SecurityElement]::Escape($part.model))</TextBlock>
        </DockPanel>
        $(New-Bar $n 4 $null $tip)"
      }
    }
  }
  if ($data.($names[0]).login) { $rows = @("<DockPanel>$bar<TextBlock/></DockPanel>") + $rows }
  $content = New-WidgetFrame '18,12,18,16' "<StackPanel Width='260'>$rows$(if ($settings.chart) { New-Chart $data })</StackPanel>"
  foreach ($name in $accounts) {
    $row = $content.FindName("add$name")
    if ($row) { $row.Tag = $name; $row.add_Click({ Add-Account $this.Tag }) }
    foreach ($w in $windows) {
      $row = $content.FindName("reset$name$($w[0])")
      if ($row) { $row.add_Click({ Switch-Setting 'countdown' }) }
    }
  }
  $content.FindName('chart').add_Click({ Switch-Setting 'chart' })
  $content.FindName('again').add_Click({ $script:next = Get-Date })
  # Menüdeki bir sonraki seçeneğe basar; kayıt ve işaret orada yapılır.
  $content.FindName('every').add_Click({
    $items = @($menus.refresh.DropDownItems)
    $items[([array]::IndexOf($items, ($items | Where-Object Checked)) + 1) % $items.Count].PerformClick()
  })
  $content
}

# Hep üstte kapalıysa en alta gönder: widget masaüstünde dursun, pencerelerin üstüne çıkmasın.
function Set-WidgetLevel {
  $h = (New-Object Windows.Interop.WindowInteropHelper $script:widget).Handle
  [void][Win.Api]::SetWindowPos($h, [IntPtr]$(if ($script:settings.ontop) { -1 } else { 1 }), 0, 0, 0, 0, 0x13)
}

function Save-Settings { $script:settings | ConvertTo-Json | Set-Content $settingsFile -Encoding UTF8 }

function Switch-Setting($key) {
  $script:settings.$key = -not $script:settings.$key
  Save-Settings
  Update-Widget
}

function Get-Dip { [Windows.PresentationSource]::FromVisual($script:widget).CompositionTarget.TransformFromDevice.M11 }

# İçeriği yeniler; kayıtlı yere koyar, taşan kısmı en yakın ekranın içine çeker (büyüyünce ya da ekran çıkarılınca).
function Update-Widget([switch]$Animate) {
  $w = $script:widget
  $full = New-WidgetContent $script:data
  if ($script:busy) { $w.Content = $full; return } # Fareyle taşınırken yerini değiştirme.
  $full.Measure((New-Object Windows.Size ([double]::PositiveInfinity), ([double]::PositiveInfinity)))
  $size = $full.DesiredSize
  $area = [Windows.SystemParameters]::WorkArea
  $left = if ($null -ne $script:settings.left) { $script:settings.left } else { $area.Right - 320 }
  $top = if ($null -ne $script:settings.top) { $script:settings.top } else { $area.Top + 24 }
  $dip = Get-Dip
  $screen = [Windows.Forms.Screen]::FromRectangle((New-Object Drawing.Rectangle ([int]($left / $dip)), ([int]($top / $dip)), ([int]($size.Width / $dip)), ([int]($size.Height / $dip)))).WorkingArea
  $left = [math]::Max($screen.Left * $dip, [math]::Min($left, $screen.Right * $dip - $size.Width))
  $top = [math]::Max($screen.Top * $dip, [math]::Min($top, $screen.Bottom * $dip - $size.Height))
  if ($script:settings.mini -and ($Animate -or -not $script:open)) {
    $mini = New-MiniContent $script:data
    $mini.Measure((New-Object Windows.Size ([double]::PositiveInfinity), ([double]::PositiveInfinity)))
    # Büyük halin ekran kenarına yakın köşesinde dur: büyüyünce fare hep içeride kalır.
    $toRight = $left + $size.Width / 2 -gt ($screen.Left + $screen.Right) / 2 * $dip
    $toBottom = $top + $size.Height / 2 -gt ($screen.Top + $screen.Bottom) / 2 * $dip
    if ($Animate) { Start-Morph $full $mini.DesiredSize $toRight $toBottom }
    else {
      if ($toRight) { $left += $size.Width - $mini.DesiredSize.Width }
      if ($toBottom) { $top += $size.Height - $mini.DesiredSize.Height }
      $w.Content = $mini
    }
  } else { $w.Content = $full }
  $w.UpdateLayout()
  $w.Left = $left
  $w.Top = $top
}

function New-Tween($from, $to, $ms) {
  New-Object Windows.Media.Animation.DoubleAnimation -Property @{ From = $from; To = $to; Duration = [timespan]::FromMilliseconds($ms)
    EasingFunction = New-Object Windows.Media.Animation.CubicEase -Property @{ EasingMode = 'EaseInOut' } }
}

# Pencere büyük halin boyunda durur, içindeki kutu köşesinden büyür ya da köşesine küçülür; bitince asıl içerik konur.
function Start-Morph($full, $target, $toRight, $toBottom) {
  $scale = $script:settings.scale
  $big = @{ w = $full.DesiredSize.Width / $scale; h = $full.DesiredSize.Height / $scale; o = 1 }
  $small = @{ w = $target.Width / $scale; h = $target.Height / $scale; o = 0 }
  $from, $to = if ($script:open) { $small, $big } else { $big, $small }
  $old = $script:widget.Content
  if ($old -is [Windows.Controls.Grid]) { # Önceki animasyon yarıda kaldıysa oradan sürdür.
    $box = $old.Children[0]
    $from = @{ w = $box.ActualWidth; h = $box.ActualHeight; o = $box.Child.Opacity }
  }
  $full.HorizontalAlignment = if ($toRight) { 'Right' } else { 'Left' }
  $full.VerticalAlignment = if ($toBottom) { 'Bottom' } else { 'Top' }
  $full.ClipToBounds = $true
  $stage = New-Object Windows.Controls.Grid -Property @{ Width = $full.DesiredSize.Width; Height = $full.DesiredSize.Height }
  [void]$stage.Children.Add($full)
  $width = New-Tween $from.w $to.w 300
  if ($script:open) { $width.add_Completed({ if ($script:widget -and $script:open) { Update-Widget } }) }
  else {
    $width.add_Completed({
      if (-not $script:widget -or $script:open) { return }
      Update-Widget
      $script:widget.Content.Child.BeginAnimation([Windows.UIElement]::OpacityProperty, (New-Tween 0 1 150))
    })
  }
  $full.Child.BeginAnimation([Windows.UIElement]::OpacityProperty, (New-Tween $from.o $to.o $(if ($script:open) { 300 } else { 200 })))
  $full.BeginAnimation([Windows.FrameworkElement]::HeightProperty, (New-Tween $from.h $to.h 300))
  $full.BeginAnimation([Windows.FrameworkElement]::WidthProperty, $width)
  $script:widget.Content = $stage
}

# Farenin altındaki kenar: x ve y için -1, 0 ya da 1.
function Get-Edge($point) {
  $right = $script:widget.ActualWidth - $point.X; $bottom = $script:widget.ActualHeight - $point.Y
  $nearX = [math]::Min($point.X, $right); $nearY = [math]::Min($point.Y, $bottom)
  # Yuvarlak köşenin ucu saydam, tıklama arkaya geçer; köşe bu yüzden yarıçap (14) kadar geniş.
  $corner = 14 * $script:settings.scale
  $isCorner = $nearX -lt $corner -and $nearY -lt $corner
  if ($nearX -ge 8 -and -not $isCorner) { 0 } elseif ($point.X -lt $right) { -1 } else { 1 }
  if ($nearY -ge 8 -and -not $isCorner) { 0 } elseif ($point.Y -lt $bottom) { -1 } else { 1 }
}

function Start-Resize($edge, $mouse) {
  $w = $script:widget
  $script:busy = $true
  $w.Content = New-WidgetContent $script:data # Açılma animasyonu sürüyorsa bitir.
  $script:grip = @{ x = $edge[0]; y = $edge[1]; mouse = $mouse; dip = Get-Dip; scale = $script:settings.scale
    left = $w.Left; top = $w.Top; width = $w.ActualWidth; height = $w.ActualHeight }
}

# Oran sabit; çekilen kenarın karşısı yerinde kalır.
function Step-Resize($mouse) {
  $g = $script:grip; $w = $script:widget
  $x = 1 + $g.x * ($mouse.X - $g.mouse.X) * $g.dip / $g.width
  $y = 1 + $g.y * ($mouse.Y - $g.mouse.Y) * $g.dip / $g.height
  $ratio = if (-not $g.x) { $y } elseif (-not $g.y) { $x } else { [math]::Max($x, $y) }
  $script:settings.scale = [math]::Round([math]::Max($scaleMin, [math]::Min($scaleMax, $g.scale * $ratio)), 3)
  $w.Content.LayoutTransform = New-Object Windows.Media.ScaleTransform $script:settings.scale, $script:settings.scale
  $w.UpdateLayout()
  if ($g.x -lt 0) { $w.Left = $g.left + $g.width - $w.ActualWidth }
  if ($g.y -lt 0) { $w.Top = $g.top + $g.height - $w.ActualHeight }
}

function Stop-Resize {
  $changed = $script:settings.scale -ne $script:grip.scale
  $script:grip = $null
  $script:busy = $false
  if (-not $changed) { return }
  $script:settings.left = $script:widget.Left; $script:settings.top = $script:widget.Top
  foreach ($item in $menus.scale.DropDownItems) { $item.Checked = $item.Tag.value -eq $script:settings.scale }
  Save-Settings
  Update-Widget
}

function Get-Desktop { [Win.Api]::FindWindow('Progman', 'Program Manager') }

function Show-Widget {
  $w = New-Object Windows.Window -Property @{
    Title = 'Limitler'; WindowStyle = 'None'; AllowsTransparency = $true; Background = 'Transparent'
    ShowInTaskbar = $false; ShowActivated = $false; ResizeMode = 'NoResize'; SizeToContent = 'WidthAndHeight'
    WindowStartupLocation = 'Manual'
  }
  # Sahibi masaüstü olunca "Masaüstünü göster" (Win+D) widget'ı gizlemez.
  (New-Object Windows.Interop.WindowInteropHelper $w).Owner = Get-Desktop
  $w.add_MouseLeftButtonDown({
    $edge = Get-Edge $_.GetPosition($script:widget)
    if ($edge[0] -or $edge[1]) {
      if ($script:widget.CaptureMouse()) { Start-Resize $edge ([Windows.Forms.Cursor]::Position) }
      return
    }
    $x = $script:widget.Left; $y = $script:widget.Top
    $script:busy = $true
    try { $script:widget.DragMove() } finally { $script:busy = $false }
    # Yalnızca tıklandıysa kayıtlı yeri ezme.
    if ($script:widget.Left -ne $x -or $script:widget.Top -ne $y) {
      $script:settings.left = $script:widget.Left; $script:settings.top = $script:widget.Top
      Save-Settings
    }
    Set-WidgetLevel
  })
  $w.add_MouseMove({
    if ($script:grip) { Step-Resize ([Windows.Forms.Cursor]::Position); return }
    $x, $y = Get-Edge $_.GetPosition($script:widget)
    $script:widget.Cursor = if ($x -and $y) { if ($x -eq $y) { 'SizeNWSE' } else { 'SizeNESW' } } elseif ($x) { 'SizeWE' } elseif ($y) { 'SizeNS' } else { 'Arrow' }
  })
  $w.add_MouseLeftButtonUp({ if ($script:grip) { $script:widget.ReleaseMouseCapture() } })
  $w.add_LostMouseCapture({ if ($script:grip) { Stop-Resize } })
  $w.add_MouseEnter({
    $shrink.Stop()
    if ($script:open) { return }
    $script:open = $true
    if ($script:settings.mini) { Update-Widget -Animate }
  })
  $w.add_MouseLeave({ $shrink.Stop(); $shrink.Start() })
  $w.add_MouseRightButtonUp({ Set-WidgetLevel; $menu.Show([Windows.Forms.Cursor]::Position) })
  # Explorer yeniden başlarsa pencere kapanır; zamanlayıcı yenisini açar.
  $w.add_Closed({ $script:widget = $script:grip = $null; $script:busy = $script:open = $false })
  $script:widget = $w
  $w.Show()
  Update-Widget
  Set-WidgetLevel
}

function Update-All($data) {
  $script:data = $data
  if ($data) { Set-Tray (Get-Window $data.(@(Get-Accounts)[0]) '5h').used (Format-Tip $data) }
  else { Set-Tray $null 'Limitler okunamadı, yeniden denenecek' }
  $alerts = if ($data) { Get-Alerts $data }
  if ($alerts -and $script:settings.notify) { $tray.ShowBalloonTip(10000, 'Limitler', ($alerts -join "`n"), 'Info') }
  if ($script:widget) { Update-Widget }
}

$options = [ordered]@{
  refresh = [ordered]@{ '1 dk' = 1; '5 dk' = 5; '15 dk' = 15 }
  scale = [ordered]@{ 'Küçük' = 0.85; 'Normal' = 1; 'Büyük' = 1.3; 'Çok büyük' = 1.6 }
  opacity = [ordered]@{ 'Yok' = 1; 'Az' = 0.85; 'Çok' = 0.65 }
}
$settingsFile = "$PSScriptRoot\widget.json"
$settings = [pscustomobject]@{ on = $true; left = $null; top = $null; scale = 1; opacity = 1; ontop = $false; notify = $true; refresh = 5; mini = $true; gemini = 'Gemini'; hidden = @(); countdown = $false; chart = $false }
$scaleMin = 0.6; $scaleMax = 3.0 # Tam sayı olursa [math]::Min ölçeği yuvarlar.
try {
  $saved = Get-Content $settingsFile -Raw -Encoding UTF8 | ConvertFrom-Json
  foreach ($key in 'ontop', 'notify', 'mini', 'countdown', 'chart') { if ($saved.$key -is [bool]) { $settings.$key = $saved.$key } }
  if ($saved.gemini -is [string] -and $saved.gemini) { $settings.gemini = $saved.gemini }
  $hidden = @($accounts | Where-Object { $_ -in $saved.hidden })
  if ($hidden.Count -lt $accounts.Count) { $settings.hidden = $hidden }
  foreach ($key in 'left', 'top') { if ($null -ne $saved.$key) { $settings.$key = [double]$saved.$key } }
  foreach ($key in 'opacity', 'refresh') { if ($saved.$key -in $options.$key.Values) { $settings.$key = $saved.$key } }
  if ($saved.scale -ge $scaleMin -and $saved.scale -le $scaleMax) { $settings.scale = [double]$saved.scale }
} catch { } # Dosya yoksa ya da bozuksa varsayılan.

# Widgy güncellenip yeniden açılınca eski widget'ın kapanması birkaç saniye sürebilir.
$mutex = New-Object Threading.Mutex $false, 'Local\LimitlerTepsi'
if (-not $Deneme) {
  $mine = try { $mutex.WaitOne(5000) } catch { $true } # Öteki, kilidi bırakmadan kapandıysa kilit bizimdir.
  if (-not $mine) { exit }
}
$parent = $quit = $null
if ($Widgy) {
  $parent = Get-Process -Id $Widgy -ErrorAction SilentlyContinue
  if (-not $parent) { exit }
  $quit = [Threading.EventWaitHandle]::OpenExisting('Local\WidgyLimitKapat')
}

if ($Deneme) {
  . "$PSScriptRoot\oku.ps1"
  $data = Read-Limits
  # Bildirim kuralları: 60 (başlangıç), 72 (uyar), 80 (sus), 100 (uyar), 3 (sıfırlandı).
  $count = foreach ($used in 60, 72, 80, 100, 3) {
    @(Get-Alerts ([pscustomobject]@{ Claude = [pscustomobject]@{ limits = @([pscustomobject]@{ window = '5h'; used = $used }) } })).Count
  }
  if ("$count" -ne '0 1 0 1 1') { throw "Bildirim kuralları bozuk: $count" }
  $tip = Format-Tip $data
  "$tip`n[$($tip.Length) karakter]"
  $content = New-WidgetContent $data
  $content.Measure((New-Object Windows.Size 1000, 1000))
  $content.Arrange((New-Object Windows.Rect $content.DesiredSize))
  $target = New-Object Windows.Media.Imaging.RenderTargetBitmap ([int]($content.DesiredSize.Width * 2)), ([int]($content.DesiredSize.Height * 2)), 192, 192, ([Windows.Media.PixelFormats]::Pbgra32)
  $target.Render($content)
  $png = New-Object Windows.Media.Imaging.PngBitmapEncoder
  $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($target))
  $file = [IO.File]::Create($Deneme); $png.Save($file); $file.Close()
  exit
}

$data = $null
$widget = $grip = $null
$busy = $open = $false

$tray = New-Object Windows.Forms.NotifyIcon
$menu = New-Object Windows.Forms.ContextMenuStrip -Property @{ Font = New-Object Drawing.Font 'Segoe UI', 12 }
[void]$menu.Items.Add('Yenile', $null, { $script:next = Get-Date })
$toggle = $menu.Items.Add('Widget''ı göster', $null, {
  $script:settings.on = -not $script:settings.on # Yalnızca bu açılış için; Widgy'den seçilince hep görünür.
  $toggle.Checked = $script:settings.on
  if ($script:settings.on) { Show-Widget } elseif ($script:widget) { $script:widget.Close() }
})
$toggle.Checked = $settings.on
$menus = @{}
foreach ($pair in @('Otomatik yenileme', 'refresh'), @('Widget boyutu', 'scale'), @('Widget saydamlığı', 'opacity')) {
  $parent = $menu.Items.Add($pair[0])
  $menus[$pair[1]] = $parent
  foreach ($name in $options[$pair[1]].Keys) {
    $item = $parent.DropDownItems.Add($name, $null, {
      $script:settings.($this.Tag.key) = $this.Tag.value
      foreach ($other in $this.Owner.Items) { $other.Checked = $other -eq $this }
      if ($this.Tag.key -eq 'refresh') { $script:next = (Get-Date).AddMinutes($this.Tag.value) }
      if ($script:widget) { Update-Widget }
      Save-Settings
    })
    $item.Tag = @{ key = $pair[1]; value = $options[$pair[1]][$name] }
    $item.Checked = $settings.($pair[1]) -eq $item.Tag.value
  }
}
$parent = $menu.Items.Add('Hesaplar')
foreach ($name in $accounts) {
  $item = $parent.DropDownItems.Add($name, $null, {
    $name = $this.Tag
    if ($this.Checked) {
      if (@(Get-Accounts).Count -eq 1) { return } # En az bir hesap görünsün.
      $script:settings.hidden = @($script:settings.hidden) + $name
    } else {
      $script:settings.hidden = @($script:settings.hidden | Where-Object { $_ -ne $name })
      $script:fresh += $name
    }
    $this.Checked = -not $this.Checked
    Save-Settings
    if ($script:data) { Update-All $script:data }
  })
  $item.Tag = $name
  $item.Checked = $name -notin $settings.hidden
}
$pin = $menu.Items.Add('Widget hep üstte', $null, {
  $script:settings.ontop = -not $script:settings.ontop
  $pin.Checked = $script:settings.ontop
  if ($script:widget) { Set-WidgetLevel }
  Save-Settings
})
$pin.Checked = $settings.ontop
$small = $menu.Items.Add('Küçük mod', $null, {
  $script:settings.mini = -not $script:settings.mini
  $small.Checked = $script:settings.mini
  $script:open = $false
  if ($script:widget) { Update-Widget }
  Save-Settings
})
$small.Checked = $settings.mini
$shrink = New-Object Windows.Forms.Timer
$shrink.Interval = 1000
$shrink.add_Tick({
  if ($script:busy -or $menu.Visible) { return } # Sürüklerken ya da menü açıkken bekle, 1 saniye sonra yeniden bak.
  $shrink.Stop()
  if (-not $script:widget -or $script:widget.IsMouseOver) { return }
  $script:open = $false
  if ($script:settings.mini) { Update-Widget -Animate }
})
$bell = $menu.Items.Add('Bildirimler', $null, {
  $script:settings.notify = -not $script:settings.notify
  $bell.Checked = $script:settings.notify
  Save-Settings
})
$bell.Checked = $settings.notify
[void]$menu.Items.Add('Widget seç…', $null, { Start-Process "$(Split-Path $PSScriptRoot)\Widgy.exe" })
$tray.ContextMenuStrip = $menu
$tray.add_MouseClick({ if ($_.Button -eq 'Left') { $toggle.PerformClick() } })
Set-Tray $null 'Limitler'
$tray.Visible = $true

# Okuma ayrı bir iş parçacığında sürer; zamanlayıcı yalnızca bitip bitmediğine bakar, menü donmaz.
$reader = [powershell]::Create()
[void]$reader.AddScript(". '$($PSScriptRoot -replace "'", "''")\oku.ps1'").Invoke()
$next = (Get-Date).AddSeconds(2)
$task = $null
$fresh = @() # Girişi yeni biten, limiti beklenen hesaplar.
$asked = @()
$minute = $null
$timer = New-Object Windows.Forms.Timer
$timer.Interval = 250
$timer.add_Tick({
  if (($quit -and $quit.WaitOne(0)) -or ($parent -and $parent.HasExited)) { [Windows.Forms.Application]::Exit(); return }
  if ($script:settings.on -and -not $script:widget -and (Get-Desktop) -ne [IntPtr]::Zero) { Show-Widget }
  foreach ($name in @($signin.Keys)) {
    if ($signin[$name].HasExited) { $signin.Remove($name); $script:fresh += $name }
  }
  # Geri sayım her dakika ilerlesin.
  if ($script:settings.countdown -and $script:widget -and -not $script:busy -and ($script:open -or -not $script:settings.mini) -and $script:minute -ne (Get-Date).Minute) {
    $script:minute = (Get-Date).Minute
    Update-Widget
  }
  if ($script:task) {
    if (-not $script:task.IsCompleted) { return }
    try {
      $data = $reader.EndInvoke($script:task)[0]
      $script:task = $null
      # Girişten sonra yalnızca yeni hesap okunur; ötekinin son değeri kalır.
      foreach ($name in $accounts) { if ($null -eq $data.$name) { $data.$name = $script:data.$name } }
      $script:fresh = @($script:fresh | Where-Object { $_ -notin $script:asked })
      Update-All $data
      # Uykudan uyanınca ağ geç gelebilir: hesap okunamadıysa erken dene.
      $wait = if (Get-Accounts | Where-Object { $data.$_.error }) { 30 } else { 60 * $script:settings.refresh }
    } catch {
      $script:task = $null
      $script:fresh = @($script:fresh | Where-Object { $_ -notin $script:asked })
      Update-All $null
      $wait = 15
    }
    if (-not $script:asked -or $wait -le 30) { $script:next = (Get-Date).AddSeconds($wait) }
  } elseif ($script:fresh -or (Get-Date) -ge $script:next) {
    $script:asked = $script:fresh
    $reader.Commands.Clear()
    [void]$reader.AddScript('param($names) Read-Limits $names').AddArgument($(if ($script:asked) { $script:asked } else { @(Get-Accounts) }))
    $script:task = $reader.BeginInvoke()
    if ($script:widget) { Update-Widget }
  }
})
$timer.Start()
try { [Windows.Forms.Application]::Run() }
finally { $tray.Dispose() }
