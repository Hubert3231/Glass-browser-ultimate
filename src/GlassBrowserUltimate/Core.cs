using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

internal static class AppData
{
    public static bool Portable { get; private set; }
    public static readonly string Dir = ComputeDir();

    private static string ComputeDir()
    {
        try
        {
            var exe = Environment.ProcessPath ?? "";
            var dir = Path.GetDirectoryName(exe) ?? "";
            var name = Path.GetFileNameWithoutExtension(exe);
            if (name.Contains("Portable", StringComparison.OrdinalIgnoreCase) || File.Exists(Path.Combine(dir, "portable.flag")))
            {
                Portable = true;
                return Path.Combine(dir, "GlassBrowserData");
            }
        }
        catch { }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GlassBrowserUltimate");
    }

    private static readonly JsonSerializerOptions Opt = new() { WriteIndented = true };

    static AppData() { try { Directory.CreateDirectory(Dir); } catch { } }

    public static T Load<T>(string name) where T : new()
    {
        try
        {
            var p = Path.Combine(Dir, name);
            if (File.Exists(p)) return JsonSerializer.Deserialize<T>(File.ReadAllText(p), Opt) ?? new T();
        }
        catch { }
        return new T();
    }

    public static void Save(string name, object data)
    {
        try { File.WriteAllText(Path.Combine(Dir, name), JsonSerializer.Serialize(data, data.GetType(), Opt)); }
        catch { }
    }
}

internal static class Engines
{
    public static readonly (string Id, string Name, string Url)[] All =
    {
        ("duckduckgo", "DuckDuckGo", "https://duckduckgo.com/?q=%s"),
        ("google", "Google", "https://www.google.com/search?q=%s"),
        ("bing", "Bing", "https://www.bing.com/search?q=%s"),
        ("brave", "Brave Search", "https://search.brave.com/search?q=%s"),
        ("ecosia", "Ecosia", "https://www.ecosia.org/search?q=%s"),
        ("startpage", "Startpage", "https://www.startpage.com/do/search?q=%s"),
        ("qwant", "Qwant", "https://www.qwant.com/?q=%s"),
        ("yahoo", "Yahoo", "https://search.yahoo.com/search?p=%s"),
        ("custom", "Własna", ""),
    };
}

internal sealed class Settings
{
    // wygląd
    public string Theme { get; set; } = "crystal";
    public string Accent { get; set; } = "#4F8CFF";
    public string TabStyle { get; set; } = "round";      // round, semi, classic
    public string IconPack { get; set; } = "line";       // line, thin, bold, duo, accent
    public string TabWidth { get; set; } = "normal";     // narrow, normal, wide
    public string Density { get; set; } = "normal";      // compact, normal, comfy
    public int Glass { get; set; } = 55;                 // 0-100
    public string Backdrop { get; set; } = "auto";       // auto, acrylic, mica, blur, clear, none
    public bool GlassAll { get; set; }
    public bool Transparency { get; set; } = true;       // szkło w każdym motywie
    public int GlassDim { get; set; } = 15;             // przyciemnienie szkła 0-100
    public bool Animations { get; set; } = true;
    // wyszukiwanie i start
    public string Search { get; set; } = "duckduckgo";
    public string CustomSearch { get; set; } = "https://example.com/search?q=%s";
    public string Startup { get; set; } = "newtab";      // newtab, restore, home
    public string HomePage { get; set; } = "https://duckduckgo.com";
    public bool ShowBookmarksBar { get; set; } = true;
    public string BookmarksBar { get; set; } = "always"; // always, newtab, never
    public string UiStyle { get; set; } = "classic";     // classic, air
    public string SearchPos { get; set; } = "center";    // center, top, bottom, left, right
    public string ClockPos { get; set; } = "center";     // center, left, right
    public List<string> ToolbarLeft { get; set; } = new() { "back", "forward", "reload", "home" };
    public List<string> ToolbarRight { get; set; } = new() { "media", "download", "menu" };
    public bool SideBookmarks { get; set; } = true;
    public string SearchShape { get; set; } = "auto";         // auto, pill, round, soft, square
    public List<string> LumenOrder { get; set; } = new() { "favorites", "privacy", "reading", "widgets" };
    public List<string> LumenHidden { get; set; } = new();
    public string StoreWallpaper { get; set; } = "";          // "id/plik" tapety ze sklepu, która jest w użyciu
    public Dictionary<string, double> SiteZoom { get; set; } = new();
    public string PageTheme { get; set; } = "auto";            // auto, light, dark
    public long FocusUntil { get; set; }                        // koniec trybu skupienia (ticks UTC)
    public List<string> FocusSites { get; set; } = new() { "facebook.com", "instagram.com", "tiktok.com", "x.com", "twitter.com", "reddit.com", "netflix.com", "twitch.tv" };
    public List<TabCollection> Collections { get; set; } = new();
    public Dictionary<string, string> Shortcuts { get; set; } = new();   // id polecenia -> skrót ("" = wyłączony)
    public bool AlwaysTabBar { get; set; }                    // Lumen: zawsze pokazuj pasek kart
    public List<StoreItem> StoreInstalled { get; set; } = new();
    public List<ReadItem> ReadingList { get; set; } = new();
    public Dictionary<string, int> BlockedTop { get; set; } = new();
    public bool WarnRiskyDownloads { get; set; } = true;     // ostrzeżenie przy pobieraniu programów i skryptów
    public bool BlockPopups { get; set; } = true;            // blokuj wyskakujące okna bez kliknięcia
    public string AnimBg { get; set; } = "none";             // none, aurora, bubbles, stars, snow, rain, waves, fireflies
    public int SideWidth { get; set; } = 250;
    public List<UserTile> UserTiles { get; set; } = new();
    public bool UserTilesInit { get; set; }
    public bool BackgroundAudio { get; set; } = true;        // dźwięk w tle bez spowalniania (wymaga restartu)
    public bool MessengerLinksNewTab { get; set; } = true;   // linki z komunikatorów w nowej karcie
    public string AddressWidth { get; set; } = "auto";       // auto, full, medium, narrow
    public List<string> TileOrder { get; set; } = new();
    public List<ReminderInfo> Reminders { get; set; } = new();
    public bool ShowClock { get; set; } = true;
    public bool Hour12 { get; set; } = false;
    public bool ClockSeconds { get; set; } = false;
    public bool ShowTitle { get; set; } = true;
    public bool ShowTiles { get; set; } = true;
    public bool ShowSearch { get; set; } = true;
    public string Wallpaper { get; set; } = "theme";
    // komunikatory, tłumacz, powitanie
    public bool AutoAllowCalls { get; set; } = true;
    public bool NoSleepMessengers { get; set; } = true;
    public bool AutoTranslate { get; set; } = false;
    public bool ShowWidgets { get; set; } = true;
    public bool GoogleCompat { get; set; } = true;
    public string WallpaperFile { get; set; } = "";
    public int WallpaperVer { get; set; }
    public int WallpaperDim { get; set; } = 30;
    public List<WidgetInfo> Widgets { get; set; } = new() { new WidgetInfo { Id = "w1", Type = "weather", W = 2 }, new WidgetInfo { Id = "w2", Type = "notes" } };
    public bool HttpsOnly { get; set; } = true;
    public List<string> HttpAllowed { get; set; } = new();
    public string TrackingLevel { get; set; } = "balanced";   // none, basic, balanced, strict
    public string TabLayout { get; set; } = "top";            // top, side
    public bool SideCompact { get; set; } = false;
    public bool AutoUpdateCheck { get; set; } = true;
    public string UpdateRepo { get; set; } = "Hubert3231/Glass-browser-ultimate";
    public string SkippedVersion { get; set; } = "";
    public List<ProfileInfo> Profiles { get; set; } = new();
    public List<CustomTheme> CustomThemes { get; set; } = new();
    public Dictionary<string, string> Permissions { get; set; } = new();
    public string TranslateTo { get; set; } = "pl";
    public bool WelcomeDone { get; set; } = false;
    public int SettingsVersion { get; set; } = 0;
    // prywatność i bloker
    public bool BlockAds { get; set; } = true;
    public bool BlockTrackers { get; set; } = true;
    public bool CosmeticFilter { get; set; } = true;
    public bool YoutubeAds { get; set; } = true;
    public bool StripParams { get; set; } = true;
    public bool Gpc { get; set; } = true;
    public List<string> DisabledSites { get; set; } = new();
    public string CustomRules { get; set; } = "";
    // karty i pobieranie
    public int SleepMinutes { get; set; } = 5;
    public bool AskDownload { get; set; } = false;
    public string DownloadDir { get; set; } = "";
    public bool Autofill { get; set; } = true;
    public bool SavePasswords { get; set; } = true;
    // stan (nie do edycji ze strony ustawień)
    public long TotalBlocked { get; set; }
    public string ListsUpdated { get; set; } = "";
    public double WinLeft { get; set; } = -99999;
    public double WinTop { get; set; } = -99999;
    public double WinWidth { get; set; } = 1280;
    public double WinHeight { get; set; } = 800;
    public bool WinMaximized { get; set; }

    private static readonly HashSet<string> Locked = new() { "Reminders", "UserTiles", "StoreInstalled", "ReadingList", "BlockedTop", "SiteZoom", "FocusUntil", "Collections", "Shortcuts", "WallpaperFile", "WallpaperVer", "Widgets", "Profiles", "CustomThemes", "SkippedVersion", "Permissions", "WelcomeDone", "SettingsVersion", "TotalBlocked", "ListsUpdated", "WinLeft", "WinTop", "WinWidth", "WinHeight", "WinMaximized" };

    public bool Apply(string key, JsonElement v)
    {
        var p = typeof(Settings).GetProperty(key, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        if (p == null || !p.CanWrite || Locked.Contains(p.Name)) return false;
        try
        {
            if (p.PropertyType == typeof(string)) p.SetValue(this, v.GetString() ?? "");
            else if (p.PropertyType == typeof(bool)) p.SetValue(this, v.GetBoolean());
            else if (p.PropertyType == typeof(int)) p.SetValue(this, v.GetInt32());
            else if (p.PropertyType == typeof(List<string>)) p.SetValue(this, v.EnumerateArray().Select(x => x.GetString() ?? "").ToList());
            else return false;
            Validate();
            return true;
        }
        catch { return false; }
    }

    public void Validate()
    {
        if (!Themes.Exists(Theme)) Theme = "crystal";
        if (!new[] { "round", "semi", "classic", "pill", "square", "leaf", "tall", "mini", "bubble", "lumen", "float" }.Contains(TabStyle)) TabStyle = "round";
        if (!Icons.Packs.Any(p => p.Id == IconPack)) IconPack = "line";
        if (!new[] { "none", "aurora", "bubbles", "stars", "snow", "rain", "waves", "fireflies" }.Contains(AnimBg)) AnimBg = "none";
        SideWidth = Math.Clamp(SideWidth, 170, 420);
        UserTiles ??= new();
        StoreInstalled ??= new();
        if (!new[] { "narrow", "normal", "wide" }.Contains(TabWidth)) TabWidth = "normal";
        if (!new[] { "compact", "normal", "comfy" }.Contains(Density)) Density = "normal";
        if (!new[] { "auto", "acrylic", "mica", "blur", "clear", "none" }.Contains(Backdrop)) Backdrop = "auto";
        if (!new[] { "newtab", "restore", "home" }.Contains(Startup)) Startup = "newtab";
        if (!Engines.All.Any(e => e.Id == Search)) Search = "duckduckgo";
        if (!System.Text.RegularExpressions.Regex.IsMatch(Accent ?? "", "^#[0-9a-fA-F]{6}$")) Accent = "#4F8CFF";
        if (!Langs.ContainsKey(TranslateTo)) TranslateTo = "pl";
        Glass = Math.Clamp(Glass, 0, 100);
        GlassDim = Math.Clamp(GlassDim, 0, 100);
        WallpaperDim = Math.Clamp(WallpaperDim, 0, 90);
        SleepMinutes = Math.Clamp(SleepMinutes, 1, 240);
        DisabledSites ??= new();
        CustomRules ??= "";
        if (!new[] { "always", "newtab", "never" }.Contains(BookmarksBar)) BookmarksBar = "always";
        if (UiStyle == "air") UiStyle = "lumen";
        if (UiStyle != "lumen" && UiStyle != "prisma" && UiStyle != "float") UiStyle = "classic";
        if (Theme == "air-day") Theme = "lumen-light";
        if (Theme == "air-night") Theme = "lumen-dark";
        ReadingList ??= new();
        BlockedTop ??= new();
        if (!new[] { "auto", "pill", "round", "soft", "square" }.Contains(SearchShape)) SearchShape = "auto";
        var lumenSecs = new[] { "favorites", "privacy", "reading", "widgets" };
        LumenOrder = (LumenOrder ?? new()).Where(lumenSecs.Contains).Distinct().ToList();
        foreach (var k in lumenSecs) if (!LumenOrder.Contains(k)) LumenOrder.Add(k);
        LumenHidden = (LumenHidden ?? new()).Where(lumenSecs.Contains).Distinct().ToList();
        StoreWallpaper ??= "";
        SiteZoom ??= new();
        if (!new[] { "auto", "light", "dark" }.Contains(PageTheme)) PageTheme = "auto";
        FocusSites = (FocusSites ?? new()).Select(x => x.Trim().ToLowerInvariant().Replace("https://", "").Replace("http://", "").Replace("www.", "").TrimEnd('/'))
            .Where(x => x.Length > 2 && !x.Contains(' ')).Distinct().Take(100).ToList();
        Collections ??= new();
        Shortcuts ??= new();
        Shortcuts = Shortcuts.Where(kv => System.Text.RegularExpressions.Regex.IsMatch(kv.Key, "^[a-z0-9]{2,20}$") && System.Text.RegularExpressions.Regex.IsMatch(kv.Value, "^[a-z0-9+]{0,40}$"))
            .Take(80).ToDictionary(kv => kv.Key, kv => kv.Value);
        if (!new[] { "center", "top", "bottom", "left", "right" }.Contains(SearchPos)) SearchPos = "center";
        if (!new[] { "center", "left", "right" }.Contains(ClockPos)) ClockPos = "center";
        var knownTools = new[] { "back", "forward", "reload", "home", "download", "menu", "media", "bookmarks", "history", "settings", "newwindow", "fullscreen", "newtab", "profile", "reader", "share", "readlist", "sidebar", "overview", "palette", "screenshot", "pip", "focus" };
        ToolbarLeft = (ToolbarLeft ?? new()).Where(knownTools.Contains).Distinct().ToList();
        ToolbarRight = (ToolbarRight ?? new()).Where(k => knownTools.Contains(k) && !ToolbarLeft.Contains(k)).Distinct().ToList();
        if (!ToolbarLeft.Contains("menu") && !ToolbarRight.Contains("menu")) ToolbarRight.Add("menu");
        Reminders ??= new();
        TileOrder ??= new();
        if (!new[] { "auto", "full", "medium", "narrow" }.Contains(AddressWidth)) AddressWidth = "auto";
        Widgets ??= new();
        if (Widgets.Count > 16) Widgets = Widgets.Take(16).ToList();
        Permissions ??= new();
        HttpAllowed ??= new();
        Profiles ??= new();
        CustomThemes ??= new();
        if (!new[] { "top", "side" }.Contains(TabLayout)) TabLayout = "top";
        if (!new[] { "none", "basic", "balanced", "strict" }.Contains(TrackingLevel)) TrackingLevel = "balanced";
        UpdateRepo = string.IsNullOrWhiteSpace(UpdateRepo) ? "Hubert3231/Glass-browser-ultimate" : UpdateRepo.Trim();
    }

    public static readonly Dictionary<string, string> Langs = new()
    {
        ["pl"] = "Polski", ["en"] = "English", ["de"] = "Deutsch", ["fr"] = "Français", ["es"] = "Español", ["it"] = "Italiano",
        ["uk"] = "Українська", ["cs"] = "Čeština", ["ru"] = "Русский", ["pt"] = "Português", ["nl"] = "Nederlands", ["sv"] = "Svenska",
    };

    public string SearchUrl(string query)
    {
        var tpl = Search == "custom" ? CustomSearch : Engines.All.First(e => e.Id == Search).Url;
        if (!tpl.Contains("%s")) tpl = Engines.All[0].Url;
        return tpl.Replace("%s", Uri.EscapeDataString(query));
    }

    public string SearchTemplate => Search == "custom" ? CustomSearch : Engines.All.First(e => e.Id == Search).Url;
    public string SearchName => Engines.All.First(e => e.Id == Search).Name;
}

internal sealed class Bookmark
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Folder { get; set; } = "";
    public DateTime Added { get; set; } = DateTime.Now;
}

internal sealed class HistoryEntry
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime Time { get; set; } = DateTime.Now;
    public int Visits { get; set; } = 1;
}

internal sealed class BookmarkFile { public List<Bookmark> Items { get; set; } = new(); public List<string> Folders { get; set; } = new(); public List<string> BarOrder { get; set; } = new(); }
internal sealed class HistoryFile { public List<HistoryEntry> Items { get; set; } = new(); }

internal sealed class SessionTab { public string Url { get; set; } = ""; public string Group { get; set; } = ""; public bool Pinned { get; set; } public string Profile { get; set; } = "main"; }
internal sealed class SessionGroup { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Color { get; set; } = "#4F8CFF"; public bool Collapsed { get; set; } }
internal sealed class SessionFile { public List<SessionTab> Tabs { get; set; } = new(); public List<SessionGroup> Groups { get; set; } = new(); }

internal sealed class DownloadRecord
{
    public string Name { get; set; } = ""; public string Path { get; set; } = ""; public string Url { get; set; } = "";
    public long Size { get; set; } public string State { get; set; } = "done"; public DateTime Time { get; set; } = DateTime.Now;
}
internal sealed class DownloadFile { public List<DownloadRecord> Items { get; set; } = new(); }

internal sealed class Store
{
    private readonly BookmarkFile _bf = AppData.Load<BookmarkFile>("bookmarks.json");
    public List<Bookmark> Bookmarks => _bf.Items;
    public List<string> Folders => _bf.Folders;
    public List<string> BarOrder => _bf.BarOrder;
    public List<HistoryEntry> History { get; } = AppData.Load<HistoryFile>("history.json").Items;
    private bool _dirtyB, _dirtyH;

    public void SaveBookmarks() => _dirtyB = true;
    public void FlushIfDirty()
    {
        if (_dirtyB) { AppData.Save("bookmarks.json", _bf); _dirtyB = false; }
        if (_dirtyH) { AppData.Save("history.json", new HistoryFile { Items = History }); _dirtyH = false; }
    }

    public Bookmark? FindBookmark(string url) =>
        Bookmarks.FirstOrDefault(b => string.Equals(b.Url.TrimEnd('/'), url.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));

    public void AddHistory(string url, string title)
    {
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase) || url.Contains("gb.internal")) return;
        var e = History.FirstOrDefault(h => h.Url == url);
        if (e != null) { e.Visits++; e.Time = DateTime.Now; if (!string.IsNullOrWhiteSpace(title)) e.Title = title; History.Remove(e); History.Insert(0, e); }
        else History.Insert(0, new HistoryEntry { Url = url, Title = title, Time = DateTime.Now });
        if (History.Count > 4000) History.RemoveRange(4000, History.Count - 4000);
        _dirtyH = true;
    }

    public void ClearHistory() { History.Clear(); _dirtyH = true; }
    public void RemoveHistory(string url) { History.RemoveAll(h => h.Url == url); _dirtyH = true; }

    public IEnumerable<(string Title, string Url)> TopSites(int n)
    {
        var seen = new HashSet<string>();
        foreach (var h in History.OrderByDescending(h => h.Visits))
        {
            if (!Uri.TryCreate(h.Url, UriKind.Absolute, out var u)) continue;
            if (!seen.Add(u.Host)) continue;
            yield return (string.IsNullOrWhiteSpace(h.Title) ? u.Host : h.Title, u.GetLeftPart(UriPartial.Authority));
            if (seen.Count >= n) yield break;
        }
    }
}

internal sealed class DownloadItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    public Action? Changed;

    public CoreWebView2DownloadOperation? Op { get; private set; }
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string Url { get; set; } = "";
    public long Total { get; set; }
    public long Received { get; set; }
    public string State { get; set; } = "progress"; // progress, paused, done, failed, cancelled
    public DateTime Time { get; set; } = DateTime.Now;

    public double Progress => Total > 0 ? Received * 100.0 / Total : 0;
    public bool Active => State == "progress" || State == "paused";
    public Visibility ProgressVis => Active ? Visibility.Visible : Visibility.Collapsed;
    public Visibility PauseVis => State == "progress" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ResumeVis => State == "paused" ? Visibility.Visible : Visibility.Collapsed;
    public Visibility CancelVis => Active ? Visibility.Visible : Visibility.Collapsed;
    public Visibility OpenVis => State == "done" ? Visibility.Visible : Visibility.Collapsed;

    public string Status => State switch
    {
        "progress" => Fmt(Received) + " / " + (Total > 0 ? Fmt(Total) : "?"),
        "paused" => "Wstrzymano – " + Fmt(Received) + " / " + (Total > 0 ? Fmt(Total) : "?"),
        "done" => "Ukończono – " + Fmt(Total > 0 ? Total : Received),
        "cancelled" => "Anulowano",
        _ => "Nie udało się pobrać",
    };

    public static string Fmt(long b)
    {
        double v = b; string[] u = { "B", "KB", "MB", "GB" }; int i = 0;
        while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
        return v.ToString(i == 0 ? "0" : "0.0") + " " + u[i];
    }

    public void Attach(CoreWebView2DownloadOperation op)
    {
        Op = op;
        op.BytesReceivedChanged += (_, _) =>
        {
            Received = (long)op.BytesReceived;
            var t = (long?)op.TotalBytesToReceive;
            if (t.HasValue && t.Value > 0) Total = t.Value;
            Raise();
        };
        op.StateChanged += (_, _) =>
        {
            if (State == "cancelled") { Raise(); Changed?.Invoke(); return; }
            switch (op.State)
            {
                case CoreWebView2DownloadState.Completed: State = "done"; break;
                case CoreWebView2DownloadState.Interrupted: State = op.CanResume ? "paused" : "failed"; break;
                default: State = "progress"; break;
            }
            Raise();
            Changed?.Invoke();
        };
    }

    public void Pause() { try { Op?.Pause(); } catch { } }
    public void Resume() { try { Op?.Resume(); } catch { } }
    public void Cancel() { try { Op?.Cancel(); } catch { } State = "cancelled"; Raise(); Changed?.Invoke(); }
}

internal static class FaviconCache
{
    private static readonly HashSet<string> Pending = new();

    private static string Folder
    {
        get { var d = Path.Combine(AppData.Dir, "favicons"); try { Directory.CreateDirectory(d); } catch { } return d; }
    }

    public static string Key(string host)
    {
        host = (host ?? "").ToLowerInvariant();
        return host.StartsWith("www.") ? host[4..] : host;
    }

    public static string HostOf(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? Key(u.Host) : "";
    private static string FileFor(string host) => Path.Combine(Folder, Key(host).Replace(':', '_') + ".bin");
    public static bool Has(string host) => host.Length > 0 && File.Exists(FileFor(host));

    public static string? ContentType(byte[] b)
    {
        if (b.Length < 6) return null;
        if (b[0] == 0x89 && b[1] == 0x50) return "image/png";
        if (b[0] == 0 && b[1] == 0 && b[2] == 1 && b[3] == 0) return "image/x-icon";
        if (b[0] == 0xFF && b[1] == 0xD8) return "image/jpeg";
        if (b[0] == 0x47 && b[1] == 0x49) return "image/gif";
        return null;
    }

    public static void Save(string host, byte[] bytes)
    {
        if (host.Length == 0 || bytes.Length < 50 || bytes.Length > 300_000 || ContentType(bytes) == null) return;
        try { File.WriteAllBytes(FileFor(host), bytes); } catch { }
    }

    public static byte[]? Read(string host)
    {
        try { var f = FileFor(host); return File.Exists(f) ? File.ReadAllBytes(f) : null; } catch { return null; }
    }

    public static BitmapImage? Load(string host)
    {
        var b = Read(host);
        if (b == null) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = new MemoryStream(b);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch { return null; }
    }

    /// <summary>Pobiera /favicon.ico strony w tle (np. dla zaimportowanych zakładek).</summary>
    public static async Task EnsureAsync(string host, Action? done)
    {
        host = Key(host);
        if (host.Length == 0 || Has(host) || !Pending.Add(host)) return;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
            var bytes = await http.GetByteArrayAsync("https://" + host + "/favicon.ico");
            if (ContentType(bytes) != null) { Save(host, bytes); done?.Invoke(); }
        }
        catch { }
    }
}

internal sealed class WidgetInfo
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public string Data { get; set; } = "";
    public int W { get; set; } = 1;
    public int H { get; set; } = 1;
}

internal sealed class ReminderInfo
{
    public string Id { get; set; } = "";
    public string Text { get; set; } = "";
    public string At { get; set; } = "";       // yyyy-MM-ddTHH:mm
    public string Repeat { get; set; } = "";   // "" albo "daily"
    public bool Done { get; set; }
}

internal sealed class UserTile
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
}

internal sealed class ReadItem
{
    public string Url { get; set; } = "";
    public string Title { get; set; } = "";
    public string Added { get; set; } = "";
    public bool Read { get; set; }
}
