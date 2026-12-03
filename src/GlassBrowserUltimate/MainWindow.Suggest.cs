using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GlassBrowserUltimate;

/// <summary>Podpowiedzi w pasku adresu: zakładki, historia i szybkie wyszukiwanie.</summary>
public partial class MainWindow
{
    private Popup? _sugPopup;
    private StackPanel? _sugPanel;
    private readonly List<(string Url, string Text, string Sub)> _sugItems = new();
    private int _sugIndex = -1;

    private static bool Matches(string[] tokens, string title, string url)
    {
        var hay = ((title ?? "") + " " + url).ToLowerInvariant();
        return tokens.All(t => hay.Contains(t));
    }

    private void UpdateSuggestions()
    {
        if (!AddressBox.IsKeyboardFocusWithin) return;
        var text = AddressBox.Text.Trim();
        if (text.Length == 0) { CloseSuggestions(); return; }

        var tokens = text.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _sugItems.Clear();
        var looksLikeUrl = !text.Contains(' ') && (text.Contains('.') || text.StartsWith("gb://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("http", StringComparison.OrdinalIgnoreCase));
        _sugItems.Add(looksLikeUrl ? (ToUrl(text), "Otwórz: " + text, "") : (S.SearchUrl(text), "Szukaj: " + text, S.SearchName));

        var seen = new HashSet<string>();
        foreach (var b in _store.Bookmarks)
            if (Matches(tokens, b.Title, b.Url) && seen.Add(b.Url.TrimEnd('/')))
                _sugItems.Add((b.Url, string.IsNullOrWhiteSpace(b.Title) ? b.Url : b.Title, b.Url));
        foreach (var h in _store.History.Take(4000))
        {
            if (_sugItems.Count >= 8) break;
            if (Matches(tokens, h.Title, h.Url) && seen.Add(h.Url.TrimEnd('/')))
                _sugItems.Add((h.Url, string.IsNullOrWhiteSpace(h.Title) ? h.Url : h.Title, h.Url));
        }
        if (_sugItems.Count > 8) _sugItems.RemoveRange(8, _sugItems.Count - 8);
        _sugIndex = -1;
        RenderSuggestions();
    }

    private void RenderSuggestions()
    {
        if (_sugPopup == null)
        {
            _sugPanel = new StackPanel();
            var card = new Border
            {
                Margin = new Thickness(10), Padding = new Thickness(6), CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1),
                Child = _sugPanel, Effect = new DropShadowEffect { BlurRadius = 16, Opacity = 0.3, ShadowDepth = 2 },
            };
            card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
            _sugPopup = new Popup
            {
                PlacementTarget = AddressBox, Placement = PlacementMode.Bottom, HorizontalOffset = -44, StaysOpen = true,
                AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, Child = card,
            };
        }
        ((Border)_sugPopup.Child).Width = Math.Max(340, AddressBox.ActualWidth + 88);

        _sugPanel!.Children.Clear();
        for (var i = 0; i < _sugItems.Count; i++)
        {
            var idx = i;
            var it = _sugItems[i];
            FrameworkElement icon = i == 0 ? Icons.Vector("find", 15) : BmIcon(it.Url);
            icon.VerticalAlignment = VerticalAlignment.Center;
            var title = new TextBlock { Text = it.Text, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis };
            title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
            var texts = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(title);
            if (it.Sub.Length > 0)
            {
                var sub = new TextBlock { Text = it.Sub, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
                sub.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
                texts.Children.Add(sub);
            }
            var dock = new DockPanel();
            DockPanel.SetDock(icon, Dock.Left);
            dock.Children.Add(icon);
            dock.Children.Add(texts);
            var row = new Border { Padding = new Thickness(10, 7, 10, 7), CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, Child = dock, Cursor = Cursors.Hand };
            row.MouseEnter += (_, _) => { _sugIndex = idx; HighlightSuggestion(); };
            row.MouseLeftButtonUp += (_, _) =>
            {
                var url = it.Url;
                CloseSuggestions();
                Go(url);
                _current?.View.Focus();
            };
            _sugPanel.Children.Add(row);
        }
        HighlightSuggestion();
        _sugPopup.IsOpen = true;
    }

    private void HighlightSuggestion()
    {
        if (_sugPanel == null) return;
        for (var i = 0; i < _sugPanel.Children.Count; i++)
            if (_sugPanel.Children[i] is Border b)
                b.Background = i == _sugIndex ? (Brush)Application.Current.Resources["HoverBrush"] : Brushes.Transparent;
    }

    private void MoveSuggestion(int delta)
    {
        if (_sugItems.Count == 0) return;
        if (_sugIndex < 0) _sugIndex = delta > 0 ? 0 : _sugItems.Count - 1;
        else _sugIndex = Math.Clamp(_sugIndex + delta, 0, _sugItems.Count - 1);
        HighlightSuggestion();
    }

    private void CloseSuggestions()
    {
        if (_sugPopup != null) _sugPopup.IsOpen = false;
        _sugIndex = -1;
    }
}
