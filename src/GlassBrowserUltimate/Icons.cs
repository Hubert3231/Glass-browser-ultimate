using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GlassBrowserUltimate;

internal static class Icons
{
    public static readonly (string Id, string Name, string Font)[] Packs =
    {
        ("brave", "Brave (liniowe)", "Segoe Fluent Icons, Segoe MDL2 Assets"),
        ("fluent", "Fluent (Windows 11)", "Segoe Fluent Icons, Segoe MDL2 Assets"),
        ("emoji", "Kolorowe", "Segoe UI Emoji"),
        ("minimal", "Minimalne", "Segoe UI Symbol"),
        ("bold", "Pogrubione", "Segoe UI Symbol"),
    };

    private static readonly Dictionary<string, string[]> G = new()
    {
        //                 back     forward  reload   stop     home     newtab   menu     close    star     starOn   shield   download min      max      restore  closeWin find
        ["fluent"]  = new[] { "\uE72B", "\uE72A", "\uE72C", "\uE711", "\uE80F", "\uE710", "\uE712", "\uE711", "\uE734", "\uE735", "\uEA18", "\uE896", "\uE921", "\uE922", "\uE923", "\uE8BB", "\uE721" },
        ["emoji"]   = new[] { "⬅️", "➡️", "🔄", "✖️", "🏠", "➕", "⋯", "✖", "☆", "⭐", "🛡️", "⬇️", "➖", "⬜", "🗗", "✖", "🔍" },
        ["minimal"] = new[] { "‹", "›", "⟳", "×", "⌂", "+", "⋯", "×", "☆", "★", "⛨", "↓", "–", "▢", "❐", "✕", "⌕" },
        ["bold"]    = new[] { "←", "→", "↻", "✕", "⌂", "＋", "≡", "✕", "☆", "★", "◈", "⇩", "—", "□", "❐", "✕", "⌕" },
    };

    private static readonly string[] Keys =
        { "back", "forward", "reload", "stop", "home", "newtab", "menu", "close", "star", "starOn", "shield", "download", "min", "max", "restore", "closeWin", "find" };

    public static string Glyph(string pack, string key)
    {
        var i = Array.IndexOf(Keys, key);
        if (i < 0) return "?";
        return (G.TryGetValue(pack, out var g) ? g : G["fluent"])[i];
    }

    public static FontFamily Font(string pack) =>
        new((Packs.FirstOrDefault(p => p.Id == pack).Font) ?? Packs[0].Font);

    // ---------- ikony wektorowe (siatka 24x24, cienka linia, zaokrąglone końce) ----------

    private static readonly Dictionary<string, string> PathData = new()
    {
        ["back"] = "M19,12 H5 M12,19 L5,12 L12,5",
        ["forward"] = "M5,12 H19 M12,5 L19,12 L12,19",
        ["reload"] = "M20,12 A8,8 0 1 1 17.66,6.34 M20.5,3.5 V8.5 H15.5",
        ["stop"] = "M18,6 L6,18 M6,6 L18,18",
        ["close"] = "M18,6 L6,18 M6,6 L18,18",
        ["closeWin"] = "M18,6 L6,18 M6,6 L18,18",
        ["home"] = "M3,10 L12,3 L21,10 V20 A1,1 0 0 1 20,21 H4 A1,1 0 0 1 3,20 Z M9,21 V13 H15 V21",
        ["newtab"] = "M12,5 V19 M5,12 H19",
        ["menu"] = "M4,6 H20 M4,12 H20 M4,18 H20",
        ["star"] = "M6,3 H18 A1,1 0 0 1 19,4 V21 L12,16.5 L5,21 V4 A1,1 0 0 1 6,3 Z",
        ["shield"] = "M12,3 L20,6 V12 C20,16.5 16.5,19.8 12,21 C7.5,19.8 4,16.5 4,12 V6 Z",
        ["download"] = "M12,3 V15 M7,10 L12,15 L17,10 M4,17 V19 A2,2 0 0 0 6,21 H18 A2,2 0 0 0 20,19 V17",
        ["min"] = "M5,12 H19",
        ["max"] = "M5,5 H19 V19 H5 Z",
        ["restore"] = "M8,8 V5 H19 V16 H16 M5,8 H16 V19 H5 Z",
        ["find"] = "M10.5,3 A7.5,7.5 0 1 1 10.5,18 A7.5,7.5 0 1 1 10.5,3 Z M21,21 L16,16",
        ["translate"] = "M4,5 H13 M9,3 V5 M11,5 C11,9 8,12 4,14 M6,8 C7,10 9,12 12,13.5 M13,21 L17,11 L21,21 M14.5,18 H19.5",
        ["folder"] = "M3,6 A1,1 0 0 1 4,5 H9 L11,7 H20 A1,1 0 0 1 21,8 V18 A1,1 0 0 1 20,19 H4 A1,1 0 0 1 3,18 Z",
        ["play"] = "M7,4 L19,12 L7,20 Z",
        ["pause"] = "M8,5 V19 M16,5 V19",
        ["next"] = "M5,5 L15,12 L5,19 Z M19,5 V19",
        ["prev"] = "M19,5 L9,12 L19,19 Z M5,5 V19",
        ["music"] = "M9,18 V6 L19,4 V16 M9,18 A3,3 0 1 1 6,15 A3,3 0 0 1 9,18 Z M19,16 A3,3 0 1 1 16,13 A3,3 0 0 1 19,16 Z",
        ["side"] = "M4,5 H20 V19 H4 Z M9,5 V19",
        ["history"] = "M12,7 V12 L15,14 M3,12 A9,9 0 1 0 5.6,5.6 M3,4 V8 H7",
        ["settings"] = "M12,9 A3,3 0 1 0 12,15 A3,3 0 1 0 12,9 Z M12,2 V5 M12,19 V22 M4.2,4.2 L6.3,6.3 M17.7,17.7 L19.8,19.8 M2,12 H5 M19,12 H22 M4.2,19.8 L6.3,17.7 M17.7,6.3 L19.8,4.2",
        ["bell"] = "M6,8 A6,6 0 0 1 18,8 C18,15 21,17 21,17 H3 C3,17 6,15 6,8 Z M10.3,21 A2,2 0 0 0 13.7,21",
        ["globe"] = "M12,3 A9,9 0 1 1 12,21 A9,9 0 1 1 12,3 Z M3,12 H21 M12,3 C15,6 15,18 12,21 C9,18 9,6 12,3",
    };

    public static string PathOf(string key) => PathData.TryGetValue(key, out var d) ? d : PathData["globe"];

    public static FrameworkElement Vector(string key, double size = 18, bool accent = false, bool fill = false)
    {
        var filled = key == "starOn";
        if (key == "starOn") key = "star";
        if (!PathData.TryGetValue(key, out var d)) d = PathData["globe"];
        var path = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(d), StrokeThickness = 1.8, StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
        };
        path.SetResourceReference(Shape.StrokeProperty, filled || accent ? "AccentBrush" : "FgBrush");
        if (filled) path.SetResourceReference(Shape.FillProperty, "AccentBrush");
        else if (fill) path.SetResourceReference(Shape.FillProperty, accent ? "AccentBrush" : "FgBrush");
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(path);
        return new Viewbox { Width = size, Height = size, Child = canvas };
    }

    /// <summary>Ustawia ikonę przycisku w wybranym zestawie (wektorowym albo czcionkowym).</summary>
    public static void Apply(Button b, string pack, string key, double size = 18, bool accent = false)
    {
        if (pack == "brave" || Array.IndexOf(Keys, key) < 0) { b.Content = Vector(key, size, accent); return; }
        b.FontFamily = Font(pack);
        b.Content = Glyph(pack, key);
    }
}
