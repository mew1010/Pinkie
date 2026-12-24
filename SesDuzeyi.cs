using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Çalan programın Windows ses karıştırıcısındaki sesi. Program orada bulunamazsa bütün bilgisayarın sesi.
public class SesDuzeyi
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Numaralayici { }

    // Kullanılmayan yöntemler yalnız sırayı tutmak için yazılıdır.
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface INumaralayici { void A1(); IAygit OlaganAygit(int yon, int gorev); }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAygit { [return: MarshalAs(UnmanagedType.IUnknown)] object Ac(ref Guid tur, int baglam, IntPtr bos); }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IYonetici { void A1(); void A2(); IOturumlar Oturumlar(); }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOturumlar { int Sayi(); [return: MarshalAs(UnmanagedType.IUnknown)] object Al(int no); }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOturum { void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9(); void A10(); void A11(); uint Surec(); }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IProgramSesi { void Yaz(float duzey, ref Guid kim); float Oku(); void SessizYaz([MarshalAs(UnmanagedType.Bool)] bool sessiz, ref Guid kim); [return: MarshalAs(UnmanagedType.Bool)] bool SessizOku(); }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAnaSes { void A1(); void A2(); void A3(); void A4(); void Yaz(float duzey, ref Guid kim); void A6(); float Oku(); void A8(); void A9(); void A10(); void A11(); void SessizYaz([MarshalAs(UnmanagedType.Bool)] bool sessiz, ref Guid kim); [return: MarshalAs(UnmanagedType.Bool)] bool SessizOku(); }

    readonly List<IProgramSesi> program = new List<IProgramSesi>(); // tarayıcının birden çok süreci olabilir
    IAnaSes ana;
    Guid kim;

    public bool Programin { get { return program.Count > 0; } }
    public double Duzey { get { return Programin ? program[0].Oku() : ana.Oku(); } }
    public bool Sessiz { get { return Programin ? program[0].SessizOku() : ana.SessizOku(); } }

    public void Yaz(double duzey, bool sessiz)
    {
        float d = (float)Math.Max(0, Math.Min(1, duzey));
        foreach (var p in program) { p.Yaz(d, ref kim); p.SessizYaz(sessiz, ref kim); }
        if (!Programin) { ana.Yaz(d, ref kim); ana.SessizYaz(sessiz, ref kim); }
    }

    // uygulama: Windows'un verdiği ad; "Spotify.exe", "SpotifyAB.SpotifyMusic_…!Spotify", "MSEdge" gibi. Ses aygıtı yoksa hata verir.
    public static SesDuzeyi Bul(string uygulama)
    {
        var s = new SesDuzeyi();
        var aygit = ((INumaralayici)new Numaralayici()).OlaganAygit(0, 1);
        Guid tur = typeof(IYonetici).GUID;
        var oturumlar = ((IYonetici)aygit.Ac(ref tur, 23, IntPtr.Zero)).Oturumlar();
        for (int i = 0, n = oturumlar.Sayi(); i < n; i++)
        {
            try
            {
                var o = oturumlar.Al(i);
                using (var p = Process.GetProcessById((int)((IOturum)o).Surec()))
                    if (AyniProgram(uygulama, p.ProcessName)) s.program.Add((IProgramSesi)o);
            }
            catch (Exception) { } // Süreç o an kapandı.
        }
        tur = typeof(IAnaSes).GUID;
        s.ana = (IAnaSes)aygit.Ac(ref tur, 23, IntPtr.Zero);
        return s;
    }

    public static bool AyniProgram(string uygulama, string surec)
    {
        return !string.IsNullOrEmpty(uygulama) && surec.Length > 2 && uygulama.IndexOf(surec, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
