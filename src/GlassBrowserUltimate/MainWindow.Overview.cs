using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    private Grid? _ovLayer;
    private WrapPanel? _ovPanel;

    // ---------- miniatury kart ----------

    private async Task CaptureThumbAsync(BrowserTab tab)
    {
        try
        {
            if (tab.View.CoreWebView2 is not { } cw || tab.View.Visibility != Visibility.Visible) return;
            using var ms = new MemoryStream();
            await cw.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, ms);
            ms.Position = 0;
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.DecodePixelWidth = 520;
            bi.StreamSource = ms;
            bi.EndInit();
            bi.Freeze();
            tab.Thumb = bi;
        }
        catch { }
    }

    private async Task DelayedThumbAsync(BrowserTab tab)
    {
        await Task.Delay(900);
        if (tab == _current && _ovLayer?.Visibility != Visibility.Visible) await CaptureThumbAsync(tab);
    }

    // ---------- przegląd kart ----------

    private void EnsureOverview()
    {
        if (_ovLayer != null) return;
        _ovPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(28, 26, 28, 40) };
        var sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _ovPanel };
        _ovLayer = new Grid { Visibility = Visibility.Collapsed };
        _ovLayer.SetResourceReference(Panel.BackgroundProperty, "BarBrush");
        _ovLayer.Children.Add(sv);
        Grid.SetColumn(_ovLayer, 1);
        BodyGrid.Children.Add(_ovLayer);
    }

    private async void ToggleOverview()
    {
        EnsureOverview();
        if (_ovLayer!.Visibility == Visibility.Visible) { HideOverview(); return; }
        if (_current != null) await CaptureThumbAsync(_current);
        BuildOverview();
        WebHost.Visibility = Visibility.Collapsed;
        _ovLayer.Visibility = Visibility.Visible;
    }

    private void HideOverview()
    {
        if (_ovLayer == null || _ovLayer.Visibility != Visibility.Visible) return;
        _ovLayer.Visibility = Visibility.Collapsed;
        WebHost.Visibility = Visibility.Visible;
    }

    private void BuildOverview()
    {
        _ovPanel!.Children.Clear();
        var i = 0;
        foreach (var t in _tabs.ToList())
        {
            var card = MakeOverviewCard(t);
            _ovPanel.Children.Add(card);
            AnimateCardIn(card, i++);
        }
        var plus = new Border { Width = 252, Height = 188, Margin = new Thickness(10), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1.5), Cursor = System.Windows.Input.Cursors.Hand, Background = Brushes.Transparent };
        plus.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
        var sign = new TextBlock { Text = "+", FontSize = 44, FontWeight = FontWeights.Light, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.6 };
        sign.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        plus.Child = sign;
        plus.MouseLeftButtonUp += (_, _) => { HideOverview(); _ = NewTabAndFocusAsync(false); };
        _ovPanel.Children.Add(plus);
        AnimateCardIn(plus, i);
    }

    private Border MakeOverviewCard(BrowserTab tab)
    {
        var current = tab == _current;
        var thumb = new Border { Height = 150, CornerRadius = new CornerRadius(11, 11, 0, 0) };
        if (tab.Thumb != null) thumb.Background = new ImageBrush(tab.Thumb) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top };
        else thumb.SetResourceReference(Border.BackgroundProperty, "FieldBrush");

        var title = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(tab.TitleText.Text) ? "Nowa karta" : tab.TitleText.Text, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 30, 0),
        };
        title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var footer = new Grid { Height = 36 };
        footer.Children.Add(title);

        var body = new Grid();
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(150) });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(footer, 1);
        body.Children.Add(thumb);
        body.Children.Add(footer);

        var close = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 8, 0), Opacity = 0, Cursor = System.Windows.Input.Cursors.Hand, Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)) };
        close.Child = new TextBlock { Text = "✕", FontSize = 11, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        close.MouseLeftButtonUp += (_, e) => { e.Handled = true; CloseTab(tab); if (_ovLayer?.Visibility == Visibility.Visible) BuildOverview(); };
        body.Children.Add(close);

        var card = new Border { Width = 252, Margin = new Thickness(10), CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(current ? 2 : 1), Child = body, Cursor = System.Windows.Input.Cursors.Hand, ClipToBounds = false };
        card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        card.SetResourceReference(Border.BorderBrushProperty, current ? "AccentBrush" : "FieldBorderBrush");
        card.MouseEnter += (_, _) => close.Opacity = 1;
        card.MouseLeave += (_, _) => close.Opacity = 0;
        card.MouseLeftButtonUp += (_, e) => { if (e.Handled) return; Select(tab); HideOverview(); };
        return card;
    }

    private void AnimateCardIn(FrameworkElement card, int index)
    {
        if (!S.Animations) return;
        var st = new ScaleTransform(0.88, 0.88);
        card.RenderTransformOrigin = new Point(0.5, 0.5);
        card.RenderTransform = st;
        card.Opacity = 0;
        var delay = TimeSpan.FromMilliseconds(Math.Min(index * 30, 300));
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        card.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)) { BeginTime = delay });
        st.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(300)) { BeginTime = delay, EasingFunction = ease });
        st.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(300)) { BeginTime = delay, EasingFunction = ease });
    }
}
