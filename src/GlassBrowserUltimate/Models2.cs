using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace GlassBrowserUltimate;

internal sealed class ProfileInfo
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Profil";
    public string Color { get; set; } = "#4F8CFF";
}

internal sealed class CustomTheme
{
    public string Id { get; set; } = "custom-" + Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Mój motyw";
    public string Kind { get; set; } = "dark-glass";   // dark-glass, light-glass, dark-solid, light-solid
    public string Win { get; set; } = "#1E1630";
    public string P1 { get; set; } = "#5A2F9A";
    public string P2 { get; set; } = "#A03A7A";
    public string P3 { get; set; } = "#2A3C8A";
    public string PB { get; set; } = "#140F24";
    public string Accent { get; set; } = "#B48CFF";
    // szczegółowe kolory (puste = automatycznie)
    public string Fg { get; set; } = "";
    public string Bar { get; set; } = "";
    public string Tool { get; set; } = "";
    public string Field { get; set; } = "";
    public string FieldBorder { get; set; } = "";
    public string Hover { get; set; } = "";
    public string TabSel { get; set; } = "";
    public string TabIdle { get; set; } = "";
    public string Panel { get; set; } = "";
}

internal sealed class MediaInfo
{
    public string Title = "", Artist = "", Art = "";
    public double Pos, Dur;
    public bool Playing;
}

internal static class Native
{
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

    public const byte MediaNext = 0xB0, MediaPrev = 0xB1, MediaPlayPause = 0xB3;

    public static void MediaKey(byte vk)
    {
        keybd_event(vk, 0, 0, UIntPtr.Zero);
        keybd_event(vk, 0, 2, UIntPtr.Zero);
    }
}

internal sealed class UpdateInfo
{
    public string Version = "", Url = "", AssetName = "", Notes = "", PageUrl = "";
    public bool PageOnly;
}

/// <summary>Sprawdzanie i pobieranie nowych wersji z GitHub Releases.</summary>
internal static class Updater
{
    public static Version Current
    {
        get
        {
            var v = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(1, 0, 0);
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }
    }

    private static HttpClient NewClient(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("GlassBrowserUltimate");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    /// <summary>Najnowsza wersja widziana na GitHubie przy ostatnim sprawdzeniu (do komunikatów).</summary>
    public static string LastLatest = "";

    public static async Task<UpdateInfo?> CheckAsync(string repo, bool portable)
    {
        using var http = NewClient(TimeSpan.FromSeconds(15));
        var json = await http.GetStringAsync("https://api.github.com/repos/" + repo.Trim().Trim('/') + "/releases?per_page=30");
        using var doc = JsonDocument.Parse(json);

        JsonElement best = default;
        Version? bestV = null;
        foreach (var r in doc.RootElement.EnumerateArray())
        {
            if (r.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) continue;
            if (r.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True) continue;
            var tag = (r.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V');
            if (!Version.TryParse(tag, out var v)) continue;
            if (bestV == null || v > bestV) { bestV = v; best = r; }
        }

        LastLatest = bestV?.ToString(3) ?? "brak wydań";
        if (bestV == null || bestV <= Current) return null;

        string? url = null, name = null;
        foreach (var a in best.GetProperty("assets").EnumerateArray())
        {
            var n = a.GetProperty("name").GetString() ?? "";
            if (!n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            var isPortable = n.Contains("portable", StringComparison.OrdinalIgnoreCase);
            var isSetup = n.Contains("setup", StringComparison.OrdinalIgnoreCase);
            if ((portable && isPortable) || (!portable && isSetup))
            {
                url = a.GetProperty("browser_download_url").GetString();
                name = n;
                break;
            }
        }

        return new UpdateInfo
        {
            Version = bestV.ToString(3),
            Url = url ?? "",
            AssetName = name ?? "",
            PageUrl = best.TryGetProperty("html_url", out var hu) ? hu.GetString() ?? "" : "",
            PageOnly = url == null,
            Notes = best.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "",
        };
    }

    public static async Task<string> DownloadAsync(UpdateInfo u, Action<double> progress)
    {
        var dir = Path.Combine(Path.GetTempPath(), "GlassBrowserUltimate-Update");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, u.AssetName);
        using var http = NewClient(TimeSpan.FromMinutes(20));
        using var resp = await http.GetAsync(u.Url, HttpCompletionOption.ResponseHeadersRead);
        resp.EnsureSuccessStatusCode();
        var total = resp.Content.Headers.ContentLength ?? 0;
        await using var src = await resp.Content.ReadAsStreamAsync();
        await using var dst = File.Create(path);
        var buf = new byte[81920];
        long read = 0;
        int n;
        while ((n = await src.ReadAsync(buf)) > 0)
        {
            await dst.WriteAsync(buf.AsMemory(0, n));
            read += n;
            if (total > 0) progress((double)read / total);
        }
        return path;
    }

    public static void Install(string file, bool portable)
    {
        if (!portable)
        {
            Process.Start(new ProcessStartInfo(file, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS") { UseShellExecute = true });
            return;
        }
        var cur = Environment.ProcessPath!;
        var old = cur + ".old";
        try { if (File.Exists(old)) File.Delete(old); } catch { }
        File.Move(cur, old);
        File.Move(file, cur);
        Process.Start(new ProcessStartInfo(cur) { UseShellExecute = true });
    }

    public static void CleanOld()
    {
        try { var old = (Environment.ProcessPath ?? "") + ".old"; if (File.Exists(old)) File.Delete(old); } catch { }
    }
}
