using System.Windows.Media.Animation;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    // ---------- układ kart: góra albo bok (jak w Zen / Arc) ----------

    private void ApplyLayout()
    {
        var side = S.TabLayout == "side";
        var rail = false;
        SidePanel.Visibility = side || rail ? Visibility.Visible : Visibility.Collapsed;
        SideCol.Width = side ? new GridLength(S.SideCompact ? 64 : S.SideWidth) : rail ? new GridLength(66) : new GridLength(0);
        SideGrip.Visibility = side ? Visibility.Visible : Visibility.Collapsed;
        RailPanel.Visibility = rail ? Visibility.Visible : Visibility.Collapsed;
        SideScroll.Visibility = rail ? Visibility.Collapsed : Visibility.Visible;
        SideNewBtn.Visibility = rail ? Visibility.Collapsed : Visibility.Visible;
        SideToggleBtn.Visibility = rail ? Visibility.Collapsed : Visibility.Visible;
        RailHome.Content = Icons.Vector("home", 19); RailBm.Content = Icons.Vector("star", 19); RailHist.Content = Icons.Vector("history", 19);
        RailDl.Content = Icons.Vector("download", 19); RailSet.Content = Icons.Vector("settings", 19);
        TabStrip.Visibility = side ? Visibility.Collapsed : Visibility.Visible;
        NewTabBtn.Visibility = side ? Visibility.Collapsed : Visibility.Visible;
        SideNewTxt.Visibility = S.SideCompact ? Visibility.Collapsed : Visibility.Visible;
        SideNewIcon.Content = Icons.Vector("newtab", 16);
        Icons.Apply(SideToggleBtn, S.IconPack, "side", 17);
        RebuildStrip();
        UpdateTabWidths(false);
    }

    private void SideNewBtn_Click(object sender, RoutedEventArgs e) => _ = NewTabAndFocusAsync(false);

    private void SideToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        S.SideCompact = !S.SideCompact;
        SaveSettings();
        ApplyEverywhere();
    }

    // ---------- profile (osobne ciasteczka i dane stron) ----------

    private static readonly Dictionary<string, CoreWebView2Environment> _profileEnvs = new();

    private async Task<CoreWebView2Environment?> GetProfileEnvAsync(string id)
    {
        if (_profileEnvs.TryGetValue(id, out var env)) return env;
        try
        {
            var dir = Path.Combine(AppData.Dir, "Profiles", id);
            env = await CoreWebView2Environment.CreateAsync(null, dir, MakeOptions());
            _profileEnvs[id] = env;
            return env;
        }
        catch { return null; }
    }

    private object ProfilesPayload() => new
    {
        t = "profiles",
        items = S.Profiles.Select(p => new { p.Id, p.Name, p.Color }),
    };

    // ---------- ochrona przed śledzeniem ----------

    private void ApplyTracking(BrowserTab tab)
    {
        if (tab.View.CoreWebView2 is not { } cw) return;
        try
        {
            cw.Profile.PreferredTrackingPreventionLevel = S.TrackingLevel switch
            {
                "none" => CoreWebView2TrackingPreventionLevel.None,
                "basic" => CoreWebView2TrackingPreventionLevel.Basic,
                "strict" => CoreWebView2TrackingPreventionLevel.Strict,
                _ => CoreWebView2TrackingPreventionLevel.Balanced,
            };
        }
        catch { }
    }

    // ---------- tryb HTTPS i ostrzeżenia o niebezpiecznych stronach ----------

    private static readonly HashSet<string> _certAllowed = new(StringComparer.OrdinalIgnoreCase);

    private static bool IsLocalHost(string host)
    {
        host = host.ToLowerInvariant();
        if (host == "localhost" || host.EndsWith(".localhost") || host.EndsWith(".local") || host == "::1" || host == "[::1]" || !host.Contains('.')) return true;
        if (System.Net.IPAddress.TryParse(host, out var ip))
        {
            var b = ip.GetAddressBytes();
            if (b.Length != 4) return true;
            return b[0] == 10 || b[0] == 127 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 169 && b[1] == 254);
        }
        return false;
    }

    private static string WarnUrl(string kind, string url, string detail) =>
        "https://gb.internal/warning?k=" + kind + "&u=" + Uri.EscapeDataString(url) + "&d=" + Uri.EscapeDataString(detail);

    private bool TryUpgradeHttps(BrowserTab tab, CoreWebView2 cw, string uriText)
    {
        if (!S.HttpsOnly || !Uri.TryCreate(uriText, UriKind.Absolute, out var u) || u.Scheme != "http" || !u.IsDefaultPort) return false;
        var host = u.Host.ToLowerInvariant();
        if (IsLocalHost(host) || S.HttpAllowed.Contains(host)) return false;
        var https = new UriBuilder(u) { Scheme = "https", Port = -1 }.Uri.AbsoluteUri;
        tab.UpgradedFrom = uriText;
        Dispatcher.BeginInvoke(new Action(() => cw.Navigate(https)));
        return true;
    }

    /// <summary>Zwraca true, gdy przejście na HTTPS się nie udało i pokazaliśmy ostrzeżenie.</summary>
    private bool HandleUpgradeResult(BrowserTab tab, CoreWebView2 cw, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (tab.UpgradedFrom.Length == 0) return false;
        if (e.IsSuccess) { tab.UpgradedFrom = ""; return false; }
        if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return false;
        var from = tab.UpgradedFrom;
        tab.UpgradedFrom = "";
        if (e.WebErrorStatus.ToString().StartsWith("Certificate", StringComparison.Ordinal)) return false;
        cw.Navigate(WarnUrl("http", from, e.WebErrorStatus.ToString()));
        return true;
    }

    private void OnCertError(BrowserTab tab, CoreWebView2ServerCertificateErrorDetectedEventArgs e)
    {
        if (!Uri.TryCreate(e.RequestUri, UriKind.Absolute, out var u)) return;
        if (_certAllowed.Contains(u.Host)) { e.Action = CoreWebView2ServerCertificateErrorAction.AlwaysAllow; return; }
        e.Action = CoreWebView2ServerCertificateErrorAction.Cancel;
        if (!tab.Loading || !string.Equals(u.Host, tab.TopHost, StringComparison.OrdinalIgnoreCase)) return; // błąd podzasobu – po prostu go blokujemy
        tab.UpgradedFrom = "";
        var url = e.RequestUri;
        var detail = e.ErrorStatus.ToString();
        var cw = tab.View.CoreWebView2;
        Dispatcher.BeginInvoke(new Action(() => cw?.Navigate(WarnUrl("cert", url, detail))));
    }

    // ---------- wiadomości ze stron wewnętrznych (ciasteczka, uprawnienia, motywy, profile) ----------

    private static string Str(JsonElement r, string name) =>
        r.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static string FixColor(string c, string fallback) => Regex.IsMatch(c ?? "", "^#[0-9a-fA-F]{6}$") ? c! : fallback;

    private bool HandleExtraMessage(BrowserTab tab, CoreWebView2 cw, string type, JsonElement r)
    {
        switch (type)
        {
            case "ck-list": _ = SendCookiesAsync(cw); return true;
            case "ck-del": _ = DeleteCookieAsync(cw, Str(r, "name"), Str(r, "domain"), Str(r, "path")); return true;
            case "ck-del-domain": _ = DeleteDomainCookiesAsync(cw, Str(r, "domain")); return true;
            case "ck-clear":
                try { cw.CookieManager.DeleteAllCookies(); } catch { }
                _ = SendCookiesAsync(cw);
                return true;

            case "perm-set":
            {
                var key = Str(r, "key"); var val = Str(r, "value");
                if (val == "ask") S.Permissions.Remove(key); else if (val == "allow" || val == "deny") S.Permissions[key] = val;
                SaveSettings();
                return true;
            }
            case "perm-site":
            {
                var prefix = Str(r, "host") + "|";
                foreach (var k in S.Permissions.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList()) S.Permissions.Remove(k);
                SaveSettings();
                return true;
            }
            case "perm-clear": S.Permissions.Clear(); SaveSettings(); return true;

            case "warn-back":
                if (cw.CanGoBack) cw.GoBack(); else cw.Navigate(NewTabUrl);
                return true;
            case "warn-go":
            {
                var kind = Str(r, "k"); var url = Str(r, "u");
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uu)) return true;
                if (kind == "cert") _certAllowed.Add(uu.Host);
                else if (kind == "http") { var h = uu.Host.ToLowerInvariant(); if (!S.HttpAllowed.Contains(h)) S.HttpAllowed.Add(h); SaveSettings(); }
                cw.Navigate(url);
                return true;
            }

            case "ct-save":
            {
                var ct = JsonSerializer.Deserialize<CustomTheme>(r.GetProperty("theme").GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (ct == null) return true;
                if (string.IsNullOrWhiteSpace(ct.Id) || !ct.Id.StartsWith("custom-")) ct.Id = "custom-" + Guid.NewGuid().ToString("N")[..8];
                ct.Name = string.IsNullOrWhiteSpace(ct.Name) ? "Mój motyw" : ct.Name.Trim();
                if (!new[] { "dark-glass", "light-glass", "dark-solid", "light-solid" }.Contains(ct.Kind)) ct.Kind = "dark-glass";
                ct.Win = FixColor(ct.Win, "#1E1630"); ct.P1 = FixColor(ct.P1, "#5A2F9A"); ct.P2 = FixColor(ct.P2, "#A03A7A");
                ct.P3 = FixColor(ct.P3, "#2A3C8A"); ct.PB = FixColor(ct.PB, "#140F24"); ct.Accent = FixColor(ct.Accent, "#B48CFF");
                var i = S.CustomThemes.FindIndex(x => x.Id == ct.Id);
                if (i >= 0) S.CustomThemes[i] = ct; else S.CustomThemes.Add(ct);
                Themes.SetCustom(S.CustomThemes);
                S.Theme = ct.Id; S.Accent = ct.Accent;
                SaveSettings(); ApplyEverywhere();
                Post(cw, new { t = "customs", items = S.CustomThemes, theme = S.Theme });
                return true;
            }
            case "ct-del":
            {
                var id = Str(r, "id");
                S.CustomThemes.RemoveAll(x => x.Id == id);
                Themes.SetCustom(S.CustomThemes);
                if (S.Theme == id) S.Theme = "crystal";
                SaveSettings(); ApplyEverywhere();
                Post(cw, new { t = "customs", items = S.CustomThemes, theme = S.Theme });
                return true;
            }
            case "ct-use":
            {
                var id = Str(r, "id");
                var ct = S.CustomThemes.FirstOrDefault(x => x.Id == id);
                if (ct == null) return true;
                S.Theme = ct.Id; S.Accent = ct.Accent;
                SaveSettings(); ApplyEverywhere();
                Post(cw, new { t = "customs", items = S.CustomThemes, theme = S.Theme });
                return true;
            }
            case "ct-export": ExportThemes(); return true;
            case "ct-import": ImportThemes(cw); return true;

            case "prof-add":
            {
                var name = Str(r, "name").Trim();
                if (name.Length == 0) return true;
                S.Profiles.Add(new ProfileInfo { Name = name, Color = FixColor(Str(r, "color"), "#4F8CFF") });
                SaveSettings();
                Post(cw, ProfilesPayload());
                return true;
            }
            case "prof-rename":
            {
                var p = S.Profiles.FirstOrDefault(x => x.Id == Str(r, "id"));
                if (p == null) return true;
                var name = Str(r, "name").Trim();
                if (name.Length > 0) p.Name = name;
                p.Color = FixColor(Str(r, "color"), p.Color);
                SaveSettings();
                foreach (var t in _tabs.Where(x => x.ProfileId == p.Id)) t.SetProfile(p.Id, p.Color);
                Post(cw, ProfilesPayload());
                return true;
            }
            case "prof-del":
            {
                var id = Str(r, "id");
                foreach (var t in _tabs.Where(x => x.ProfileId == id).ToList()) CloseTab(t);
                S.Profiles.RemoveAll(x => x.Id == id);
                SaveSettings();
                Post(cw, ProfilesPayload());
                return true;
            }
            case "prof-open": _ = AddTabAsync(null, false, Str(r, "id")); return true;

            case "upd-check": _ = CheckUpdatesAsync(true, cw); return true;
            case "utiles-save":
            {
                var list = JsonSerializer.Deserialize<List<UserTile>>(r.GetProperty("items").GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
                S.UserTiles = list.Where(x => !string.IsNullOrWhiteSpace(x.Url)).Take(40).Select(x =>
                {
                    var u = x.Url.Trim();
                    if (!u.Contains("://")) u = "https://" + u;
                    var title = (x.Title ?? "").Trim();
                    return new UserTile
                    {
                        Id = string.IsNullOrWhiteSpace(x.Id) ? Guid.NewGuid().ToString("N")[..8] : x.Id,
                        Title = title.Length > 60 ? title[..60] : title,
                        Url = u.Length > 2000 ? u[..2000] : u,
                    };
                }).ToList();
                S.UserTilesInit = true;
                SaveSettings();
                return true;
            }
            case "shortcut-set": case "shortcut-reset": case "shortcut-resetall":
                return HandleShortcutMessage(cw, type, r);
            case "col-open": case "col-del": case "col-rename": case "settings-export": case "settings-import": case "focus-end": case "focus-start":
                return HandleToolsMessage(type, r);
            case "rl-read":
            {
                var u = Str(r, "url");
                var it = S.ReadingList.FirstOrDefault(x => x.Url == u);
                if (it != null) { it.Read = r.GetProperty("read").GetBoolean(); SaveSettings(); }
                return true;
            }
            case "rl-del": S.ReadingList.RemoveAll(x => x.Url == Str(r, "url")); SaveSettings(); return true;
            case "rl-clear": S.ReadingList.RemoveAll(x => x.Read); SaveSettings(); return true;
            case "privacy-reset": S.TotalBlocked = 0; S.BlockedTop.Clear(); SaveSettings(); return true;
            case "store-load": case "store-install": case "store-remove": case "store-toggle":
            case "store-apply": case "store-theme": case "store-wall": case "store-links":
                return HandleStoreMessage(cw, type, r);
            case "glass-reapply":
                ApplyEverywhere();
                PushToInternal(new { t = "glass", text = Dwm.LastInfo });
                return true;
            case "open-network":
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:network") { UseShellExecute = true }); } catch { }
                return true;
            case "tile-order":
            {
                S.TileOrder = r.GetProperty("urls").EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).Take(60).ToList();
                SaveSettings();
                return true;
            }
            case "rem-save":
            {
                var list = JsonSerializer.Deserialize<List<ReminderInfo>>(r.GetProperty("items").GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
                S.Reminders = list.Where(x => !string.IsNullOrWhiteSpace(x.Text) && DateTime.TryParse(x.At, out _)).Take(50)
                    .Select(x => new ReminderInfo
                    {
                        Id = string.IsNullOrWhiteSpace(x.Id) ? Guid.NewGuid().ToString("N")[..8] : x.Id,
                        Text = x.Text.Trim().Length > 200 ? x.Text.Trim()[..200] : x.Text.Trim(),
                        At = DateTime.Parse(x.At).ToString("yyyy-MM-ddTHH:mm"),
                        Repeat = x.Repeat == "daily" ? "daily" : "",
                    }).ToList();
                SaveSettings();
                return true;
            }
            case "bm-order": ReorderBookmark(Str(r, "id"), Str(r, "before")); return true;

            case "w-save":
            {
                var list = JsonSerializer.Deserialize<List<WidgetInfo>>(r.GetProperty("widgets").GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
                var allowed = new[] { "weather", "notes", "todo", "calendar", "blocker", "bookmarks", "breathing", "sounds", "focus", "calculator", "stopwatch", "timer", "reminders", "quick", "worldclock", "aclock", "countdown", "yearp", "quote", "rates", "counter", "dice", "convert", "passgen" };
                S.Widgets = list.Where(w => allowed.Contains(w.Type)).Take(16)
                    .Select(w => new WidgetInfo { Id = string.IsNullOrWhiteSpace(w.Id) ? Guid.NewGuid().ToString("N")[..8] : w.Id, Type = w.Type, Data = (w.Data ?? "").Length > 40000 ? "" : w.Data ?? "", W = Math.Clamp(w.W, 1, 4), H = Math.Clamp(w.H, 1, 3) }).ToList();
                SaveSettings();
                return true;
            }
        }
        return false;
    }

    // ---------- menedżer ciasteczek ----------

    private async Task SendCookiesAsync(CoreWebView2 cw)
    {
        try
        {
            var list = await cw.CookieManager.GetCookiesAsync(null);
            var items = list.Select(c => new
            {
                name = c.Name, domain = c.Domain, path = c.Path,
                value = c.Value.Length > 80 ? c.Value[..80] + "…" : c.Value,
                session = c.IsSession, secure = c.IsSecure, http = c.IsHttpOnly,
                exp = c.IsSession ? "" : c.Expires.ToString("yyyy-MM-dd HH:mm"), same = c.SameSite.ToString(),
            }).ToList();
            Post(cw, new { t = "cookies", items });
        }
        catch { Post(cw, new { t = "cookies", items = new List<string>() }); }
    }

    private async Task DeleteCookieAsync(CoreWebView2 cw, string name, string domain, string path)
    {
        try { cw.CookieManager.DeleteCookiesWithDomainAndPath(name, domain, path); } catch { }
        await SendCookiesAsync(cw);
    }

    private async Task DeleteDomainCookiesAsync(CoreWebView2 cw, string domain)
    {
        try
        {
            var list = await cw.CookieManager.GetCookiesAsync(null);
            foreach (var c in list.Where(x => x.Domain == domain).ToList()) cw.CookieManager.DeleteCookie(c);
        }
        catch { }
        await SendCookiesAsync(cw);
    }

    // ---------- własne motywy: eksport / import ----------

    private void ExportThemes()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog { Filter = "Motywy (*.gbtheme.json)|*.json", FileName = "motywy.gbtheme.json", Title = "Eksportuj własne motywy" };
        if (dlg.ShowDialog(this) != true) return;
        try { File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(S.CustomThemes, new JsonSerializerOptions { WriteIndented = true })); }
        catch (Exception ex) { MessageBox.Show("Nie udało się zapisać: " + ex.Message, "Motywy"); }
    }

    private void ImportThemes(CoreWebView2 cw)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Motywy (*.json)|*.json", Title = "Importuj motywy" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var text = File.ReadAllText(dlg.FileName);
            var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var list = text.TrimStart().StartsWith("[") ? JsonSerializer.Deserialize<List<CustomTheme>>(text, opt) : new List<CustomTheme> { JsonSerializer.Deserialize<CustomTheme>(text, opt)! };
            foreach (var ct in list ?? new())
            {
                ct.Id = "custom-" + Guid.NewGuid().ToString("N")[..8];
                ct.Win = FixColor(ct.Win, "#1E1630"); ct.P1 = FixColor(ct.P1, "#5A2F9A"); ct.P2 = FixColor(ct.P2, "#A03A7A");
                ct.P3 = FixColor(ct.P3, "#2A3C8A"); ct.PB = FixColor(ct.PB, "#140F24"); ct.Accent = FixColor(ct.Accent, "#B48CFF");
                S.CustomThemes.Add(ct);
            }
            Themes.SetCustom(S.CustomThemes);
            SaveSettings();
            Post(cw, new { t = "customs", items = S.CustomThemes, theme = S.Theme });
        }
        catch (Exception ex) { MessageBox.Show("Nie udało się zaimportować: " + ex.Message, "Motywy"); }
    }

    // ---------- automatyczne aktualizacje ----------

    private UpdateInfo? _upd;
    private string _updFile = "";
    private bool _installOnExit;
    private readonly Action?[] _updActions = new Action?[3];
    private readonly DispatcherTimer _updTimer = new() { Interval = TimeSpan.FromHours(6) };

    private void StartUpdateChecks()
    {
        _updTimer.Tick += async (_, _) => await CheckUpdatesAsync(false, null);
        _updTimer.Start();
        var first = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        first.Tick += async (_, _) => { first.Stop(); await CheckUpdatesAsync(false, null); };
        first.Start();
    }

    private void ShowUpdateBar(string text, params (string Label, Action Do)[] actions)
    {
        UpdText.Text = text;
        UpdProgress.Visibility = Visibility.Collapsed;
        var buttons = new[] { UpdBtn1, UpdBtn2, UpdBtn3 };
        for (var i = 0; i < 3; i++)
        {
            if (i < actions.Length) { buttons[i].Content = actions[i].Label; buttons[i].Visibility = Visibility.Visible; _updActions[i] = actions[i].Do; }
            else { buttons[i].Visibility = Visibility.Collapsed; _updActions[i] = null; }
        }
        UpdateBar.Visibility = Visibility.Visible;
    }

    private void HideUpdateBar() => UpdateBar.Visibility = Visibility.Collapsed;
    private void UpdBtn1_Click(object sender, RoutedEventArgs e) => _updActions[0]?.Invoke();
    private void UpdBtn2_Click(object sender, RoutedEventArgs e) => _updActions[1]?.Invoke();
    private void UpdBtn3_Click(object sender, RoutedEventArgs e) => _updActions[2]?.Invoke();

    private async Task CheckUpdatesAsync(bool manual, CoreWebView2? reply)
    {
        if (!manual && !S.AutoUpdateCheck) return;
        try
        {
            var u = await Updater.CheckAsync(S.UpdateRepo, AppData.Portable);
            if (u == null)
            {
                if (manual)
                {
                    var msg = "Masz najnowszą wersję (" + Updater.Current.ToString(3) + "). Na GitHubie: " + Updater.LastLatest + ".";
                    ShowUpdateBar(msg, ("OK", HideUpdateBar));
                    if (reply != null) Post(reply, new { t = "toast", text = msg });
                }
                return;
            }
            if (!manual && u.Version == S.SkippedVersion) return;
            _upd = u;
            ShowUpdateFound();
        }
        catch (Exception ex)
        {
            if (manual) ShowUpdateBar("Nie udało się sprawdzić aktualizacji: " + ex.Message, ("OK", HideUpdateBar));
        }
    }

    private void ShowUpdateFound()
    {
        if (_upd == null) return;
        var u = _upd;
        var skip = ("Pomiń tę wersję", (Action)(() => { S.SkippedVersion = u.Version; SaveSettings(); HideUpdateBar(); }));
        if (u.PageOnly)
        {
            ShowUpdateBar("Dostępna nowa wersja " + u.Version + " (obecna: " + Updater.Current.ToString(3) + "). Nie znaleziono pliku dla tej wersji programu – otwórz stronę pobierania.",
                ("Otwórz stronę pobierania", () =>
                {
                    try { Process.Start(new ProcessStartInfo(u.PageUrl) { UseShellExecute = true }); } catch { }
                    HideUpdateBar();
                }),
                ("Później", HideUpdateBar), skip);
            return;
        }
        ShowUpdateBar("Dostępna nowa wersja " + u.Version + " (obecna: " + Updater.Current.ToString(3) + "). Pobrać teraz?",
            ("Pobierz i zainstaluj", () => _ = DownloadUpdateAsync()),
            ("Później", HideUpdateBar), skip);
    }

    private async Task DownloadUpdateAsync()
    {
        if (_upd == null) return;
        UpdText.Text = "Pobieranie wersji " + _upd.Version + "…";
        UpdBtn1.Visibility = UpdBtn2.Visibility = UpdBtn3.Visibility = Visibility.Collapsed;
        UpdProgress.Value = 0;
        UpdProgress.Visibility = Visibility.Visible;
        try
        {
            _updFile = await Updater.DownloadAsync(_upd, p => Dispatcher.Invoke(() =>
            {
                UpdProgress.Value = p * 100;
                UpdText.Text = $"Pobieranie wersji {_upd.Version}… {p * 100:0}%";
            }));
            ShowUpdateBar("Pobrano wersję " + _upd.Version + ". Zainstalować teraz? Przeglądarka uruchomi się ponownie.",
                ("Zainstaluj teraz", InstallUpdate), ("Później", HideUpdateBar));
        }
        catch (Exception ex)
        {
            ShowUpdateBar("Nie udało się pobrać aktualizacji: " + ex.Message, ("Spróbuj ponownie", () => _ = DownloadUpdateAsync()), ("Zamknij", HideUpdateBar));
        }
    }

    private void InstallUpdate()
    {
        if (_updFile.Length == 0) return;
        _installOnExit = true;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (_installOnExit && _updFile.Length > 0)
        {
            try { Updater.Install(_updFile, AppData.Portable); }
            catch (Exception ex) { MessageBox.Show("Nie udało się zainstalować aktualizacji: " + ex.Message, "Glass Browser Ultimate"); }
        }
    }

    // ---------- zakładki i karty: pomocnicze ----------

    private void MoveBookmarkTo(string id, string folder)
    {
        var b = _store.Bookmarks.FirstOrDefault(x => x.Id == id);
        if (b == null || b.Folder == folder) return;
        b.Folder = folder;
        BookmarksChanged();
    }

    /// <summary>Nowa karta otwarta ze strony trafia obok niej i do tej samej grupy.</summary>
    private void PlaceNextTo(BrowserTab created, BrowserTab opener)
    {
        if (opener.Group != null) { SetTabGroup(created, opener.Group, true); return; }
        if (opener.Pinned || created.Pinned) return;
        _tabs.Remove(created);
        var i = _tabs.IndexOf(opener);
        _tabs.Insert(i >= 0 ? i + 1 : _tabs.Count, created);
        RebuildStrip();
        UpdateTabWidths(false);
    }

    // ---------- wiele okien ----------

    private static List<MainWindow> AllWindows() => Application.Current.Windows.OfType<MainWindow>().ToList();

    private static void ApplyEverywhere()
    {
        foreach (var w in AllWindows()) w.ApplyAll();
    }

    private void OpenNewWindow(string? url = null, bool priv = false)
    {
        var w = new MainWindow(url, priv);
        w.Show();
        w.Activate();
    }

    // ---------- panele boczne (pobieranie, odtwarzacz) ----------

    /// <summary>Panel wyrównany do prawej krawędzi okna, tuż pod paskiem narzędzi (przy przycisku menu).</summary>
    private readonly HashSet<Popup> _animPopups = new();

    private void PlaceSidePopup(Popup p, double fallbackWidth, FrameworkElement? anchor = null)
    {
        if (S.Animations && _animPopups.Add(p))
            p.Opened += (_, _) =>
            {
                if (p.Child is not FrameworkElement ch) return;
                var tr = new TranslateTransform(0, 10);
                ch.RenderTransform = tr;
                ch.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)));
                tr.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            };
        var width = fallbackWidth;
        if (p.Child is FrameworkElement fe)
        {
            // panel nie może dziedziczyć czcionki ikon z przycisku, przy którym jest zakotwiczony
            TextElement.SetFontFamily(fe, new FontFamily("Segoe UI Variable Text, Segoe UI, Arial"));
            TextElement.SetFontSize(fe, 13);
            TextElement.SetFontWeight(fe, FontWeights.Normal);
            TextElement.SetFontStyle(fe, FontStyles.Normal);
            fe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (fe.DesiredSize.Width > 40) width = fe.DesiredSize.Width;
        }
        // panel otwiera się przy własnym przycisku i po jego stronie okna (lewa połowa = wyrównany do lewej, prawa = do prawej)
        var a = anchor != null && anchor.IsVisible && anchor.ActualWidth > 0 ? anchor : MenuBtn;
        var onLeft = a.TranslatePoint(new Point(a.ActualWidth / 2, 0), this).X < ActualWidth / 2;
        p.PlacementTarget = a;
        p.HorizontalOffset = 0;
        p.VerticalOffset = 0;
        p.Placement = PlacementMode.Custom;
        // rozmiar okna panelu jest znany dopiero przy otwarciu, więc pozycję liczymy w wywołaniu zwrotnym (poprawne także przy skalowaniu ekranu)
        p.CustomPopupPlacementCallback = (popupSize, targetSize, _) => new[]
        {
            new CustomPopupPlacement(new Point(onLeft ? -6 : targetSize.Width - popupSize.Width + 6, targetSize.Height + 2), PopupPrimaryAxis.None),
        };
    }

    // ---------- pasek zakładek: tylko na stronie startowej ----------

    private bool OnNewTabPage() =>
        (_current?.View.CoreWebView2?.Source ?? "").StartsWith("https://gb.internal/newtab", StringComparison.OrdinalIgnoreCase);

    private void UpdateBmBarVisibility()
    {
        var has = _store.Bookmarks.Count > 0 || _store.Folders.Count > 0;
        var show = S.BookmarksBar switch { "never" => false, "newtab" => OnNewTabPage(), _ => true };
        BmBar.Visibility = show && has ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CycleBookmarksBar()
    {
        S.BookmarksBar = S.BookmarksBar switch { "always" => "newtab", "newtab" => "never", _ => "always" };
        SaveSettings();
        foreach (var w in AllWindows()) w.UpdateBmBarVisibility();
    }

    // ---------- import zakładek z innych przeglądarek ----------

    private sealed record ImportSource(string Label, string Path);

    private static List<ImportSource> FindBrowserSources()
    {
        var list = new List<ImportSource>();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        (string Name, string Dir)[] roots =
        {
            ("Google Chrome", Path.Combine(local, "Google", "Chrome", "User Data")),
            ("Microsoft Edge", Path.Combine(local, "Microsoft", "Edge", "User Data")),
            ("Brave", Path.Combine(local, "BraveSoftware", "Brave-Browser", "User Data")),
            ("Vivaldi", Path.Combine(local, "Vivaldi", "User Data")),
            ("Opera", Path.Combine(roaming, "Opera Software", "Opera Stable")),
            ("Opera GX", Path.Combine(roaming, "Opera Software", "Opera GX Stable")),
        };
        foreach (var (name, dir) in roots)
        {
            if (!Directory.Exists(dir)) continue;
            var direct = Path.Combine(dir, "Bookmarks");
            if (File.Exists(direct)) { list.Add(new ImportSource(name, direct)); continue; }
            foreach (var p in Directory.GetDirectories(dir))
            {
                var n = Path.GetFileName(p);
                if (n != "Default" && !n.StartsWith("Profile ", StringComparison.Ordinal)) continue;
                var f = Path.Combine(p, "Bookmarks");
                if (File.Exists(f)) list.Add(new ImportSource(name + " – profil " + n, f));
            }
        }
        return list;
    }

    private int ImportChromiumBookmarks(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var doc = JsonDocument.Parse(fs);
        var roots = doc.RootElement.GetProperty("roots");
        var added = 0;

        void Walk(JsonElement node, string folder)
        {
            var type = node.TryGetProperty("type", out var tp) ? tp.GetString() : "";
            var name = node.TryGetProperty("name", out var np) ? np.GetString() ?? "" : "";
            if (type == "url")
            {
                var url = node.TryGetProperty("url", out var up) ? up.GetString() ?? "" : "";
                if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase) || _store.FindBookmark(url) != null) return;
                if (folder.Length > 0 && !_store.Folders.Contains(folder)) _store.Folders.Add(folder);
                _store.Bookmarks.Add(new Bookmark { Title = string.IsNullOrWhiteSpace(name) ? url : name, Url = url, Folder = folder });
                added++;
            }
            else if (node.TryGetProperty("children", out var kids))
            {
                foreach (var c in kids.EnumerateArray()) Walk(c, folder.Length == 0 ? name : folder + " / " + name);
            }
        }

        foreach (var (key, label) in new[] { ("bookmark_bar", ""), ("other", "Inne zakładki"), ("synced", "Zakładki mobilne") })
            if (roots.TryGetProperty(key, out var root) && root.TryGetProperty("children", out var top))
                foreach (var c in top.EnumerateArray()) Walk(c, label);
        return added;
    }

    private void ShowImportDialog()
    {
        var sources = FindBrowserSources();
        var panel = new StackPanel { Margin = new Thickness(22), Width = 400 };
        var title = new TextBlock { Text = "Importuj zakładki", FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };
        title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        panel.Children.Add(title);

        var boxes = new List<(CheckBox Box, ImportSource Src)>();
        foreach (var src in sources)
        {
            var cb = new CheckBox { Content = src.Label, IsChecked = true, Margin = new Thickness(0, 4, 0, 4), FontSize = 13 };
            cb.SetResourceReference(Control.ForegroundProperty, "FgBrush");
            boxes.Add((cb, src));
            panel.Children.Add(cb);
        }
        var info = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 10, 0, 14),
            Text = sources.Count == 0
                ? "Nie znaleziono zakładek w Chrome, Edge, Brave, Vivaldi ani Operze. Firefox: wyeksportuj zakładki do pliku HTML i użyj przycisku „Z pliku HTML…”."
                : "Zakładki zostaną zaimportowane razem z folderami. Przeglądarka może być otwarta. Firefox: wyeksportuj zakładki do pliku HTML i użyj „Z pliku HTML…”.",
        };
        info.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
        panel.Children.Add(info);

        var go = new Button { Content = "Importuj zaznaczone", Height = 32, Padding = new Thickness(14, 0, 14, 0), IsDefault = true, Margin = new Thickness(0, 0, 8, 0), IsEnabled = sources.Count > 0 };
        var file = new Button { Content = "Z pliku HTML…", Height = 32, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Anuluj", Height = 32, Padding = new Thickness(14, 0, 14, 0), IsCancel = true };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(go); row.Children.Add(file); row.Children.Add(cancel);
        panel.Children.Add(row);

        var win = new Window
        {
            Title = "Import zakładek", SizeToContent = SizeToContent.WidthAndHeight, Owner = this, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Content = panel,
        };
        win.SetResourceReference(BackgroundProperty, "WindowBrush");
        go.Click += (_, _) =>
        {
            var total = 0;
            var errors = new List<string>();
            foreach (var (box, src) in boxes.Where(x => x.Box.IsChecked == true))
            {
                try { total += ImportChromiumBookmarks(src.Path); }
                catch (Exception ex) { errors.Add(src.Label + ": " + ex.Message); }
            }
            BookmarksChanged();
            win.Close();
            MessageBox.Show("Zaimportowano zakładek: " + total + (errors.Count > 0 ? "\n\nBłędy:\n" + string.Join("\n", errors) : ""), "Import zakładek", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        file.Click += (_, _) => { win.Close(); ImportBookmarks(); };
        win.ShowDialog();
    }

    // ---------- tapeta strony startowej (własny obraz) ----------

    private void PickWallpaper(CoreWebView2 cw)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Obrazy|*.jpg;*.jpeg;*.png;*.webp;*.bmp|Wszystkie pliki|*.*", Title = "Wybierz tapetę" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
            if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".bmp")) { Post(cw, new { t = "toast", text = "Obsługiwane formaty: JPG, PNG, WEBP, BMP" }); return; }
            if (new FileInfo(dlg.FileName).Length > 40_000_000) { Post(cw, new { t = "toast", text = "Plik jest za duży (limit 40 MB)" }); return; }
            foreach (var old in Directory.GetFiles(AppData.Dir, "wallpaper.*")) { try { File.Delete(old); } catch { } }
            var name = "wallpaper" + ext;
            File.Copy(dlg.FileName, Path.Combine(AppData.Dir, name), true);
            S.WallpaperFile = name;
            S.StoreWallpaper = "";
            S.WallpaperVer++;
            S.Wallpaper = "custom";
            SaveSettings();
            ApplyEverywhere();
            Post(cw, new { t = "wall", file = S.WallpaperFile, ver = S.WallpaperVer, wallpaper = S.Wallpaper });
        }
        catch (Exception ex) { Post(cw, new { t = "toast", text = "Nie udało się ustawić tapety: " + ex.Message }); }
    }

    // ---------- zgodność z logowaniem Google (przedstawianie się jak zwykły Edge) ----------

    private static string BrowserMajor()
    {
        var v = _env?.BrowserVersionString ?? "124.0.0.0";
        var i = v.IndexOf('.');
        return i > 0 ? v[..i] : v;
    }

    private static string ChUaHeader() =>
        "\"Chromium\";v=\"" + BrowserMajor() + "\", \"Microsoft Edge\";v=\"" + BrowserMajor() + "\", \"Not-A.Brand\";v=\"99\"";

    private static string ClientHintsJs()
    {
        var major = BrowserMajor();
        var full = _env?.BrowserVersionString ?? (major + ".0.0.0");
        return "(function(){try{var d=navigator.userAgentData;if(!d)return;var b=[{brand:'Chromium',version:'" + major + "'},{brand:'Microsoft Edge',version:'" + major + "'},{brand:'Not-A.Brand',version:'99'}];" +
               "var p=Object.getPrototypeOf(d);Object.defineProperty(p,'brands',{get:function(){return b;},configurable:true});" +
               "var o=p.getHighEntropyValues;if(o){p.getHighEntropyValues=function(h){return o.call(this,h).then(function(r){r.brands=b;" +
               "if(r.fullVersionList){r.fullVersionList=[{brand:'Chromium',version:'" + full + "'},{brand:'Microsoft Edge',version:'" + full + "'},{brand:'Not-A.Brand',version:'99.0.0.0'}];}return r;});};}}catch(e){}})();";
    }

    // ---------- styl interfejsu: klasyczny / Air ----------

    private CornerRadius? _abRadius;
    private double _abMax = double.PositiveInfinity;
    private Thickness? _stripMargin;
    private bool _tabBarShown = true;

    private void ArrangeLumenRows(bool lumen)
    {
        if (_fs) return;
        var toolH = lumen ? 56 : S.Density == "compact" ? 40 : S.Density == "comfy" ? 52 : 46;
        var winPanel = MinBtn.Parent as Panel;
        if (lumen)
        {
            Grid.SetRow(ToolBarGrid, 0);
            Grid.SetRow(TitleBar, 1);
            RootGrid.RowDefinitions[0].Height = new GridLength(toolH);
            var show = S.TabLayout == "top" && (_tabs.Count > 1 || S.AlwaysTabBar);
            _tabBarShown = show;
            ToolRow.Height = new GridLength(show ? 38 : 0);
            if (winPanel != null && !ReferenceEquals(winPanel.Parent, ToolBarGrid))
            {
                (winPanel.Parent as Panel)?.Children.Remove(winPanel);
                if (ToolBarGrid.ColumnDefinitions.Count < 4) ToolBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                Grid.SetColumn(winPanel, 3);
                ToolBarGrid.Children.Add(winPanel);
            }
        }
        else
        {
            Grid.SetRow(ToolBarGrid, 1);
            Grid.SetRow(TitleBar, 0);
            RootGrid.RowDefinitions[0].Height = new GridLength(44);
            _tabBarShown = true;
            if (winPanel != null && ReferenceEquals(winPanel.Parent, ToolBarGrid))
            {
                ToolBarGrid.Children.Remove(winPanel);
                Grid.SetColumn(winPanel, 3);
                TitleBar.Children.Add(winPanel);
                if (ToolBarGrid.ColumnDefinitions.Count > 3) ToolBarGrid.ColumnDefinitions.RemoveAt(3);
            }
        }
    }

    private readonly Dictionary<object, int> _rowAnim = new();

    /// <summary>Płynna zmiana wysokości wiersza (np. pojawianie się paska kart).</summary>
    private void AnimateRow(RowDefinition row, double to, int ms)
    {
        var from = row.Height.Value;
        if (!S.Animations || Math.Abs(from - to) < 0.5) { row.Height = new GridLength(to); return; }
        var token = _rowAnim.TryGetValue(row, out var n) ? n + 1 : 1;
        _rowAnim[row] = token;
        var start = DateTime.UtcNow;
        EventHandler? h = null;
        h = (_, _) =>
        {
            if (_rowAnim.TryGetValue(row, out var cur) && cur != token) { CompositionTarget.Rendering -= h!; return; }
            var t = Math.Min(1, (DateTime.UtcNow - start).TotalMilliseconds / ms);
            var e = 1 - Math.Pow(1 - t, 3);
            row.Height = new GridLength(from + (to - from) * e);
            if (t >= 1) CompositionTarget.Rendering -= h!;
        };
        CompositionTarget.Rendering += h;
    }

    private void UpdateTabBarVisibility()
    {
        if (S.UiStyle is not ("lumen" or "float") || _fs) { _tabBarShown = true; return; }
        var want = S.TabLayout == "top" && (_tabs.Count > 1 || S.AlwaysTabBar);
        if (want == _tabBarShown) return;
        _tabBarShown = want;
        AnimateRow(ToolRow, want ? 34 : 0, 220);
    }

    private void ApplyUiStyle()
    {
        var lumen = S.UiStyle == "lumen";
        var prisma = S.UiStyle == "prisma";
        var flo = S.UiStyle == "float";
        var top = lumen || flo;
        var chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(this);
        if (chrome != null && !_fs) chrome.CaptionHeight = top ? 0 : 44;
        LoadBar.Visibility = top ? Visibility.Collapsed : Visibility.Visible;
        LogoImg.Visibility = top ? Visibility.Collapsed : Visibility.Visible;
        if (prisma) { TitleBar.Background = Brushes.Transparent; ToolBarGrid.Background = Brushes.Transparent; }
        else
        {
            TitleBar.SetResourceReference(Panel.BackgroundProperty, "BarBrush");
            ToolBarGrid.SetResourceReference(Panel.BackgroundProperty, "ToolBrush");
        }
        ToolBarGrid.Margin = prisma ? new Thickness(10, 2, 10, 6) : new Thickness(0);
        ArrangeLumenRows(top);
        if ((AddressBox.Parent as FrameworkElement)?.Parent is Border ab)
        {
            _abRadius ??= ab.CornerRadius;
            var wmax = S.AddressWidth switch { "full" => double.PositiveInfinity, "medium" => 760.0, "narrow" => 520.0, _ => lumen ? 960.0 : flo ? 860.0 : prisma ? 820.0 : double.PositiveInfinity };
            ab.BeginAnimation(FrameworkElement.MaxWidthProperty, null);
            ab.MaxWidth = wmax;
            _abMax = wmax;
            ab.HorizontalAlignment = HorizontalAlignment.Stretch;
            ab.MinHeight = lumen ? 40 : flo ? 38 : prisma ? 36 : 32;
            ab.CornerRadius = ShapeRadius(lumen ? new CornerRadius(14) : flo ? new CornerRadius(11) : prisma ? new CornerRadius(20) : _abRadius.Value);
            if (_fill != null) _fill.CornerRadius = ab.CornerRadius;
            AddressBox.FontSize = top ? 14.5 : 13.5;
            FitAddress();
            _stripMargin ??= TabStrip.Margin;
            TabStrip.Margin = flo ? new Thickness(10, 0, 0, 0) : _stripMargin.Value;
        }
        if (!AddressBox.IsKeyboardFocusWithin) SetAddressText(_addrFull);
        AddressBox.TextAlignment = top && !AddressBox.IsKeyboardFocusWithin ? TextAlignment.Center : TextAlignment.Left;
        if (!_fs) WebHost.Margin = flo ? new Thickness(0) : lumen ? new Thickness(2, 0, 2, 2) : prisma ? new Thickness(10, 0, 10, 10) : new Thickness(6, 0, 6, 6);
        SidePanel.Margin = flo ? new Thickness(0) : lumen ? new Thickness(0, 0, 0, 2) : prisma ? new Thickness(10, 0, 0, 10) : new Thickness(6, 0, 0, 6);
        SidePanel.CornerRadius = top ? new CornerRadius(0) : prisma ? new CornerRadius(22) : new CornerRadius(16);
    }

    private CornerRadius ShapeRadius(CornerRadius fallback) => S.SearchShape switch
    {
        "pill" => new CornerRadius(20),
        "round" => new CornerRadius(13),
        "soft" => new CornerRadius(8),
        "square" => new CornerRadius(2),
        _ => fallback,
    };

    private void ApplyStylePreset()
    {
        var th = S.Theme;
        if (S.UiStyle == "lumen")
        {
            S.AlwaysTabBar = false;
            if (!th.StartsWith("lumen-", StringComparison.Ordinal)) { S.Theme = "lumen-light"; S.Accent = "#0A84FF"; }
            S.TabLayout = "top"; S.Density = "normal"; S.TabStyle = "lumen"; S.IconPack = "line";
            S.Wallpaper = "theme"; S.ShowTitle = false; S.ShowClock = false; S.ShowTiles = true; S.ShowWidgets = false; S.ShowSearch = true;
            S.BookmarksBar = "newtab"; S.Transparency = true; S.AddressWidth = "auto"; S.SearchPos = "center";
            S.ToolbarLeft = new List<string> { "sidebar", "back", "forward", "reload" };
            S.ToolbarRight = new List<string> { "download", "reader", "share", "newtab", "overview", "menu" };
        }
        else if (S.UiStyle == "prisma")
        {
            if (!th.StartsWith("prisma-", StringComparison.Ordinal)) { S.Theme = "prisma-night"; S.Accent = "#8B7BFF"; }
            S.TabLayout = "top"; S.Density = "comfy"; S.TabStyle = "pill"; S.IconPack = "line";
            S.Wallpaper = "theme"; S.ShowTitle = false; S.ShowClock = true; S.ShowTiles = true; S.ShowWidgets = true; S.ShowSearch = true;
            S.BookmarksBar = "newtab"; S.Transparency = true; S.AddressWidth = "auto"; S.SearchPos = "center"; S.AnimBg = "aurora";
            S.ToolbarLeft = new List<string> { "back", "forward", "reload", "home" };
            S.ToolbarRight = new List<string> { "palette", "download", "menu" };
        }
        else if (S.UiStyle == "float")
        {
            if (!th.StartsWith("float-", StringComparison.Ordinal)) { S.Theme = "float-light"; S.Accent = "#2F7CF6"; }
            S.TabLayout = "top"; S.Density = "comfy"; S.TabStyle = "float"; S.IconPack = "line"; S.AlwaysTabBar = true;
            S.Wallpaper = "theme"; S.ShowTitle = false; S.ShowClock = true; S.ShowTiles = true; S.ShowWidgets = false; S.ShowSearch = true;
            S.BookmarksBar = "newtab"; S.Transparency = true; S.AddressWidth = "auto"; S.SearchPos = "center";
            S.ToolbarLeft = new List<string> { "sidebar", "back", "forward", "reload" };
            S.ToolbarRight = new List<string> { "download", "reader", "newtab", "menu" };
        }
        else
        {
            if (th.StartsWith("float-", StringComparison.Ordinal) || th.StartsWith("lumen-", StringComparison.Ordinal) || th.StartsWith("prisma-", StringComparison.Ordinal)) { S.Theme = "crystal"; S.Accent = "#4F8CFF"; }
            S.TabLayout = "top"; S.Density = "normal"; S.Wallpaper = "theme";
            S.ShowTitle = true; S.ShowClock = true; S.ShowTiles = true; S.ShowWidgets = true;
            S.ToolbarLeft = new List<string> { "back", "forward", "reload", "home" };
            S.ToolbarRight = new List<string> { "media", "download", "menu" };
        }
        SaveSettings();
    }

    private void RailHome_Click(object sender, RoutedEventArgs e) => HomeBtn_Click(sender, e);
    private void RailBm_Click(object sender, RoutedEventArgs e) => _ = AddTabAsync("gb://bookmarks");
    private void RailHist_Click(object sender, RoutedEventArgs e) => _ = AddTabAsync("gb://history");
    private void RailDl_Click(object sender, RoutedEventArgs e) => ShowDownloads();
    private void RailSet_Click(object sender, RoutedEventArgs e) => _ = AddTabAsync("gb://settings");

    private void ReorderBookmark(string id, string beforeId)
    {
        var b = _store.Bookmarks.FirstOrDefault(x => x.Id == id);
        var t = _store.Bookmarks.FirstOrDefault(x => x.Id == beforeId);
        if (b == null || t == null || b == t) return;
        _store.Bookmarks.Remove(b);
        _store.Bookmarks.Insert(_store.Bookmarks.IndexOf(t), b);
        b.Folder = t.Folder;
        BookmarksChanged();
    }
}
