using System;
using System.IO;
using System.Media;

// Kağıt sesleri. Hazır kayıt kullanılmaz, dalga burada üretilir. Kapalı gelir.
public static class Ses
{
    public enum Tur { Cevir, Yirt, Kapak }

    public static bool Acik;
    const int Hiz = 22050;
    static readonly SoundPlayer[] calan = new SoundPlayer[3];

    public static void Cal(Tur t)
    {
        if (!Acik) return;
        // Ses aygıtı yoksa sessiz kalır.
        try
        {
            var c = calan[(int)t] ?? (calan[(int)t] = new SoundPlayer(new MemoryStream(Dalga(t))));
            c.Stream.Position = 0;
            c.Play();
        }
        catch (InvalidOperationException) { }
    }

    // 16 bit, tek kanal WAV.
    public static byte[] Dalga(Tur t)
    {
        double sure = t == Tur.Cevir ? 0.42 : t == Tur.Yirt ? 0.55 : 0.3, alcak = 0, dip = 0, citirti = 0;
        int n = (int)(sure * Hiz);
        var r = new Random(7);
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + n * 2); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Hiz); w.Write(Hiz * 2); w.Write((short)2); w.Write((short)16);
        w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(n * 2);
        for (int i = 0; i < n; i++)
        {
            double x = (double)i / n, gurultu = r.NextDouble() * 2 - 1, s;
            // Hışırtı: iki süzgecin farkı orta tizleri bırakır; süzgeç hareketle açılıp kapanır.
            double ac = t == Tur.Cevir ? 0.12 + 0.4 * Math.Sin(Math.PI * x) : t == Tur.Yirt ? 0.65 : 0.1;
            alcak += ac * (gurultu - alcak);
            dip += 0.04 * (alcak - dip);
            s = alcak - dip;
            if (t == Tur.Cevir) s *= 0.4 * Math.Pow(Math.Sin(Math.PI * Math.Pow(x, 0.7)), 2);
            else if (t == Tur.Yirt)
            {
                // Lifler tek tek kopar.
                if (r.NextDouble() < 0.012) citirti = 0.4 + 0.6 * r.NextDouble();
                citirti *= 0.985;
                s *= 0.34 * (0.25 + citirti) * Math.Min(1, x * 12) * Math.Pow(1 - x, 0.6);
            }
            else s = (0.32 * Math.Sin(2 * Math.PI * (95 - 40 * x) * i / Hiz) + 0.8 * s) * Math.Exp(-14 * x) * Math.Min(1, x * 60);
            w.Write((short)(Math.Max(-1, Math.Min(1, s)) * short.MaxValue));
        }
        return m.ToArray();
    }
}
