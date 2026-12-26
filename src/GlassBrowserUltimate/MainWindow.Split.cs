using System.Net;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

// Podział ekranu (dwie karty obok siebie) i strona gb://diag.
partial class MainWindow
{
    private (BrowserTab Left, BrowserTab Right)? _split;
    private readonly HashSet<BrowserTab> _focusHooked = new();

    private void ShowSplitMenu()
    {
        var m = NewMenu(SiteBtn);
        if (_split != null) AddItem(m, "Zakończ podział ekranu", () => { _split = null; ApplySplit(); });
        AddItem(m, "Obok otwórz nową kartę", () => _ = SplitWithNewAsync());
        foreach (var other in _tabs.Where(t => t != _current))
        {
            var item = new MenuItem { Header = new TextBlock { Text = "Obok: " + other.TitleText.Text } };
            item.Click += (_, _) => { if (_current != null) StartSplit(_current, other); };
            m.Items.Add(item);
        }
        m.IsOpen = true;
    }

    private async Task SplitWithNewAsync()
    {
        var left = _current;
        if (left == null) return;
        await AddTabAsync(null, left.Private, left.ProfileId);
        if (_current != null && _current != left) StartSplit(left, _current);
    }

    private void StartSplit(BrowserTab left, BrowserTab right)
    {
        _split = (left, right);
        foreach (var t in new[] { left, right })
            if (_focusHooked.Add(t)) t.View.GotFocus += (_, _) =>
            {
                if (_split is { } s && (t == s.Left || t == s.Right) && t != _current) Select(t);
            };
        Select(left);
    }

    private void ApplySplit()
    {
        if (_split is { } s && (!_tabs.Contains(s.Left) || !_tabs.Contains(s.Right))) _split = null;
        var on = _split is { } p && (_current == p.Left || _current == p.Right);
        WebHost.ColumnDefinitions.Clear();
        if (on)
        {
            WebHost.ColumnDefinitions.Add(new ColumnDefinition());
            WebHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            WebHost.ColumnDefinitions.Add(new ColumnDefinition());
        }
        foreach (var t in _tabs)
        {
            var shown = on ? t == _split!.Value.Left || t == _split.Value.Right : t == _current;
            Grid.SetColumn(t.View, on && t == _split!.Value.Right ? 2 : 0);
            t.View.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            if (!shown || t.View.CoreWebView2 is not { } cw) continue;
            try
            {
                cw.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Normal;
                if (t.Suspended) { cw.Resume(); t.Suspended = false; }
            }
            catch { }
        }
    }

    private string DiagPage()
    {
        var report = WebUtility.HtmlEncode(BuildReport(0));
        return "<!doctype html><meta charset='utf-8'><title>Diagnostyka</title>" +
            "<style>:root{color-scheme:light dark}body{font:14px Segoe UI,sans-serif;max-width:800px;margin:40px auto;padding:0 20px}" +
            "pre{white-space:pre-wrap;padding:16px;border:1px solid #8885;border-radius:12px}button{padding:8px 16px;border-radius:10px;border:1px solid #8885}</style>" +
            "<h2>Diagnostyka</h2><button onclick=\"navigator.clipboard.writeText(document.querySelector('pre').textContent)\">Kopiuj raport</button>" +
            "<pre>" + report + "</pre>";
    }
}
