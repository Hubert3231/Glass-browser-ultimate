using System.Windows.Media;

namespace GlassBrowserUltimate;

internal sealed class ThemeDef
{
    public string Id = "", Name = "", Sub = "";
    public bool Dark, Glass, Opaque;
    public string Win2 = "";
    public string Win = "#FF202433", Fg = "", Bar = "", Tool = "", Field = "", FieldBorder = "", Hover = "", Press = "", TabSel = "", TabIdle = "", Panel = "";
    public string P1 = "", P2 = "", P3 = "", PB = "";
}

internal static class Themes
{
    public static readonly List<ThemeDef> All = new()
    {
        LG("crystal", "Kryształ", "Zaokrąglony, lekko przezroczysty", "#FFE4ECF9", "#c4dbff", "#e3d2ff", "#c8f1ea", "#eef3fc"),
        DG("glass-dark", "Szkło ciemne", "Ciemne, przezroczyste", "#FF1A2030", "#2f4fa0", "#5a2f9a", "#1f7a8a", "#10162a"),
        LG("frosted", "Matowe szkło", "Mleczne, stonowane", "#FFDDE1E8", "#d9dfeb", "#e6e1f0", "#dbe8ea", "#eceef3"),
        With(LG("lumen-light", "Lumen – jasny", "Czysty, jasny, matowy", "#FFE9E9EB", "#eef1f8", "#e4e9f4", "#f4f1f9", "#f5f5f7"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Win = "#FFE9E9EB"; t.Win2 = "#FFF3F3F5"; t.Fg = "#FF1D1D1F";
            t.Bar = "#E6E3E3E6"; t.Tool = "#E6F4F4F6"; t.Field = "#14000000"; t.FieldBorder = "#00000000"; t.Hover = "#14000000"; t.Press = "#24000000";
            t.TabSel = "#F2FFFFFF"; t.TabIdle = "#00000000"; t.Panel = "#FAF6F6F8";
        }),
        With(DG("lumen-dark", "Lumen – ciemny", "Czysty, grafitowy", "#FF2B2B2D", "#2c2f3a", "#262a38", "#302c3a", "#1c1c1e"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Win = "#FF2B2B2D"; t.Win2 = "#FF1F1F21"; t.Fg = "#FFF5F5F7";
            t.Bar = "#E61F1F21"; t.Tool = "#E62F2F31"; t.Field = "#1FFFFFFF"; t.FieldBorder = "#00000000"; t.Hover = "#1FFFFFFF"; t.Press = "#2EFFFFFF";
            t.TabSel = "#4DFFFFFF"; t.TabIdle = "#00000000"; t.Panel = "#F5262628";
        }),
        With(LG("prisma-dawn", "Prisma – świt", "Kolorowe szkło, jasne", "#FFF1EAFF", "#ffd1f3", "#c9d6ff", "#ffe7c2", "#fbf7ff"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Win = "#FFF1EAFF"; t.Win2 = "#FFE6F0FF"; t.Fg = "#FF2A2540";
            t.Bar = "#80FFFFFF"; t.Tool = "#66FFFFFF"; t.Field = "#B3FFFFFF"; t.FieldBorder = "#59FFFFFF"; t.Hover = "#1F000000"; t.Press = "#33000000";
            t.TabSel = "#E6FFFFFF"; t.TabIdle = "#33FFFFFF"; t.Panel = "#FAFCF8FF";
        }),
        With(DG("prisma-night", "Prisma – noc", "Kolorowe szkło, ciemne", "#FF15122B", "#6a3df0", "#00c6ff", "#ff4fd8", "#0e0b1f"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Win = "#FF15122B"; t.Win2 = "#FF0F1A33"; t.Fg = "#FFF4F2FF";
            t.Bar = "#2EFFFFFF"; t.Tool = "#1FFFFFFF"; t.Field = "#29FFFFFF"; t.FieldBorder = "#40FFFFFF"; t.Hover = "#33FFFFFF"; t.Press = "#47FFFFFF";
            t.TabSel = "#70FFFFFF"; t.TabIdle = "#14FFFFFF"; t.Panel = "#F01C1838";
        }),
        With(LG("float-light", "Float – jasny", "Jasne szkło", "#FFE4ECF7", "#cfe0ff", "#eed9ff", "#bff0e6", "#eef2fb"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Fg = "#FF1B2430"; t.Bar = "#9EFFFFFF"; t.Tool = "#75FFFFFF"; t.Field = "#8CFFFFFF"; t.FieldBorder = "#1F142850"; t.Hover = "#8CFFFFFF"; t.Press = "#B3FFFFFF"; t.TabSel = "#E0FFFFFF"; t.TabIdle = "#57FFFFFF"; t.Panel = "#FAF8FAFD";
        }),
        With(DG("float-dark", "Float – ciemny", "Ciemne szkło", "#FF1C2233", "#25407a", "#4a2a73", "#1c5a58", "#121726"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Fg = "#FFEEF3FA"; t.Bar = "#26FFFFFF"; t.Tool = "#17FFFFFF"; t.Field = "#1AFFFFFF"; t.FieldBorder = "#1AFFFFFF"; t.Hover = "#29FFFFFF"; t.Press = "#40FFFFFF"; t.TabSel = "#42FFFFFF"; t.TabIdle = "#17FFFFFF"; t.Panel = "#F52C2C32";
        }),
        With(LG("crystal-ice", "Crystal · Lód", "Mroźny kryształ", "#FFE8F4FF", "#bfe3ff", "#d9d4ff", "#c4fbf0", "#f4f9ff"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Fg = "#FF14233A"; t.Bar = "#80FFFFFF"; t.Tool = "#66FFFFFF"; t.Field = "#8CFFFFFF"; t.FieldBorder = "#59FFFFFF"; t.Hover = "#99FFFFFF"; t.TabSel = "#E6FFFFFF"; t.TabIdle = "#66FFFFFF"; t.Panel = "#F2F6FBFF";
        }),
        With(LG("crystal-rose", "Crystal · Róża", "Różowy kwarc", "#FFFFEEF4", "#ffc2d9", "#e4c8ff", "#ffe2c4", "#fff6fa"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Fg = "#FF3A1A2C"; t.Bar = "#80FFFFFF"; t.Tool = "#66FFFFFF"; t.Field = "#8CFFFFFF"; t.FieldBorder = "#59FFFFFF"; t.Hover = "#99FFFFFF"; t.TabSel = "#E6FFFFFF"; t.TabIdle = "#66FFFFFF"; t.Panel = "#F2FFF5F9";
        }),
        With(DG("crystal-aurora", "Crystal · Zorza", "Zorza polarna", "#FF0C1726", "#0f766e", "#4338ca", "#0e7490", "#081019"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Fg = "#FFEFFCF9"; t.Bar = "#24FFFFFF"; t.Tool = "#18FFFFFF"; t.Field = "#1FFFFFFF"; t.FieldBorder = "#59FFFFFF"; t.Hover = "#2EFFFFFF"; t.TabSel = "#45FFFFFF"; t.TabIdle = "#18FFFFFF"; t.Panel = "#F2142230";
        }),
        With(DG("crystal-amethyst", "Crystal · Ametyst", "Nocny fiolet", "#FF150F26", "#6d28d9", "#be185d", "#1d4ed8", "#0d0918"), t =>
        {
            t.Glass = true; t.Opaque = false; t.Fg = "#FFF6F1FF"; t.Bar = "#24FFFFFF"; t.Tool = "#18FFFFFF"; t.Field = "#1FFFFFFF"; t.FieldBorder = "#59FFFFFF"; t.Hover = "#2EFFFFFF"; t.TabSel = "#45FFFFFF"; t.TabIdle = "#18FFFFFF"; t.Panel = "#F2211A35";
        }),
        With(DG("glass-clear", "Szyba", "Prawie całkiem przezroczysty", "#FF1A2030", "#2f4fa0", "#5a2f9a", "#1f7a8a", "#10162a"), t =>
        {
            t.Bar = "#0AFFFFFF"; t.Tool = "#06FFFFFF"; t.Field = "#18FFFFFF"; t.FieldBorder = "#26FFFFFF"; t.Hover = "#26FFFFFF"; t.Press = "#40FFFFFF";
            t.TabSel = "#30FFFFFF"; t.TabIdle = "#0AFFFFFF"; t.Panel = "#E61C2030";
        }),
        With(LG("glass-matte", "Matowy szron", "Lekko matowy, jasny", "#FFE9ECF1", "#dfe3ea", "#e8e4ef", "#dde7e9", "#eef0f4"), t =>
        {
            t.Bar = "#B3F1F3F7"; t.Tool = "#99F1F3F7"; t.Field = "#CCFFFFFF"; t.FieldBorder = "#80FFFFFF"; t.Hover = "#99FFFFFF"; t.Press = "#B3FFFFFF";
            t.TabSel = "#E6FFFFFF"; t.TabIdle = "#66FFFFFF"; t.Panel = "#FAF4F6FA";
        }),
        DG("dusk", "Zmierzch", "Fiolet i róż", "#FF1E1630", "#5a2f9a", "#a03a7a", "#2a3c8a", "#140f24", "#33B48CFF"),
        DG("ocean", "Ocean", "Turkus i błękit", "#FF0E2230", "#0f6a88", "#138a7a", "#1c4aa0", "#0a1a26", "#334FD1C5"),
        DG("forest", "Las", "Głęboka zieleń", "#FF10241A", "#1f6a43", "#4a6a1f", "#0f5a58", "#0c1a12", "#336FD08C"),
        LG("sakura", "Sakura", "Jasny róż", "#FFFBEAF1", "#ffc9df", "#ffdcc4", "#e6c9ff", "#fdf0f5"),
        Solid("white", "Biały", "Zwykły, bez efektów", false, "#FFF3F5F8", "#FF1B2430", "#FFFFFFFF", "#FFF7F8FA", "#FFEDEFF3", "#FFD9DEE6", "#FFE4E8EE", "#FFD3D9E2", "#FFFFFFFF", "#FFE6E9EF", "#FFFFFFFF", "#f4f6fa", "#eef1f6", "#e9edf4", "#f3f5f8"),
        Solid("black", "Czarny", "Zwykły, bez efektów", true, "#FF000000", "#FFF2F6FC", "#FF111111", "#FF161616", "#FF1F1F1F", "#FF2E2E2E", "#FF262626", "#FF343434", "#FF2A2A2A", "#FF141414", "#FF1A1A1A", "#0a0a0a", "#0a0a0a", "#0a0a0a", "#000000"),
        Solid("nord", "Nord", "Chłodny granat", true, "#FF2E3440", "#FFECEFF4", "#FF353C4A", "#FF2A303C", "#FF2A303C", "#FF434C5E", "#FF3B4252", "#FF4C566A", "#FF3B4252", "#FF2A303C", "#FF3B4252", "#2e3440", "#2e3440", "#2e3440", "#2e3440"),
        Solid("mocha", "Mocha", "Ciepły brąz", true, "#FF181210", "#FFF1E6D8", "#FF322824", "#FF231C19", "#FF1B1513", "#FF3D312C", "#FF2D2420", "#FF40342F", "#FF3A2F2A", "#FF201A17", "#FF261E1B", "#181210", "#181210", "#181210", "#181210"),
    };

    public static List<ThemeDef> Custom = new();
    public static IEnumerable<ThemeDef> Every => All.Concat(Custom);
    public static bool Exists(string id) => Every.Any(t => t.Id == id);
    private static ThemeDef With(ThemeDef t, Action<ThemeDef> tweak) { tweak(t); return t; }

    public static ThemeDef Get(string id) => Every.FirstOrDefault(t => t.Id == id) ?? All[0];

    public static void SetCustom(IEnumerable<CustomTheme> list) => Custom = list.Select(FromCustom).ToList();

    private static string Mix(string hex, string with, double t)
    {
        var a = Parse(hex); var b = Parse(with);
        byte M(byte x, byte y) => (byte)Math.Clamp((int)Math.Round(x + (y - x) * t), 0, 255);
        return "#FF" + M(a.R, b.R).ToString("X2") + M(a.G, b.G).ToString("X2") + M(a.B, b.B).ToString("X2");
    }

    public static ThemeDef FromCustom(CustomTheme c)
    {
        var t = BaseCustom(c);
        static string Ov(string cur, string rgb) => string.IsNullOrWhiteSpace(rgb) || rgb.TrimStart('#').Length != 6 ? cur : "#" + (cur.Length == 9 ? cur.Substring(1, 2) : "FF") + rgb.TrimStart('#');
        t.Fg = Ov(t.Fg, c.Fg); t.Bar = Ov(t.Bar, c.Bar); t.Tool = Ov(t.Tool, c.Tool); t.Field = Ov(t.Field, c.Field);
        t.FieldBorder = Ov(t.FieldBorder, c.FieldBorder); t.Hover = Ov(t.Hover, c.Hover);
        t.TabSel = Ov(t.TabSel, c.TabSel); t.TabIdle = Ov(t.TabIdle, c.TabIdle); t.Panel = Ov(t.Panel, c.Panel);
        return t;
    }

    private static ThemeDef BaseCustom(CustomTheme c)
    {
        var rgb = c.Win.TrimStart('#');
        var win = "#FF" + rgb;
        switch (c.Kind)
        {
            case "light-glass": return LG(c.Id, c.Name, "Własny", win, c.P1, c.P2, c.P3, c.PB);
            case "dark-solid":
                return Solid(c.Id, c.Name, "Własny", true, win, "#FFF2F6FC", Mix(win, "#FFFFFFFF", .07), Mix(win, "#FFFFFFFF", .04), Mix(win, "#FF000000", .25),
                    Mix(win, "#FFFFFFFF", .16), Mix(win, "#FFFFFFFF", .14), Mix(win, "#FFFFFFFF", .22), Mix(win, "#FFFFFFFF", .12), Mix(win, "#FF000000", .12),
                    Mix(win, "#FFFFFFFF", .07), "#" + rgb, "#" + rgb, "#" + rgb, "#" + rgb);
            case "light-solid":
                return Solid(c.Id, c.Name, "Własny", false, win, "#FF1B2430", Mix(win, "#FFFFFFFF", .55), Mix(win, "#FFFFFFFF", .35), "#FFFFFFFF",
                    Mix(win, "#FF000000", .12), Mix(win, "#FF000000", .07), Mix(win, "#FF000000", .12), "#FFFFFFFF", Mix(win, "#FF000000", .05),
                    "#FFFFFFFF", "#" + rgb, "#" + rgb, "#" + rgb, "#" + rgb);
            default: return DG(c.Id, c.Name, "Własny", win, c.P1, c.P2, c.P3, c.PB);
        }
    }

    private static ThemeDef DG(string id, string name, string sub, string win, string p1, string p2, string p3, string pb, string? bar = null) => new()
    {
        Id = id, Name = name, Sub = sub, Dark = true, Glass = true, Win = win, Fg = "#FFF2F6FC",
        Bar = bar ?? "#20FFFFFF", Tool = "#12FFFFFF", Field = "#26FFFFFF", FieldBorder = "#30FFFFFF", Hover = "#30FFFFFF", Press = "#48FFFFFF",
        TabSel = "#4DFFFFFF", TabIdle = "#1AFFFFFF", Panel = "#F0" + win.Substring(3), P1 = p1, P2 = p2, P3 = p3, PB = pb,
    };

    private static ThemeDef LG(string id, string name, string sub, string win, string p1, string p2, string p3, string pb) => new()
    {
        Id = id, Name = name, Sub = sub, Dark = false, Glass = true, Win = win, Fg = "#FF1B2430",
        Bar = "#66FFFFFF", Tool = "#4DFFFFFF", Field = "#88FFFFFF", FieldBorder = "#66FFFFFF", Hover = "#66FFFFFF", Press = "#88FFFFFF",
        TabSel = "#B3FFFFFF", TabIdle = "#40FFFFFF", Panel = "#F5FFFFFF", P1 = p1, P2 = p2, P3 = p3, PB = pb,
    };

    private static ThemeDef Solid(string id, string name, string sub, bool dark, string win, string fg, string bar, string tool, string field, string fieldBorder,
        string hover, string press, string tabSel, string tabIdle, string panel, string p1, string p2, string p3, string pb) => new()
    {
        Id = id, Name = name, Sub = sub, Dark = dark, Glass = false, Win = win, Fg = fg, Bar = bar, Tool = tool, Field = field, FieldBorder = fieldBorder,
        Hover = hover, Press = press, TabSel = tabSel, TabIdle = tabIdle, Panel = panel, P1 = p1, P2 = p2, P3 = p3, PB = pb,
    };

    public static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static SolidColorBrush Brush(string hex, double alphaFactor = 1.0)
    {
        var c = Parse(hex);
        c.A = (byte)Math.Clamp((int)(c.A * alphaFactor), 0, 255);
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    public static string Css(string hex)
    {
        var c = Parse(hex);
        return $"rgba({c.R},{c.G},{c.B},{(c.A / 255.0).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)})";
    }

    public static readonly Dictionary<string, string[]> Wallpapers = new()
    {
        ["aurora"] = new[] { "#1f6a4a", "#3a4fa0", "#7a2a8a", "#0f1a2a" },
        ["ocean"] = new[] { "#0f6a88", "#138a7a", "#1c4aa0", "#0a1a26" },
        ["sunset"] = new[] { "#b4503a", "#c43a7a", "#5a2f9a", "#1c1226" },
        ["forest"] = new[] { "#1f6a43", "#4a6a1f", "#0f5a58", "#0c1a12" },
        ["graphite"] = new[] { "#3a3f4a", "#2a2f3a", "#4a4f5a", "#14161c" },
        ["candy"] = new[] { "#ff9ac9", "#9ad0ff", "#c8a0ff", "#fff0fa" },
    };

    public static string PageGradient(string p1, string p2, string p3, string pb) =>
        $"radial-gradient(700px 500px at 12% 15%, {p1} 0, transparent 60%), radial-gradient(650px 500px at 90% 18%, {p2} 0, transparent 60%), radial-gradient(700px 520px at 55% 100%, {p3} 0, transparent 60%), {pb}";

    private static string? CustomWallpaper(Settings s)
    {
        if (s.Wallpaper != "custom" || string.IsNullOrEmpty(s.WallpaperFile)) return null;
        var dim = (Math.Clamp(s.WallpaperDim, 0, 90) / 100.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return "linear-gradient(rgba(0,0,0," + dim + "),rgba(0,0,0," + dim + ")),url(https://gb.internal/wallpaper?v=" + s.WallpaperVer + ") center/cover no-repeat";
    }

    public static readonly Dictionary<string, (string Svg, bool LightText)> Scenes = new()
    {
        ["hills"] = ("""
<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 1600 900' preserveAspectRatio='xMidYMid slice'><defs>
<linearGradient id='s' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#bfe3ea'/><stop offset='.55' stop-color='#e7efd9'/><stop offset='1' stop-color='#f4ecc9'/></linearGradient>
<linearGradient id='a' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#7d9a52'/><stop offset='1' stop-color='#47652a'/></linearGradient>
<linearGradient id='b' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#5f8431'/><stop offset='1' stop-color='#2f4d19'/></linearGradient>
<linearGradient id='c' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#46681f'/><stop offset='1' stop-color='#1f3510'/></linearGradient>
<filter id='f'><feGaussianBlur stdDeviation='7'/></filter></defs>
<rect width='1600' height='900' fill='url(#s)'/>
<path d='M0 520 C200 440 380 470 560 430 C760 385 900 450 1100 410 C1300 370 1450 430 1600 400 L1600 900 L0 900Z' fill='url(#a)' filter='url(#f)' opacity='.8'/>
<path d='M0 620 C240 540 420 600 640 560 C860 520 1040 600 1240 560 C1400 530 1520 570 1600 550 L1600 900 L0 900Z' fill='url(#b)'/>
<ellipse cx='820' cy='600' rx='760' ry='55' fill='#ffffff' opacity='.28' filter='url(#f)'/>
<path d='M0 750 C260 670 480 740 720 700 C980 655 1160 740 1380 710 C1500 695 1560 710 1600 705 L1600 900 L0 900Z' fill='url(#c)'/></svg>
""", false),
        ["dusk"] = ("""
<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 1600 900' preserveAspectRatio='xMidYMid slice'><defs>
<linearGradient id='s' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#2a2358'/><stop offset='.5' stop-color='#8a5aa8'/><stop offset='1' stop-color='#f0a9a0'/></linearGradient>
<linearGradient id='m' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#4a3a7a'/><stop offset='1' stop-color='#241c4a'/></linearGradient>
<linearGradient id='n' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#352a63'/><stop offset='1' stop-color='#150f33'/></linearGradient>
<filter id='f'><feGaussianBlur stdDeviation='6'/></filter></defs>
<rect width='1600' height='900' fill='url(#s)'/><circle cx='1180' cy='330' r='70' fill='#ffe9d6' opacity='.85' filter='url(#f)'/>
<path d='M0 560 L220 400 L380 520 L620 330 L860 540 L1080 420 L1320 560 L1600 430 L1600 900 L0 900Z' fill='url(#m)' opacity='.9'/>
<path d='M0 700 L260 560 L470 690 L760 540 L1010 700 L1290 580 L1600 700 L1600 900 L0 900Z' fill='url(#n)'/></svg>
""", true),
        ["sea"] = ("""
<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 1600 900' preserveAspectRatio='xMidYMid slice'><defs>
<linearGradient id='s' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#a9d6f0'/><stop offset='1' stop-color='#f6efe0'/></linearGradient>
<linearGradient id='w' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#7fc3d8'/><stop offset='1' stop-color='#2f7f9c'/></linearGradient>
<filter id='f'><feGaussianBlur stdDeviation='9'/></filter></defs>
<rect width='1600' height='900' fill='url(#s)'/><rect y='470' width='1600' height='430' fill='url(#w)'/>
<ellipse cx='800' cy='470' rx='900' ry='36' fill='#ffffff' opacity='.55' filter='url(#f)'/>
<path d='M0 640 C200 610 400 660 640 630 C880 600 1100 660 1340 630 C1460 615 1540 630 1600 625 L1600 900 L0 900Z' fill='#ffffff' opacity='.12'/>
<path d='M0 760 C240 730 480 780 760 750 C1020 722 1240 780 1600 745 L1600 900 L0 900Z' fill='#ffffff' opacity='.1'/></svg>
""", false),
    };

    public static string? SceneCss(string id) =>
        Scenes.TryGetValue(id, out var sc) ? "url(\"data:image/svg+xml," + Uri.EscapeDataString(sc.Svg.Trim()) + "\") center/cover no-repeat" : null;

    public static string CssVars(Settings s)
    {
        var t = Get(s.Theme);
        string[] w = s.Wallpaper != "theme" && Wallpapers.TryGetValue(s.Wallpaper, out var wp) ? wp : new[] { t.P1, t.P2, t.P3, t.PB };
        var light = t.Dark ? false : true;
        var wallLight = s.Wallpaper == "candy" || (s.Wallpaper == "theme" && !t.Dark);
        if (Scenes.TryGetValue(s.Wallpaper, out var scene)) wallLight = !scene.LightText;
        var fg = s.Wallpaper != "theme" ? (wallLight ? "#1b2430" : "#f2f6fc") : (t.Dark ? "#f2f6fc" : "#1b2430");
        var dark = fg == "#f2f6fc";
        return ":root{--fg:" + fg + ";--dim:" + (dark ? "rgba(242,246,252,.62)" : "rgba(27,36,48,.62)") +
               ";--accent:" + s.Accent + ";--panel:" + (dark ? "rgba(255,255,255,.10)" : "rgba(255,255,255,.60)") +
               ";--edge:" + (dark ? "rgba(255,255,255,.18)" : "rgba(30,50,90,.16)") +
               ";--field:" + (dark ? "rgba(255,255,255,.12)" : "rgba(255,255,255,.75)") +
               ";--hover:" + (dark ? "rgba(255,255,255,.2)" : "rgba(255,255,255,.95)") +
               ";color-scheme:" + (dark ? "dark" : "light") + ";--menu:" + (dark ? "rgba(34,38,52,.98)" : "rgba(255,255,255,.98)") + ";--page:" + (CustomWallpaper(s) ?? SceneCss(s.Wallpaper) ?? PageGradient(w[0], w[1], w[2], w[3])) + ";--scheme:" + (dark ? "dark" : "light") + ";}";
    }
}
