using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

internal sealed record ShortcutCmd(string Id, string Name, string Def, Action Run);

public partial class MainWindow
{
    private List<ShortcutCmd>? _shortcutCmds;

    private static readonly Regex ComboRe = new(
        "^(ctrl\\+)?(alt\\+)?(shift\\+)?([a-z0-9]|f([1-9]|1[0-2])|left|right|up|down|tab|space|return|back|delete|insert|home|end|prior|next|comma|plus|minus|oemperiod|oemtilde)$");

    private static bool ValidCombo(string c)
    {
        if (!ComboRe.IsMatch(c)) return false;
        var isF = Regex.IsMatch(c, "(^|\\+)f([1-9]|1[0-2])$");
        return c.Contains("ctrl+") || c.Contains("alt+") || isF;
    }

    private List<ShortcutCmd> ShortcutCommands()
    {
        if (_shortcutCmds != null) return _shortcutCmds;
        var l = new List<ShortcutCmd>();
        void C(string id, string name, string def, Action run) => l.Add(new ShortcutCmd(id, name, def, run));
        CoreWebView2? Cw() => _current?.View.CoreWebView2;

        C("newtab", "Nowa karta", "ctrl+t", () => _ = NewTabAndFocusAsync(false));
        C("closetab", "Zamknij kartę", "ctrl+w", () => { var t = _current; if (t != null) Dispatcher.BeginInvoke(new Action(() => CloseTab(t))); });
        C("reopen", "Przywróć zamkniętą kartę", "ctrl+shift+t", () => { if (_closed.Count > 0) _ = AddTabAsync(_closed.Pop()); });
        C("newwin", "Nowe okno", "ctrl+n", () => OpenNewWindow());
        C("privwin", "Okno prywatne", "ctrl+shift+n", () => OpenNewWindow(null, true));
        C("nexttab", "Następna karta", "ctrl+tab", () => SwitchTab(1));
        C("prevtab", "Poprzednia karta", "ctrl+shift+tab", () => SwitchTab(-1));
        C("address", "Przejdź do paska adresu", "ctrl+l", () => AddressBox.Focus());
        C("reload", "Odśwież stronę", "ctrl+r", () => Cw()?.Reload());
        C("back", "Wstecz", "alt+left", () => { var c = Cw(); if (c != null && c.CanGoBack) c.GoBack(); });
        C("forward", "Dalej", "alt+right", () => { var c = Cw(); if (c != null && c.CanGoForward) c.GoForward(); });
        C("home", "Strona domowa", "alt+home", () => Go(string.IsNullOrWhiteSpace(S.HomePage) ? null : S.HomePage));
        C("bookmark", "Dodaj zakładkę", "ctrl+d", () => ToggleBookmark());
        C("bookmarks", "Zakładki", "ctrl+shift+o", () => _ = AddTabAsync("gb://bookmarks"));
        C("bmbar", "Pasek zakładek", "ctrl+shift+b", () => { S.BookmarksBar = S.BookmarksBar == "never" ? "always" : "never"; SaveSettings(); foreach (var w in AllWindows()) w.UpdateBmBarVisibility(); });
        C("history", "Historia", "ctrl+h", () => _ = AddTabAsync("gb://history"));
        C("downloads", "Pobieranie", "ctrl+j", () => ShowDownloads());
        C("find", "Szukaj na stronie", "ctrl+f", () => OpenFind());
        C("print", "Drukuj", "ctrl+p", () => { try { Cw()?.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); } catch { } });
        C("devtools", "Narzędzia deweloperskie", "f12", () => Cw()?.OpenDevToolsWindow());
        C("zoomin", "Powiększ", "ctrl+plus", () => Zoom(+0.1));
        C("zoomout", "Pomniejsz", "ctrl+minus", () => Zoom(-0.1));
        C("zoomreset", "Zoom 100%", "ctrl+0", () => Zoom(0));
        C("settings", "Ustawienia", "ctrl+comma", () => _ = AddTabAsync("gb://settings"));
        C("translate", "Tłumacz stronę", "ctrl+shift+l", () => TranslateCurrent());
        C("openfile", "Otwórz plik z dysku", "ctrl+o", () => OpenLocalFile());
        C("fullscreen", "Pełny ekran", "f11", () => { if (_fs) { _fsManual = false; SetFullscreen(false); } else { _fsManual = true; SetFullscreen(true); } });
        C("palette", "Paleta poleceń", "ctrl+shift+p", () => ShowPalette());
        C("overview", "Przegląd kart", "ctrl+shift+a", () => ToggleOverview());
        C("reader", "Widok czytnika", "", () => ToggleReader());
        C("readlist", "Dodaj do listy czytelniczej", "", () => AddToReadingList(MenuBtn));
        C("screenshot", "Zrzut ekranu strony", "", () => _ = ScreenshotAsync());
        C("savepdf", "Zapisz stronę jako PDF", "", () => _ = SavePdfAsync());
        C("pip", "Obraz w obrazie", "", () => TogglePip());
        C("focus25", "Tryb skupienia 25 min", "", () => StartFocus(25));
        C("collection", "Zapisz karty jako kolekcję", "", () => SaveCollection());
        C("store", "Sklep rozszerzeń", "", () => _ = AddTabAsync("gb://store"));
        C("togglestyle", "Zmień styl interfejsu", "", () => ToggleStyle());
        return _shortcutCmds = l;
    }

    private string EffectiveCombo(ShortcutCmd c) => S.Shortcuts.TryGetValue(c.Id, out var v) ? v : c.Def;

    /// <summary>Zwraca true, gdy skrót został rozstrzygnięty (wykonany lub zablokowany) – wtedy stara obsługa nie działa.</summary>
    private bool TryCustomShortcut(string combo, out bool handled)
    {
        handled = false;
        var cmds = ShortcutCommands();
        foreach (var c in cmds)
        {
            var eff = EffectiveCombo(c);
            if (eff.Length > 0 && eff == combo) { handled = true; c.Run(); return true; }
        }
        foreach (var c in cmds)
            if (c.Def == combo && EffectiveCombo(c) != combo) return true; // skrót domyślny został przypisany gdzie indziej albo wyłączony
        return false;
    }

    private bool IsCustomCombo(string combo) =>
        ShortcutCommands().Any(c => EffectiveCombo(c) == combo && c.Def != combo);

    private object ShortcutDto() => ShortcutCommands().Select(c => new { id = c.Id, name = c.Name, def = c.Def, cur = EffectiveCombo(c) }).ToList();

    private string KeyScript()
    {
        var extra = ShortcutCommands().Where(c => EffectiveCombo(c).Length > 0 && EffectiveCombo(c) != c.Def)
            .Select(c => EffectiveCombo(c)).Distinct().ToDictionary(x => x, _ => 1);
        return "window.__gbKeys=" + JsonSerializer.Serialize(extra) + ";";
    }

    private async Task RefreshKeyScriptAsync(BrowserTab t)
    {
        if (t.View.CoreWebView2 is not { } c) return;
        var js = KeyScript();
        try
        {
            if (!string.IsNullOrEmpty(t.KeyScriptId)) c.RemoveScriptToExecuteOnDocumentCreated(t.KeyScriptId);
            t.KeyScriptId = await c.AddScriptToExecuteOnDocumentCreatedAsync(js);
            _ = c.ExecuteScriptAsync(js);
        }
        catch { }
    }

    private void AfterShortcutChange(CoreWebView2 cw)
    {
        SaveSettings();
        Post(cw, new { t = "shortcuts", items = ShortcutDto() });
        foreach (var t in _tabs.ToList()) _ = RefreshKeyScriptAsync(t);
    }

    private bool HandleShortcutMessage(CoreWebView2 cw, string type, JsonElement r)
    {
        switch (type)
        {
            case "shortcut-set":
            {
                var id = Str(r, "id");
                var combo = Str(r, "combo").Trim().ToLowerInvariant();
                var cmd = ShortcutCommands().FirstOrDefault(c => c.Id == id);
                if (cmd == null) return true;
                if (combo.Length > 0 && !ValidCombo(combo))
                {
                    Post(cw, new { t = "toast", text = "Ten skrót jest niedozwolony." });
                    Post(cw, new { t = "shortcuts", items = ShortcutDto() });
                    return true;
                }
                var clash = combo.Length == 0 ? null : ShortcutCommands().FirstOrDefault(c => c.Id != id && EffectiveCombo(c) == combo);
                if (clash != null)
                {
                    Post(cw, new { t = "toast", text = "Ten skrót jest już używany: " + clash.Name });
                    Post(cw, new { t = "shortcuts", items = ShortcutDto() });
                    return true;
                }
                if (combo == cmd.Def) S.Shortcuts.Remove(id); else S.Shortcuts[id] = combo;
                AfterShortcutChange(cw);
                return true;
            }
            case "shortcut-reset":
                S.Shortcuts.Remove(Str(r, "id"));
                AfterShortcutChange(cw);
                return true;
            case "shortcut-resetall":
                S.Shortcuts.Clear();
                AfterShortcutChange(cw);
                return true;
        }
        return false;
    }
}
