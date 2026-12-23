using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media.Imaging;

// Her sayfası tek resim olan en yalın PDF. Ek kütüphane gerekmez.
public static class Pdf
{
    // Resimlerin 96 dpi ölçüsü sayfa boyunu verir; PDF birimi 1/72 inçtir.
    public static void Yaz(Stream s, IList<BitmapSource> sayfalar)
    {
        var yer = new List<long>();
        var bas = s.Position;
        System.Action<string> yaz = m => { var b = Encoding.ASCII.GetBytes(m); s.Write(b, 0, b.Length); };
        System.Action<string> nesne = m => { yer.Add(s.Position - bas); yaz(yer.Count + " 0 obj\n" + m); };
        yaz("%PDF-1.4\n");
        nesne("<</Type/Catalog/Pages 2 0 R>>\nendobj\n");
        nesne("<</Type/Pages/Count " + sayfalar.Count + "/Kids[" + string.Join(" ", sayfalar.Select((x, i) => 3 + i * 3 + " 0 R")) + "]>>\nendobj\n");
        for (int i = 0; i < sayfalar.Count; i++)
        {
            var r = sayfalar[i];
            int no = 3 + i * 3;
            string en = Sayi(r.Width * 0.75), boy = Sayi(r.Height * 0.75), ciz = "q " + en + " 0 0 " + boy + " 0 0 cm /R Do Q";
            nesne("<</Type/Page/Parent 2 0 R/MediaBox[0 0 " + en + " " + boy + "]/Resources<</XObject<</R " + (no + 2) + " 0 R>>>>/Contents " + (no + 1) + " 0 R>>\nendobj\n");
            nesne("<</Length " + ciz.Length + ">>\nstream\n" + ciz + "\nendstream\nendobj\n");
            var m = new MemoryStream();
            var jpg = new JpegBitmapEncoder { QualityLevel = 92 };
            jpg.Frames.Add(BitmapFrame.Create(r));
            jpg.Save(m);
            nesne("<</Type/XObject/Subtype/Image/Width " + r.PixelWidth + "/Height " + r.PixelHeight +
                "/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter/DCTDecode/Length " + m.Length + ">>\nstream\n");
            m.WriteTo(s);
            yaz("\nendstream\nendobj\n");
        }
        long tablo = s.Position - bas;
        yaz("xref\n0 " + (yer.Count + 1) + "\n0000000000 65535 f \n" + string.Concat(yer.Select(y => y.ToString("D10") + " 00000 n \n")));
        yaz("trailer\n<</Size " + (yer.Count + 1) + "/Root 1 0 R>>\nstartxref\n" + tablo + "\n%%EOF\n");
    }

    static string Sayi(double d) { return d.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }
}
