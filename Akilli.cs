using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

// "=" ile biten satırın sonucu. Yer: metinde "=" işaretinden sonraki harfin sırası.
public class Sonuc { public int Yer; public string Yazi; }

// Satırda hesap: 1.250 bin iki yüz elli, 1,5 bir buçuktur. Yalnızca "=" ile biten satıra bakar.
public static class Hesap
{
    // Yazıya, saate ya da telefona yapışık sayıdan başlamaz; satır başındaki "- " madde işaretidir, eksi değildir.
    static readonly Regex desen = new Regex(@"(?<![\w.,/:\-])(?:-(?=[\d(]))?[\d(][\d \t\u00A0.,+\-−*/xX×÷()]{0,200}=(?=[ \t]*(?:\n|$))");
    // Hesabın önünde işlem kalmışsa ("100 TL + 50 + 25 =") sonuç eksik olurdu. Yazıdan sonraki tire ayraç da olabilir, yalnızca sayı varsa işlemdir.
    static readonly Regex yarim = new Regex(@"(?:\d.*[-−]|\S.*(?:[+*/×÷%]|(?<!\p{L})[xX]))[ \t]*$");
    static readonly Regex siraNo = new Regex(@"^[ \t]*\d+[.)][ \t]+(?=[\d(-])");
    static readonly Regex parca = new Regex(@"\G[ \t\u00A0]*(?:(?<s>(?!0\d|0\.\d{3})(?:\d{1,3}(?:\.\d{3})+(?:,\d+)?|\d+(?:,\d+|\.\d{1,2})?)(?![\d.,]))|(?<i>[+\-−*/xX×÷()]))[ \t\u00A0]*");
    static readonly CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");

    public static List<Sonuc> Bul(string metin)
    {
        var bulunan = new List<Sonuc>();
        int bas = 0;
        foreach (string s in metin.Split('\n'))
        {
            int sira = siraNo.Match(s).Length;
            var m = s.IndexOf('=') < 0 ? Match.Empty : desen.Match(s, sira);
            decimal? r = m.Success && !yarim.IsMatch(s.Substring(sira, m.Index - sira) + (m.Value[0] == '-' ? "-" : "")) ? Coz(m.Value.TrimEnd('=')) : null;
            if (r != null) bulunan.Add(new Sonuc { Yer = bas + m.Index + m.Length, Yazi = Math.Round(r.Value, 4).ToString("#,0.####", tr) });
            bas += s.Length + 1;
        }
        return bulunan;
    }

    // İşlem yoksa ya da yazım bozuksa null: yanlış sonuç göstermektense hiç göstermez.
    static decimal? Coz(string s)
    {
        var p = new List<string>();
        int i = 0;
        for (Match m; i < s.Length && (m = parca.Match(s, i)).Success; i += m.Length)
        {
            string sayi = m.Groups["s"].Value;
            // Noktadan sonra üç hane binliktir, bir iki hane kuruştur.
            if (sayi != "") sayi = Regex.IsMatch(sayi, @"\.\d{1,2}$") ? sayi : sayi.Replace(".", "").Replace(',', '.');
            p.Add(sayi != "" ? sayi : m.Groups["i"].Value);
        }
        if (i < s.Length || p.Count(x => char.IsDigit(x[0])) < 2) return null;
        try
        {
            int yer = 0;
            decimal r = Toplam(p, ref yer);
            return yer == p.Count ? r : (decimal?)null;
        }
        catch (FormatException) { return null; }
        catch (ArithmeticException) { return null; }
    }

    static string Bak(List<string> p, int i) { return i < p.Count ? p[i] : ""; }

    static decimal Toplam(List<string> p, ref int i)
    {
        decimal r = Carpim(p, ref i);
        for (string o; (o = Bak(p, i)) == "+" || o == "-" || o == "−"; )
        {
            i++;
            decimal b = Carpim(p, ref i);
            r = o == "+" ? r + b : r - b;
        }
        return r;
    }

    static decimal Carpim(List<string> p, ref int i)
    {
        decimal r = Deger(p, ref i);
        for (string o; (o = Bak(p, i)) != "" && "*xX×/÷".Contains(o); )
        {
            i++;
            decimal b = Deger(p, ref i);
            r = o == "/" || o == "÷" ? r / b : r * b;
        }
        return r;
    }

    static decimal Deger(List<string> p, ref int i)
    {
        string s = Bak(p, i++);
        if (s == "-" || s == "−") return -Deger(p, ref i);
        if (s != "(") return decimal.Parse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        decimal r = Toplam(p, ref i);
        if (Bak(p, i++) != ")") throw new FormatException();
        return r;
    }
}

// Metinde yakalanan tarih. Bas/Boy: işaretlenecek yer; bir tarih iki parça olabilir ("yarın ... 15:30").
public class TarihIzi { public int Bas, Boy; public DateTime An; public bool Goreli; }

// Yazıdaki Türkçe tarih ve saatleri bulur. Geçmişte kalan ya da emin olunamayan işaretlenmez.
public static class Tarih
{
    static readonly string[] gunler = { "pazartesi", "sali", "carsamba", "persembe", "cuma", "cumartesi", "pazar" };
    static readonly string[] aylar = { "ocak", "subat", "mart", "nisan", "mayis", "haziran", "temmuz", "agustos", "eylul", "ekim", "kasim", "aralik" };
    static readonly string[] sayilar = { "yarim", "bir", "iki", "uc", "dort", "bes", "alti", "yedi", "sekiz", "dokuz", "on" };
    const string Ek = @"(?:'?(?:[dt][ae]n?|y?[ae]|n[ae]))?";
    const string GunAdi = @"(?<hg>pazartesi|sali|carsamba|persembe|cumartesi|cuma|pazar)(?:'?y?[ae]|[ \t]+gunu(?:n[ae])?)?";

    const string Haftanin = @"(?:pazartesi|sali|carsamba|persembe|cumartesi|cuma|pazar)(?:[ \t]+gunu)?";

    // Metin önce Sade ile düzleştirilir; desenler o yüzden Türkçe harfsizdir.
    static readonly Regex gun = new Regex(@"(?<!\w|\d[.,/:\-])(?:" +
        // Tarihin yanındaki gün adı ayrı bir tarih değildir: "Salı, 5 Ocak", "5 Ocak Salı".
        "(?:" + Haftanin + @",?[ \t]+)?(?:(?<g>\d{1,2})[ \t]+(?<a>ocak|subat|mart|nisan|mayis|haziran|temmuz|agustos|eylul|ekim|kasim|aralik)(?:[ \t]+(?<y>\d{4}))?" +
        @"|(?<g>\d{1,2})(?<n>[./])(?<a>\d{1,2})\k<n>(?<y>\d{4}))(?:,?[ \t]+" + Haftanin + @"(?!\w))?" + Ek + "|" +
        @"(?<sonra>\d{1,3}|yarim|bir|iki|uc|dort|bes|alti|yedi|sekiz|dokuz|on)[ \t]+(?<birim>dakika|dk|saat|gun|hafta|ay)[ \t]+sonra(?:ya|si|sina)?" +
        @"|(?<hafta>haftaya|(?:gelecek|onumuzdeki)[ \t]+hafta)(?:[ \t]+" + GunAdi + ")?" +
        @"|(?:(?:bu|gelecek|onumuzdeki)[ \t]+)?" + GunAdi +
        @"|(?<bugun>bugun)|(?<yarin>yarin)" + Ek + @"|(?<obur>obur[ \t]*gun)" + Ek +
        @"|(?:bu[ \t]+|(?<gelecekay>gelecek|onumuzdeki)[ \t]+)?ayin[ \t]+(?<ayin>\d{1,2})(?:'?s?[iu]?n?(?:[dt][ae]|[ae])?)?" +
        @")(?!\w|'\w|[./]\d)");

    static readonly Regex saat = new Regex(@"(?<![\w.,:/'-])(?:" +
        @"(?:(?<dilim>sabah|ogleden[ \t]+sonra|ogle|aksam|gece)[a-z]{0,3}[ \t]+)?(?<onek>saat[ \t]+)?(?<s>\d{1,2})(?:(?<iki>:)(?<d>\d{2})|\.(?<d>\d{2})|[ \t]+(?<bucuk>bucuk))?(?<ek>'?[dt][ae]|'y?[ae])?(?![ \t]*(?:tl|lira|kg|gr|km|cm|m|₺|\$|€|%)(?!\w))" +
        @"|(?<yalniz>sabah|ogleden[ \t]+sonra|oglen|ogle|aksam|gece)(?:[iy]?[ae]?)?)(?![\w'/:]|[.,]\d)");

    // Harf sayısı değişmez; bulunan yerler asıl metinde de geçerlidir.
    static string Sade(string s)
    {
        var c = s.ToLower(CultureInfo.GetCultureInfo("tr-TR")).ToCharArray();
        for (int i = 0; i < c.Length; i++)
        {
            int n = "ışçğöüâîû’".IndexOf(c[i]);
            // \d başka yazıların rakamlarını da tanır, int.Parse tanımaz.
            if (c[i] > 127 && char.IsDigit(c[i])) c[i] = '?';
            if (n >= 0) c[i] = "iscgouaiu'"[n];
        }
        return new string(c);
    }

    public static List<TarihIzi> Bul(string metin, DateTime simdi)
    {
        var bulunan = new List<TarihIzi>();
        int bas = 0;
        foreach (string s in Sade(metin).Split('\n'))
        {
            var gunleri = gun.Matches(s).Cast<Match>().ToList();
            var saatleri = saat.Matches(s).Cast<Match>().Where(z => !gunleri.Any(g => z.Index < g.Index + g.Length && g.Index < z.Index + z.Length)).ToList();
            for (int i = 0; i < gunleri.Count; i++)
            {
                var g = gunleri[i];
                int son = i + 1 < gunleri.Count ? gunleri[i + 1].Index : s.Length;
                var uygun = saatleri.Select(z => new { z, t = Saat(z, true) }).Where(x => x.t != null).ToList();
                // Saat günden sonra aranır; ilk günün önünde de olabilir ("saat 15:30, cuma").
                var x1 = uygun.FirstOrDefault(x => x.z.Index > g.Index && x.z.Index < son) ?? (i == 0 ? uygun.LastOrDefault(x => x.z.Index < g.Index) : null);
                bool goreli;
                var an = An(g, x1 == null ? (TimeSpan?)null : x1.t, simdi, out goreli);
                if (an == null || an <= simdi) continue;
                bulunan.Add(new TarihIzi { Bas = bas + g.Index, Boy = g.Length, An = an.Value, Goreli = goreli });
                if (x1 != null && !g.Groups["birim"].Value.StartsWith("d") && g.Groups["birim"].Value != "saat")
                    bulunan.Add(new TarihIzi { Bas = bas + x1.z.Index, Boy = x1.z.Length, An = an.Value, Goreli = goreli });
            }
            if (gunleri.Count == 0)
            {
                var z = saatleri.FirstOrDefault(x => Saat(x, false) != null);
                if (z != null)
                {
                    var an = simdi.Date + Saat(z, false).Value;
                    bulunan.Add(new TarihIzi { Bas = bas + z.Index, Boy = z.Length, An = an > simdi ? an : an.AddDays(1), Goreli = true });
                }
            }
            bas += s.Length + 1;
        }
        return bulunan;
    }

    // Yanında gün yoksa yalnızca açıkça saat olan yazı sayılır (15:30, saat 5, akşam 8).
    static TimeSpan? Saat(Match m, bool gunlu)
    {
        string dilim = m.Groups["dilim"].Value, yalniz = m.Groups["yalniz"].Value;
        if (yalniz != "")
            return !gunlu ? (TimeSpan?)null : TimeSpan.FromHours(yalniz == "sabah" ? 9 : yalniz == "aksam" ? 19 : yalniz == "gece" ? 21 : yalniz.EndsWith("sonra") ? 14 : 12);
        int s = int.Parse(m.Groups["s"].Value), d = m.Groups["d"].Success ? int.Parse(m.Groups["d"].Value) : m.Groups["bucuk"].Success ? 30 : 0;
        bool acik = m.Groups["iki"].Success || m.Groups["onek"].Success || dilim != "";
        if (s > 23 || d > 59 || !acik && !(gunlu && (m.Groups["d"].Success || m.Groups["ek"].Success))) return null;
        // "akşam 8" 20:00, "saat 3" 15:00 sayılır; dakikası yazılmış saat olduğu gibi alınır.
        if (dilim == "gece" && s == 12) s = gunlu ? 24 : 0; // "yarın gece 12" yarının bitişidir
        else if (s < 12 && (dilim == "aksam" || dilim.StartsWith("ogle") && s < 7 || dilim == "gece" && s > 6 || dilim == "" && s > 0 && s < 7 && !m.Groups["d"].Success)) s += 12;
        return new TimeSpan(s, d, 0);
    }

    static DateTime? An(Match m, TimeSpan? t, DateTime simdi, out bool goreli)
    {
        goreli = true;
        Func<string, string> al = ad => m.Groups[ad].Value;
        var bugun = simdi.Date;
        var saati = t ?? TimeSpan.FromHours(9);
        try
        {
            if (al("sonra") != "")
            {
                double n;
                if (!double.TryParse(al("sonra"), out n)) n = Array.IndexOf(sayilar, al("sonra"));
                bool yarim = al("sonra") == "yarim";
                if (yarim) n = 0.5;
                // Kayıt dakikaya kadardır; "5 dakika sonra" erken çalmasın diye saniye atılmaz, yukarı yuvarlanır.
                var dk = simdi.AddSeconds(59);
                dk = dk.Date.AddHours(dk.Hour).AddMinutes(dk.Minute);
                switch (al("birim"))
                {
                    case "saat": return dk.AddHours(n);
                    case "dk": case "dakika": return dk.AddMinutes(n);
                }
                if (yarim) return null;
                return (al("birim") == "gun" ? bugun.AddDays(n) : al("birim") == "hafta" ? bugun.AddDays(7 * n) : bugun.AddMonths((int)n)) + saati;
            }
            // Saat yazılmadan "bugün" denmişse kurulacak an belli değildir.
            if (al("bugun") != "") return t == null ? (DateTime?)null : bugun + saati;
            if (al("yarin") != "") return bugun.AddDays(1) + saati;
            if (al("obur") != "") return bugun.AddDays(2) + saati;
            int hg = Array.IndexOf(gunler, al("hg")), buHg = ((int)simdi.DayOfWeek + 6) % 7;
            if (al("hafta") != "") return bugun.AddDays(7 + (hg < 0 ? 0 : hg - buHg)) + saati;
            if (hg >= 0)
            {
                var an = bugun.AddDays((hg - buHg + 7) % 7) + saati;
                return an > simdi ? an : an.AddDays(7);
            }
            if (al("ayin") != "")
            {
                var ay = bugun.AddDays(1 - bugun.Day).AddMonths(al("gelecekay") != "" ? 1 : 0);
                int g = int.Parse(al("ayin"));
                var an = new DateTime(ay.Year, ay.Month, g) + saati;
                if (an > simdi) return an;
                ay = ay.AddMonths(1);
                return new DateTime(ay.Year, ay.Month, g) + saati;
            }
            goreli = al("y") == "";
            int ayNo = Array.IndexOf(aylar, al("a")) + 1;
            if (ayNo == 0) ayNo = int.Parse(al("a"));
            var tarih = new DateTime(goreli ? bugun.Year : int.Parse(al("y")), ayNo, int.Parse(al("g"))) + saati;
            if (tarih.Date == bugun && t == null) return null;
            return goreli && tarih <= simdi ? tarih.AddYears(1) : tarih;
        }
        // 31 Şubat gibi olmayan gün.
        catch (ArgumentOutOfRangeException) { return null; }
    }
}
