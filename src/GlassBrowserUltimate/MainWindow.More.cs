using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    private bool _gripDown;
    private Button? _profileBtn;
    private ImageSource? _defIcon, _defLogo;

    private void InitMoreUi()
    {
        // szkło: ponowne zastosowanie, gdy okno jest już widoczne (Windows bywa wtedy bardziej „łaskawy”)
        ContentRendered += (_, _) =>
        {
            foreach (var ms in new[] { 150, 700, 2000 })
            {
                var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
                tm.Tick += (sender, _) => { ((DispatcherTimer)sender!).Stop(); ApplyBackdropCore(); };
                tm.Start();
            }
        };
        StateChanged += (_, _) => Dispatcher.BeginInvoke(new Action(() => { Dwm.HideSystemButtons(_hwnd); Dwm.Refresh(_hwnd); }), DispatcherPriority.Background);
        // uchwyt zmiany szerokości panelu bocznego
        SideGrip.MouseEnter += (_, _) => SideGrip.Background = (Brush)Application.Current.Resources["HoverBrush"];
        SideGrip.MouseLeave += (_, _) => { if (!_gripDown) SideGrip.Background = Brushes.Transparent; };
        SideGrip.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) { S.SideCompact = !S.SideCompact; SaveSettings(); ApplyAll(); e.Handled = true; return; }
            _gripDown = true;
            SideGrip.CaptureMouse();
            e.Handled = true;
        };
        SideGrip.MouseMove += (_, e) =>
        {
            if (!_gripDown) return;
            SideCol.Width = new GridLength(Math.Clamp(e.GetPosition(BodyGrid).X, 64, 420));
        };
        SideGrip.MouseLeftButtonUp += (_, e) =>
        {
            if (!_gripDown) return;
            _gripDown = false;
            SideGrip.ReleaseMouseCapture();
            SideGrip.Background = Brushes.Transparent;
            var x = e.GetPosition(BodyGrid).X;
            if (x < 120) S.SideCompact = true;
            else { S.SideCompact = false; S.SideWidth = (int)Math.Clamp(x, 170, 420); }
            SaveSettings();
            ApplyAll();
        };

        // upuszczenie linku na „+” otwiera go w nowej karcie
        HookNewTabDrop(NewTabBtn);
        HookNewTabDrop(SideNewBtn);
    }

    private static string? DroppedText(IDataObject d)
    {
        try
        {
            if (d.GetDataPresent(DataFormats.UnicodeText) && d.GetData(DataFormats.UnicodeText) is string t1 && !string.IsNullOrWhiteSpace(t1))
                return t1.Split('\n')[0].Trim();
            if (d.GetDataPresent(DataFormats.Text) && d.GetData(DataFormats.Text) is string t2 && !string.IsNullOrWhiteSpace(t2))
                return t2.Split('\n')[0].Trim();
        }
        catch { }
        return null;
    }

    private void HookNewTabDrop(UIElement el)
    {
        el.AllowDrop = true;
        el.DragOver += (_, e) => { e.Effects = DroppedText(e.Data) != null ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        el.Drop += (_, e) =>
        {
            var t = DroppedText(e.Data);
            if (t != null) _ = AddTabAsync(ToUrl(t));
            e.Handled = true;
        };
    }

    // ---------- ikona aplikacji ----------

    private void ApplyAppIcon()
    {
        _defIcon ??= Icon;
        _defLogo ??= LogoImg.Source;
        if (AppIcons.Source == null)
        {
            AppIcons.Source = AppIcons.LoadSource();
            if (AppIcons.Source == null && _defLogo is BitmapSource bs)
            {
                if (!bs.IsFrozen && bs.CanFreeze) { bs = bs.Clone(); bs.Freeze(); }
                AppIcons.Source = bs;
            }
        }
        var img = AppIcons.Render(S.AppIcon);
        Icon = img ?? _defIcon;
        LogoImg.Source = img ?? _defLogo;
    }

    // ---------- profile na pasku narzędzi ----------

    private void UpdateProfileButton()
    {
        if (_profileBtn == null) return;
        var pid = _current?.ProfileId ?? "main";
        var prof = S.Profiles.FirstOrDefault(p => p.Id == pid);
        var color = prof != null ? Themes.Parse(prof.Color) : ((SolidColorBrush)Application.Current.Resources["AccentBrush"]).Color;
        var name = prof?.Name ?? "Główny";
        var grid = new Grid { Width = 26, Height = 26 };
        var icon = Icons.Vector("profile", 22);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        icon.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(icon);
        var dot = new Border
        {
            Width = 11, Height = 11, CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(color), BorderThickness = new Thickness(1.5),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
        };
        dot.SetResourceReference(Border.BorderBrushProperty, "PanelBrush");
        grid.Children.Add(dot);
        _profileBtn.Content = grid;
        _profileBtn.ToolTip = "Profil tej karty: " + name;
    }

    private void ShowProfileMenu(FrameworkElement anchor)
    {
        var m = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        AddItem(m, "Nowa karta: Główny", () => _ = AddTabAsync(null, false, "main"));
        foreach (var p in S.Profiles.ToList())
        {
            var id = p.Id;
            AddItem(m, "Nowa karta: " + p.Name, () => _ = AddTabAsync(null, false, id));
        }
        m.Items.Add(new Separator());
        AddItem(m, "Nowa karta prywatna", () => _ = NewTabAndFocusAsync(true));
        AddItem(m, "Dodaj lub zarządzaj profilami…", () => _ = AddTabAsync("gb://settings#profile"));
        m.IsOpen = true;
    }

    // ---------- brak internetu i błędy połączenia ----------

    private bool HandleNetworkError(BrowserTab tab, CoreWebView2 cw, CoreWebView2NavigationCompletedEventArgs e)
    {
        var st = e.WebErrorStatus;
        if (st is not (CoreWebView2WebErrorStatus.Disconnected or CoreWebView2WebErrorStatus.CannotConnect or CoreWebView2WebErrorStatus.HostNameNotResolved
            or CoreWebView2WebErrorStatus.ConnectionAborted or CoreWebView2WebErrorStatus.ConnectionReset or CoreWebView2WebErrorStatus.Timeout
            or CoreWebView2WebErrorStatus.ServerUnreachable)) return false;
        var url = tab.LastNavUrl;
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase) || url.Contains("gb.internal", StringComparison.OrdinalIgnoreCase)) return false;
        var net = System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
        var kind = !net || st == CoreWebView2WebErrorStatus.Disconnected ? "offline"
            : st == CoreWebView2WebErrorStatus.HostNameNotResolved ? "dns"
            : st == CoreWebView2WebErrorStatus.Timeout ? "timeout" : "refused";
        cw.Navigate("https://gb.internal/offline?k=" + kind + "&u=" + Uri.EscapeDataString(url) + "&d=" + Uri.EscapeDataString(st.ToString()));
        return true;
    }

    // ---------- bezpieczeństwo ----------

    private static readonly HashSet<string> RiskyExt = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".msi", ".bat", ".cmd", ".ps1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".scr", ".com", ".pif", ".lnk",
        ".jar", ".hta", ".reg", ".dll", ".cpl", ".msix", ".appx", ".msp", ".application",
    };

    private static bool IsRiskyFile(string name) => RiskyExt.Contains(System.IO.Path.GetExtension(name));

    // ---------- Lumen: przeciąganie okna, postęp ładowania w polu adresu ----------

    private Border? _fill;
    private ScaleTransform? _fillScale;

    /// <summary>Element, względem którego wyrównujemy listę podpowiedzi (cały pasek adresu).</summary>
    private FrameworkElement SugTarget() => (AddressBox.Parent as FrameworkElement)?.Parent as FrameworkElement ?? AddressBox;

    private void InitLumenUi()
    {
        System.Windows.Input.MouseButtonEventHandler drag = (sender, e) =>
        {
            if (S.UiStyle != "lumen" || e.ChangedButton != System.Windows.Input.MouseButton.Left || !ReferenceEquals(e.OriginalSource, sender)) return;
            if (e.ClickCount == 2) { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; return; }
            try { DragMove(); } catch { }
        };
        SugTarget().SizeChanged += (_, _) =>
        {
            if (_sugPopup is { IsOpen: true, Child: Border c }) c.Width = Math.Max(300, SugTarget().ActualWidth);
        };
        ToolBarGrid.MouseLeftButtonDown += drag;
        TitleBar.MouseLeftButtonDown += drag;
        AddressBox.LostKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(new Action(UpdateAddress), DispatcherPriority.Background);

        if (AddressBox.Parent is Grid g)
        {
            _fillScale = new ScaleTransform(0, 1);
            _fill = new Border { IsHitTestVisible = false, RenderTransformOrigin = new Point(0, 0.5), RenderTransform = _fillScale, Opacity = 0 };
            _fill.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
            Grid.SetColumnSpan(_fill, Math.Max(1, g.ColumnDefinitions.Count));
            g.Children.Insert(0, _fill);
        }
    }

    private void ProgressStart()
    {
        if (_fill == null || _fillScale == null || S.UiStyle != "lumen") return;
        _fillScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        _fill.BeginAnimation(UIElement.OpacityProperty, null);
        _fillScale.ScaleX = 0;
        _fill.Opacity = 0.22;
        _fillScale.BeginAnimation(ScaleTransform.ScaleXProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 0.8, TimeSpan.FromSeconds(5))
        { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } });
    }

    private void ProgressDone()
    {
        if (_fill == null || _fillScale == null) return;
        var cur = _fillScale.ScaleX;
        _fillScale.BeginAnimation(ScaleTransform.ScaleXProperty, new System.Windows.Media.Animation.DoubleAnimation(cur, 1, TimeSpan.FromMilliseconds(180)));
        var fade = new System.Windows.Media.Animation.DoubleAnimation(_fill.Opacity, 0, TimeSpan.FromMilliseconds(320)) { BeginTime = TimeSpan.FromMilliseconds(180) };
        fade.Completed += (_, _) => { _fillScale.BeginAnimation(ScaleTransform.ScaleXProperty, null); _fillScale.ScaleX = 0; };
        _fill.BeginAnimation(UIElement.OpacityProperty, fade);
    }
}
