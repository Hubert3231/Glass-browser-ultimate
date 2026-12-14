using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    // ---------- statystyki blokad (raport prywatności) ----------

    private void RecordBlocked(string host)
    {
        try
        {
            var h = host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
            var parts = h.Split('.');
            if (parts.Length > 2) h = string.Join('.', parts[^2..]);
            S.BlockedTop[h] = S.BlockedTop.TryGetValue(h, out var n) ? n + 1 : 1;
            if (S.BlockedTop.Count > 400)
                foreach (var k in S.BlockedTop.OrderBy(x => x.Value).Take(80).Select(x => x.Key).ToList()) S.BlockedTop.Remove(k);
        }
        catch { }
    }

    // ---------- podpowiedź przy przycisku ----------

    private void ShowHint(FrameworkElement anchor, string text)
    {
        var tb = new TextBlock { Text = text, FontSize = 12.5, Margin = new Thickness(12, 8, 12, 8) };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var card = new Border { Child = tb, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Margin = new Thickness(8) };
        card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
        var p = new Popup
        {
            PlacementTarget = anchor, Placement = PlacementMode.Bottom, AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade, StaysOpen = true, Child = card, IsOpen = true,
        };
        var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1900) };
        tm.Tick += (_, _) => { tm.Stop(); p.IsOpen = false; };
        tm.Start();
    }

    // ---------- lista czytelnicza, czytnik, udostępnianie ----------

    private void AddToReadingList(FrameworkElement hintAnchor)
    {
        var cw = _current?.View.CoreWebView2;
        var url = cw?.Source ?? "";
        if (cw == null || !(url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            || url.Contains("gb.internal", StringComparison.OrdinalIgnoreCase))
        {
            ShowHint(hintAnchor, "Tej strony nie można dodać do listy.");
            return;
        }
        if (S.ReadingList.Any(x => x.Url == url)) { ShowHint(hintAnchor, "Ta strona już jest na liście."); return; }
        var title = string.IsNullOrWhiteSpace(cw.DocumentTitle) ? url : cw.DocumentTitle;
        S.ReadingList.Insert(0, new ReadItem { Url = url, Title = title.Length > 120 ? title[..120] : title, Added = DateTime.Now.ToString("yyyy-MM-ddTHH:mm") });
        if (S.ReadingList.Count > 300) S.ReadingList.RemoveRange(300, S.ReadingList.Count - 300);
        SaveSettings();
        ShowHint(hintAnchor, "Dodano do listy czytelniczej");
    }

    private void ToggleReader()
    {
        var cw = _current?.View.CoreWebView2;
        if (cw == null) return;
        var url = cw.Source ?? "";
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase) || url.Contains("gb.internal", StringComparison.OrdinalIgnoreCase)) return;
        _ = cw.ExecuteScriptAsync(Reader.Script(Themes.Get(S.Theme).Dark));
    }

    private void ShowShareMenu(FrameworkElement anchor)
    {
        var cw = _current?.View.CoreWebView2;
        var url = cw?.Source ?? "";
        var title = cw?.DocumentTitle ?? "";
        var m = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        var web = url.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !url.Contains("gb.internal", StringComparison.OrdinalIgnoreCase);
        AddItem(m, "Kopiuj link", () => { if (web) { try { Clipboard.SetText(url); } catch { } ShowHint(anchor, "Skopiowano link"); } });
        AddItem(m, "Wyślij link e-mailem", () =>
        {
            if (!web) return;
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    "mailto:?subject=" + Uri.EscapeDataString(title) + "&body=" + Uri.EscapeDataString(url)) { UseShellExecute = true });
            }
            catch { }
        });
        m.Items.Add(new Separator());
        AddItem(m, "Dodaj do listy czytelniczej", () => AddToReadingList(anchor));
        AddItem(m, "Widok czytnika", ToggleReader);
        m.IsOpen = true;
    }

    private void ShowReadMenu(FrameworkElement anchor)
    {
        var m = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        AddItem(m, "Dodaj bieżącą stronę do listy", () => AddToReadingList(anchor));
        AddItem(m, "Pokaż listę czytelniczą", () => _ = AddTabAsync("gb://reading"));
        m.IsOpen = true;
    }
}
