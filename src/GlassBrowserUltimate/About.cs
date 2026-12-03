using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace GlassBrowserUltimate;

/// <summary>Okno „O programie”: ikona, nazwa i wersja.</summary>
internal sealed class AboutWindow : Window
{
    public AboutWindow(Settings s, string engine)
    {
        var theme = Themes.Get(s.Theme);
        var accent = Themes.Parse(s.Accent);
        var fg = Themes.Brush(theme.Fg);
        var dim = Themes.Brush(theme.Fg, 0.65);

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var v = Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(1, 0, 0);
        var version = v.Major + "." + v.Minor;
        var build = Math.Max(0, v.Build);

        var logo = new Image
        {
            Width = 92, Height = 92, Margin = new Thickness(0, 6, 0, 14),
            Effect = new DropShadowEffect { BlurRadius = 22, Opacity = 0.45, ShadowDepth = 4, Color = accent },
        };
        try { logo.Source = new BitmapImage(new Uri("pack://application:,,,/logo.png")); } catch { }

        TextBlock Text(string text, double size, Brush brush, FontWeight? weight = null, double top = 0) => new()
        {
            Text = text, FontSize = size, Foreground = brush, FontWeight = weight ?? FontWeights.Normal,
            HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, top, 0, 0), TextWrapping = TextWrapping.Wrap,
        };

        var pill = new Border
        {
            CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 3, 14, 4), Margin = new Thickness(0, 10, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = new SolidColorBrush(Color.FromArgb(0x33, accent.R, accent.G, accent.B)),
            Child = Text("Wersja " + version, 13, new SolidColorBrush(accent), FontWeights.SemiBold),
        };

        var close = new Button { Content = "Zamknij", Width = 120, Height = 34, Margin = new Thickness(0, 24, 0, 0), IsDefault = true, IsCancel = true };
        close.Click += (_, _) => Close();

        var panel = new StackPanel { Width = 340, Margin = new Thickness(30, 30, 30, 28) };
        panel.Children.Add(logo);
        panel.Children.Add(Text("Glass Browser Ultimate", 22, fg, FontWeights.SemiBold));
        panel.Children.Add(pill);
        panel.Children.Add(Text("Szklana przeglądarka na silniku Chromium.", 12.5, dim, null, 16));
        panel.Children.Add(Text("Kompilacja " + build + " · Silnik WebView2: " + engine, 12, dim, null, 6));
        panel.Children.Add(Text(AppData.Portable ? "Wersja przenośna" : "Wersja zainstalowana", 12, dim, null, 2));
        panel.Children.Add(Text("Autor: Hubert3231 (GitHub)", 13, fg, FontWeights.SemiBold, 16));
        panel.Children.Add(Text("Stworzone z pomocą Claude AI (Anthropic)", 12, dim, null, 3));
        var link = new Hyperlink(new Run("github.com/Hubert3231/Glass-browser-ultimate")) { Foreground = new SolidColorBrush(accent) };
        link.Click += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo("https://github.com/Hubert3231/Glass-browser-ultimate") { UseShellExecute = true }); } catch { }
        };
        panel.Children.Add(new TextBlock(link) { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(close);

        var card = new Border
        {
            Margin = new Thickness(22), CornerRadius = new CornerRadius(26), Child = panel, BorderThickness = new Thickness(1),
            BorderBrush = Themes.Brush(theme.FieldBorder), Background = new SolidColorBrush(Themes.Parse(theme.Win)),
            Effect = new DropShadowEffect { BlurRadius = 30, Opacity = 0.5, ShadowDepth = 6 },
        };
        var glow = new Border
        {
            Margin = new Thickness(22), CornerRadius = new CornerRadius(26), IsHitTestVisible = false,
            Background = new RadialGradientBrush(Color.FromArgb(0x55, accent.R, accent.G, accent.B), Colors.Transparent)
            { Center = new Point(0.5, 0), GradientOrigin = new Point(0.5, 0), RadiusX = 0.85, RadiusY = 0.6 },
        };
        var root = new Grid();
        root.Children.Add(card);
        root.Children.Add(glow);
        Content = root;

        MouseLeftButtonDown += (_, e) => { try { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); } catch { } };
    }
}
