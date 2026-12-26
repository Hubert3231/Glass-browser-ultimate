using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    // Skróty, które strona przekazuje do przeglądarki (WebView2 przechwytuje klawisze).
    private static readonly HashSet<string> ShortcutKeys = new()
    {
        "f11", "ctrl+shift+a", "ctrl+shift+p", "ctrl+t", "ctrl+n", "ctrl+shift+b", "ctrl+shift+n", "ctrl+w", "ctrl+shift+t", "ctrl+l", "f6", "ctrl+tab", "ctrl+shift+tab", "ctrl+d", "ctrl+shift+o",
        "ctrl+h", "ctrl+j", "ctrl+f", "ctrl+comma", "alt+home", "ctrl+1", "ctrl+2", "ctrl+3", "ctrl+4", "ctrl+5", "ctrl+6", "ctrl+7", "ctrl+8", "ctrl+9",
    };

    private const string ShortcutJs = """
        (function(){
          var ok={'f11':1,'ctrl+shift+a':1,'ctrl+shift+p':1,'ctrl+t':1,'ctrl+n':1,'ctrl+shift+b':1,'ctrl+shift+n':1,'ctrl+w':1,'ctrl+shift+t':1,'ctrl+l':1,'f6':1,'ctrl+tab':1,'ctrl+shift+tab':1,'ctrl+d':1,'ctrl+shift+o':1,'ctrl+h':1,'ctrl+j':1,'ctrl+f':1,'ctrl+comma':1,'alt+home':1};
          for(var i=1;i<10;i++)ok['ctrl+'+i]=1;
          window.addEventListener('keydown',function(e){
            var k=e.key; if(!k) return;
            var NM={'ArrowLeft':'left','ArrowRight':'right','ArrowUp':'up','ArrowDown':'down','PageUp':'prior','PageDown':'next','Enter':'return','Backspace':'back','+':'plus','=':'plus','-':'minus',',':'comma','.':'oemperiod',' ':'space'};
            k=NM[k]||k.toLowerCase();
            var c=(e.ctrlKey?'ctrl+':'')+(e.altKey?'alt+':'')+(e.shiftKey?'shift+':'')+k;
            if(ok[c]||(window.__gbKeys&&window.__gbKeys[c])){e.preventDefault();window.chrome.webview.postMessage('k:'+c);}
          },true);
        })();
        """;

    private static readonly HashSet<string> BlockerKeys = new() { "BlockAds", "BlockTrackers", "CosmeticFilter", "YoutubeAds", "DisabledSites", "CustomRules", "GoogleCompat" };

    // ---------- środowisko prywatne ----------

    private async Task<CoreWebView2Environment?> GetPrivEnvAsync()
    {
        if (_privEnv != null) return _privEnv;
        try
        {
            CleanupPrivateDirs();
            _privDir = Path.Combine(Path.GetTempPath(), "gbu-private-" + Guid.NewGuid().ToString("N"));
            _privEnv = await CoreWebView2Environment.CreateAsync(null, _privDir, MakeOptions());
        }
        catch { }
        return _privEnv;
    }

    private void CleanupPrivateDirs()
    {
        try
        {
            foreach (var d in Directory.GetDirectories(Path.GetTempPath(), "gbu-private-*"))
                if (d != _privDir) { try { Directory.Delete(d, true); } catch { } }
        }
        catch { }
    }

    // ---------- podłączanie karty ----------

    private static void Post(CoreWebView2? cw, object message)
    {
        try { cw?.PostWebMessageAsJson(JsonSerializer.Serialize(message)); } catch { }
    }

    private void PushToInternal(object message)
    {
        foreach (var t in _tabs.ToList())
        {
            var cw = t.View.CoreWebView2;
            if (cw != null && cw.Source.StartsWith("https://gb.internal/", StringComparison.OrdinalIgnoreCase)) Post(cw, message);
        }
    }

    private void WireTab(BrowserTab tab)
    {
        var cw = tab.View.CoreWebView2;
        cw.Settings.IsStatusBarEnabled = false;
        cw.Settings.IsGeneralAutofillEnabled = S.Autofill;
        cw.Settings.IsPasswordAutosaveEnabled = S.SavePasswords && !tab.Private;
        try { cw.Profile.PreferredColorScheme = Themes.Get(S.Theme).Dark ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light; } catch { }

        cw.DocumentTitleChanged += (_, _) =>
        {
            var title = cw.DocumentTitle;
            if (string.IsNullOrWhiteSpace(title) || title.StartsWith("https://gb.internal", StringComparison.OrdinalIgnoreCase)) title = tab.Private ? "Prywatna karta" : "Nowa karta";
            tab.TitleText.Text = title;
            tab.Header.ToolTip = title;
            if (tab == _current) Title = title + (_privateWindow ? " – Prywatne" : "") + " – Glass Browser Ultimate";
        };

        cw.SourceChanged += (_, _) =>
        {
            if (Uri.TryCreate(cw.Source, UriKind.Absolute, out var u)) tab.TopHost = u.Host;
            if (tab == _current) { UpdateAddress(); UpdateStar(); UpdateShield(); UpdateTranslateIcon(); UpdateBmBarVisibility(); }
        };

        cw.HistoryChanged += (_, _) => { if (tab == _current) UpdateNav(); };
        cw.NavigationStarting += (_, e) => OnNavStarting(tab, cw, e);
        cw.NavigationCompleted += (_, e) =>
        {
            tab.Loading = false;
            if (HandleUpgradeResult(tab, cw, e)) return;
            if (!e.IsSuccess && HandleNetworkError(tab, cw, e)) return;
            if (e.IsSuccess && tab == _current) _ = DelayedThumbAsync(tab);
            if (e.IsSuccess) ApplySiteZoom(tab);
            if (tab == _current) { UpdateReloadIcon(); SetLoadBar(false); UpdateNav(); UpdateStar(); UpdateAddress(); }
            if (e.IsSuccess && !tab.Private) _store.AddHistory(cw.Source, cw.DocumentTitle);
            if (e.IsSuccess && cw.Source.StartsWith("http", StringComparison.OrdinalIgnoreCase)) _ = DetectLanguageAsync(tab, cw);
        };

        cw.NewWindowRequested += async (_, e) =>
        {
            if (S.BlockPopups && !e.IsUserInitiated && !Sites.IsMessenger(tab.TopHost)) { e.Handled = true; return; }
            var deferral = e.GetDeferral();
            try
            {
                var created = await CreateTabAsync(tab.Private, tab.ProfileId);
                if (created?.View.CoreWebView2 != null)
                {
                    e.NewWindow = created.View.CoreWebView2;
                    e.Handled = true;
                    PlaceNextTo(created, tab);
                }
            }
            finally { deferral.Complete(); }
        };

        cw.WindowCloseRequested += (_, _) => Dispatcher.BeginInvoke(new Action(() => CloseTab(tab)));
        ApplyPageTheme(cw);
        _ = RefreshKeyScriptAsync(tab);
            tab.View.ZoomFactorChanged += (_, _) => RememberZoom(tab);
            cw.ContainsFullScreenElementChanged += (_, _) => { if (!_fsManual) SetFullscreen(cw.ContainsFullScreenElement); };
        cw.WebMessageReceived += (_, e) => OnWebMessage(tab, cw, e);
        _ = HookPageToolsAsync(tab, cw);
        cw.FaviconChanged += async (_, _) =>
        {
            var host = FaviconCache.Key(tab.TopHost);
            var had = FaviconCache.Has(host);
            await LoadFaviconAsync(tab, cw);
            if (!had && FaviconCache.Has(host) && _store.Bookmarks.Any(b => FaviconCache.HostOf(b.Url) == host)) RefreshBookmarksBar();
        };
        cw.PermissionRequested += (_, e) => OnPermission(e);
        cw.ServerCertificateErrorDetected += (_, e) => OnCertError(tab, e);
        try { cw.Settings.IsReputationCheckingRequired = true; } catch { }
        ApplyTracking(tab);
        cw.IsDocumentPlayingAudioChanged += (_, _) => { tab.Playing = cw.IsDocumentPlayingAudio; tab.LastAudible = DateTime.UtcNow; UpdateAudioIcon(tab); };
        cw.DownloadStarting += (_, e) => OnDownload(e);

        cw.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        cw.WebResourceRequested += (_, e) => OnResource(tab, e);

        _ = InstallScriptsAsync(tab);
    }

    private void OnNavStarting(BrowserTab tab, CoreWebView2 cw, CoreWebView2NavigationStartingEventArgs e)
    {
        tab.LastNavUrl = e.Uri;
        var fromHost = tab.TopHost;
        if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var u)) tab.TopHost = u.Host;

        if (u != null && (u.Scheme == "http" || u.Scheme == "https") && IsFocusBlocked(u.Host))
        {
            tab.TopHost = fromHost;
            e.Cancel = true;
            var blocked = u.AbsoluteUri;
            Dispatcher.BeginInvoke(new Action(() => cw.Navigate("https://gb.internal/focus?u=" + Uri.EscapeDataString(blocked))));
            return;
        }

        if (S.MessengerLinksNewTab && e.IsUserInitiated && !e.IsRedirected && u != null && (u.Scheme == "http" || u.Scheme == "https") && Sites.IsMessenger(fromHost))
        {
            var target = u;
            var wrapped = false;
            if (u.Host.StartsWith("l.", StringComparison.OrdinalIgnoreCase) && u.AbsolutePath.StartsWith("/l.php", StringComparison.OrdinalIgnoreCase))
            {
                var real = System.Web.HttpUtility.ParseQueryString(u.Query)["u"];
                if (!string.IsNullOrEmpty(real) && Uri.TryCreate(real, UriKind.Absolute, out var ru)) { target = ru; wrapped = true; }
            }
            if (wrapped || !Sites.IsMessenger(u.Host))
            {
                tab.TopHost = fromHost;
                e.Cancel = true;
                _ = AddTabAsync(target.AbsoluteUri);
                return;
            }
        }

        if (TryUpgradeHttps(tab, cw, e.Uri)) { e.Cancel = true; return; }

        if (S.StripParams && !e.IsRedirected)
        {
            var clean = Blocker.CleanUrl(e.Uri);
            if (clean != null && clean != e.Uri)
            {
                e.Cancel = true;
                Dispatcher.BeginInvoke(new Action(() => cw.Navigate(clean)));
                return;
            }
        }

        tab.Loading = true;
        tab.Blocked = 0;
        tab.NeedsTranslate = false;
        tab.MediaSeen = false;
        if (tab == _current) { UpdateReloadIcon(); SetLoadBar(true); UpdateShield(); }
    }

    private static async Task LoadFaviconAsync(BrowserTab tab, CoreWebView2 cw)
    {
        try
        {
            using var stream = await cw.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
            if (stream == null) return;
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var bytes = ms.ToArray();
            if (!tab.Private && tab.TopHost.Length > 0) FaviconCache.Save(FaviconCache.Key(tab.TopHost), bytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = new MemoryStream(bytes);
            bmp.EndInit();
            bmp.Freeze();
            tab.Favicon.Source = bmp;
            tab.Favicon.Visibility = Visibility.Visible;
        }
        catch
        {
            if (!tab.Pinned) tab.Favicon.Visibility = Visibility.Collapsed;
        }
    }

    private async Task DetectLanguageAsync(BrowserTab tab, CoreWebView2 cw)
    {
        try
        {
            if (Translator.IsTranslated(cw.Source) || cw.Source.Contains("gb.internal"))
            {
                tab.NeedsTranslate = false;
                if (tab == _current) UpdateTranslateIcon();
                return;
            }
            var raw = await cw.ExecuteScriptAsync("(document.documentElement.lang||'')");
            var lang = (JsonSerializer.Deserialize<string>(raw) ?? "").Trim().ToLowerInvariant();
            if (lang.Length >= 2) lang = lang[..2];
            var need = lang.Length == 2 && lang != S.TranslateTo;
            tab.NeedsTranslate = need;
            if (tab == _current) UpdateTranslateIcon();
            if (need && S.AutoTranslate)
            {
                var url = Translator.ToTranslated(cw.Source, S.TranslateTo);
                if (url != null) cw.Navigate(url);
            }
        }
        catch { }
    }

    // ---------- uprawnienia stron (kamera, mikrofon, powiadomienia – komunikatory) ----------

    private static string? PermLabel(CoreWebView2PermissionKind kind) => kind switch
    {
        CoreWebView2PermissionKind.Microphone => "mikrofonu",
        CoreWebView2PermissionKind.Camera => "kamery",
        CoreWebView2PermissionKind.Geolocation => "lokalizacji",
        CoreWebView2PermissionKind.Notifications => "powiadomień",
        CoreWebView2PermissionKind.ClipboardRead => "odczytu schowka",
        _ => null,
    };

    private void OnPermission(CoreWebView2PermissionRequestedEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var u)) return;
        if (u.Host == "gb.internal") { e.State = CoreWebView2PermissionState.Allow; e.Handled = true; return; }
        var label = PermLabel(e.PermissionKind);
        if (label == null) return;

        var host = SiteKey(u.Host);
        var key = host + "|" + e.PermissionKind;
        if (S.Permissions.TryGetValue(key, out var saved))
        {
            e.State = saved == "allow" ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny;
            e.Handled = true;
            return;
        }

        var call = e.PermissionKind is CoreWebView2PermissionKind.Microphone or CoreWebView2PermissionKind.Camera or CoreWebView2PermissionKind.Notifications;
        if (call && S.AutoAllowCalls && Sites.IsMessenger(u.Host))
        {
            e.State = CoreWebView2PermissionState.Allow;
            e.Handled = true;
            return;
        }

        var deferral = e.GetDeferral();
        Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                var answer = AskPermission(host, label);
                if (answer == "allow") { e.State = CoreWebView2PermissionState.Allow; S.Permissions[key] = "allow"; SaveSettings(); }
                else if (answer == "deny") { e.State = CoreWebView2PermissionState.Deny; S.Permissions[key] = "deny"; SaveSettings(); }
                else e.State = CoreWebView2PermissionState.Deny;
                e.Handled = true;
            }
            finally { deferral.Complete(); }
        }));
    }

    // ---------- skrypty wstrzykiwane (skróty, bloker) ----------

    private async Task InstallScriptsAsync(BrowserTab tab)
    {
        if (tab.View.CoreWebView2 is not { } cw) return;
        foreach (var id in tab.ScriptIds.ToList()) { try { cw.RemoveScriptToExecuteOnDocumentCreated(id); } catch { } }
        tab.ScriptIds.Clear();
        try
        {
            tab.ScriptIds.Add(await cw.AddScriptToExecuteOnDocumentCreatedAsync(ShortcutJs));
            tab.ScriptIds.Add(await cw.AddScriptToExecuteOnDocumentCreatedAsync(Blocker.BuildScript(S)));
            tab.ScriptIds.Add(await cw.AddScriptToExecuteOnDocumentCreatedAsync(MediaHookJs));
            if (S.GoogleCompat) tab.ScriptIds.Add(await cw.AddScriptToExecuteOnDocumentCreatedAsync(ClientHintsJs()));
            foreach (var us in StoreManager.UserScripts(S)) { try { tab.ScriptIds.Add(await cw.AddScriptToExecuteOnDocumentCreatedAsync(us)); } catch { } }
        }
        catch { }
    }

    private void ReinstallScripts()
    {
        foreach (var t in _tabs.ToList()) _ = InstallScriptsAsync(t);
    }

    // ---------- blokowanie żądań i strony wewnętrzne ----------

    private void OnResource(BrowserTab tab, CoreWebView2WebResourceRequestedEventArgs e)
    {
        if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri)) return;
        if (uri.Host == "gb.internal") { ServeInternal(tab, uri, e); return; }

        if (S.GoogleCompat)
        {
            try { e.Request.Headers.SetHeader("sec-ch-ua", ChUaHeader()); } catch { }
        }

        var top = tab.TopHost;
        if (top.Length > 0 && (Blocker.IsBypass(top) || IsSiteDisabled(SiteKey(top)))) return;

        if (S.Gpc && !Blocker.IsBypass(uri.Host))
        {
            try { e.Request.Headers.SetHeader("Sec-GPC", "1"); e.Request.Headers.SetHeader("DNT", "1"); } catch { }
        }

        if (_blocker.Check(uri, top.Length > 0 ? top : null, S) == Verdict.Allow) return;

        e.Response = tab.Env!.CreateWebResourceResponse(null, 403, "Blocked", "");
        tab.Blocked++;
        S.TotalBlocked++;
        RecordBlocked(uri.Host);
        if (tab == _current) UpdateShield();
    }

    private void ServeInternal(BrowserTab tab, Uri uri, CoreWebView2WebResourceRequestedEventArgs e)
    {
        var path = uri.AbsolutePath.Trim('/').ToLowerInvariant();

        if (path.StartsWith("fav/", StringComparison.Ordinal))
        {
            var host = path[4..];
            if (host.EndsWith(".png")) host = host[..^4];
            var data = FaviconCache.Read(host);
            if (data == null)
            {
                _ = FaviconCache.EnsureAsync(host, () => Dispatcher.BeginInvoke(new Action(() => PushToInternal(new { t = "favs" }))));
                e.Response = tab.Env!.CreateWebResourceResponse(null, 404, "Not Found", "");
                return;
            }
            var type = FaviconCache.ContentType(data) ?? "image/png";
            e.Response = tab.Env!.CreateWebResourceResponse(new MemoryStream(data), 200, "OK", "Content-Type: " + type + "\r\nCache-Control: max-age=600");
            return;
        }
        if (path == "store-file")
        {
            try
            {
                var f = StoreManager.FilePath(S, QueryValue(uri, "id"), QueryValue(uri, "f"));
                if (f == null) { e.Response = tab.Env!.CreateWebResourceResponse(null, 404, "Not Found", ""); return; }
                var ctype = Path.GetExtension(f).ToLowerInvariant() switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
                e.Response = tab.Env!.CreateWebResourceResponse(new MemoryStream(File.ReadAllBytes(f)), 200, "OK", "Content-Type: " + ctype + "\r\nCache-Control: max-age=3600");
            }
            catch { e.Response = tab.Env!.CreateWebResourceResponse(null, 404, "Not Found", ""); }
            return;
        }
        if (path == "wallpaper")
        {
            try
            {
                var f = Path.Combine(AppData.Dir, S.WallpaperFile ?? "");
                if (string.IsNullOrEmpty(S.WallpaperFile) || !File.Exists(f)) { e.Response = tab.Env!.CreateWebResourceResponse(null, 404, "Not Found", ""); return; }
                var type = Path.GetExtension(f).ToLowerInvariant() switch { ".png" => "image/png", ".webp" => "image/webp", ".bmp" => "image/bmp", _ => "image/jpeg" };
                e.Response = tab.Env!.CreateWebResourceResponse(new MemoryStream(File.ReadAllBytes(f)), 200, "OK", "Content-Type: " + type + "\r\nCache-Control: max-age=86400");
            }
            catch { e.Response = tab.Env!.CreateWebResourceResponse(null, 404, "Not Found", ""); }
            return;
        }
        if (path == "logo.png")
        {
            try
            {
                var res = Application.GetResourceStream(new Uri("pack://application:,,,/logo.png"));
                using var ms = new MemoryStream();
                res.Stream.CopyTo(ms);
                e.Response = tab.Env!.CreateWebResourceResponse(new MemoryStream(ms.ToArray()), 200, "OK", "Content-Type: image/png");
            }
            catch { e.Response = tab.Env!.CreateWebResourceResponse(null, 404, "Not Found", ""); }
            return;
        }

        string? html = path switch
        {
            "welcome" => Pages.Welcome(S),
            "cookies" => Pages.Cookies(S, ProfileLabel(tab)),
            "permissions" => Pages.Permissions(S),
            "store" => Pages.Store(S),
            "reading" => Pages.Reading(S),
            "focus" => Pages.Focus(S, QueryValue(uri, "u")),
            "collections" => Pages.Collections(S),
            "privacy" => Pages.Privacy(S),
            "offline" => Pages.Offline(S, QueryValue(uri, "k"), QueryValue(uri, "u"), QueryValue(uri, "d")),
            "warning" => Pages.Warning(S, QueryValue(uri, "k"), QueryValue(uri, "u"), QueryValue(uri, "d")),
            "" or "newtab" => Pages.NewTab(S, _store, _blocker),
            "settings" => Pages.SettingsPage(S, _blocker, _env?.BrowserVersionString ?? ""),
            "bookmarks" => Pages.BookmarksPage(S, _store),
            "history" => Pages.HistoryPage(S, _store),
            "diag" => DiagPage(),
            _ => null,
        };
        if (html == null)
        {
            e.Response = tab.Env!.CreateWebResourceResponse(null, 404, "Not Found", "");
            return;
        }
        var bytes = Encoding.UTF8.GetBytes(html);
        e.Response = tab.Env!.CreateWebResourceResponse(new MemoryStream(bytes), 200, "OK", "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
    }

    // ---------- wiadomości ze stron ----------

    private void OnWebMessage(BrowserTab tab, CoreWebView2 cw, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string? str = null;
        try { str = e.TryGetWebMessageAsString(); } catch { }
        if (str != null)
        {
            if (str.StartsWith("m:", StringComparison.Ordinal)) { OnMediaMessage(tab, str[2..]); return; }
            if (str.StartsWith("k:", StringComparison.Ordinal) && (ShortcutKeys.Contains(str[2..]) || IsCustomCombo(str[2..]))) HandleCombo(str[2..]);
            return;
        }
        if ((e.Source ?? "").StartsWith("https://gb.internal/", StringComparison.OrdinalIgnoreCase))
            HandleInternalMessage(tab, cw, e.WebMessageAsJson);
    }

    private void SaveSettings() => AppData.Save("settings.json", S);

    private void OnSettingChanged(string key)
    {
        if (key == "UiStyle") ApplyStylePreset();
        SaveSettings();
        ApplyEverywhere();
        PushToInternal(new { t = "glass", text = Dwm.LastInfo });
        if (key == "UiStyle") PushToInternal(new { t = "reload" });
        if (BlockerKeys.Contains(key))
        {
            if (key == "CustomRules") _blocker.SetCustom(S.CustomRules);
            foreach (var w in AllWindows()) w.ReinstallScripts();
        }
        foreach (var w in AllWindows()) w.UpdateBmBarVisibility();
        if (key is "Autofill" or "SavePasswords")
            foreach (var t in _tabs)
                if (t.View.CoreWebView2 is { } c)
                {
                    c.Settings.IsGeneralAutofillEnabled = S.Autofill;
                    c.Settings.IsPasswordAutosaveEnabled = S.SavePasswords && !t.Private;
                }
    }

    private void HandleInternalMessage(BrowserTab tab, CoreWebView2 cw, string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object || !r.TryGetProperty("t", out var tp)) return;
            if (HandleExtraMessage(tab, cw, tp.GetString() ?? "", r)) return;

            switch (tp.GetString())
            {
                case "set":
                {
                    var key = r.GetProperty("k").GetString() ?? "";
                    if (S.Apply(key, r.GetProperty("v"))) OnSettingChanged(key);
                    break;
                }
                case "act":
                    DoAction(tab, cw, r.GetProperty("a").GetString() ?? "");
                    break;
                case "bm-add":
                {
                    var url = ToUrl(r.GetProperty("url").GetString() ?? "");
                    var title = r.GetProperty("title").GetString() ?? url;
                    var folder = r.TryGetProperty("folder", out var fp) ? fp.GetString() ?? "" : "";
                    if (_store.FindBookmark(url) == null) _store.Bookmarks.Add(new Bookmark { Title = title, Url = url, Folder = folder });
                    BookmarksChanged();
                    break;
                }
                case "bm-edit":
                {
                    var id = r.GetProperty("id").GetString();
                    var b = _store.Bookmarks.FirstOrDefault(x => x.Id == id);
                    if (b != null)
                    {
                        b.Title = r.GetProperty("title").GetString() ?? b.Title;
                        b.Url = ToUrl(r.GetProperty("url").GetString() ?? b.Url);
                        if (r.TryGetProperty("folder", out var ef)) b.Folder = ef.GetString() ?? "";
                        BookmarksChanged();
                    }
                    break;
                }
                case "bm-del":
                {
                    var id = r.GetProperty("id").GetString();
                    _store.Bookmarks.RemoveAll(x => x.Id == id);
                    _store.SaveBookmarks();
                    _store.FlushIfDirty();
                    RefreshBookmarksBar();
                    UpdateStar();
                    break;
                }
                case "fld-add":
                {
                    var name = (r.GetProperty("name").GetString() ?? "").Trim();
                    if (name.Length > 0 && !_store.Folders.Contains(name)) { _store.Folders.Add(name); BookmarksChanged(); }
                    break;
                }
                case "fld-rename":
                {
                    var old = r.GetProperty("old").GetString() ?? "";
                    var name = (r.GetProperty("name").GetString() ?? "").Trim();
                    if (name.Length > 0 && name != old && !_store.Folders.Contains(name)) RenameFolder(old, name);
                    break;
                }
                case "fld-del": DeleteFolder(r.GetProperty("name").GetString() ?? ""); break;
                case "bm-move":
                {
                    var id = r.GetProperty("id").GetString();
                    var b = _store.Bookmarks.FirstOrDefault(x => x.Id == id);
                    if (b != null) { b.Folder = r.GetProperty("folder").GetString() ?? ""; BookmarksChanged(); }
                    break;
                }
                case "welcome-done":
                    S.WelcomeDone = true;
                    SaveSettings();
                    cw.Navigate(NewTabUrl);
                    break;
                case "bm-import": ShowImportDialog(); break;
                case "bm-export": ExportBookmarks(); break;
                case "hist-del": _store.RemoveHistory(r.GetProperty("url").GetString() ?? ""); _store.FlushIfDirty(); break;
                case "hist-clear": _store.ClearHistory(); _store.FlushIfDirty(); break;
                case "ext-list": _ = SendExtensionsAsync(cw); break;
                case "ext-toggle":
                {
                    var id = r.GetProperty("id").GetString() ?? "";
                    var on = r.GetProperty("on").GetBoolean();
                    _ = ToggleExtensionAsync(cw, id, on);
                    break;
                }
                case "ext-remove":
                {
                    var id = r.GetProperty("id").GetString() ?? "";
                    _ = RemoveExtensionAsync(cw, id);
                    break;
                }
            }
        }
        catch { }
    }

    private void DoAction(BrowserTab tab, CoreWebView2 cw, string action)
    {
        switch (action)
        {
            case "updateLists": _ = UpdateListsAsync(cw); break;
            case "clearData": _ = ClearDataAsync(cw); break;
            case "openDlFolder": OpenDownloadFolder(); break;
            case "pickWallpaper": PickWallpaper(cw); break;
            case "resetPerms": S.Permissions.Clear(); SaveSettings(); Post(cw, new { t = "toast", text = "Zapamiętane uprawnienia wyczyszczone" }); break;
            case "addExt": _ = AddExtensionAsync(cw); break;
            case "reset":
            {
                var def = new Settings();
                foreach (var p in typeof(Settings).GetProperties())
                    if (p.CanWrite) p.SetValue(S, p.GetValue(def));
                S.WelcomeDone = true;
                S.SettingsVersion = 2;
                SaveSettings();
                ApplyEverywhere();
                ReinstallScripts();
                cw.Reload();
                break;
            }
        }
    }

    // ---------- listy filtrów, dane, zakładki (import/eksport) ----------

    private async Task UpdateListsAsync(CoreWebView2 cw)
    {
        try
        {
            await _blocker.UpdateAsync(msg => Post(cw, new { t = "toast", text = msg }));
            await _blocker.LoadAsync(S.CustomRules);
            S.ListsUpdated = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            SaveSettings();
            Post(cw, new { t = "bsum", text = _blocker.Summary + " (aktualizacja: " + S.ListsUpdated + ")" });
            Post(cw, new { t = "toast", text = "Listy filtrów zaktualizowane" });
        }
        catch (Exception ex) { Post(cw, new { t = "toast", text = "Błąd aktualizacji: " + ex.Message }); }
    }

    private async Task ClearDataAsync(CoreWebView2 cw)
    {
        try
        {
            await cw.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllSite | CoreWebView2BrowsingDataKinds.DiskCache);
            Post(cw, new { t = "toast", text = "Dane przeglądania wyczyszczone" });
        }
        catch (Exception ex) { Post(cw, new { t = "toast", text = "Nie udało się wyczyścić: " + ex.Message }); }
    }

    private void ImportBookmarks()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Zakładki HTML (*.html;*.htm)|*.html;*.htm", Title = "Importuj zakładki" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var html = File.ReadAllText(dlg.FileName);
            var added = 0;
            var stack = new Stack<string>();
            var pending = "";
            var skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Pasek zakładek", "Bookmarks bar", "Bookmarks", "Zakładki", "Favorites bar", "Ulubione" };
            foreach (Match m in Regex.Matches(html, @"<H3[^>]*>(.*?)</H3>|<DL[^>]*>|</DL>|<A[^>]*?HREF=""([^""]+)""[^>]*>(.*?)</A>", RegexOptions.IgnoreCase | RegexOptions.Singleline))
            {
                var tag = m.Value;
                if (tag.StartsWith("<H3", StringComparison.OrdinalIgnoreCase))
                    pending = WebUtility.HtmlDecode(Regex.Replace(m.Groups[1].Value, "<.*?>", "")).Trim();
                else if (tag.StartsWith("<DL", StringComparison.OrdinalIgnoreCase))
                {
                    stack.Push(pending.Length > 0 ? pending : (stack.Count > 0 ? stack.Peek() : ""));
                    pending = "";
                }
                else if (tag.StartsWith("</DL", StringComparison.OrdinalIgnoreCase))
                {
                    if (stack.Count > 0) stack.Pop();
                }
                else
                {
                    var url = WebUtility.HtmlDecode(m.Groups[2].Value);
                    var title = WebUtility.HtmlDecode(Regex.Replace(m.Groups[3].Value, "<.*?>", "")).Trim();
                    if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase) || _store.FindBookmark(url) != null) continue;
                    var folder = stack.Count > 0 ? stack.Peek() : "";
                    if (skip.Contains(folder)) folder = "";
                    if (folder.Length > 0 && !_store.Folders.Contains(folder)) _store.Folders.Add(folder);
                    _store.Bookmarks.Add(new Bookmark { Title = string.IsNullOrWhiteSpace(title) ? url : title, Url = url, Folder = folder });
                    added++;
                }
            }
            BookmarksChanged();
            MessageBox.Show("Zaimportowano zakładek: " + added, "Zakładki", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) { MessageBox.Show("Nie udało się zaimportować: " + ex.Message, "Zakładki"); }
    }

    private void ExportBookmarks()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog { Filter = "Zakładki HTML (*.html)|*.html", FileName = "zakladki.html", Title = "Eksportuj zakładki" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var sb = new StringBuilder("<!DOCTYPE NETSCAPE-Bookmark-file-1>\n<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">\n<TITLE>Zakładki</TITLE>\n<H1>Zakładki</H1>\n<DL><p>\n");
            void Add(Bookmark b, string indent) =>
                sb.Append(indent).Append("<DT><A HREF=\"").Append(WebUtility.HtmlEncode(b.Url)).Append("\">").Append(WebUtility.HtmlEncode(b.Title)).Append("</A>\n");
            foreach (var f in _store.Folders)
            {
                sb.Append("    <DT><H3>").Append(WebUtility.HtmlEncode(f)).Append("</H3>\n    <DL><p>\n");
                foreach (var b in _store.Bookmarks.Where(x => x.Folder == f)) Add(b, "        ");
                sb.Append("    </DL><p>\n");
            }
            foreach (var b in _store.Bookmarks.Where(x => string.IsNullOrEmpty(x.Folder) || !_store.Folders.Contains(x.Folder))) Add(b, "    ");
            sb.Append("</DL><p>\n");
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
        }
        catch (Exception ex) { MessageBox.Show("Nie udało się wyeksportować: " + ex.Message, "Zakładki"); }
    }

    // ---------- rozszerzenia ----------

    private async Task SendExtensionsAsync(CoreWebView2 cw)
    {
        try
        {
            var list = await cw.Profile.GetBrowserExtensionsAsync();
            Post(cw, new { t = "ext", items = list.Select(x => new { id = x.Id, name = x.Name, enabled = x.IsEnabled }).ToList() });
        }
        catch { Post(cw, new { t = "ext", items = new List<string>() }); }
    }

    private async Task AddExtensionAsync(CoreWebView2 cw)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Wybierz folder rozpakowanego rozszerzenia" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            await cw.Profile.AddBrowserExtensionAsync(dlg.FolderName);
            Post(cw, new { t = "toast", text = "Dodano rozszerzenie" });
            await SendExtensionsAsync(cw);
        }
        catch (Exception ex) { Post(cw, new { t = "toast", text = "Nie udało się dodać: " + ex.Message }); }
    }

    private async Task ToggleExtensionAsync(CoreWebView2 cw, string id, bool on)
    {
        try
        {
            var list = await cw.Profile.GetBrowserExtensionsAsync();
            var ext = list.FirstOrDefault(x => x.Id == id);
            if (ext != null) await ext.EnableAsync(on);
        }
        catch { }
    }

    private async Task RemoveExtensionAsync(CoreWebView2 cw, string id)
    {
        try
        {
            var list = await cw.Profile.GetBrowserExtensionsAsync();
            var ext = list.FirstOrDefault(x => x.Id == id);
            if (ext != null) await ext.RemoveAsync();
            await SendExtensionsAsync(cw);
        }
        catch { }
    }

    // ---------- pobieranie (silnik) ----------

    private static string UniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path) ?? "";
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (var i = 1; i < 1000; i++)
        {
            var p = Path.Combine(dir, name + " (" + i + ")" + ext);
            if (!File.Exists(p)) return p;
        }
        return path;
    }

    private void OnDownload(CoreWebView2DownloadStartingEventArgs e)
    {
        e.Handled = true; // własny panel pobierania
        var dir = DownloadDir();
        var name = Path.GetFileName(e.ResultFilePath);
        if (string.IsNullOrWhiteSpace(name)) name = "plik";
        if (S.WarnRiskyDownloads && IsRiskyFile(name))
        {
            var host = "";
            try { host = new Uri(e.DownloadOperation.Uri).Host; } catch { }
            var ans = MessageBox.Show(this,
                "Pobierasz program lub skrypt:\n\n" + name + "\nze strony: " + host + "\n\nTakie pliki mogą zawierać wirusy. Pobieraj je tylko od zaufanych wydawców i nie uruchamiaj, jeśli nie masz pewności.\n\nCzy na pewno pobrać?",
                "Ostrzeżenie bezpieczeństwa", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (ans != MessageBoxResult.Yes) { e.Cancel = true; return; }
        }
        var path = Path.Combine(dir, name);

        if (S.AskDownload)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog { FileName = name, InitialDirectory = dir };
            if (dlg.ShowDialog(this) != true) { e.Cancel = true; return; }
            path = dlg.FileName;
        }
        else path = UniquePath(path);

        e.ResultFilePath = path;
        var op = e.DownloadOperation;
        var item = new DownloadItem { Name = Path.GetFileName(path), Path = path, Url = op.Uri };
        var total = (long?)op.TotalBytesToReceive;
        if (total.HasValue && total.Value > 0) item.Total = total.Value;
        item.Attach(op);
        item.Changed = () => { SaveDownloads(); UpdateDownloadsEmpty(); };
        _downloads.Insert(0, item);
        UpdateDownloadsEmpty();
        PlaceSidePopup(DownloadsPopup, 414, DownloadBtn);
        DownloadsPopup.IsOpen = true;
    }

    // ---------- zamykanie i sesja ----------

    private void SaveSession()
    {
        var f = new SessionFile();
        foreach (var g in _groups) f.Groups.Add(new SessionGroup { Id = g.Id, Name = g.Name, Color = g.Color, Collapsed = g.Collapsed });
        foreach (var t in _tabs.Where(x => !x.Private))
        {
            var src = t.View.CoreWebView2?.Source ?? "";
            if (src.StartsWith("https://gb.internal/newtab", StringComparison.OrdinalIgnoreCase)) src = "";
            f.Tabs.Add(new SessionTab { Url = src, Group = t.Group?.Id ?? "", Pinned = t.Pinned, Profile = t.ProfileId });
        }
        AppData.Save("session.json", f);
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        var rb = WindowState == WindowState.Maximized ? RestoreBounds : new Rect(Left, Top, Width, Height);
        S.WinLeft = rb.Left; S.WinTop = rb.Top; S.WinWidth = rb.Width; S.WinHeight = rb.Height;
        S.WinMaximized = WindowState == WindowState.Maximized;
        SaveSettings();
        if (Application.Current.Windows.OfType<MainWindow>().Count() <= 1) SaveSession();
        SaveDownloads();
        _store.FlushIfDirty();
    }

    private static string QueryValue(Uri uri, string key)
    {
        foreach (var part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv[0] == key) return kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "";
        }
        return "";
    }

    private string ProfileLabel(BrowserTab tab)
    {
        if (tab.Private) return "Karta prywatna";
        return tab.ProfileId == "main" ? "Główny" : S.Profiles.FirstOrDefault(p => p.Id == tab.ProfileId)?.Name ?? "Profil";
    }
}
