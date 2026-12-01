using System.Windows.Media;

namespace GlassBrowserUltimate;

internal static class Icons
{
    public static readonly (string Id, string Name, string Font)[] Packs =
    {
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
}
