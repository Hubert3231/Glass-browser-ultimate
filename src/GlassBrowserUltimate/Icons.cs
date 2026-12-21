using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GlassBrowserUltimate;

internal static class Icons
{
    public static readonly (string Id, string Name)[] Packs =
    {
        ("line", "Liniowe (domyślne)"),
        ("thin", "Cienkie"),
        ("bold", "Grube"),
        ("duo", "Dwukolorowe"),
        ("accent", "Akcentowe"),
    };

    /// <summary>Aktualnie wybrany styl ikon (ustawiany przy zmianie wyglądu).</summary>
    public static string Current = "line";

    public static (double Stroke, bool Duo, bool Accent) StyleOf(string id) => id switch
    {
        "thin" => (1.25, false, false),
        "bold" => (2.5, false, false),
        "duo" => (1.8, true, false),
        "accent" => (1.9, false, true),
        _ => (1.8, false, false),
    };

    private static readonly HashSet<string> Closed = new() { "home", "shield", "star", "globe", "music", "folder", "download" };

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
        ["profile"] = "M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M12,13 A3,3 0 1 0 12,7 A3,3 0 0 0 12,13 Z M6.2,18.6 C7.4,16.5 9.5,15.4 12,15.4 C14.5,15.4 16.6,16.5 17.8,18.6",
        ["reader"] = "M2,4 H8 A4,4 0 0 1 12,8 V20 A3,3 0 0 0 9,17 H2 Z M22,4 H16 A4,4 0 0 0 12,8 V20 A3,3 0 0 1 15,17 H22 Z",
        ["share"] = "M12,3 V15 M7,8 L12,3 L17,8 M5,13 V19 A2,2 0 0 0 7,21 H17 A2,2 0 0 0 19,19 V13",
        ["readlist"] = "M8,6 H21 M8,12 H21 M8,18 H21 M3,6 H3.01 M3,12 H3.01 M3,18 H3.01",
        ["overview"] = "M8,8 H20 V20 H8 Z M4,16 V4 H16",
        ["sidebar"] = "M3,5 H21 V19 H3 Z M9,5 V19",
        ["camera"] = "M4,8 H7 L9,5 H15 L17,8 H20 V19 H4 Z M12,10 A3.5,3.5 0 1 0 12,17 A3.5,3.5 0 0 0 12,10 Z",
        ["pip"] = "M3,5 H21 V19 H3 Z M12,12 H19 V17 H12 Z",
        ["focus"] = "M12,3 A9,9 0 1 0 12,21 A9,9 0 0 0 12,3 Z M12,7 A5,5 0 1 0 12,17 A5,5 0 0 0 12,7 Z M12,11 A1,1 0 1 0 12,13 A1,1 0 0 0 12,11 Z",
        ["globe"] = "M12,3 A9,9 0 1 1 12,21 A9,9 0 1 1 12,3 Z M3,12 H21 M12,3 C15,6 15,18 12,21 C9,18 9,6 12,3",
    };

    public static string PathOf(string key) => PathData.TryGetValue(key, out var d) ? d : PathData["globe"];

    public static FrameworkElement Vector(string key, double size = 18, bool accent = false, bool fill = false)
    {
        var filled = key == "starOn";
        if (key == "starOn") key = "star";
        if (!PathData.TryGetValue(key, out var d)) d = PathData["globe"];
        var (stroke, duo, accentPack) = StyleOf(Current);
        var geo = Geometry.Parse(d);
        var canvas = new Canvas { Width = 24, Height = 24 };
        if (duo && Closed.Contains(key) && !filled)
        {
            var tint = new System.Windows.Shapes.Path { Data = geo, Opacity = 0.22, StrokeThickness = 0 };
            tint.SetResourceReference(Shape.FillProperty, "AccentBrush");
            canvas.Children.Add(tint);
        }
        var path = new System.Windows.Shapes.Path
        {
            Data = geo, StrokeThickness = stroke, StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
        };
        path.SetResourceReference(Shape.StrokeProperty, filled || accent || accentPack ? "AccentBrush" : "FgBrush");
        if (filled) path.SetResourceReference(Shape.FillProperty, "AccentBrush");
        else if (fill) path.SetResourceReference(Shape.FillProperty, accent ? "AccentBrush" : "FgBrush");
        canvas.Children.Add(path);
        return new Viewbox { Width = size, Height = size, Child = canvas };
    }

    /// <summary>Ustawia ikonę przycisku (wszystkie style są wektorowe).</summary>
    public static void Apply(Button b, string pack, string key, double size = 18, bool accent = false) => b.Content = Vector(key, size, accent);
}
