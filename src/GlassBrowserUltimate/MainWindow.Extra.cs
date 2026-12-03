using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    // ---------- układ kart: góra albo bok (jak w Zen / Arc) ----------

    private void ApplyLayout()
    {
        var side = S.TabLayout == "side";
        SidePanel.Visibility = side ? Visibility.Visible : Visibility.Collapsed;
        SideCol.Width = side ? new GridLength(S.SideCompact ? 64 : 250) : new GridLength(0);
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
        ApplyAll();
    }

    // ---------- profile (osobne ciasteczka i dane stron) ----------

    private readonly Dictionary<string, CoreWebView2Environment> _profileEnvs = new();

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

    private readonly HashSet<string> _certAllowed = new(StringComparer.OrdinalIgnoreCase);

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
                SaveSettings(); ApplyAll();
                Post(cw, new { t = "customs", items = S.CustomThemes, theme = S.Theme });
                return true;
            }
            case "ct-del":
            {
                var id = Str(r, "id");
                S.CustomThemes.RemoveAll(x => x.Id == id);
                Themes.SetCustom(S.CustomThemes);
                if (S.Theme == id) S.Theme = "crystal";
                SaveSettings(); ApplyAll();
                Post(cw, new { t = "customs", items = S.CustomThemes, theme = S.Theme });
                return true;
            }
            case "ct-use":
            {
                var id = Str(r, "id");
                var ct = S.CustomThemes.FirstOrDefault(x => x.Id == id);
                if (ct == null) return true;
                S.Theme = ct.Id; S.Accent = ct.Accent;
                SaveSettings(); ApplyAll();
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
                    var msg = "Masz najnowszą wersję (" + Updater.Current.ToString(3) + ").";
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
        ShowUpdateBar("Dostępna nowa wersja " + u.Version + " (obecna: " + Updater.Current.ToString(3) + "). Pobrać teraz?",
            ("Pobierz i zainstaluj", () => _ = DownloadUpdateAsync()),
            ("Później", HideUpdateBar),
            ("Pomiń tę wersję", () => { S.SkippedVersion = u.Version; SaveSettings(); HideUpdateBar(); }));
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
            _updFile = await Updater.DownloadAsync(_upd, p => Dispatcher.Invoke(() => UpdProgress.Value = p * 100));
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
        _closing = true;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (_installOnExit && _updFile.Length > 0)
        {
            try { Updater.Install(_updFile, AppData.Portable); } catch { }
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
}
