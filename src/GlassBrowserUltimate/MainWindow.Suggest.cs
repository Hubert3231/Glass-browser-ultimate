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
                _sugItems.Add((b.Url, string.IsNullOrWhiteSpace(b.Title) ? b.Url : b.Title, SugHost(b.Url)));
        foreach (var h in _store.History.Take(4000))
        {
            if (_sugItems.Count >= 7) break;
            if (Matches(tokens, h.Title, h.Url) && seen.Add(h.Url.TrimEnd('/')))
                _sugItems.Add((h.Url, string.IsNullOrWhiteSpace(h.Title) ? h.Url : h.Title, SugHost(h.Url)));
        }
        if (_sugItems.Count > 7) _sugItems.RemoveRange(7, _sugItems.Count - 7);
        _sugIndex = -1;
        RenderSuggestions();
    }

    private static string SugHost(string url)
    {
        try { return new Uri(url).Host.Replace("www.", ""); } catch { return url; }
    }

    private void RenderSuggestions()
    {
        if (_sugPopup == null)
        {
            _sugPanel = new StackPanel();
            var card = new Border
            {
                Margin = new Thickness(14), Padding = new Thickness(7), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1),
                Child = _sugPanel, Effect = new DropShadowEffect { BlurRadius = 28, Opacity = 0.32, ShadowDepth = 8, Direction = 270 },
            };
            card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
            _sugPopup = new Popup
            {
                PlacementTarget = SugTarget(), Placement = PlacementMode.Bottom, HorizontalOffset = -14, VerticalOffset = -8, StaysOpen = true,
                AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, Child = card,
            };
        }
        {
            var cb = (Border)_sugPopup.Child;
            cb.Width = Math.Max(300, SugTarget().ActualWidth);
            cb.CornerRadius = new CornerRadius(Math.Clamp((SugTarget() as Border)?.CornerRadius.TopLeft ?? 12, 8, 18));
        }

        _sugPanel!.Children.Clear();
        for (var i = 0; i < _sugItems.Count; i++)
        {
            var idx = i;
            var it = _sugItems[i];
            FrameworkElement icon = i == 0 ? Icons.Vector("find", 15) : BmIcon(it.Url);
            icon.VerticalAlignment = VerticalAlignment.Center;
            var tile = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(9), Margin = new Thickness(0, 0, 11, 0), Child = icon };
            tile.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            var title = new TextBlock { Text = it.Text, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
            var dock = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(tile, Dock.Left);
            dock.Children.Add(tile);
            if (it.Sub.Length > 0)
            {
                var sub = new TextBlock { Text = it.Sub, FontSize = 12, Margin = new Thickness(14, 0, 0, 0), MaxWidth = 170, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                sub.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
                DockPanel.SetDock(sub, Dock.Right);
                dock.Children.Add(sub);
            }
            dock.Children.Add(title);
            var row = new Border { Padding = new Thickness(8, 6, 12, 6), Margin = new Thickness(0, 1, 0, 1), BorderThickness = new Thickness(3, 0, 0, 0), BorderBrush = Brushes.Transparent, CornerRadius = new CornerRadius(12), Background = Brushes.Transparent, Child = dock, Cursor = Cursors.Hand };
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
        // Wysunięcie tylko przy otwieraniu, żeby lista nie skakała przy każdej literze.
        if (!_sugPopup.IsOpen && S.Animations)
        {
            var card2 = (Border)_sugPopup.Child;
            var slide = new TranslateTransform(0, -10);
            card2.RenderTransform = slide;
            var ease = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
            slide.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
            card2.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        }
        _sugPopup.IsOpen = true;
    }

    private void HighlightSuggestion()
    {
        if (_sugPanel == null) return;
        for (var i = 0; i < _sugPanel.Children.Count; i++)
            if (_sugPanel.Children[i] is Border b)
            {
                b.BorderBrush = i == _sugIndex ? (Brush)Application.Current.Resources["AccentBrush"] : Brushes.Transparent;
                b.Background = i == _sugIndex ? (Brush)Application.Current.Resources["HoverBrush"] : Brushes.Transparent;
            }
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
