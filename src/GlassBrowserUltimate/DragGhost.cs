using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace GlassBrowserUltimate;

/// <summary>Półprzezroczysty „duch” przeciąganego elementu (podąża za kursorem).</summary>
internal sealed class DragGhost : Window
{
    [StructLayout(LayoutKind.Sequential)] private struct Pt { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pt p);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int i, int v);

    public DragGhost(string text)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false;
        Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual; Left = -10000; Top = -10000;
        var tb = new TextBlock { Text = text, FontSize = 12.5, MaxWidth = 200, TextTrimming = TextTrimming.CharacterEllipsis };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var card = new Border
        {
            Margin = new Thickness(8), Padding = new Thickness(12, 6, 12, 6), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1),
            Child = tb, Opacity = 0.95, Effect = new DropShadowEffect { BlurRadius = 14, Opacity = 0.35, ShadowDepth = 2 },
        };
        card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        Content = card;
        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x20 | 0x08000000 | 0x80); // przezroczysty dla myszy, bez aktywacji
        };
    }

    public void MoveToCursor()
    {
        if (!GetCursorPos(out var p)) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        Left = p.X / dpi.DpiScaleX + 12;
        Top = p.Y / dpi.DpiScaleY + 12;
    }
}

/// <summary>Powiadomienie o przypomnieniu (prawy dolny róg ekranu).</summary>
internal sealed class ReminderToast : Window
{
    [DllImport("user32.dll")] private static extern bool MessageBeep(uint type);

    public ReminderToast(string text, Action<int> snooze)
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false;
        Topmost = true; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual; Left = -10000; Top = -10000;

        var icon = Icons.Vector("bell", 20);
        icon.Margin = new Thickness(0, 0, 10, 0);
        var title = new TextBlock { Text = "Przypomnienie", FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
        title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(icon); head.Children.Add(title);

        var body = new TextBlock { Text = text, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, MaxWidth = 290, Margin = new Thickness(0, 10, 0, 14) };
        body.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");

        var ok = new Button { Content = "OK", Width = 84, Height = 30, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var later = new Button { Content = "Za 5 min", Width = 92, Height = 30 };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(ok); row.Children.Add(later);

        var panel = new StackPanel { Width = 310 };
        panel.Children.Add(head); panel.Children.Add(body); panel.Children.Add(row);
        var card = new Border
        {
            Margin = new Thickness(14), Padding = new Thickness(16), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Child = panel,
            Effect = new DropShadowEffect { BlurRadius = 20, Opacity = 0.4, ShadowDepth = 3 },
        };
        card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        Content = card;

        ok.Click += (_, _) => FadeClose();
        later.Click += (_, _) => { snooze(5); FadeClose(); };
        Loaded += (_, _) =>
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Right - ActualWidth - 6;
            var top = wa.Bottom - ActualHeight - 6;
            Top = top + 30;
            Opacity = 0;
            BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220)));
            BeginAnimation(TopProperty, new DoubleAnimation(top, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            MessageBeep(0x30);
        };
    }

    private void FadeClose()
    {
        var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
        a.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, a);
    }
}
