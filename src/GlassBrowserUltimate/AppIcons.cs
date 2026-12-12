using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GlassBrowserUltimate;

/// <summary>Warianty ikony aplikacji (okno i pasek zadań) rysowane w locie.</summary>
internal static class AppIcons
{
    public static readonly (string Id, string Name, string C1, string C2, string Ink)[] All =
    {
        ("default", "Szkło (domyślna)", "#4F8CFF", "#7A5CFF", "#FFFFFF"),
        ("ocean", "Ocean", "#2F6BFF", "#1EC8E6", "#FFFFFF"),
        ("aurora", "Zorza", "#1FC98A", "#2A7FDB", "#FFFFFF"),
        ("sunset", "Zachód słońca", "#FF8A4C", "#E8449A", "#FFFFFF"),
        ("violet", "Fiolet", "#8E5BFF", "#3D3FD6", "#FFFFFF"),
        ("night", "Noc", "#2B3044", "#0E1018", "#9DB8FF"),
        ("snow", "Śnieg", "#FFFFFF", "#C9D6EA", "#5C78A8"),
    };

    private static Color Col(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    /// <summary>Zwraca null dla ikony domyślnej (wtedy zostaje oryginalna).</summary>
    public static ImageSource? Render(string id, int size = 256)
    {
        if (id == "default") return null;
        var v = All.FirstOrDefault(x => x.Id == id);
        if (v.Id == null) return null;
        var ink = Col(v.Ink);
        SolidColorBrush Ink(byte a) => new(Color.FromArgb(a, ink.R, ink.G, ink.B));

        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var rad = size * 0.22;
            dc.DrawRoundedRectangle(new LinearGradientBrush(Col(v.C1), Col(v.C2), 55), null, new Rect(0, 0, size, size), rad, rad);
            var c = new Point(size / 2.0, size / 2.0);
            var bubble = new RadialGradientBrush(Color.FromArgb(120, ink.R, ink.G, ink.B), Color.FromArgb(18, ink.R, ink.G, ink.B))
            { GradientOrigin = new Point(0.35, 0.3), Center = new Point(0.5, 0.5) };
            dc.DrawEllipse(bubble, new Pen(Ink(230), size * 0.035), c, size * 0.29, size * 0.29);
            dc.DrawEllipse(Ink(150), null, new Point(c.X - size * 0.10, c.Y - size * 0.11), size * 0.075, size * 0.045);
            dc.DrawEllipse(null, new Pen(Ink(170), size * 0.02), new Point(c.X + size * 0.26, c.Y - size * 0.24), size * 0.07, size * 0.07);
        }
        var bmp = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        bmp.Freeze();
        return bmp;
    }
}
