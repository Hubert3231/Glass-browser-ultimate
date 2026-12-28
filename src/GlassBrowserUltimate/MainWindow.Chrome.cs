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
using System.Windows.Media.Effects;
using System.Windows.Threading;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    private static readonly string[] GroupColors = { "#80868B", "#4F8CFF", "#E5484D", "#F5C518", "#1FA971", "#E0479E", "#8A5CFF", "#14A3C7", "#F08A24" };
    private static readonly string[] GroupColorNames = { "Szary", "Niebieski", "Czerwony", "Żółty", "Zielony", "Różowy", "Fioletowy", "Turkusowy", "Pomarańczowy" };

    // ---------- motyw, ikony, układ ----------

    private void ApplyAll()
    {
        Icons.Current = S.IconPack;
        ApplyThemeResources();
        ApplyBackdrop();
        ApplyIcons();
        ToolRow.Height = new GridLength(S.Density == "compact" ? 40 : S.Density == "comfy" ? 52 : 46);
        foreach (var t in _tabs) t.ApplyStyle(S);
        ApplyLayout();
        ApplyUiStyle();
        ApplyToolbarLayout();
        UpdateProfileButton();
        ApplyPageThemeAll();
        RefreshSideBookmarks();
        foreach (var g in _groups) StyleChip(g);
        UpdateTabWidths(false);
        RefreshBookmarksBar();
        var scheme = Themes.Get(S.Theme).Dark ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light;
        foreach (var t in _tabs)
            if (t.View.CoreWebView2 != null) { try { t.View.CoreWebView2.Profile.PreferredColorScheme = scheme; } catch { } ApplyTracking(t); }
        PushToInternal(new { t = "css", css = Themes.CssVars(S) });
    }

    private void ApplyThemeResources()
    {
        var t = Themes.Get(S.Theme);
        var seeThrough = S.Transparency && S.Backdrop != "none";
        var f = t.Opaque ? 1.0 : t.Glass ? Math.Clamp(0.35 + S.Glass / 100.0 * 1.3, 0.2, 2.0) : (seeThrough ? Math.Clamp(0.30 + S.Glass / 100.0 * 0.9, 0.3, 1.0) : 1.0);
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
        r["PanelBrush"] = Themes.Brush(t.Panel, S.GlassAll && S.Transparency && !t.Opaque ? 0.82 : 1.0);
        r["AccentBrush"] = Themes.Brush(S.Accent);
        r["WindowBrush"] = Themes.Brush(t.Win);
    }

    private void ApplyBackdrop()
    {
        ApplyBackdropCore();
        // ponowne zastosowanie po chwili: Windows czasem ignoruje efekt, gdy zmienia się zaraz po poprzednim
        Dispatcher.BeginInvoke(new Action(ApplyBackdropCore), DispatcherPriority.ApplicationIdle);
    }

    private bool _accentActive, _dwmActive;

    private void ApplyBackdropCore()
    {
        if (_hwnd == IntPtr.Zero) return;
        var t = Themes.Get(S.Theme);
        var build = Environment.OSVersion.Version.Build;
        var win11 = build >= 22621;
        var mode = S.Backdrop;
        if (mode == "auto") mode = t.Id == "glass-clear" ? "clear" : win11 ? "mica" : "blur";
        var want = S.Transparency && mode != "none" && !t.Opaque;
        var ok = false;
        var method = "wyłączone (jednolite okno)";

        if (!want)
        {
            if (_accentActive) { Dwm.SetAccent(_hwnd, 0, 0); _accentActive = false; }
            if (_dwmActive) { Dwm.SetBackdrop(_hwnd, t.Dark, 1); _dwmActive = false; }
        }
        else
        {
            // Mika i Akryl: efekty systemowe Windows 11
            if (win11 && (mode == "acrylic" || mode == "mica"))
            {
                if (_accentActive) { Dwm.SetAccent(_hwnd, 0, 0); _accentActive = false; }
                ok = Dwm.SetBackdrop(_hwnd, t.Dark, mode == "mica" ? 2 : 3);
                _dwmActive = ok;
                method = mode == "mica" ? "Mika (system Windows 11)" : "Akryl (system Windows 11)";
            }
            // klasyczna metoda (Windows 10 i zapas dla Windows 11)
            if (!ok)
            {
                if (_dwmActive) { Dwm.SetBackdrop(_hwnd, t.Dark, 1); _dwmActive = false; }
                Dwm.Extend(_hwnd);
                var state = mode == "clear" ? 2 : (mode == "acrylic" && build >= 17134) ? 4 : 3;
                var tint = Themes.Parse(t.Win);
                var alpha = state == 4 ? 0x18u : 0x01u;
                var abgr = (alpha << 24) | ((uint)tint.B << 16) | ((uint)tint.G << 8) | tint.R;
                ok = Dwm.SetAccent(_hwnd, state, abgr);
                _accentActive = ok;
                method = (state == 2 ? "przezroczyste" : state == 4 ? "akryl" : "rozmyte") + " (klasyczna metoda)";
            }
        }

        Dwm.LastInfo = "Windows " + Environment.OSVersion.Version + " · metoda: " + method + " · " + (want ? (ok ? "OK" : "nie udało się włączyć") : "wyłączone")
            + (Dwm.TransparencyEnabled() ? "" : " · UWAGA: w Windows wyłączone są efekty przezroczystości (Ustawienia → Personalizacja → Kolory)");

        if (ok)
        {
            var c = Themes.Parse(t.Win);
            c.A = (byte)Math.Clamp((int)(S.GlassDim / 100.0 * 235), 0, 235);
            Background = new SolidColorBrush(c);
            if (HwndSource.FromHwnd(_hwnd)?.CompositionTarget is { } ct) ct.BackgroundColor = Colors.Transparent;
        }
        else if (t.Opaque && t.Win2.Length > 0) Background = new LinearGradientBrush(Themes.Parse(t.Win), Themes.Parse(t.Win2), 40);
        else Background = (Brush)Application.Current.Resources["WindowBrush"];

        Dwm.HideSystemButtons(_hwnd);
        Dwm.Refresh(_hwnd);
    }

    private void ApplyIcons()
    {
        var p = S.IconPack;
        Icons.Current = p;
        Icons.Apply(BackBtn, p, "back"); Icons.Apply(FwdBtn, p, "forward"); Icons.Apply(HomeBtn, p, "home");
        Icons.Apply(NewTabBtn, p, "newtab", 17); Icons.Apply(MenuBtn, p, "menu"); Icons.Apply(DownloadBtn, p, "download");
        Icons.Apply(ShieldBtn, p, "shield", 17); Icons.Apply(MinBtn, p, "min", 12); Icons.Apply(CloseBtn, p, "closeWin", 12);
        Icons.Apply(FindClose, p, "close", 14);
        MediaBtn.Content = Icons.Vector("music", 17, _lastMediaPlaying);
        UpdateReloadIcon();
        UpdateMaxIcon();
        UpdateStar();
        UpdateTranslateIcon();
    }

    private void UpdateMaxIcon() => Icons.Apply(MaxBtn, S.IconPack, WindowState == WindowState.Maximized ? "restore" : "max", 12);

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
        if (S.UiStyle is "lumen" or "float") { if (loading) ProgressStart(); else ProgressDone(); return; }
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

    // ---------- grupy kart (jak w Brave) ----------

    private TabGroup MakeGroup(string name, string color, bool collapsed, string? id = null)
    {
        var g = new TabGroup { Name = name, Color = color, Collapsed = collapsed };
        if (!string.IsNullOrEmpty(id)) g.Id = id;
        g.ChipText = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        g.Chip = new Border
        {
            Tag = g, HorizontalAlignment = HorizontalAlignment.Left, Height = 24, MinWidth = 24, CornerRadius = new CornerRadius(12), Margin = new Thickness(4, 0, 4, 0),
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
        var named = !string.IsNullOrWhiteSpace(g.Name);
        g.ChipText.Text = (g.Collapsed ? "▸ " : "") + (named ? g.Name : (g.Collapsed ? "" : ""));
        g.Chip.Padding = named ? new Thickness(10, 0, 10, 0) : new Thickness(0);
        g.Chip.Background = new SolidColorBrush(Themes.Parse(g.Color));
        g.Chip.Opacity = g.Collapsed ? 0.72 : 1;
        g.Chip.ToolTip = named ? g.Name : "Grupa kart";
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

    private void CreateGroupFor(BrowserTab tab)
    {
        var g = MakeGroup("", GroupColors[(_groups.Count + 1) % GroupColors.Length], false);
        _groups.Add(g);
        SetTabGroup(tab, g, true);
        Dispatcher.BeginInvoke(new Action(() => ShowGroupEditor(g)), DispatcherPriority.Loaded);
    }

    private async Task NewTabInGroupAsync(TabGroup g)
    {
        var t = await CreateTabAsync(false);
        if (t?.View.CoreWebView2 == null) return;
        t.View.CoreWebView2.Navigate(NewTabUrl);
        SetTabGroup(t, g, true);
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

    private Border PopupCard(UIElement content)
    {
        var card = new Border
        {
            Child = content, Margin = new Thickness(12), Padding = new Thickness(16), CornerRadius = new CornerRadius(16),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 18, Opacity = 0.35, ShadowDepth = 2 },
        };
        // kolory „na żywo”: panel zmienia się razem z motywem
        card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
        return card;
    }

    private Window MakeDialog(UIElement content)
    {
        var win = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false, SizeToContent = SizeToContent.WidthAndHeight, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = PopupCard(content),
        };
        win.KeyDown += (_, e) => { if (e.Key == Key.Escape) win.Close(); };
        return win;
    }

    private void ShowGroupEditor(TabGroup g)
    {
        var title = new TextBlock { Text = "Grupa kart", FontWeight = FontWeights.SemiBold, FontSize = 15, Margin = new Thickness(0, 0, 0, 12) };
        title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var name = new TextBox { Text = g.Name, Width = 260, FontSize = 13.5, Padding = new Thickness(10, 7, 10, 7) };
        var color = g.Color;
        var colors = new WrapPanel { Width = 260, Margin = new Thickness(0, 14, 0, 0) };
        var dots = new List<(Border Dot, string Value)>();

        void Paint()
        {
            foreach (var (dot, value) in dots)
            {
                if (value == color) dot.SetResourceReference(Border.BorderBrushProperty, "FgBrush");
                else dot.BorderBrush = Brushes.Transparent;
            }
        }

        foreach (var c in GroupColors)
        {
            var chosen = c;
            var d = new Border
            {
                Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Margin = new Thickness(3), Cursor = Cursors.Hand,
                Background = new SolidColorBrush(Themes.Parse(c)), BorderThickness = new Thickness(2.5), BorderBrush = Brushes.Transparent,
            };
            d.MouseLeftButtonUp += (_, _) => { color = chosen; Paint(); };
            dots.Add((d, c));
            colors.Children.Add(d);
        }
        Paint();

        var ok = new Button { Content = "Gotowe", Width = 100, Height = 32, IsDefault = true, Margin = new Thickness(0, 16, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        var panel = new StackPanel();
        panel.Children.Add(title); panel.Children.Add(name); panel.Children.Add(colors); panel.Children.Add(ok);

        var win = MakeDialog(panel);
        ok.Click += (_, _) =>
        {
            g.Name = name.Text.Trim();
            g.Color = color;
            StyleChip(g);
            foreach (var t in _tabs.Where(x => x.Group == g)) t.SetGroup(g);
            UpdateTabWidths(false);
            win.Close();
        };
        win.Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
        win.ShowDialog();
    }

    private void ShowTabMenu(BrowserTab tab)
    {
        var m = NewMenu(tab.Header);
        AddItem(m, "Nowa karta", () => _ = NewTabAndFocusAsync(false));
        AddItem(m, "Duplikuj kartę", () => _ = AddTabAsync(tab.View.CoreWebView2?.Source, tab.Private));
        AddItem(m, "Przenieś do nowego okna", () => { OpenNewWindow(tab.View.CoreWebView2?.Source, tab.Private); CloseTab(tab); });
        AddItem(m, tab.Pinned ? "Odepnij kartę" : "Przypnij kartę", () => TogglePin(tab));
        AddItem(m, tab.Muted ? "Włącz dźwięk karty" : "Wycisz kartę", () => ToggleMute(tab));
        AddSep(m);
        AddItem(m, "Dodaj do nowej grupy", () => CreateGroupFor(tab));
        foreach (var g in _groups.ToList())
        {
            var group = g;
            if (tab.Group != group) AddItem(m, "Dodaj do grupy: " + (string.IsNullOrWhiteSpace(group.Name) ? GroupColorNames[Math.Max(0, Array.IndexOf(GroupColors, group.Color))] : group.Name), () => SetTabGroup(tab, group, true));
        }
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
        AddItem(m, "Nowa karta w grupie", () => _ = NewTabInGroupAsync(g));
        AddItem(m, "Edytuj grupę (nazwa, kolor)…", () => ShowGroupEditor(g));
        AddSep(m);
        AddItem(m, g.Collapsed ? "Rozwiń grupę" : "Zwiń grupę", () => { g.Collapsed = !g.Collapsed; StyleChip(g); RebuildStrip(); UpdateTabWidths(true); });
        AddItem(m, "Rozgrupuj", () => { foreach (var t in _tabs.Where(x => x.Group == g).ToList()) SetTabGroup(t, null, false); RebuildStrip(); UpdateTabWidths(true); });
        AddItem(m, "Zamknij grupę", () => { foreach (var t in _tabs.Where(x => x.Group == g).ToList()) CloseTab(t); });
        m.IsOpen = true;
    }

    // ---------- zakładki (foldery, ikony stron, edytor) ----------

    private void UpdateStar()
    {
        var url = _current?.View.CoreWebView2?.Source ?? "";
        var on = url.StartsWith("http", StringComparison.OrdinalIgnoreCase) && _store.FindBookmark(url) != null;
        Icons.Apply(StarBtn, S.IconPack, on ? "starOn" : "star", 17, on);
        StarBtn.SetResourceReference(ForegroundProperty, on ? "AccentBrush" : "FgBrush");
    }

    private void StarBtn_Click(object sender, RoutedEventArgs e) => ToggleBookmark();

    private void ToggleBookmark()
    {
        if (_current?.View.CoreWebView2 is not { } cw) return;
        var url = cw.Source;
        if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return;
        var b = _store.FindBookmark(url);
        var isNew = b == null;
        if (b == null)
        {
            b = new Bookmark { Title = string.IsNullOrWhiteSpace(cw.DocumentTitle) ? url : cw.DocumentTitle, Url = url };
            _store.Bookmarks.Add(b);
            BookmarksChanged();
        }
        ShowBookmarkEditor(b, isNew, StarBtn);
    }

    private void BookmarksChanged()
    {
        _store.SaveBookmarks();
        _store.FlushIfDirty();
        foreach (var w in AllWindows())
        {
            w.RefreshBookmarksBar();
            w.UpdateStar();
            w.PushToInternal(new { t = "bms", items = _store.Bookmarks.Select(b => new { b.Id, b.Title, b.Url, b.Folder }), folders = _store.Folders });
        }
    }

    private static FrameworkElement BmIcon(string url)
    {
        var host = FaviconCache.HostOf(url);
        var bmp = host.Length > 0 ? FaviconCache.Load(host) : null;
        if (bmp != null) return new Image { Source = bmp, Width = 16, Height = 16 };
        return Icons.Vector("globe", 15);
    }

    private static FrameworkElement BmContent(FrameworkElement icon, string text)
    {
        var tb = new TextBlock { Text = text, FontSize = 12, Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 150 };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        icon.VerticalAlignment = VerticalAlignment.Center;
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        sp.Children.Add(icon);
        sp.Children.Add(tb);
        return sp;
    }

    private bool _favBusy;

    private void FetchMissingFavicons(List<string> hosts)
    {
        if (hosts.Count == 0 || _favBusy) return;
        _favBusy = true;
        _ = Task.Run(async () =>
        {
            var any = false;
            foreach (var h in hosts.Take(40)) await FaviconCache.EnsureAsync(h, () => any = true);
            Dispatcher.Invoke(() =>
            {
                _favBusy = false;
                if (any) { RefreshBookmarksBar(); PushToInternal(new { t = "favs" }); }
            });
        });
    }

    private void ShowFolderMenu(string folder, UIElement target)
    {
        var m = NewMenu(target);
        var items = _store.Bookmarks.Where(b => b.Folder == folder).ToList();
        if (items.Count == 0) AddItem(m, "(pusty folder)", () => { }, false);
        foreach (var b in items)
        {
            var bm = b;
            var item = new MenuItem { Header = BmContent(BmIcon(bm.Url), string.IsNullOrWhiteSpace(bm.Title) ? bm.Url : bm.Title) };
            item.Click += (_, _) => Go(bm.Url);
            AttachBarDrag(item, "b:" + bm.Id, string.IsNullOrWhiteSpace(bm.Title) ? bm.Url : bm.Title);
            item.MouseRightButtonUp += (_, e) => { ShowBookmarkMenu(bm, item); e.Handled = true; };
            m.Items.Add(item);
        }
        if (items.Count > 1)
        {
            AddSep(m);
            AddItem(m, "Otwórz wszystkie w kartach", () => { foreach (var b in items) _ = AddTabAsync(b.Url); });
        }
        m.IsOpen = true;
    }

    private void ShowFolderContextMenu(string folder, UIElement target)
    {
        var m = NewMenu(target);
        AddItem(m, "Zmień nazwę folderu…", () =>
        {
            var n = Ask("Nazwa folderu", folder);
            if (!string.IsNullOrWhiteSpace(n) && n != folder && !_store.Folders.Contains(n)) RenameFolder(folder, n);
        });
        AddItem(m, "Usuń folder (zakładki zostają)", () => DeleteFolder(folder));
        m.IsOpen = true;
    }

    private void NewFolderPrompt()
    {
        var n = Ask("Nowy folder zakładek", "");
        if (string.IsNullOrWhiteSpace(n) || _store.Folders.Contains(n)) return;
        _store.Folders.Add(n);
        BookmarksChanged();
    }

    private void RenameFolder(string oldName, string name)
    {
        var i = _store.Folders.IndexOf(oldName);
        if (i >= 0) _store.Folders[i] = name;
        foreach (var b in _store.Bookmarks.Where(x => x.Folder == oldName)) b.Folder = name;
        for (var k = 0; k < _store.BarOrder.Count; k++) if (_store.BarOrder[k] == "f:" + oldName) _store.BarOrder[k] = "f:" + name;
        BookmarksChanged();
    }

    private void DeleteFolder(string name)
    {
        _store.Folders.Remove(name);
        foreach (var b in _store.Bookmarks.Where(x => x.Folder == name)) b.Folder = "";
        BookmarksChanged();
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
        AddItem(m, "Edytuj zakładkę (nazwa, folder)…", () => ShowBookmarkEditor(b, false, target));
        AddSep(m);
        foreach (var f in _store.Folders.ToList())
        {
            var folderName = f;
            if (b.Folder != folderName) AddItem(m, "Przenieś do folderu: " + folderName, () => MoveBookmarkTo(b.Id, folderName));
        }
        if (!string.IsNullOrEmpty(b.Folder)) AddItem(m, "Przenieś na pasek zakładek", () => MoveBookmarkTo(b.Id, ""));
        AddItem(m, "Przenieś do nowego folderu…", () =>
        {
            var n = Ask("Nowy folder", "");
            if (string.IsNullOrWhiteSpace(n)) return;
            if (!_store.Folders.Contains(n)) _store.Folders.Add(n);
            MoveBookmarkTo(b.Id, n);
        });
        AddSep(m);
        AddItem(m, "Usuń zakładkę", () => { _store.Bookmarks.Remove(b); BookmarksChanged(); });
        m.IsOpen = true;
    }

    private void ShowBookmarkEditor(Bookmark b, bool isNew, UIElement anchor)
    {
        const string NewFolder = "\u0001new";
        var selected = b.Folder ?? "";

        var title = new TextBlock { Text = isNew ? "Dodano zakładkę" : "Edytuj zakładkę", FontWeight = FontWeights.SemiBold, FontSize = 15, Margin = new Thickness(0, 0, 0, 12) };
        title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var name = new TextBox { Text = b.Title, Width = 330, FontSize = 13.5, Padding = new Thickness(10, 7, 10, 7) };
        var url = new TextBlock { Text = b.Url, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 330, Margin = new Thickness(2, 6, 0, 0) };
        url.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
        var label = new TextBlock { Text = "Folder", FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 14, 0, 6) };
        label.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");

        var list = new StackPanel();
        var newBox = new TextBox { Width = 330, FontSize = 13, Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed, ToolTip = "Nazwa nowego folderu" };
        var rows = new List<(Border Row, System.Windows.Shapes.Ellipse Dot, string Value)>();

        void Paint()
        {
            foreach (var (row, dot, value) in rows)
            {
                var on = value == selected;
                dot.Visibility = on ? Visibility.Visible : Visibility.Hidden;
                row.Background = on ? (Brush)Application.Current.Resources["HoverBrush"] : Brushes.Transparent;
            }
        }

        void AddRow(string text, string value, FrameworkElement icon)
        {
            var tb = new TextBlock { Text = text, FontSize = 13, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
            var dot = new System.Windows.Shapes.Ellipse { Width = 9, Height = 9, VerticalAlignment = VerticalAlignment.Center };
            dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "AccentBrush");
            icon.VerticalAlignment = VerticalAlignment.Center;
            var dock = new DockPanel();
            DockPanel.SetDock(icon, Dock.Left);
            DockPanel.SetDock(dot, Dock.Right);
            dock.Children.Add(icon); dock.Children.Add(dot); dock.Children.Add(tb);
            var row = new Border { Padding = new Thickness(10, 7, 10, 7), CornerRadius = new CornerRadius(9), Cursor = Cursors.Hand, Child = dock, Background = Brushes.Transparent };
            row.MouseLeftButtonUp += (_, _) =>
            {
                selected = value;
                Paint();
                newBox.Visibility = value == NewFolder ? Visibility.Visible : Visibility.Collapsed;
                if (value == NewFolder) newBox.Focus();
            };
            rows.Add((row, dot, value));
            list.Children.Add(row);
        }

        AddRow("Pasek zakładek", "", Icons.Vector("star", 15));
        foreach (var f in _store.Folders.ToList()) AddRow(f, f, Icons.Vector("folder", 15));
        AddRow("Nowy folder…", NewFolder, Icons.Vector("newtab", 15));
        Paint();

        var scroll = new ScrollViewer { MaxHeight = 190, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = list };

        var remove = new Button { Content = "Usuń", Width = 84, Height = 32 };
        var cancel = new Button { Content = "Anuluj", Width = 84, Height = 32, Margin = new Thickness(0, 0, 8, 0), IsCancel = true };
        var save = new Button { Content = "Zapisz", Width = 96, Height = 32, IsDefault = true };
        var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        right.Children.Add(cancel); right.Children.Add(save);
        var bar = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(remove, Dock.Left);
        bar.Children.Add(remove); bar.Children.Add(right);

        var panel = new StackPanel();
        panel.Children.Add(title); panel.Children.Add(name); panel.Children.Add(url); panel.Children.Add(label);
        panel.Children.Add(scroll); panel.Children.Add(newBox); panel.Children.Add(bar);

        var win = MakeDialog(panel);
        try
        {
            var pt = anchor.PointToScreen(new Point(anchor.RenderSize.Width, anchor.RenderSize.Height));
            var dip = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice.Transform(pt) ?? pt;
            win.WindowStartupLocation = WindowStartupLocation.Manual;
            win.Left = Math.Max(0, dip.X - 400);
            win.Top = dip.Y + 4;
        }
        catch { }

        save.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(name.Text)) b.Title = name.Text.Trim();
            if (selected == NewFolder)
            {
                var nn = newBox.Text.Trim();
                if (nn.Length > 0) { if (!_store.Folders.Contains(nn)) _store.Folders.Add(nn); b.Folder = nn; }
            }
            else b.Folder = selected;
            BookmarksChanged();
            win.Close();
        };
        remove.Click += (_, _) => { _store.Bookmarks.Remove(b); BookmarksChanged(); win.Close(); };
        win.Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
        win.ShowDialog();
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

    private void MenuBtn_Click(object sender, RoutedEventArgs e) => ShowMainMenu();

    private Border MenuRow(string text, string hint, Action action, Popup popup)
    {
        var tb = new TextBlock { Text = text, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var dock = new DockPanel { LastChildFill = true };
        if (hint.Length > 0)
        {
            var h = new TextBlock { Text = hint, FontSize = 11.5, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            h.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
            DockPanel.SetDock(h, Dock.Right);
            dock.Children.Add(h);
        }
        dock.Children.Add(tb);
        var row = new Border { Padding = new Thickness(12, 8, 12, 8), CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = dock };
        row.MouseEnter += (_, _) => row.Background = (Brush)Application.Current.Resources["HoverBrush"];
        row.MouseLeave += (_, _) => row.Background = Brushes.Transparent;
        row.MouseLeftButtonUp += (_, _) => { popup.IsOpen = false; action(); };
        return row;
    }

    private Border MenuTile(string iconKey, string text, Action action, Popup popup)
    {
        var tb = new TextBlock { Text = text, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var icon = Icons.Vector(iconKey, 20);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        var sp = new StackPanel();
        sp.Children.Add(icon);
        sp.Children.Add(tb);
        var tile = new Border { Padding = new Thickness(6, 12, 6, 10), Margin = new Thickness(3), CornerRadius = new CornerRadius(12), Cursor = Cursors.Hand, Child = sp };
        tile.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
        tile.MouseEnter += (_, _) => tile.Background = (Brush)Application.Current.Resources["HoverBrush"];
        tile.MouseLeave += (_, _) => tile.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
        tile.MouseLeftButtonUp += (_, _) => { popup.IsOpen = false; action(); };
        return tile;
    }

    private static Border MenuSep()
    {
        var b = new Border { Height = 1, Margin = new Thickness(8, 5, 8, 5) };
        b.SetResourceReference(Border.BackgroundProperty, "FieldBorderBrush");
        return b;
    }

    private static StackPanel MenuSection(string title, bool open, IEnumerable<UIElement> rows)
    {
        var body = new StackPanel { Visibility = open ? Visibility.Visible : Visibility.Collapsed };
        foreach (var r in rows) body.Children.Add(r);
        var arrow = new TextBlock { Text = open ? "▾" : "▸", FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
        var label = new TextBlock { Text = title, FontSize = 12, FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        arrow.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
        label.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(arrow);
        line.Children.Add(label);
        var head = new Border { Padding = new Thickness(12, 9, 12, 7), Cursor = Cursors.Hand, Background = Brushes.Transparent, Child = line };
        head.MouseLeftButtonUp += (_, _) =>
        {
            var show = body.Visibility != Visibility.Visible;
            body.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            arrow.Text = show ? "▾" : "▸";
        };
        var section = new StackPanel();
        section.Children.Add(head);
        section.Children.Add(body);
        return section;
    }

    private void ShowMainMenu()
    {
        var popup = new Popup { StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade };
        var cw = _current?.View.CoreWebView2;
        var stack = new StackPanel();

        var tiles = new UniformGrid { Columns = 3, Margin = new Thickness(2, 2, 2, 6) };
        tiles.Children.Add(MenuTile("newtab", "Nowa karta", () => _ = NewTabAndFocusAsync(false), popup));
        tiles.Children.Add(MenuTile("globe", "Nowe okno", () => OpenNewWindow(), popup));
        tiles.Children.Add(MenuTile("shield", "Okno prywatne", () => OpenNewWindow(null, true), popup));
        stack.Children.Add(tiles);

        stack.Children.Add(MenuRow("Zakładki", "Ctrl+Shift+O", () => _ = AddTabAsync("gb://bookmarks"), popup));
        stack.Children.Add(MenuRow("Historia", "Ctrl+H", () => _ = AddTabAsync("gb://history"), popup));
        stack.Children.Add(MenuRow("Pobieranie", "Ctrl+J", ShowDownloads, popup));
        stack.Children.Add(MenuRow("Hasła", "", ShowPasswords, popup));
        if (_media != null && _mediaTab != null) stack.Children.Add(MenuRow("Odtwarzacz mediów", "", ShowMedia, popup));
        if (_upd != null) stack.Children.Add(MenuRow("Dostępna aktualizacja " + _upd.Version, "", ShowUpdateFound, popup));
        stack.Children.Add(MenuSep());
        stack.Children.Add(MenuSection("Narzędzia", false, new UIElement[]
        {
            MenuRow("Menedżer zadań (RAM)", "", ShowTaskManager, popup),
            MenuRow("Paleta poleceń", "Ctrl+Shift+P", () => ShowPalette(), popup),
            MenuRow("Podziel ekran", "", ShowSplitMenu, popup),
            MenuRow("Tryb skupienia", "", () => ShowFocusMenu(MenuBtn), popup),
            MenuRow("Raport prywatności", "", () => _ = AddTabAsync("gb://privacy"), popup),
            MenuRow("Sklep rozszerzeń", "", () => _ = AddTabAsync("gb://store"), popup),
            MenuRow("Diagnostyka", "", () => _ = AddTabAsync("gb://diag"), popup),
        }));
        stack.Children.Add(MenuSection("Czytanie i kolekcje", false, new UIElement[]
        {
            MenuRow("Widok czytnika", "", () => ToggleReader(), popup),
            MenuRow("Lista czytelnicza", "", () => _ = AddTabAsync("gb://reading"), popup),
            MenuRow("Dodaj do listy czytelniczej", "", () => AddToReadingList(MenuBtn), popup),
            MenuRow("Kolekcje kart", "", () => _ = AddTabAsync("gb://collections"), popup),
            MenuRow("Zapisz karty jako kolekcję", "", () => SaveCollection(), popup),
        }));
        stack.Children.Add(MenuSection("Wygląd", false, new UIElement[]
        {
            MenuRow(S.GlassAll ? "Szkło wszędzie: wł." : "Szkło wszędzie: wył.", "", ToggleGlassAll, popup),
            MenuRow("Pokaż/ukryj przestrzenie", "", ToggleWorkspaces, popup),
        }));
        stack.Children.Add(MenuSep());
        stack.Children.Add(MenuSection("Strona", false, new UIElement[]
        {
            MenuRow("Znajdź na stronie", "Ctrl+F", OpenFind, popup),
            MenuRow("Przetłumacz stronę", "Ctrl+Shift+L", TranslateCurrent, popup),
            MenuRow("Otwórz plik (PDF, obraz)…", "Ctrl+O", OpenLocalFile, popup),
            MenuRow("Drukuj", "Ctrl+P", () => { try { cw?.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); } catch { } }, popup),
            MenuRow("Zapisz stronę jako PDF", "", () => _ = SavePdfAsync(), popup),
            MenuRow("Obraz w obrazie", "", () => TogglePip(), popup),
            MenuRow("Zrzut ekranu strony", "", () => _ = ScreenshotAsync(), popup),
            MenuRow("Narzędzia deweloperskie", "F12", () => cw?.OpenDevToolsWindow(), popup),
        }));
        stack.Children.Add(MenuSection("Zakładki i dane", false, new UIElement[]
        {
            MenuRow("Nowy folder zakładek…", "", NewFolderPrompt, popup),
            MenuRow("Importuj zakładki z przeglądarki…", "", ShowImportDialog, popup),
            MenuRow("Pasek zakładek: " + (S.BookmarksBar == "always" ? "zawsze" : S.BookmarksBar == "newtab" ? "tylko na starcie" : "ukryty"), "zmień", CycleBookmarksBar, popup),
            MenuRow("Ciasteczka", "", () => _ = AddTabAsync("gb://cookies"), popup),
            MenuRow("Uprawnienia stron", "", () => _ = AddTabAsync("gb://permissions"), popup),
        }));
        var profileRows = new List<UIElement> { MenuRow("Nowa karta prywatna", "", () => _ = NewTabAndFocusAsync(true), popup) };
        foreach (var prof in S.Profiles.ToList())
        {
            var pid = prof.Id;
            profileRows.Add(MenuRow("Nowa karta w profilu: " + prof.Name, "", () => _ = AddTabAsync(null, false, pid), popup));
        }
        profileRows.Add(MenuRow("Zarządzaj profilami…", "", () => _ = AddTabAsync("gb://settings#profile"), popup));
        stack.Children.Add(MenuSection("Profile i karty prywatne", false, profileRows));

        stack.Children.Add(MenuSep());
        stack.Children.Add(MenuRow("Ustawienia", "Ctrl+,", () => _ = AddTabAsync("gb://settings"), popup));
        stack.Children.Add(MenuRow("Sprawdź aktualizacje", "", () => _ = CheckUpdatesAsync(true, null), popup));
        stack.Children.Add(MenuRow("O programie", "", ShowAbout, popup));

        var maxH = Math.Max(260, RootGrid.ActualHeight - TitleBar.ActualHeight - ToolBarGrid.ActualHeight - 46);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = maxH, Width = 300, Content = stack };
        var card = new Border
        {
            Margin = new Thickness(12), Padding = new Thickness(8), CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Child = scroll,
            Effect = new DropShadowEffect { BlurRadius = 18, Opacity = 0.35, ShadowDepth = 2 },
        };
        card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
        popup.Child = card;
        PlaceSidePopup(popup, 324, MenuBtn);
        popup.IsOpen = true;
    }

    private async Task ScreenshotAsync()
    {
        if (_current?.View.CoreWebView2 is not { } cw) return;
        try
        {
            var dir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            var path = Path.Combine(dir, "GlassBrowser-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
            using (var fs = File.Create(path)) await cw.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
            try
            {
                var bi = new System.Windows.Media.Imaging.BitmapImage();
                bi.BeginInit();
                bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(path);
                bi.EndInit();
                Clipboard.SetImage(bi);
            }
            catch { }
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
    private void ShowDownloads() { UpdateDownloadsEmpty(); PlaceSidePopup(DownloadsPopup, 414, DownloadBtn); DownloadsPopup.IsOpen = !DownloadsPopup.IsOpen; }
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

    private bool _fs, _fsManual, _fsUpdVisible;
    private Rect _fsRestore;
    private WindowState _fsState;

    private Rect MonitorRect()
    {
        var px = Dwm.MonitorBounds(_hwnd);
        if (px is not { } r) return new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
        var m = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice;
        if (m is not { } tr) return r;
        return new Rect(tr.Transform(new Point(r.Left, r.Top)), tr.Transform(new Point(r.Right, r.Bottom)));
    }

    /// <summary>Prawdziwy pełny ekran: sam film, bez pasków, ramki i paska zadań.</summary>
    private void SetFullscreen(bool fullscreen)
    {
        if (fullscreen == _fs) return;
        _fs = fullscreen;
        var chrome = System.Windows.Shell.WindowChrome.GetWindowChrome(this);

        if (fullscreen)
        {
            _fsState = WindowState;
            _fsRestore = WindowState == WindowState.Maximized ? RestoreBounds : new Rect(Left, Top, Width, Height);
            _fsUpdVisible = UpdateBar.Visibility == Visibility.Visible;
            RootGrid.RowDefinitions[0].Height = new GridLength(0);
            ToolRow.Height = new GridLength(0);
            TitleBar.Visibility = Visibility.Collapsed;
            ToolBarGrid.Visibility = Visibility.Collapsed;
            BmBar.Visibility = Visibility.Collapsed;
            FindBar.Visibility = Visibility.Collapsed;
            UpdateBar.Visibility = Visibility.Collapsed;
            SidePanel.Visibility = Visibility.Collapsed;
            SideCol.Width = new GridLength(0);
            WebHost.Margin = new Thickness(0);
            RootGrid.Margin = new Thickness(0);
            if (chrome != null) { chrome.CaptionHeight = 0; chrome.ResizeBorderThickness = new Thickness(0); }
            WindowState = WindowState.Normal;
            var r = MonitorRect();
            Left = r.Left; Top = r.Top; Width = r.Width; Height = r.Height;
            Topmost = true;
        }
        else
        {
            Topmost = false;
            if (chrome != null) { chrome.CaptionHeight = S.UiStyle is "lumen" or "float" ? 0 : 44; chrome.ResizeBorderThickness = new Thickness(6); }
            RootGrid.RowDefinitions[0].Height = new GridLength(44);
            TitleBar.Visibility = Visibility.Visible;
            ToolBarGrid.Visibility = Visibility.Visible;
            UpdateBar.Visibility = _fsUpdVisible ? Visibility.Visible : Visibility.Collapsed;
            if (_fsState == WindowState.Maximized) WindowState = WindowState.Maximized;
            else { WindowState = WindowState.Normal; Left = _fsRestore.Left; Top = _fsRestore.Top; Width = _fsRestore.Width; Height = _fsRestore.Height; }
            ApplyAll();
        }
    }

    // ---------- tłumacz stron ----------

    private void TranslateBtn_Click(object sender, RoutedEventArgs e) => TranslateCurrent();

    private void TranslateCurrent()
    {
        if (_current?.View.CoreWebView2 is not { } cw) return;
        var src = cw.Source;
        var original = Translator.Original(src);
        if (original != null) { cw.Navigate(original); return; }
        var translated = Translator.ToTranslated(src, S.TranslateTo);
        if (translated != null) cw.Navigate(translated);
    }

    private void UpdateTranslateIcon()
    {
        var src = _current?.View.CoreWebView2?.Source ?? "";
        var translated = Translator.IsTranslated(src);
        var can = src.StartsWith("http", StringComparison.OrdinalIgnoreCase);
        Icons.Apply(TranslateBtn, S.IconPack, "translate", 17, translated || (_current?.NeedsTranslate ?? false));
        TranslateBtn.IsEnabled = can;
        TranslateBtn.Opacity = can ? 1 : 0.35;
        TranslateBtn.ToolTip = translated ? "Pokaż oryginał" : "Przetłumacz stronę na: " + (Settings.Langs.TryGetValue(S.TranslateTo, out var n) ? n : S.TranslateTo) + " (Ctrl+Shift+L)";
    }

    // ---------- plik lokalny (PDF), O programie, uprawnienia ----------

    private void OpenLocalFile()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "PDF i strony|*.pdf;*.html;*.htm;*.svg;*.png;*.jpg;*.jpeg;*.gif;*.webp|Wszystkie pliki|*.*", Title = "Otwórz plik" };
        if (dlg.ShowDialog(this) != true) return;
        _ = AddTabAsync(new Uri(dlg.FileName).AbsoluteUri);
    }

    private void ShowAbout() => new AboutWindow(S, _env?.BrowserVersionString ?? "brak") { Owner = this }.ShowDialog();

    /// <summary>Pyta o zgodę dla strony. Zwraca „allow”, „deny” albo „later”.</summary>
    private string AskPermission(string host, string what)
    {
        var result = "later";
        var text = new TextBlock { Text = host + " chce uzyskać dostęp do " + what + ".", TextWrapping = TextWrapping.Wrap, FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 16), MaxWidth = 360 };
        text.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var allow = new Button { Content = "Zezwól", Width = 100, Height = 32, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var deny = new Button { Content = "Zablokuj", Width = 100, Height = 32, Margin = new Thickness(0, 0, 8, 0) };
        var later = new Button { Content = "Nie teraz", Width = 100, Height = 32, IsCancel = true };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(allow); row.Children.Add(deny); row.Children.Add(later);
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(text); panel.Children.Add(row);
        var win = new Window
        {
            Title = "Uprawnienia strony", SizeToContent = SizeToContent.WidthAndHeight, Owner = this, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Content = panel,
        };
        win.SetResourceReference(BackgroundProperty, "WindowBrush");
        allow.Click += (_, _) => { result = "allow"; win.Close(); };
        deny.Click += (_, _) => { result = "deny"; win.Close(); };
        win.ShowDialog();
        return result;
    }
}
