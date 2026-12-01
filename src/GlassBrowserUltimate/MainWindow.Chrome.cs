using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    private static readonly string[] GroupColors = { "#4F8CFF", "#E5484D", "#F08A24", "#1FA971", "#8A5CFF", "#E0479E", "#14A3C7" };
    private static readonly string[] GroupColorNames = { "Niebieski", "Czerwony", "Pomarańczowy", "Zielony", "Fioletowy", "Różowy", "Turkusowy" };

    // ---------- motyw, ikony, układ ----------

    private void ApplyAll()
    {
        ApplyThemeResources();
        ApplyBackdrop();
        ApplyIcons();
        ToolRow.Height = new GridLength(S.Density == "compact" ? 40 : S.Density == "comfy" ? 52 : 46);
        foreach (var t in _tabs) t.ApplyStyle(S);
        foreach (var g in _groups) StyleChip(g);
        UpdateTabWidths(false);
        RefreshBookmarksBar();
        var scheme = Themes.Get(S.Theme).Dark ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light;
        foreach (var t in _tabs)
            if (t.View.CoreWebView2 != null) { try { t.View.CoreWebView2.Profile.PreferredColorScheme = scheme; } catch { } }
        PushToInternal(new { t = "css", css = Themes.CssVars(S) });
    }

    private void ApplyThemeResources()
    {
        var t = Themes.Get(S.Theme);
        var f = t.Glass ? Math.Clamp(0.35 + S.Glass / 100.0 * 1.3, 0.2, 2.0) : 1.0;
        var r = Application.Current.Resources;
        r["FgBrush"] = Themes.Brush(t.Fg);
        r["FgDimBrush"] = Themes.Brush(t.Fg, 0.62);
        r["BarBrush"] = Themes.Brush(t.Bar, f);
        r["ToolBrush"] = Themes.Brush(t.Tool, f);
        r["FieldBrush"] = Themes.Brush(t.Field, f);
        r["FieldBorderBrush"] = Themes.Brush(t.FieldBorder);
        r["HoverBrush"] = Themes.Brush(t.Hover);
        r["PressBrush"] = Themes.Brush(t.Press);
        r["TabSelBrush"] = Themes.Brush(t.TabSel, f);
        r["TabIdleBrush"] = Themes.Brush(t.TabIdle, f);
        r["PanelBrush"] = Themes.Brush(t.Panel);
        r["AccentBrush"] = Themes.Brush(S.Accent);
        r["WindowBrush"] = Themes.Brush(t.Win);
    }

    private void ApplyBackdrop()
    {
        if (_hwnd == IntPtr.Zero) return;
        var t = Themes.Get(S.Theme);
        var ok = false;
        if (t.Glass && S.Backdrop != "none") ok = Dwm.SetBackdrop(_hwnd, t.Dark, S.Backdrop == "mica" ? 2 : 3);
        else Dwm.SetBackdrop(_hwnd, t.Dark, 1);

        if (ok)
        {
            Background = Brushes.Transparent;
            if (HwndSource.FromHwnd(_hwnd)?.CompositionTarget is { } ct) ct.BackgroundColor = Colors.Transparent;
        }
        else Background = (Brush)Application.Current.Resources["WindowBrush"];
    }

    private void SetIcon(Button b, string key)
    {
        b.FontFamily = Icons.Font(S.IconPack);
        b.Content = Icons.Glyph(S.IconPack, key);
    }

    private void ApplyIcons()
    {
        SetIcon(BackBtn, "back"); SetIcon(FwdBtn, "forward"); SetIcon(ReloadBtn, "reload"); SetIcon(HomeBtn, "home");
        SetIcon(NewTabBtn, "newtab"); SetIcon(MenuBtn, "menu"); SetIcon(DownloadBtn, "download"); SetIcon(ShieldBtn, "shield");
        SetIcon(MinBtn, "min"); SetIcon(CloseBtn, "closeWin"); SetIcon(FindClose, "close"); SetIcon(StarBtn, "star"); SetIcon(MaxBtn, "max");
        UpdateReloadIcon();
        UpdateMaxIcon();
        UpdateStar();
    }

    private void UpdateMaxIcon() => MaxBtn.Content = Icons.Glyph(S.IconPack, WindowState == WindowState.Maximized ? "restore" : "max");

    private void OnStateChanged(object? sender, EventArgs e)
    {
        RootGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(8) : new Thickness(0);
        UpdateMaxIcon();
    }

    private void MinBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaxBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void SetLoadBar(bool loading)
    {
        LoadBar.BeginAnimation(WidthProperty, null);
        LoadBar.BeginAnimation(OpacityProperty, null);
        var full = Math.Max(ToolBarGrid.ActualWidth, 200);
        if (loading)
        {
            LoadBar.Opacity = 1;
            LoadBar.Width = 0;
            if (S.Animations)
                LoadBar.BeginAnimation(WidthProperty, new DoubleAnimation(0, full * 0.85, TimeSpan.FromSeconds(3)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
            else LoadBar.Width = full * 0.5;
        }
        else
        {
            LoadBar.Width = full;
            if (S.Animations) LoadBar.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(380)));
            else LoadBar.Opacity = 0;
        }
    }

    // ---------- okno dialogowe ----------

    private string? Ask(string title, string initial)
    {
        var box = new TextBox { Text = initial, Margin = new Thickness(0, 0, 0, 14), Padding = new Thickness(8, 6, 8, 6), FontSize = 13.5 };
        var ok = new Button { Content = "OK", Width = 84, Height = 30, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Anuluj", Width = 84, Height = 30, IsCancel = true };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok); buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(box); panel.Children.Add(buttons);

        var win = new Window
        {
            Title = title, Width = 400, SizeToContent = SizeToContent.Height, Owner = this, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Content = panel,
        };
        win.SetResourceReference(BackgroundProperty, "WindowBrush");
        win.SetResourceReference(ForegroundProperty, "FgBrush");
        ok.Click += (_, _) => win.DialogResult = true;
        win.Loaded += (_, _) => { box.Focus(); box.SelectAll(); };
        return win.ShowDialog() == true ? box.Text.Trim() : null;
    }

    // ---------- menu pomocnicze ----------

    private static ContextMenu NewMenu(UIElement target) => new() { PlacementTarget = target, Placement = PlacementMode.Bottom };

    private static void AddItem(ContextMenu m, string header, Action action, bool enabled = true)
    {
        var item = new MenuItem { Header = header, IsEnabled = enabled };
        item.Click += (_, _) => action();
        m.Items.Add(item);
    }

    private static void AddSep(ContextMenu m) => m.Items.Add(new Separator());

    // ---------- grupy kart ----------

    private TabGroup MakeGroup(string name, string color, bool collapsed)
    {
        var g = new TabGroup { Name = name, Color = color, Collapsed = collapsed };
        g.ChipText = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        g.Chip = new Border
        {
            Tag = g, Height = 26, CornerRadius = new CornerRadius(13), Padding = new Thickness(11, 0, 11, 0), Margin = new Thickness(4, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center, Child = g.ChipText, Cursor = Cursors.Hand,
        };
        WindowChrome.SetIsHitTestVisibleInChrome(g.Chip, true);
        g.Chip.MouseLeftButtonUp += (_, _) =>
        {
            g.Collapsed = !g.Collapsed;
            StyleChip(g);
            RebuildStrip();
            UpdateTabWidths(true);
        };
        g.Chip.MouseRightButtonUp += (_, e) => { ShowGroupMenu(g); e.Handled = true; };
        StyleChip(g);
        return g;
    }

    private static void StyleChip(TabGroup g)
    {
        g.ChipText.Text = (g.Collapsed ? "▸ " : "") + g.Name;
        g.Chip.Background = new SolidColorBrush(Themes.Parse(g.Color));
        g.Chip.Opacity = g.Collapsed ? 0.75 : 1;
    }

    private void SetTabGroup(BrowserTab tab, TabGroup? g, bool rebuild)
    {
        tab.SetGroup(g);
        if (g != null)
        {
            _tabs.Remove(tab);
            var last = _tabs.FindLastIndex(x => x.Group == g);
            _tabs.Insert(last >= 0 ? last + 1 : _tabs.Count, tab);
        }
        foreach (var empty in _groups.Where(x => !_tabs.Any(t => t.Group == x)).ToList()) _groups.Remove(empty);
        if (rebuild) { RebuildStrip(); UpdateTabWidths(true); }
    }

    private void TogglePin(BrowserTab tab)
    {
        tab.SetPinned(!tab.Pinned);
        _tabs.Remove(tab);
        var pinnedCount = _tabs.Count(t => t.Pinned);
        _tabs.Insert(Math.Min(pinnedCount, _tabs.Count), tab);
        RebuildStrip();
        UpdateTabWidths(true);
    }

    private void ShowTabMenu(BrowserTab tab)
    {
        var m = NewMenu(tab.Header);
        AddItem(m, "Nowa karta", () => _ = NewTabAndFocusAsync(false));
        AddItem(m, "Duplikuj kartę", () => _ = AddTabAsync(tab.View.CoreWebView2?.Source, tab.Private));
        AddItem(m, tab.Pinned ? "Odepnij kartę" : "Przypnij kartę", () => TogglePin(tab));
        AddItem(m, tab.Muted ? "Włącz dźwięk karty" : "Wycisz kartę", () => ToggleMute(tab));
        AddSep(m);
        AddItem(m, "Dodaj do nowej grupy…", () =>
        {
            var name = Ask("Nowa grupa", "Grupa " + (_groups.Count + 1));
            if (name == null) return;
            var g = MakeGroup(string.IsNullOrWhiteSpace(name) ? "Grupa" : name, GroupColors[_groups.Count % GroupColors.Length], false);
            _groups.Add(g);
            SetTabGroup(tab, g, true);
        });
        foreach (var g in _groups.ToList())
            if (tab.Group != g) AddItem(m, "Do grupy: " + g.Name, () => SetTabGroup(tab, g, true));
        if (tab.Group != null) AddItem(m, "Usuń z grupy", () => SetTabGroup(tab, null, true));
        AddSep(m);
        AddItem(m, "Zamknij kartę", () => CloseTab(tab));
        AddItem(m, "Zamknij pozostałe", () => { foreach (var t in _tabs.Where(x => x != tab && !x.Pinned).ToList()) CloseTab(t); });
        AddItem(m, "Zamknij karty po prawej", () =>
        {
            var i = _tabs.IndexOf(tab);
            foreach (var t in _tabs.Skip(i + 1).ToList()) CloseTab(t);
        });
        m.IsOpen = true;
    }

    private void ShowGroupMenu(TabGroup g)
    {
        var m = NewMenu(g.Chip);
        AddItem(m, "Zmień nazwę grupy…", () =>
        {
            var n = Ask("Nazwa grupy", g.Name);
            if (!string.IsNullOrWhiteSpace(n)) { g.Name = n; StyleChip(g); UpdateTabWidths(false); }
        });
        for (var i = 0; i < GroupColors.Length; i++)
        {
            var color = GroupColors[i];
            AddItem(m, "● " + GroupColorNames[i], () =>
            {
                g.Color = color;
                StyleChip(g);
                foreach (var t in _tabs.Where(x => x.Group == g)) t.SetGroup(g);
            });
        }
        AddSep(m);
        AddItem(m, g.Collapsed ? "Rozwiń grupę" : "Zwiń grupę", () => { g.Collapsed = !g.Collapsed; StyleChip(g); RebuildStrip(); UpdateTabWidths(true); });
        AddItem(m, "Rozgrupuj", () => { foreach (var t in _tabs.Where(x => x.Group == g).ToList()) SetTabGroup(t, null, false); RebuildStrip(); UpdateTabWidths(true); });
        AddItem(m, "Zamknij grupę", () => { foreach (var t in _tabs.Where(x => x.Group == g).ToList()) CloseTab(t); });
        m.IsOpen = true;
    }

    // ---------- zakładki ----------

    private void UpdateStar()
    {
        var url = _current?.View.CoreWebView2?.Source ?? "";
        var on = url.StartsWith("http", StringComparison.OrdinalIgnoreCase) && _store.FindBookmark(url) != null;
        StarBtn.Content = Icons.Glyph(S.IconPack, on ? "starOn" : "star");
        StarBtn.SetResourceReference(ForegroundProperty, on ? "AccentBrush" : "FgBrush");
    }

    private void StarBtn_Click(object sender, RoutedEventArgs e) => ToggleBookmark();

    private void ToggleBookmark()
    {
        if (_current?.View.CoreWebView2 is not { } cw) return;
        var url = cw.Source;
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return;
        var existing = _store.FindBookmark(url);
        if (existing != null) _store.Bookmarks.Remove(existing);
        else _store.Bookmarks.Add(new Bookmark { Title = string.IsNullOrWhiteSpace(cw.DocumentTitle) ? url : cw.DocumentTitle, Url = url });
        BookmarksChanged();
    }

    private void BookmarksChanged()
    {
        _store.SaveBookmarks();
        _store.FlushIfDirty();
        RefreshBookmarksBar();
        UpdateStar();
        PushToInternal(new { t = "bms", items = _store.Bookmarks.Select(b => new { b.Id, b.Title, b.Url }) });
    }

    private void RefreshBookmarksBar()
    {
        BmBar.Visibility = S.ShowBookmarksBar && _store.Bookmarks.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        BmPanel.Children.Clear();
        foreach (var b in _store.Bookmarks)
        {
            var btn = new Button { Content = string.IsNullOrWhiteSpace(b.Title) ? b.Url : b.Title, Style = (Style)FindResource("BmButton"), ToolTip = b.Url };
            btn.Click += (_, _) => Go(b.Url);
            btn.MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) _ = AddTabAsync(b.Url); };
            btn.MouseRightButtonUp += (_, e) => { ShowBookmarkMenu(b, btn); e.Handled = true; };
            BmPanel.Children.Add(btn);
        }
    }

    private void ShowBookmarkMenu(Bookmark b, UIElement target)
    {
        var m = NewMenu(target);
        AddItem(m, "Otwórz", () => Go(b.Url));
        AddItem(m, "Otwórz w nowej karcie", () => _ = AddTabAsync(b.Url));
        AddItem(m, "Zmień nazwę…", () =>
        {
            var n = Ask("Nazwa zakładki", b.Title);
            if (!string.IsNullOrWhiteSpace(n)) { b.Title = n; BookmarksChanged(); }
        });
        AddItem(m, "Zmień adres…", () =>
        {
            var u = Ask("Adres zakładki", b.Url);
            if (!string.IsNullOrWhiteSpace(u)) { b.Url = u; BookmarksChanged(); }
        });
        AddSep(m);
        AddItem(m, "Usuń zakładkę", () => { _store.Bookmarks.Remove(b); BookmarksChanged(); });
        m.IsOpen = true;
    }

    // ---------- szukanie na stronie ----------

    private void OpenFind() { FindBar.Visibility = Visibility.Visible; FindBox.Focus(); FindBox.SelectAll(); }

    private void CloseFind()
    {
        FindBar.Visibility = Visibility.Collapsed;
        _ = _current?.View.CoreWebView2?.ExecuteScriptAsync("window.getSelection().removeAllRanges()");
        _current?.View.Focus();
    }

    private void DoFind(bool backwards)
    {
        var q = FindBox.Text;
        if (q.Length == 0) return;
        _ = _current?.View.CoreWebView2?.ExecuteScriptAsync("window.find(" + JsonSerializer.Serialize(q) + ",false," + (backwards ? "true" : "false") + ",true,false,false,false)");
    }

    private void FindBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { DoFind((Keyboard.Modifiers & ModifierKeys.Shift) != 0); e.Handled = true; }
        else if (e.Key == Key.Escape) { CloseFind(); e.Handled = true; }
    }

    private void FindPrev_Click(object sender, RoutedEventArgs e) => DoFind(true);
    private void FindNext_Click(object sender, RoutedEventArgs e) => DoFind(false);
    private void FindClose_Click(object sender, RoutedEventArgs e) => CloseFind();

    // ---------- menu główne i tarcza ----------

    private void MenuBtn_Click(object sender, RoutedEventArgs e)
    {
        var m = NewMenu(MenuBtn);
        var cw = _current?.View.CoreWebView2;
        AddItem(m, "Nowa karta\tCtrl+T", () => _ = NewTabAndFocusAsync(false));
        AddItem(m, "Nowa karta prywatna\tCtrl+Shift+N", () => _ = NewTabAndFocusAsync(true));
        AddSep(m);
        AddItem(m, "Zakładki", () => _ = AddTabAsync("gb://bookmarks"));
        AddItem(m, "Historia", () => _ = AddTabAsync("gb://history"));
        AddItem(m, "Pobieranie", ShowDownloads);
        AddSep(m);
        AddItem(m, "Znajdź na stronie\tCtrl+F", OpenFind);
        AddItem(m, "Drukuj\tCtrl+P", () => { try { cw?.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); } catch { } });
        AddItem(m, "Przetłumacz stronę", () =>
        {
            var src = cw?.Source ?? "";
            if (src.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Go("https://translate.google.com/translate?sl=auto&tl=pl&u=" + Uri.EscapeDataString(src));
        });
        AddItem(m, "Zrzut ekranu strony", () => _ = ScreenshotAsync());
        AddItem(m, "Narzędzia deweloperskie\tF12", () => cw?.OpenDevToolsWindow());
        AddSep(m);
        AddItem(m, "Ustawienia", () => _ = AddTabAsync("gb://settings"));
        AddItem(m, "O programie", () => MessageBox.Show("Glass Browser Ultimate 1.0\nSilnik WebView2: " + (_env?.BrowserVersionString ?? "brak"),
            "Informacje", MessageBoxButton.OK, MessageBoxImage.Information));
        m.IsOpen = true;
    }

    private async Task ScreenshotAsync()
    {
        if (_current?.View.CoreWebView2 is not { } cw) return;
        try
        {
            var dir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            var path = Path.Combine(dir, "GlassBrowser-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
            using (var fs = File.Create(path)) await cw.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
            Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true });
        }
        catch { }
    }

    private static string SiteKey(string host) => host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
    private bool IsSiteDisabled(string host) => S.DisabledSites.Any(d => host == d || host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));

    private void UpdateShield()
    {
        var t = _current;
        ShieldCount.Text = t != null && t.Blocked > 0 ? t.Blocked.ToString() : "";
        var off = t != null && t.TopHost.Length > 0 && IsSiteDisabled(t.TopHost);
        ShieldBtn.Opacity = off ? 0.4 : 1;
    }

    private void ShieldBtn_Click(object sender, RoutedEventArgs e)
    {
        var tab = _current;
        if (tab == null) return;
        var host = SiteKey(tab.TopHost);
        var off = host.Length > 0 && IsSiteDisabled(host);
        var m = NewMenu(ShieldBtn);
        AddItem(m, "Zablokowano na tej stronie: " + tab.Blocked, () => { }, false);
        AddItem(m, "Zablokowano łącznie: " + S.TotalBlocked.ToString("N0"), () => { }, false);
        AddSep(m);
        if (host.Length > 0 && !host.Contains("gb.internal"))
            AddItem(m, off ? "Włącz blokowanie na " + host : "Wyłącz blokowanie na " + host, () =>
            {
                if (off) S.DisabledSites.RemoveAll(d => d == host || host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));
                else S.DisabledSites.Add(host);
                SaveSettings();
                ReinstallScripts();
                tab.View.CoreWebView2?.Reload();
                UpdateShield();
            });
        AddItem(m, "Ustawienia blokera", () => _ = AddTabAsync("gb://settings"));
        m.IsOpen = true;
    }

    // ---------- pobieranie (interfejs) ----------

    private void DownloadBtn_Click(object sender, RoutedEventArgs e) => ShowDownloads();
    private void ShowDownloads() { UpdateDownloadsEmpty(); DownloadsPopup.IsOpen = !DownloadsPopup.IsOpen; }
    private void UpdateDownloadsEmpty() => DlEmpty.Visibility = _downloads.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    private static DownloadItem? ItemOf(object sender) => (sender as FrameworkElement)?.Tag as DownloadItem;
    private void DlPause_Click(object sender, RoutedEventArgs e) => ItemOf(sender)?.Pause();
    private void DlResume_Click(object sender, RoutedEventArgs e) => ItemOf(sender)?.Resume();
    private void DlCancel_Click(object sender, RoutedEventArgs e) => ItemOf(sender)?.Cancel();

    private void DlOpen_Click(object sender, RoutedEventArgs e)
    {
        var it = ItemOf(sender);
        if (it == null) return;
        try { if (File.Exists(it.Path)) Process.Start(new ProcessStartInfo(it.Path) { UseShellExecute = true }); } catch { }
    }

    private void DlFolder_Click(object sender, RoutedEventArgs e)
    {
        var it = ItemOf(sender);
        if (it == null) return;
        try
        {
            if (File.Exists(it.Path)) Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + it.Path + "\"") { UseShellExecute = true });
            else OpenDownloadFolder();
        }
        catch { }
    }

    private void DlRemove_Click(object sender, RoutedEventArgs e)
    {
        var it = ItemOf(sender);
        if (it == null) return;
        if (it.Active) it.Cancel();
        _downloads.Remove(it);
        SaveDownloads();
        UpdateDownloadsEmpty();
    }

    private void DlOpenFolder_Click(object sender, RoutedEventArgs e) => OpenDownloadFolder();

    private string DownloadDir()
    {
        var d = S.DownloadDir;
        if (string.IsNullOrWhiteSpace(d)) d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        try { Directory.CreateDirectory(d); } catch { d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); }
        return d;
    }

    private void OpenDownloadFolder()
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + DownloadDir() + "\"") { UseShellExecute = true }); } catch { }
    }

    private void SaveDownloads()
    {
        var items = _downloads.Where(d => !d.Active).Take(100)
            .Select(d => new DownloadRecord { Name = d.Name, Path = d.Path, Url = d.Url, Size = d.Total > 0 ? d.Total : d.Received, State = d.State, Time = d.Time }).ToList();
        AppData.Save("downloads.json", new DownloadFile { Items = items });
    }

    // ---------- pełny ekran ----------

    private void SetFullscreen(bool fullscreen)
    {
        var v = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        TitleBar.Visibility = v;
        ToolBarGrid.Visibility = v;
        if (fullscreen) { BmBar.Visibility = Visibility.Collapsed; FindBar.Visibility = Visibility.Collapsed; }
        else RefreshBookmarksBar();
        WebHost.Margin = fullscreen ? new Thickness(0) : new Thickness(6, 0, 6, 6);

        if (fullscreen) { _stateBeforeFullscreen = WindowState; WindowState = WindowState.Maximized; }
        else WindowState = _stateBeforeFullscreen;
    }
}
