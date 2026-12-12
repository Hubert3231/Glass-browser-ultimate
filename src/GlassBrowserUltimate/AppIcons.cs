using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GlassBrowserUltimate;

/// <summary>Ikona aplikacji w innych kolorach – ta sama grafika, przekolorowana (zmiana odcienia).</summary>
internal static class AppIcons
{
    // Hue: docelowy odcień (0–360); -2 = czarno-biała; -1 = oryginał
    public static readonly (string Id, string Name, double Hue)[] All =
    {
        ("default", "Domyślna", -1),
        ("blue", "Niebieska", 215),
        ("teal", "Turkusowa", 178),
        ("green", "Zielona", 140),
        ("yellow", "Żółta", 48),
        ("orange", "Pomarańczowa", 28),
        ("red", "Czerwona", 355),
        ("pink", "Różowa", 325),
        ("purple", "Fioletowa", 268),
        ("mono", "Czarno-biała", -2),
    };

    /// <summary>Oryginalne logo (ustawiane przy starcie okna).</summary>
    public static BitmapSource? Source;

    /// <summary>Wczytuje logo prosto z zasobów programu (niezależnie od elementu w oknie).</summary>
    public static BitmapSource? LoadSource()
    {
        try
        {
            var info = Application.GetResourceStream(new Uri("pack://application:,,,/logo.png"));
            if (info == null) return null;
            var dec = BitmapDecoder.Create(info.Stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var fr = dec.Frames[0];
            fr.Freeze();
            return fr;
        }
        catch { return null; }
    }

    private static readonly Dictionary<string, BitmapSource> Cache = new();
    private static readonly Dictionary<string, string> Previews = new();

    /// <summary>Przekolorowana ikona; null dla domyślnej.</summary>
    public static BitmapSource? Render(string id)
    {
        if (id == "default" || Source == null) return null;
        if (Cache.TryGetValue(id, out var cached)) return cached;
        var v = All.FirstOrDefault(x => x.Id == id);
        if (v.Id == null) return null;
        try
        {
            BitmapSource src = Source;
            if (src.PixelWidth > 256)
            {
                var k = 256.0 / src.PixelWidth;
                src = new TransformedBitmap(src, new ScaleTransform(k, k));
            }
            var conv = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            int w = conv.PixelWidth, h = conv.PixelHeight, stride = w * 4;
            var px = new byte[h * stride];
            conv.CopyPixels(px, stride, 0);

            // dominujący odcień oryginału
            double sx = 0, sy = 0, weight = 0;
            var opaque = 0;
            for (var i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] < 40) continue;
                opaque++;
                var (hh, ss, ll) = ToHsl(px[i + 2], px[i + 1], px[i]);
                var wgt = ss * (1 - Math.Abs(2 * ll - 1));
                if (ss < 0.25 || wgt < 0.08) continue;
                var rad = hh * Math.PI / 180;
                sx += Math.Cos(rad) * wgt; sy += Math.Sin(rad) * wgt; weight += wgt;
            }
            var baseHue = weight > 1 ? (Math.Atan2(sy, sx) * 180 / Math.PI + 360) % 360 : 0;
            var colorize = weight < Math.Max(1, opaque * 0.03);
            var delta = v.Hue >= 0 ? v.Hue - baseHue : 0;

            for (var i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] == 0) continue;
                var (hh, ss, ll) = ToHsl(px[i + 2], px[i + 1], px[i]);
                if (v.Hue == -2) ss = 0;
                else if (colorize) { hh = v.Hue; ss = Math.Max(ss, 0.8 * (1 - Math.Abs(2 * ll - 1))); }
                else if (ss > 0.06) hh = (hh + delta + 720) % 360;
                FromHsl(hh, ss, ll, out var r, out var g, out var b);
                px[i + 2] = r; px[i + 1] = g; px[i] = b;
            }
            var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, stride);
            bmp.Freeze();
            Cache[id] = bmp;
            return bmp;
        }
        catch { return null; }
    }

    /// <summary>Mały podgląd (PNG jako data URI) do strony ustawień.</summary>
    public static string Preview(string id)
    {
        if (Previews.TryGetValue(id, out var cached)) return cached;
        var bmp = id == "default" ? Source : Render(id);
        if (bmp == null) return "";
        try
        {
            var k = 72.0 / Math.Max(bmp.PixelWidth, 1);
            BitmapSource small = k < 1 ? new TransformedBitmap(bmp, new ScaleTransform(k, k)) : bmp;
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(small));
            using var ms = new MemoryStream();
            enc.Save(ms);
            var uri = "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
            Previews[id] = uri;
            return uri;
        }
        catch { return ""; }
    }

    private static (double H, double S, double L) ToHsl(byte r8, byte g8, byte b8)
    {
        double r = r8 / 255.0, g = g8 / 255.0, b = b8 / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        double h = 0, s = 0, l = (max + min) / 2;
        var d = max - min;
        if (d > 1e-9)
        {
            s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
            if (max == r) h = (g - b) / d + (g < b ? 6 : 0);
            else if (max == g) h = (b - r) / d + 2;
            else h = (r - g) / d + 4;
            h *= 60;
        }
        return (h, s, l);
    }

    private static void FromHsl(double h, double s, double l, out byte r, out byte g, out byte b)
    {
        double rr, gg, bb;
        if (s < 1e-9) rr = gg = bb = l;
        else
        {
            var q = l < 0.5 ? l * (1 + s) : l + s - l * s;
            var p = 2 * l - q;
            double F(double t)
            {
                if (t < 0) t += 1;
                if (t > 1) t -= 1;
                if (t < 1.0 / 6) return p + (q - p) * 6 * t;
                if (t < 0.5) return q;
                if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
                return p;
            }
            var hk = h / 360.0;
            rr = F(hk + 1.0 / 3); gg = F(hk); bb = F(hk - 1.0 / 3);
        }
        r = (byte)Math.Clamp((int)Math.Round(rr * 255), 0, 255);
        g = (byte)Math.Clamp((int)Math.Round(gg * 255), 0, 255);
        b = (byte)Math.Clamp((int)Math.Round(bb * 255), 0, 255);
    }
}
