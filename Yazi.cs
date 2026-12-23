using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

// Biçimli not metni. Dışarıya düz metin (satır sonu tek \n) ve harf başına bir işaretlik biçim dizisi verir.
public class Yazi : RichTextBox
{
    // Biçim işareti: '0' + bu değerlerin toplamı; mürekkep numarası Murekkep ile çarpılıp eklenir.
    public const int Kalin = 1, Egik = 2, Alti = 4, Fosfor = 8, Murekkep = 16;
    public static readonly Brush[] Murekkepler = { Firca(0, 0, 0), Firca(28, 78, 190), Firca(200, 30, 50), Firca(22, 120, 62) };
    static readonly Brush fosfor = Firca(255, 236, 90);

    static Brush Firca(byte r, byte g, byte b) { var f = new SolidColorBrush(Color.FromRgb(r, g, b)); f.Freeze(); return f; }

    // Kaydedilmeyen ya da satır yüksekliğini bozan biçim komutları.
    static readonly HashSet<ICommand> kapali = new HashSet<ICommand> {
        EditingCommands.IncreaseFontSize, EditingCommands.DecreaseFontSize, EditingCommands.ToggleBullets, EditingCommands.ToggleNumbering,
        EditingCommands.ToggleSubscript, EditingCommands.ToggleSuperscript, EditingCommands.AlignCenter, EditingCommands.AlignJustify,
        EditingCommands.AlignLeft, EditingCommands.AlignRight, EditingCommands.IncreaseIndentation, EditingCommands.DecreaseIndentation };

    public Yazi(string metin, string bicim, string ad, double satir)
    {
        Background = Brushes.Transparent;
        Foreground = Murekkepler[0];
        BorderThickness = new Thickness(0);
        AutomationProperties.SetName(this, ad);
        Document.PagePadding = new Thickness(0);
        Document.LineHeight = satir;
        Document.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        // Başka programın yazı tipi, rengi ve resmi gelmesin.
        DataObject.AddPastingHandler(this, (s, e) =>
        {
            var duz = e.SourceDataObject.GetData(DataFormats.UnicodeText) as string;
            if (duz == null) { e.CancelCommand(); return; }
            e.DataObject = new DataObject(DataFormats.UnicodeText, duz);
            e.FormatToApply = DataFormats.UnicodeText;
        });
        AddHandler(CommandManager.PreviewCanExecuteEvent, new CanExecuteRoutedEventHandler((s, e) =>
        {
            if (kapali.Contains(e.Command)) { e.CanExecute = false; e.Handled = true; }
        }));
        Yaz(metin, bicim);
    }

    public static string Duz(string s) { return (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n'); }

    // Eksik ya da fazla biçim dizisini metnin boyuna getirir.
    public static string Uydur(string bicim, int boy) { return (bicim ?? "").PadRight(boy, '0').Substring(0, boy); }

    public void Yaz(string metin, string bicim)
    {
        metin = Duz(metin);
        bicim = Uydur(bicim, metin.Length);
        // Eski metne Ctrl+Z ile dönülmesin.
        IsUndoEnabled = false;
        BeginChange();
        Document.Blocks.Clear();
        int i = 0;
        foreach (string satir in metin.Split('\n'))
        {
            var p = new Paragraph();
            for (int son = i + satir.Length; i < son; )
            {
                int j = i + 1;
                while (j < son && bicim[j] == bicim[i]) j++;
                var r = new Run(metin.Substring(i, j - i));
                int b = bicim[i] - '0';
                if ((b & Kalin) != 0) r.FontWeight = FontWeights.Bold;
                if ((b & Egik) != 0) r.FontStyle = FontStyles.Italic;
                if ((b & Alti) != 0) r.TextDecorations = System.Windows.TextDecorations.Underline;
                if ((b & Fosfor) != 0) r.Background = fosfor;
                if (b / Murekkep % 4 != 0) r.Foreground = Murekkepler[b / Murekkep % 4];
                p.Inlines.Add(r);
                i = j;
            }
            i++;
            Document.Blocks.Add(p);
        }
        EndChange();
        IsUndoEnabled = true;
        CizgiCek();
    }

    static IEnumerable<Inline> Uclar(InlineCollection c)
    {
        foreach (var x in c)
        {
            var s = x as Span;
            if (s == null) yield return x;
            else foreach (var y in Uclar(s.Inlines)) yield return y;
        }
    }

    static int Uzunluk(Inline x) { return x is Run ? ((Run)x).Text.Length : x is LineBreak ? 1 : 0; }

    static char Isaret(Run r)
    {
        var renk = r.Foreground as SolidColorBrush;
        int no = renk == null ? 0 : Math.Max(0, Array.FindIndex(Murekkepler, m => ((SolidColorBrush)m).Color == renk.Color));
        return (char)('0' + (r.FontWeight > FontWeights.Medium ? Kalin : 0) + (r.FontStyle != FontStyles.Normal ? Egik : 0) +
            (r.TextDecorations != null && r.TextDecorations.Any(d => d.Location == TextDecorationLocation.Underline) ? Alti : 0) +
            (r.Background != null ? Fosfor : 0) + no * Murekkep);
    }

    void Oku(StringBuilder metin, StringBuilder bicim)
    {
        bool ilk = true;
        foreach (var p in Document.Blocks.OfType<Paragraph>())
        {
            if (!ilk) { metin.Append('\n'); bicim.Append('0'); }
            ilk = false;
            foreach (var x in Uclar(p.Inlines))
            {
                var r = x as Run;
                if (r != null) { metin.Append(Duz(r.Text).Replace('\n', ' ')); bicim.Append(Isaret(r), Duz(r.Text).Length); }
                else if (x is LineBreak) { metin.Append('\n'); bicim.Append('0'); }
            }
        }
    }

    public string Text { get { var m = new StringBuilder(); Oku(m, new StringBuilder()); return m.ToString(); } }
    public string Bicim { get { var b = new StringBuilder(); Oku(new StringBuilder(), b); return b.ToString(); } }

    public TextPointer Yer(int i)
    {
        foreach (var p in Document.Blocks.OfType<Paragraph>())
        {
            foreach (var x in Uclar(p.Inlines))
            {
                int n = Uzunluk(x);
                if (x is Run && i <= n) return x.ContentStart.GetPositionAtOffset(i);
                if (x is LineBreak && i == 0) return x.ElementStart;
                i -= n;
            }
            if (i == 0) return p.ContentEnd;
            i--;
        }
        return Document.ContentEnd;
    }

    // Birden çok kod biriminden oluşan harfin (emoji) ortasına düşen yeri istenen uca taşır.
    TextPointer Uc(int i, LogicalDirection yon) { var t = Yer(i); return t.IsAtInsertionPosition ? t : t.GetInsertionPosition(yon); }

    int Sira(TextPointer t)
    {
        int i = 0;
        foreach (var p in Document.Blocks.OfType<Paragraph>())
        {
            foreach (var x in Uclar(p.Inlines))
            {
                if (t.CompareTo(x.ContentStart) <= 0) return i;
                if (x is Run && t.CompareTo(x.ContentEnd) <= 0) return i + x.ContentStart.GetOffsetToPosition(t);
                i += Uzunluk(x);
            }
            if (t.CompareTo(p.ElementEnd) < 0) return i;
            i++;
        }
        return Math.Max(0, i - 1);
    }

    public int CaretIndex { get { return Sira(CaretPosition); } set { CaretPosition = Yer(value); } }
    public int SelectionStart { get { return Sira(Selection.Start); } }
    public int SelectionLength { get { return Sira(Selection.End) - Sira(Selection.Start); } }
    public string SelectedText { get { return Text.Substring(SelectionStart, SelectionLength); } }
    public bool IlkSatirda { get { return CaretPosition.GetLineStartPosition(-1) == null; } }
    public bool SonSatirda { get { return CaretPosition.GetLineStartPosition(1) == null; } }

    // Harfin kutudaki yeri; görünmüyorsa ya da satır sonuysa boş.
    public Rect Harf(int i)
    {
        var a = Uc(i, LogicalDirection.Backward).GetCharacterRect(LogicalDirection.Forward);
        var b = Uc(i + 1, LogicalDirection.Forward).GetCharacterRect(LogicalDirection.Backward);
        return a.IsEmpty || b.IsEmpty || a.Top != b.Top || b.X < a.X ? Rect.Empty : new Rect(a.TopLeft, b.BottomRight);
    }

    // Noktanın üstündeki harf, yoksa -1.
    public int HarfNo(Point p)
    {
        var t = GetPositionFromPoint(p, false);
        if (t == null) return -1;
        int i = Sira(t);
        if (Harf(i).Contains(p)) return i;
        return i > 0 && Harf(i - 1).Contains(p) ? i - 1 : -1;
    }

    // Biten maddenin üstünü çizer; metnin biçimine karışmaz.
    bool cizili;
    public bool Cizili { set { cizili = value; CizgiCek(); } }
    void CizgiCek()
    {
        // Paragrafa değil biçeme yazılır: geri almaya girmez, yeni paragrafta da geçerlidir.
        var p = new Style(typeof(Paragraph));
        p.Setters.Add(new Setter(Block.MarginProperty, new Thickness(0)));
        if (cizili) p.Setters.Add(new Setter(Paragraph.TextDecorationsProperty, System.Windows.TextDecorations.Strikethrough));
        Document.Resources[typeof(Paragraph)] = p;
    }

    public bool Var(int bicim)
    {
        if (bicim == Kalin) return FontWeights.Bold.Equals(Selection.GetPropertyValue(TextElement.FontWeightProperty));
        if (bicim == Egik) return FontStyles.Italic.Equals(Selection.GetPropertyValue(TextElement.FontStyleProperty));
        if (bicim == Fosfor) return Selection.GetPropertyValue(TextElement.BackgroundProperty) is SolidColorBrush;
        var c = Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
        return c != null && c.Any(d => d.Location == TextDecorationLocation.Underline);
    }

    // Seçili yazıya, seçim yoksa bundan sonra yazılacaklara uygular.
    public void Degistir(int bicim)
    {
        bool ac = !Var(bicim);
        if (bicim == Kalin) Selection.ApplyPropertyValue(TextElement.FontWeightProperty, ac ? FontWeights.Bold : FontWeights.Normal);
        else if (bicim == Egik) Selection.ApplyPropertyValue(TextElement.FontStyleProperty, ac ? FontStyles.Italic : FontStyles.Normal);
        else if (bicim == Fosfor) Selection.ApplyPropertyValue(TextElement.BackgroundProperty, ac ? fosfor : null);
        else Selection.ApplyPropertyValue(Inline.TextDecorationsProperty, ac ? System.Windows.TextDecorations.Underline : new TextDecorationCollection());
    }

    public int MurekkepNo
    {
        get
        {
            var b = Selection.GetPropertyValue(TextElement.ForegroundProperty) as SolidColorBrush;
            return b == null ? -1 : Array.FindIndex(Murekkepler, m => ((SolidColorBrush)m).Color == b.Color);
        }
        set { Selection.ApplyPropertyValue(TextElement.ForegroundProperty, Murekkepler[value]); }
    }

    // Harfleri tek adımda geri alınabilecek biçimde siler; aradan çıkan sözcüğün iki yanındaki boşluktan biri de gider.
    public void Cikar(IEnumerable<int> harfler)
    {
        string metin = Text;
        var sil = new HashSet<int>(harfler.SelectMany(i =>
        {
            int bas = Sira(Uc(i, LogicalDirection.Backward));
            return Enumerable.Range(bas, Sira(Uc(i + 1, LogicalDirection.Forward)) - bas);
        }));
        foreach (int i in sil.ToList())
        {
            if (sil.Contains(i + 1) || i + 1 >= metin.Length || metin[i + 1] != ' ') continue;
            int a = i;
            while (sil.Contains(a - 1)) a--;
            if (a == 0 || metin[a - 1] == ' ' || metin[a - 1] == '\n') sil.Add(i + 1);
        }
        BeginChange();
        var sirali = sil.OrderByDescending(i => i).ToList();
        for (int k = 0; k < sirali.Count; )
        {
            int son = sirali[k] + 1, bas = sirali[k];
            while (++k < sirali.Count && sirali[k] == bas - 1) bas--;
            new TextRange(Yer(bas), Yer(son)).Text = "";
        }
        EndChange();
    }
}

// Sayfanın üstünde elde tutulan silgi. Sürtülen harfler hemen örtülür, el kalkınca metinden silinir.
public class Silgi : FrameworkElement
{
    class Kirinti { public Point P; public Vector V; public double Yas, Omur, Boy, Aci, Donus; public Brush Renk; }

    readonly Func<Point, Yazi> bul;
    readonly Func<Brush> kagit;
    readonly Brush cizgiler;
    readonly Dictionary<Yazi, HashSet<int>> silinen = new Dictionary<Yazi, HashSet<int>>();
    readonly List<Rect> ortu = new List<Rect>();
    readonly List<Kirinti> kirintilar = new List<Kirinti>();
    readonly Random r = new Random();
    static readonly Brush[] toz = { Firca(214, 120, 145), Firca(190, 100, 125), Firca(120, 105, 115) };
    static readonly Brush lastik = Firca(240, 138, 160), kilif = Firca(250, 250, 252), serit = Firca(74, 118, 214), golge = new SolidColorBrush(Color.FromArgb(50, 0, 0, 0));
    static readonly Pen kenar = new Pen(new SolidColorBrush(Color.FromArgb(90, 60, 40, 60)), 0.8);
    Point? yer;
    bool acik;
    Stopwatch saat;

    static Brush Firca(byte k, byte y, byte m) { var f = new SolidColorBrush(Color.FromRgb(k, y, m)); f.Freeze(); return f; }

    public event Action Degisti;

    public Silgi(Func<Point, Yazi> bul, Func<Brush> kagit, Brush cizgiler)
    {
        this.bul = bul;
        this.kagit = kagit;
        this.cizgiler = cizgiler;
        IsHitTestVisible = false;
        Cursor = Cursors.None;
    }

    public bool Acik
    {
        get { return acik; }
        set
        {
            acik = IsHitTestVisible = value;
            if (!value) { ReleaseMouseCapture(); yer = null; }
            InvalidateVisual();
            if (Degisti != null) Degisti();
        }
    }

    // Kutular değişiyor: yarım kalan silme eski sayfaya uygulanmaz.
    public void Vazgec()
    {
        silinen.Clear();
        ortu.Clear();
        ReleaseMouseCapture();
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        e.Handled = true;
        yer = e.GetPosition(this);
        CaptureMouse();
        Surt(yer.Value, yer.Value);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (IsMouseCaptured) Surt(yer ?? p, p);
        yer = p;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; ReleaseMouseCapture(); }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { e.Handled = true; Acik = false; }
    protected override void OnMouseLeave(MouseEventArgs e) { if (!IsMouseCaptured) { yer = null; InvalidateVisual(); } }
    protected override void OnLostMouseCapture(MouseEventArgs e) { Uygula(); }

    // El kalktı: örtülen harfleri metinden çıkarır.
    public void Uygula()
    {
        var is_ = silinen.ToList();
        silinen.Clear();
        ortu.Clear();
        foreach (var k in is_) k.Key.Cikar(k.Value);
        InvalidateVisual();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        e.Handled = true;
        var k = IsMouseCaptured ? null : bul(e.GetPosition(this));
        if (k != null) k.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent });
    }

    // Fare hızlı gidince harf atlanmasın diye aradaki yol küçük adımlarla taranır.
    public void Surt(Point a, Point b)
    {
        int adim = Math.Max(1, (int)Math.Ceiling((b - a).Length / 4));
        for (int i = 1; i <= adim; i++)
            foreach (double x in new[] { -5.0, 0, 5 })
            {
                var p = a + (b - a) * i / adim + new Vector(x, 0);
                var k = bul(p);
                int no = k == null ? -1 : k.HarfNo(TranslatePoint(p, k));
                if (no < 0) continue;
                HashSet<int> h;
                if (!silinen.TryGetValue(k, out h)) silinen[k] = h = new HashSet<int>();
                if (!h.Add(no)) continue;
                var yeri = k.TransformToVisual(this).TransformBounds(k.Harf(no));
                ortu.Add(yeri);
                if (SystemParameters.ClientAreaAnimation && k.Text[no] != ' ') Dok(yeri);
            }
        InvalidateVisual();
    }

    void Dok(Rect h)
    {
        for (int i = 0; i < 3 && kirintilar.Count < 150; i++)
            kirintilar.Add(new Kirinti
            {
                P = new Point(h.X + r.NextDouble() * h.Width, h.Y + h.Height * (0.45 + r.NextDouble() * 0.4)),
                V = new Vector(r.NextDouble() * 70 - 35, -30 - r.NextDouble() * 40), Omur = 0.6 + r.NextDouble() * 0.6,
                Boy = 2 + r.NextDouble() * 2.6, Aci = r.NextDouble() * 180, Donus = r.NextDouble() * 500 - 250, Renk = toz[r.Next(toz.Length)]
            });
        if (saat != null) return;
        saat = Stopwatch.StartNew();
        CompositionTarget.Rendering += Dus;
    }

    void Dus(object s, EventArgs e)
    {
        double sn = Math.Min(0.05, saat.Elapsed.TotalSeconds);
        if (sn < 0.001) return;
        saat.Restart();
        foreach (var k in kirintilar) { k.Yas += sn; k.V += new Vector(0, 420 * sn); k.P += k.V * sn; k.Aci += k.Donus * sn; }
        kirintilar.RemoveAll(k => k.Yas >= k.Omur);
        if (kirintilar.Count == 0) { CompositionTarget.Rendering -= Dus; saat = null; }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        foreach (var o in ortu) { dc.DrawRectangle(kagit(), null, o); dc.DrawRectangle(cizgiler, null, o); }
        dc.Pop();
        foreach (var k in kirintilar)
        {
            dc.PushOpacity(Math.Min(1, 2.5 * (1 - k.Yas / k.Omur)));
            dc.PushTransform(new TranslateTransform(k.P.X, k.P.Y));
            dc.PushTransform(new RotateTransform(k.Aci));
            dc.DrawRoundedRectangle(k.Renk, null, new Rect(-k.Boy, -k.Boy * 0.35, 2 * k.Boy, 0.7 * k.Boy), 1, 1);
            dc.Pop(); dc.Pop(); dc.Pop();
        }
        if (yer == null) return;
        // Lastik ucu farenin altındadır; basılı değilken silgi kağıttan biraz yukarıda durur.
        double kalk = IsMouseCaptured ? 0 : 3;
        dc.PushTransform(new TranslateTransform(yer.Value.X, yer.Value.Y - kalk));
        dc.PushTransform(new RotateTransform(-32));
        dc.DrawRoundedRectangle(golge, null, new Rect(-9 - kalk, -7 + kalk, 48, 19), 5, 5);
        dc.DrawRoundedRectangle(lastik, kenar, new Rect(-9, -9, 30, 18), 5, 5);
        dc.DrawRoundedRectangle(kilif, kenar, new Rect(8, -9.5, 31, 19), 2.5, 2.5);
        dc.DrawRectangle(serit, null, new Rect(14, -9.1, 6, 18.2));
        dc.DrawRectangle(serit, null, new Rect(23, -9.1, 2.5, 18.2));
        dc.Pop(); dc.Pop();
    }
}
