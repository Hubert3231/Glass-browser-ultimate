using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GlassBrowserUltimate;

/// <summary>Rozszerzenie zainstalowane ze sklepu.</summary>
internal sealed class StoreItem
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Version { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public List<string> Added { get; set; } = new();   // identyfikatory dodanych motywów
    public List<string> Files { get; set; } = new();
}

internal sealed record ThemeRef(string id, string name);

/// <summary>Sklep rozszerzeń – pobiera listę z GitHuba, sprawdza sumy SHA-256 i instaluje rozszerzenia.</summary>
internal static class StoreManager
{
    public const string BaseUrl = "https://raw.githubusercontent.com/Hubert3231/Glass-store/main/";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(40) };
    private static readonly Regex IdRe = new("^[a-z0-9][a-z0-9\\-]{1,60}$");
    private static readonly Regex FileRe = new("^[A-Za-z0-9._\\-]{1,80}$");
    private static readonly Regex ColorRe = new("^#[0-9a-fA-F]{6}$");
    private static readonly Regex MatchRe = new("^(\\*|[a-z0-9.\\-]+)$");
    private static readonly HashSet<string> Types = new() { "wallpapers", "themes", "presets", "userscript", "quicklinks" };
    private static readonly HashSet<string> Kinds = new() { "dark-glass", "light-glass", "dark-solid", "light-solid" };
    private static readonly HashSet<string> ImgExt = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly HashSet<string> PresetKeys = new()
    {
        "Theme", "Accent", "Density", "TabStyle", "TabLayout", "IconPack", "AnimBg", "UiStyle", "SearchPos", "ClockPos", "Transparency", "Backdrop",
        "GlassDim", "Glass", "SideCompact", "SideBookmarks", "Animations", "AddressWidth", "BookmarksBar", "ShowTiles", "ShowWidgets",
        "ShowClock", "ShowTitle", "ShowSearch", "ToolbarLeft", "ToolbarRight",
    };

    public static JsonDocument? LastIndex;
    public static string Dir => Path.Combine(AppData.Dir, "Store");

    public static bool IsImage(string name) => ImgExt.Contains(Path.GetExtension(name));

    public static async Task<JsonElement> FetchIndexAsync()
    {
        var json = await Http.GetStringAsync(BaseUrl + "index.json?ts=" + DateTime.UtcNow.Ticks);
        var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("extensions", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Nieprawidłowy indeks sklepu.");
        LastIndex?.Dispose();
        LastIndex = doc;
        return doc.RootElement;
    }

    public static JsonElement? Find(string id)
    {
        if (LastIndex == null) return null;
        foreach (var e in LastIndex.RootElement.GetProperty("extensions").EnumerateArray())
            if (e.TryGetProperty("id", out var v) && v.GetString() == id) return e;
        return null;
    }

    public static string[] Permissions(JsonElement ext) =>
        ext.TryGetProperty("permissions", out var p) && p.ValueKind == JsonValueKind.Array
            ? p.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToArray()
            : Array.Empty<string>();

    public static object State(Settings s) => s.StoreInstalled.Select(x => new
    {
        id = x.Id, name = x.Name, type = x.Type, version = x.Version, enabled = x.Enabled,
        files = x.Type == "wallpapers" ? x.Files.Where(IsImage).ToList() : new List<string>(),
        presets = x.Type == "presets" ? PresetNames(x.Id) : new List<string>(),
        links = x.Type == "quicklinks" ? LinkCount(x.Id) : 0,
        linksAdded = x.Type == "quicklinks" ? LinksPresent(s, x.Id) : 0,
        active = IsActive(s, x),
        activeFile = x.Type == "wallpapers" && s.Wallpaper == "custom" && s.StoreWallpaper.StartsWith(x.Id + "/", StringComparison.Ordinal) ? s.StoreWallpaper[(x.Id.Length + 1)..] : "",
        activeTheme = x.Type == "themes" && x.Added.Contains(s.Theme) ? s.Theme : "",
        themes = x.Type == "themes" ? s.CustomThemes.Where(c => x.Added.Contains(c.Id)).Select(c => new ThemeRef(c.Id, c.Name)).ToList() : new List<ThemeRef>(),
    }).ToList();

    // ---------- instalacja ----------

    public static async Task<(bool Ok, string Msg)> InstallAsync(Settings s, string id)
    {
        if (LastIndex == null) return (false, "Najpierw odśwież sklep.");
        var found = Find(id);
        if (found is not { } ext) return (false, "Nie znaleziono rozszerzenia.");
        var type = ext.GetProperty("type").GetString() ?? "";
        var version = ext.GetProperty("version").GetString() ?? "1";
        var name = ext.GetProperty("name").GetString() ?? id;
        if (!IdRe.IsMatch(id) || !Types.Contains(type)) return (false, "Nieprawidłowe rozszerzenie.");

        var dir = Path.Combine(Dir, id);
        var tmp = dir + ".tmp";
        try
        {
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            Directory.CreateDirectory(tmp);

            long total = 0;
            var files = new List<string>();
            foreach (var f in ext.GetProperty("files").EnumerateArray())
            {
                var fn = f.GetProperty("name").GetString() ?? "";
                var sha = f.GetProperty("sha256").GetString() ?? "";
                var size = f.GetProperty("size").GetInt64();
                if (!FileRe.IsMatch(fn) || sha.Length != 64 || size <= 0 || size > 8L * 1024 * 1024) throw new InvalidDataException("Nieprawidłowy plik w opisie rozszerzenia.");
                total += size;
                if (total > 40L * 1024 * 1024) throw new InvalidDataException("Rozszerzenie jest za duże.");
                var bytes = await Http.GetByteArrayAsync(BaseUrl + "extensions/" + id + "/" + fn);
                if (bytes.Length != size || !Convert.ToHexString(SHA256.HashData(bytes)).Equals(sha, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Suma kontrolna pliku „" + fn + "” nie zgadza się – instalacja przerwana.");
                await File.WriteAllBytesAsync(Path.Combine(tmp, fn), bytes);
                files.Add(fn);
            }
            if (files.Count == 0) throw new InvalidDataException("Rozszerzenie nie zawiera plików.");

            var item = new StoreItem { Id = id, Name = name, Type = type, Version = version, Enabled = true, Files = files };
            switch (type)
            {
                case "wallpapers":
                    if (!files.Any(IsImage)) throw new InvalidDataException("Brak obrazów w rozszerzeniu.");
                    item.Files = files.Where(IsImage).ToList();
                    break;
                case "themes": ApplyThemes(s, item, tmp); break;
                case "presets": ValidatePresets(Path.Combine(tmp, "presets.json")); break;
                case "userscript": ValidateScript(Path.Combine(tmp, "script.json"), Permissions(ext)); break;
                case "quicklinks": ValidateLinks(Path.Combine(tmp, "links.json")); break;
            }

            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(Dir);
            Directory.Move(tmp, dir);
            var old = s.StoreInstalled.FirstOrDefault(x => x.Id == id);
            if (old != null) item.Enabled = old.Enabled;
            s.StoreInstalled.RemoveAll(x => x.Id == id);
            s.StoreInstalled.Add(item);
            return (true, "Zainstalowano: " + name);
        }
        catch (Exception ex)
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            return (false, ex is HttpRequestException or TaskCanceledException ? "Nie udało się pobrać plików (sprawdź internet)." : ex.Message);
        }
    }

    private static string Col(JsonElement o, string key)
    {
        if (!o.TryGetProperty(key, out var v) || v.ValueKind != JsonValueKind.String) throw new InvalidDataException("Brak koloru „" + key + "”.");
        var c = v.GetString() ?? "";
        if (!ColorRe.IsMatch(c)) throw new InvalidDataException("Zły kolor „" + key + "”.");
        return c;
    }

    private static string OptCol(JsonElement o, string key) =>
        o.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String && ColorRe.IsMatch(v.GetString() ?? "") ? v.GetString()! : "";

    private static void ApplyThemes(Settings s, StoreItem item, string tmp)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(tmp, "themes.json")));
        if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Zły plik motywów.");
        var prefix = "st-" + item.Id + "-";
        var fresh = new List<CustomTheme>();
        var i = 0;
        foreach (var t in doc.RootElement.EnumerateArray())
        {
            if (i >= 12) break;
            var kind = t.GetProperty("kind").GetString() ?? "";
            if (!Kinds.Contains(kind)) throw new InvalidDataException("Zły rodzaj motywu.");
            var nm = (t.GetProperty("name").GetString() ?? "Motyw").Trim();
            if (nm.Length > 40) nm = nm[..40];
            fresh.Add(new CustomTheme
            {
                Id = prefix + i, Name = nm, Kind = kind,
                Win = Col(t, "win"), P1 = Col(t, "p1"), P2 = Col(t, "p2"), P3 = Col(t, "p3"), PB = Col(t, "pb"), Accent = Col(t, "accent"),
                Fg = OptCol(t, "fg"), Bar = OptCol(t, "bar"), Tool = OptCol(t, "tool"), Field = OptCol(t, "field"), FieldBorder = OptCol(t, "fieldBorder"),
                Hover = OptCol(t, "hover"), TabSel = OptCol(t, "tabSel"), TabIdle = OptCol(t, "tabIdle"), Panel = OptCol(t, "panel"),
            });
            i++;
        }
        if (fresh.Count == 0) throw new InvalidDataException("Brak motywów w pliku.");
        s.CustomThemes.RemoveAll(c => c.Id.StartsWith(prefix, StringComparison.Ordinal));
        s.CustomThemes.AddRange(fresh);
        item.Added = fresh.Select(c => c.Id).ToList();
        Themes.SetCustom(s.CustomThemes);
    }

    private static void ValidatePresets(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0) throw new InvalidDataException("Zły plik układów.");
        foreach (var p in doc.RootElement.EnumerateArray())
        {
            if (string.IsNullOrWhiteSpace(p.GetProperty("name").GetString())) throw new InvalidDataException("Układ bez nazwy.");
            foreach (var kv in p.GetProperty("settings").EnumerateObject())
                if (!PresetKeys.Contains(kv.Name)) throw new InvalidDataException("Niedozwolone ustawienie w układzie: " + kv.Name);
        }
    }

    private static void ValidateScript(string path, string[] permissions)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var matches = doc.RootElement.GetProperty("matches").EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
        if (matches.Length == 0 || matches.Any(m => !MatchRe.IsMatch(m))) throw new InvalidDataException("Zły wzorzec stron w skrypcie.");
        if (!matches.OrderBy(x => x).SequenceEqual(permissions.OrderBy(x => x))) throw new InvalidDataException("Uprawnienia skryptu nie zgadzają się z opisem.");
        foreach (var key in new[] { "css", "js" })
            if (doc.RootElement.TryGetProperty(key, out var v) && (v.GetString() ?? "").Length > 100_000) throw new InvalidDataException("Skrypt jest za duży.");
    }

    private static void ValidateLinks(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() is < 1 or > 24) throw new InvalidDataException("Zły plik ze stronami.");
        foreach (var l in doc.RootElement.EnumerateArray())
        {
            var url = l.GetProperty("url").GetString() ?? "";
            if (string.IsNullOrWhiteSpace(l.GetProperty("title").GetString()) || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || !Uri.TryCreate(url, UriKind.Absolute, out _)) throw new InvalidDataException("Zły adres w paczce stron.");
        }
    }

    private static bool IsActive(Settings s, StoreItem x) => x.Type switch
    {
        "userscript" => x.Enabled,
        "themes" => x.Added.Contains(s.Theme),
        "wallpapers" => s.Wallpaper == "custom" && s.StoreWallpaper.StartsWith(x.Id + "/", StringComparison.Ordinal),
        "quicklinks" => LinksPresent(s, x.Id) > 0,
        _ => false,
    };

    public static int LinksPresent(Settings s, string id)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir, id, "links.json")));
            return doc.RootElement.EnumerateArray().Count(l =>
            {
                var url = (l.GetProperty("url").GetString() ?? "").TrimEnd('/');
                return s.UserTiles.Any(t => string.Equals(t.Url.TrimEnd('/'), url, StringComparison.OrdinalIgnoreCase));
            });
        }
        catch { return 0; }
    }

    public static int LinkCount(string id)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir, id, "links.json")));
            return doc.RootElement.GetArrayLength();
        }
        catch { return 0; }
    }

    /// <summary>Dodaje strony z paczki do kafelków ulubionych (bez duplikatów). Zwraca liczbę dodanych.</summary>
    public static int ApplyLinks(Settings s, string id)
    {
        if (!IdRe.IsMatch(id) || s.StoreInstalled.All(x => x.Id != id)) return 0;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir, id, "links.json")));
            var added = 0;
            foreach (var l in doc.RootElement.EnumerateArray())
            {
                if (s.UserTiles.Count >= 40) break;
                var url = l.GetProperty("url").GetString() ?? "";
                if (s.UserTiles.Any(t => string.Equals(t.Url.TrimEnd('/'), url.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))) continue;
                s.UserTiles.Add(new UserTile { Id = Guid.NewGuid().ToString("N")[..8], Title = (l.GetProperty("title").GetString() ?? "").Trim(), Url = url });
                added++;
            }
            s.UserTilesInit = true;
            return added;
        }
        catch { return 0; }
    }

    // ---------- usuwanie i używanie ----------

    public static void Remove(Settings s, string id)
    {
        var it = s.StoreInstalled.FirstOrDefault(x => x.Id == id);
        if (it == null || !IdRe.IsMatch(id)) return;
        try { var d = Path.Combine(Dir, id); if (Directory.Exists(d)) Directory.Delete(d, true); } catch { }
        if (it.Type == "wallpapers" && s.StoreWallpaper.StartsWith(id + "/", StringComparison.Ordinal)) s.StoreWallpaper = "";
        if (it.Type == "themes")
        {
            s.CustomThemes.RemoveAll(c => it.Added.Contains(c.Id));
            if (it.Added.Contains(s.Theme)) s.Theme = "crystal";
            Themes.SetCustom(s.CustomThemes);
        }
        s.StoreInstalled.Remove(it);
    }

    public static List<string> PresetNames(string id)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir, id, "presets.json")));
            return doc.RootElement.EnumerateArray().Select(p => p.GetProperty("name").GetString() ?? "").ToList();
        }
        catch { return new List<string>(); }
    }

    public static bool ApplyPreset(Settings s, string id, int index)
    {
        if (!IdRe.IsMatch(id) || s.StoreInstalled.All(x => x.Id != id)) return false;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir, id, "presets.json")));
            var p = doc.RootElement.EnumerateArray().ElementAt(index);
            foreach (var kv in p.GetProperty("settings").EnumerateObject())
                if (PresetKeys.Contains(kv.Name)) s.Apply(kv.Name, kv.Value);
            return true;
        }
        catch { return false; }
    }

    public static string? FilePath(Settings s, string id, string file)
    {
        if (!IdRe.IsMatch(id) || !FileRe.IsMatch(file)) return null;
        var it = s.StoreInstalled.FirstOrDefault(x => x.Id == id);
        if (it == null || !it.Files.Contains(file)) return null;
        var p = Path.Combine(Dir, id, file);
        return File.Exists(p) ? p : null;
    }

    public static bool UseWallpaper(Settings s, string id, string file)
    {
        var p = FilePath(s, id, file);
        if (p == null || !IsImage(file)) return false;
        foreach (var old in Directory.GetFiles(AppData.Dir, "wallpaper.*")) { try { File.Delete(old); } catch { } }
        var name = "wallpaper" + Path.GetExtension(file).ToLowerInvariant();
        File.Copy(p, Path.Combine(AppData.Dir, name), true);
        s.WallpaperFile = name;
        s.StoreWallpaper = id + "/" + file;
        s.WallpaperVer++;
        s.Wallpaper = "custom";
        return true;
    }

    public static bool UseTheme(Settings s, string themeId)
    {
        var c = s.CustomThemes.FirstOrDefault(x => x.Id == themeId && x.Id.StartsWith("st-", StringComparison.Ordinal));
        if (c == null) return false;
        s.Theme = c.Id;
        s.Accent = c.Accent;
        return true;
    }

    // ---------- skrypty stron ----------

    public static IEnumerable<string> UserScripts(Settings s)
    {
        foreach (var it in s.StoreInstalled.Where(x => x.Type == "userscript" && x.Enabled).ToList())
        {
            string? code = null;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dir, it.Id, "script.json")));
                var r = doc.RootElement;
                var matches = JsonSerializer.Serialize(r.GetProperty("matches").EnumerateArray().Select(x => x.GetString() ?? "").Where(x => MatchRe.IsMatch(x)).ToArray());
                var css = r.TryGetProperty("css", out var c) ? c.GetString() ?? "" : "";
                var js = r.TryGetProperty("js", out var j) ? j.GetString() ?? "" : "";
                var sb = new System.Text.StringBuilder();
                sb.Append("(function(){try{if(window.top!==window||location.hostname==='gb.internal')return;var h=location.hostname.replace(/^www\\./,'');var M=").Append(matches)
                  .Append(";if(!M.some(function(p){return p==='*'||h===p||h.endsWith('.'+p)}))return;");
                if (css.Length > 0)
                    sb.Append("var C=").Append(JsonSerializer.Serialize(css))
                      .Append(";try{var sh=new CSSStyleSheet();sh.replaceSync(C);document.adoptedStyleSheets=[...document.adoptedStyleSheets,sh];}catch(e){var st=document.createElement('style');st.textContent=C;(document.head||document.documentElement).appendChild(st);}");
                if (js.Length > 0) sb.Append("try{").Append(js).Append("\n}catch(e){}");
                sb.Append("}catch(e){}})();");
                code = sb.ToString();
            }
            catch { }
            if (code != null) yield return code;
        }
    }
}
