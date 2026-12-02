namespace GlassBrowserUltimate;

/// <summary>Tłumaczenie stron przez serwer pośredniczący Google (translate.goog).</summary>
internal static class Translator
{
    private const string Suffix = ".translate.goog";

    public static bool IsTranslated(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Host.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase);

    public static string? ToTranslated(string url, string lang)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || (u.Scheme != "http" && u.Scheme != "https")) return null;
        if (u.Host.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase) || u.Host == "gb.internal") return null;
        var host = u.Host.Replace("-", "--").Replace(".", "-");
        var q = u.Query.TrimStart('?');
        var extra = "_x_tr_sl=auto&_x_tr_tl=" + lang + "&_x_tr_hl=" + lang + "&_x_tr_pto=wapp";
        return "https://" + host + Suffix + u.AbsolutePath + "?" + (q.Length > 0 ? q + "&" : "") + extra + u.Fragment;
    }

    public static string? Original(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || !u.Host.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase)) return null;
        var h = u.Host[..^Suffix.Length].Replace("--", "\u0001").Replace("-", ".").Replace("\u0001", "-");
        var parts = u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.StartsWith("_x_tr_", StringComparison.Ordinal)).ToArray();
        return "https://" + h + u.AbsolutePath + (parts.Length > 0 ? "?" + string.Join("&", parts) : "") + u.Fragment;
    }
}

internal static class Sites
{
    public static readonly string[] Messengers =
    {
        "messenger.com", "whatsapp.com", "discord.com", "discordapp.com", "teams.microsoft.com", "teams.live.com", "meet.google.com", "zoom.us",
        "slack.com", "telegram.org", "signal.org", "skype.com", "webex.com", "viber.com", "element.io", "facebook.com", "chat.google.com",
    };

    public static bool IsMessenger(string host)
    {
        host = (host ?? "").ToLowerInvariant();
        return host.Length > 0 && Messengers.Any(m => host == m || host.EndsWith("." + m));
    }
}
