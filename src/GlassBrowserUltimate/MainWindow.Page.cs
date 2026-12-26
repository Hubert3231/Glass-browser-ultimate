using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

// Menu zaznaczenia, zakreślacz i ukrywanie elementów.
partial class MainWindow
{
    private static readonly string MarksFile = Path.Combine(AppData.Dir, "page-marks.json");
    private static Dictionary<string, List<string>>? _marks;

    private static Dictionary<string, List<string>> Marks
    {
        get
        {
            if (_marks != null) return _marks;
            try { _marks = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(File.ReadAllText(MarksFile)); } catch { }
            return _marks ??= new();
        }
    }

    private static void SaveMarks()
    {
        try { File.WriteAllText(MarksFile, JsonSerializer.Serialize(Marks)); } catch { }
    }

    private static string HideKey(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? "hide:" + u.Host : "";
    private static string MarkKey(string url) => "mark:" + url.Split('#')[0];

    private const string PageToolsJs = @"
addEventListener('contextmenu', e => window.__gbTarget = e.target, true);
window.__gbHide = s => { const c = document.createElement('style'); c.textContent = s + '{display:none!important}'; document.documentElement.appendChild(c); };
window.__gbMark = (text, color, note) => {
  if (!document.body || [...document.querySelectorAll('mark[data-gb]')].some(m => m.textContent === text)) return true;
  const w = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  for (let n; (n = w.nextNode());) {
    const i = n.data.indexOf(text);
    if (i < 0 || n.parentElement.closest('script,style,textarea,[contenteditable]')) continue;
    const r = document.createRange(); r.setStart(n, i); r.setEnd(n, i + text.length);
    const m = document.createElement('mark'); m.dataset.gb = '1'; m.style.cssText = 'color:#111;background:' + (color || '#ffe566');
    if (note) m.title = note;
    r.surroundContents(m); return true;
  }
  return false;
};
window.__gbDark = () => {
  if (window.__gbIsDark) return; window.__gbIsDark = 1;
  const c = document.createElement('style');
  c.textContent = 'html{filter:invert(.9) hue-rotate(180deg)!important;background:#fff}img,video,iframe,canvas{filter:invert(1) hue-rotate(180deg)!important}';
  document.documentElement.appendChild(c);
};
window.__gbSelector = () => {
  let el = window.__gbTarget; const path = [];
  while (el && el !== document.body && el !== document.documentElement) {
    if (el.id) { path.unshift('#' + CSS.escape(el.id)); return path.join('>'); }
    let i = 1; for (let s = el; (s = s.previousElementSibling);) i++;
    path.unshift(el.localName + ':nth-child(' + i + ')'); el = el.parentElement;
  }
  return path.length ? 'body>' + path.join('>') : '';
};";

    private async Task HookPageToolsAsync(BrowserTab tab, CoreWebView2 cw)
    {
        try
        {
            cw.NavigationStarting += (_, e) => cw.Settings.IsScriptEnabled = !Marks.ContainsKey("noscript:" + (Uri.TryCreate(e.Uri, UriKind.Absolute, out var u) ? u.Host : ""));
            cw.DOMContentLoaded += (_, _) => ApplyMarks(cw);
            cw.NavigationCompleted += (_, _) => ApplyMarks(cw);
            cw.ContextMenuRequested += (_, e) => AddPageMenu(tab, cw, e);
            await cw.AddScriptToExecuteOnDocumentCreatedAsync(PageToolsJs);
        }
        catch { }
    }

    private static async void ApplyMarks(CoreWebView2 cw)
    {
        try
        {
            var url = cw.Source;
            if (Uri.TryCreate(url, UriKind.Absolute, out var u) && Marks.ContainsKey("dark:" + u.Host))
                await cw.ExecuteScriptAsync("window.__gbDark?.()");
            if (Marks.TryGetValue(HideKey(url), out var hidden))
                foreach (var s in hidden.ToList()) await cw.ExecuteScriptAsync($"window.__gbHide?.({JsonSerializer.Serialize(s)})");
            if (Marks.TryGetValue(MarkKey(url), out var texts))
                foreach (var t in texts.ToList()) {
                    var p = t.Split('\u001f');
                    await cw.ExecuteScriptAsync(MarkJs(p[0], p.Length > 1 ? p[1] : "", p.Length > 2 ? p[2] : ""));
                }
        }
        catch { }
    }

    private static string MarkJs(string text, string color, string note) =>
        $"window.__gbMark?.({JsonSerializer.Serialize(text)},{JsonSerializer.Serialize(color)},{JsonSerializer.Serialize(note)})";

    private static void Remember(string key, string value)
    {
        if (!Marks.TryGetValue(key, out var list)) Marks[key] = list = new();
        if (!list.Contains(value)) list.Add(value);
        SaveMarks();
    }

    private void AddPageMenu(BrowserTab tab, CoreWebView2 cw, CoreWebView2ContextMenuRequestedEventArgs e)
    {
        var url = cw.Source;
        var text = e.ContextMenuTarget.HasSelection ? e.ContextMenuTarget.SelectionText.Trim() : "";
        var at = 0;
        void Add(string label, Action action)
        {
            var item = cw.Environment.CreateContextMenuItem(label, null, CoreWebView2ContextMenuItemKind.Command);
            item.CustomItemSelected += (_, _) => Dispatcher.BeginInvoke(action);
            e.MenuItems.Insert(at++, item);
        }

        if (text.Length > 0)
        {
            Add("Tłumacz zaznaczenie", () => _ = AddTabAsync("https://translate.google.com/?sl=auto&tl=pl&text=" + Uri.EscapeDataString(text), tab.Private));
            Add("Szukaj zaznaczenia", () => _ = AddTabAsync(S.SearchUrl(text), tab.Private));
            Add("Kopiuj z linkiem", () => { try { Clipboard.SetText(text + "\n" + url); } catch { } });
            async Task Mark(string color, string note)
            {
                var ok = await cw.ExecuteScriptAsync(MarkJs(text, color, note));
                if (ok == "true" && !tab.Private) Remember(MarkKey(url), string.Join('\u001f', text, color, note));
                else if (ok != "true") MessageBox.Show("Zaznacz fragment w obrębie jednego akapitu, bez linków i pogrubień.", "Zakreślacz");
            }
            Add("Zakreśl na żółto", () => _ = Mark("#ffe566", ""));
            Add("Zakreśl na zielono", () => _ = Mark("#a8f0a0", ""));
            Add("Zakreśl na różowo", () => _ = Mark("#ffb3d1", ""));
            Add("Zakreśl z notatką…", () =>
            {
                var note = Ask("Notatka (zobaczysz ją po najechaniu)", "");
                if (!string.IsNullOrWhiteSpace(note)) _ = Mark("#9fd8ff", note);
            });
        }
        Add("Ukryj ten element", async () =>
        {
            var json = await cw.ExecuteScriptAsync("window.__gbSelector?.()");
            if (JsonSerializer.Deserialize<string>(json) is not { Length: > 0 } selector) return;
            await cw.ExecuteScriptAsync($"window.__gbHide({JsonSerializer.Serialize(selector)})");
            if (!tab.Private && HideKey(url).Length > 0) Remember(HideKey(url), selector);
        });
        if (Marks.ContainsKey(HideKey(url)) || Marks.ContainsKey(MarkKey(url)))
            Add("Przywróć ukryte i usuń zakreślenia", () =>
            {
                Marks.Remove(HideKey(url));
                Marks.Remove(MarkKey(url));
                SaveMarks();
                cw.Reload();
            });
    }
}
