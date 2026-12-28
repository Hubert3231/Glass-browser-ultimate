using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

internal sealed class TabCollection
{
    public string Name { get; set; } = "";
    public string Created { get; set; } = "";
    public List<string> Urls { get; set; } = new();
}

public partial class MainWindow
{
    // ---------- obraz w obrazie ----------

    private async Task SavePdfAsync()
    {
        var cw = _current?.View.CoreWebView2;
        if (cw == null) return;
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Glass Browser");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "strona-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".pdf");
            if (await cw.PrintToPdfAsync(file))
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "/select,\"" + file + "\"") { UseShellExecute = true }); } catch { }
            }
            else ShowHint(MenuBtn, "Nie udało się zapisać PDF.");
        }
        catch { ShowHint(MenuBtn, "Nie udało się zapisać PDF."); }
    }

    private void TogglePip()
    {
        var cw = _current?.View.CoreWebView2;
        if (cw == null) return;
        const string js = "(function(){var v=[].slice.call(document.querySelectorAll('video')).filter(function(x){return x.readyState>0}).sort(function(a,b){return b.videoWidth*b.videoHeight-a.videoWidth*a.videoHeight})[0];if(!v)return;if(document.pictureInPictureElement){document.exitPictureInPicture();}else{v.requestPictureInPicture().catch(function(){});}})();";
        _ = cw.CallDevToolsProtocolMethodAsync("Runtime.evaluate", JsonSerializer.Serialize(new { expression = js, userGesture = true }));
    }

    // ---------- zoom zapamiętywany dla każdej strony ----------

    private void RememberZoom(BrowserTab tab)
    {
        var host = tab.TopHost;
        if (string.IsNullOrEmpty(host) || host == "gb.internal") return;
        var z = Math.Round(tab.View.ZoomFactor, 2);
        var cur = S.SiteZoom.TryGetValue(host, out var c) ? c : 1.0;
        if (Math.Abs(z - cur) < 0.01) return;
        if (Math.Abs(z - 1.0) < 0.01) S.SiteZoom.Remove(host); else S.SiteZoom[host] = z;
        if (S.SiteZoom.Count > 300) S.SiteZoom.Remove(S.SiteZoom.Keys.First());
        SaveSettings();
    }

    private void ApplySiteZoom(BrowserTab tab)
    {
        var host = tab.TopHost;
        if (string.IsNullOrEmpty(host) || host == "gb.internal") return;
        var want = S.SiteZoom.TryGetValue(host, out var z) ? z : 1.0;
        if (Math.Abs(tab.View.ZoomFactor - want) > 0.005) tab.View.ZoomFactor = want;
    }

    // ---------- motyw stron internetowych ----------

    private void ApplyPageTheme(CoreWebView2 cw)
    {
        try
        {
            cw.Profile.PreferredColorScheme = S.PageTheme == "dark" ? CoreWebView2PreferredColorScheme.Dark
                : S.PageTheme == "light" ? CoreWebView2PreferredColorScheme.Light : CoreWebView2PreferredColorScheme.Auto;
        }
        catch { }
    }

    private void ApplyPageThemeAll()
    {
        foreach (var t in _tabs.ToList())
            if (t.View.CoreWebView2 is { } c) ApplyPageTheme(c);
    }

    // ---------- tryb skupienia ----------

    private Button? _focusBtn;
    private bool FocusActive => S.FocusUntil > DateTime.UtcNow.Ticks;

    private bool IsFocusBlocked(string host)
    {
        if (!FocusActive) return false;
        var h = host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
        return S.FocusSites.Any(d => h.Equals(d, StringComparison.OrdinalIgnoreCase) || h.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));
    }

    private void StartFocus(int minutes)
    {
        S.FocusUntil = DateTime.UtcNow.AddMinutes(minutes).Ticks;
        SaveSettings();
        UpdateFocusButton();
        ShowHint(MenuBtn, "Tryb skupienia: " + minutes + " min");
    }

    private void EndFocus(bool expired = false)
    {
        S.FocusUntil = 0;
        SaveSettings();
        UpdateFocusButton();
        if (expired) ShowReminderToast("Tryb skupienia zakończony. Dobra robota!");
    }

    private void CheckFocus()
    {
        if (S.FocusUntil != 0 && !FocusActive) EndFocus(true);
        UpdateFocusButton();
    }

    private void UpdateFocusButton()
    {
        if (_focusBtn == null) return;
        _focusBtn.Content = Icons.Vector("focus", 18, FocusActive);
        _focusBtn.ToolTip = FocusActive
            ? "Tryb skupienia – zostało " + (int)Math.Ceiling(TimeSpan.FromTicks(S.FocusUntil - DateTime.UtcNow.Ticks).TotalMinutes) + " min"
            : "Tryb skupienia";
    }

    private void ShowFocusMenu(FrameworkElement anchor)
    {
        var m = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        if (FocusActive) AddItem(m, "Zakończ tryb skupienia", () => EndFocus());
        foreach (var min in new[] { 15, 25, 45, 60 })
        {
            var mm = min;
            AddItem(m, (FocusActive ? "Ustaw na " : "Włącz na ") + mm + " min", () => StartFocus(mm));
        }
        m.Items.Add(new Separator());
        AddItem(m, "Edytuj listę blokowanych stron…", () => _ = AddTabAsync("gb://settings#skupienie"));
        m.IsOpen = true;
    }

    // ---------- kolekcje kart ----------

    private void SaveCollection()
    {
        var urls = _tabs.Select(t => t.View.CoreWebView2?.Source ?? "")
            .Where(u => u.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !u.Contains("gb.internal", StringComparison.OrdinalIgnoreCase))
            .Distinct().Take(60).ToList();
        if (urls.Count == 0) { ShowHint(MenuBtn, "Brak kart do zapisania."); return; }
        S.Collections.Insert(0, new TabCollection { Name = "Kolekcja " + DateTime.Now.ToString("d.MM HH:mm"), Created = DateTime.Now.ToString("yyyy-MM-ddTHH:mm"), Urls = urls });
        if (S.Collections.Count > 30) S.Collections.RemoveRange(30, S.Collections.Count - 30);
        SaveSettings();
        ShowHint(MenuBtn, "Zapisano " + urls.Count + " kart w kolekcji");
    }

    private void OpenCollection(int i)
    {
        if (i < 0 || i >= S.Collections.Count) return;
        foreach (var u in S.Collections[i].Urls.ToList()) _ = AddTabAsync(u);
    }

    // ---------- kopia ustawień ----------

    private void ExportSettings()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog { FileName = "glass-browser-ustawienia.json", Filter = "Plik JSON|*.json" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(S, new JsonSerializerOptions { WriteIndented = true }));
            ShowHint(MenuBtn, "Ustawienia zapisane do pliku");
        }
        catch { ShowHint(MenuBtn, "Nie udało się zapisać pliku."); }
    }

    private void ImportSettings()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Plik JSON|*.json" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var imp = JsonSerializer.Deserialize<Settings>(File.ReadAllText(dlg.FileName));
            if (imp == null) return;
            if (MessageBox.Show(this, "Zastąpić obecne ustawienia ustawieniami z pliku?", "Import ustawień", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            foreach (var p in typeof(Settings).GetProperties())
                if (p.CanWrite && p.GetIndexParameters().Length == 0 && p.Name != "StoreInstalled") p.SetValue(S, p.GetValue(imp));
            S.Validate();
            SaveSettings();
            ApplyEverywhere();
            PushToInternal(new { t = "reload" });
        }
        catch { MessageBox.Show(this, "Nie udało się wczytać pliku ustawień.", "Import ustawień", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    private bool HandleToolsMessage(string type, JsonElement r)
    {
        switch (type)
        {
            case "col-open": OpenCollection(r.GetProperty("i").GetInt32()); return true;
            case "col-del":
            {
                var i = r.GetProperty("i").GetInt32();
                if (i >= 0 && i < S.Collections.Count) { S.Collections.RemoveAt(i); SaveSettings(); }
                return true;
            }
            case "col-rename":
            {
                var i = r.GetProperty("i").GetInt32();
                var n = Str(r, "name").Trim();
                if (i >= 0 && i < S.Collections.Count && n.Length > 0) { S.Collections[i].Name = n.Length > 60 ? n[..60] : n; SaveSettings(); }
                return true;
            }
            case "settings-export": ExportSettings(); return true;
            case "settings-import": ImportSettings(); return true;
            case "focus-end": EndFocus(); return true;
            case "focus-start": StartFocus(Math.Clamp(r.GetProperty("min").GetInt32(), 1, 240)); return true;
        }
        return false;
    }

    // ---------- paleta poleceń ----------

    private PaletteWindow? _palette;

    private void ShowPalette()
    {
        if (_palette != null) { try { _palette.Close(); } catch { } _palette = null; return; }
        _palette = new PaletteWindow(this, BuildPalette);
        _palette.Closed += (_, _) => _palette = null;
        _palette.Show();
    }

    private void ToggleStyle()
    {
        S.UiStyle = S.UiStyle == "classic" ? "lumen" : S.UiStyle == "lumen" ? "prisma" : S.UiStyle == "prisma" ? "float" : "classic";
        ApplyStylePreset();
        ApplyEverywhere();
    }

    private List<(string Name, string Keys, Action Run)> Commands()
    {
        var l = new List<(string, string, Action)>();
        void C(string n, string k, Action a) => l.Add((n, k, a));
        C("Nowa karta", "karta nowa tab", () => _ = NewTabAndFocusAsync(false));
        C("Nowa karta prywatna", "prywatna incognito private", () => _ = NewTabAndFocusAsync(true));
        C("Nowe okno", "okno window", () => OpenNewWindow());
        C("Ustawienia", "settings opcje konfiguracja", () => _ = AddTabAsync("gb://settings"));
        C("Sklep rozszerzeń", "sklep rozszerzenia tapety motywy store", () => _ = AddTabAsync("gb://store"));
        C("Zakładki", "bookmarks ulubione", () => _ = AddTabAsync("gb://bookmarks"));
        C("Historia", "history", () => _ = AddTabAsync("gb://history"));
        C("Pobieranie", "downloads pliki", () => ShowDownloads());
        C("Lista czytelnicza", "reading czytanie", () => _ = AddTabAsync("gb://reading"));
        C("Raport prywatności", "privacy trackery", () => _ = AddTabAsync("gb://privacy"));
        C("Kolekcje kart", "collections zestawy sesje", () => _ = AddTabAsync("gb://collections"));
        C("Zapisz karty jako kolekcję", "kolekcja zapisz sesja", SaveCollection);
        C("Przegląd kart", "tabs overview siatka", ToggleOverview);
        C("Widok czytnika", "reader czytnik tekst", ToggleReader);
        C("Dodaj do listy czytelniczej", "reading list później", () => AddToReadingList(MenuBtn));
        C("Zrzut ekranu strony", "screenshot zrzut obraz", () => _ = ScreenshotAsync());
        C("Zapisz stronę jako PDF", "pdf zapisz drukuj", () => _ = SavePdfAsync());
        C("Skróty klawiszowe", "klawisze skróty keyboard shortcuts", () => _ = AddTabAsync("gb://settings#skroty"));
        C("Obraz w obrazie", "pip wideo film okno", TogglePip);
        C("Tryb skupienia 25 min", "focus skupienie pomodoro praca", () => StartFocus(25));
        C("Zakończ tryb skupienia", "focus koniec", () => EndFocus());
        C("Pełny ekran", "fullscreen f11", () => { if (_fs) { _fsManual = false; SetFullscreen(false); } else { _fsManual = true; SetFullscreen(true); } });
        C("Przełącz styl Lumen / klasyczny", "styl lumen classic wygląd", ToggleStyle);
        C("Eksportuj ustawienia", "kopia backup eksport zapisz", ExportSettings);
        C("Importuj ustawienia", "import przywróć wczytaj", ImportSettings);
        return l;
    }

    private List<PaletteItem> BuildPalette(string query)
    {
        var q = query.Trim().ToLowerInvariant();
        var tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var res = new List<(int Score, PaletteItem Item)>();

        void Add(string title, string sub, string kind, Action run, int boost = 0)
        {
            if (tokens.Length == 0) { res.Add((boost, new PaletteItem(title, sub, kind, run))); return; }
            var t = title.ToLowerInvariant();
            var hay = t + " " + sub.ToLowerInvariant();
            if (!tokens.All(k => hay.Contains(k))) return;
            var score = boost;
            foreach (var k in tokens) score += t.StartsWith(k) ? 4 : t.Contains(k) ? 2 : 1;
            res.Add((score, new PaletteItem(title, sub, kind, run)));
        }

        foreach (var tab in _tabs.ToList())
        {
            var tt = tab;
            var title = string.IsNullOrWhiteSpace(tt.TitleText.Text) ? "Nowa karta" : tt.TitleText.Text;
            Add(title, tt.View.CoreWebView2?.Source ?? "", "Karta", () => Select(tt), tt == _current ? 0 : 1);
        }
        foreach (var (name, keys, run) in Commands()) Add(name, keys, "Polecenie", run, 2);
        if (tokens.Length > 0)
        {
            foreach (var b in _store.Bookmarks.Take(500)) { var bb = b; Add(string.IsNullOrWhiteSpace(bb.Title) ? bb.Url : bb.Title, bb.Url, "Zakładka", () => Go(bb.Url), 1); }
            foreach (var h in _store.History.Take(600)) { var hh = h; Add(string.IsNullOrWhiteSpace(hh.Title) ? hh.Url : hh.Title, hh.Url, "Historia", () => Go(hh.Url)); }
            foreach (var r in S.ReadingList.Take(100)) { var rr = r; Add(string.IsNullOrWhiteSpace(rr.Title) ? rr.Url : rr.Title, rr.Url, "Lista czytelnicza", () => Go(rr.Url), 1); }
        }
        if (tokens.Length > 0)
            foreach (var cu in _closed.Take(8)) { var u = cu; Add("Przywróć kartę", u, "Zamknięta karta", () => _ = AddTabAsync(u)); }
        var ordered = res.OrderByDescending(x => x.Score).Select(x => x.Item).Take(9).ToList();
        if (q.Length > 0) ordered.Add(new PaletteItem("Szukaj w sieci: " + query.Trim(), "Otwórz w bieżącej karcie", "Szukaj", () => Go(ToUrl(query.Trim()))));
        return ordered;
    }
}
