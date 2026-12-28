using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow : Window
{
    private static readonly Settings S = AppData.Load<Settings>("settings.json");
    private static readonly Store _store = new();
    private static readonly Blocker _blocker = new();
    private readonly List<BrowserTab> _tabs = new();
    private readonly List<TabGroup> _groups = new();
    private static readonly ObservableCollection<DownloadItem> _downloads = new();
    private readonly Stack<string> _closed = new();
    private BrowserTab? _current;
    private static CoreWebView2Environment? _env, _privEnv;
    private static bool _booted;
    private readonly string? _startUrl;
    private readonly bool _privateWindow;
    private static string _privDir = "";
    private IntPtr _hwnd;
    private readonly DispatcherTimer _sleepTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly DispatcherTimer _flushTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private WindowState _stateBeforeFullscreen = WindowState.Normal;

    private const string NewTabUrl = "https://gb.internal/newtab";

    public MainWindow() : this(null, false) { }

    public MainWindow(string? startUrl, bool privateWindow)
    {
        _startUrl = startUrl;
        _privateWindow = privateWindow;
        Themes.SetCustom(S.CustomThemes ?? new());
        S.Validate();
        if (S.SettingsVersion < 2) { S.IconPack = "line"; S.SettingsVersion = 2; }
        if (S.SettingsVersion < 3) { if (!S.ShowBookmarksBar) S.BookmarksBar = "never"; S.SettingsVersion = 3; }
        if (S.SettingsVersion < 4) { if (S.Backdrop == "none") { S.Transparency = false; S.Backdrop = "auto"; } S.SettingsVersion = 4; }
        InitializeComponent();
        DownloadsList.ItemsSource = _downloads;
        ApplyAll();

        if (S.WinLeft > -90000 && S.WinWidth >= 720 && S.WinHeight >= 460 &&
            S.WinLeft < SystemParameters.VirtualScreenWidth - 100 && S.WinTop < SystemParameters.VirtualScreenHeight - 100)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = S.WinLeft; Top = S.WinTop; Width = S.WinWidth; Height = S.WinHeight;
        }
        if (S.WinMaximized) WindowState = WindowState.Maximized;

        var other = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(w => w != this && w.IsLoaded);
        if (other != null)
        {
            var b = other.WindowState == WindowState.Maximized ? other.RestoreBounds : new Rect(other.Left, other.Top, other.ActualWidth, other.ActualHeight);
            WindowStartupLocation = WindowStartupLocation.Manual;
            WindowState = WindowState.Normal;
            Left = b.Left + 32; Top = b.Top + 32; Width = b.Width; Height = b.Height;
        }
        if (_privateWindow) Title = "Prywatne okno – Glass Browser Ultimate";

        SourceInitialized += (_, _) => { _hwnd = new WindowInteropHelper(this).Handle; ApplyBackdrop(); };
        Loaded += async (_, _) => await InitAsync();
        StateChanged += OnStateChanged;
        SizeChanged += (_, _) => { UpdateTabWidths(false); FitAddress(); };
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += OnClosing;
        BmBar.DragOver += BmBar_DragOver;
        BmBar.DragLeave += (_, _) => ClearBarMarker();
        BmBar.Drop += BmBar_Drop;
        InitMoreUi();
        InitLumenUi();
        AddressBox.GotKeyboardFocus += (_, _) => AnimateAddress(true);
        AddressBox.LostKeyboardFocus += (_, _) => AnimateAddress(false);
        AddressBox.TextChanged += (_, _) => UpdateSuggestions();
        Deactivated += (_, _) => CloseSuggestions();
        AddressBox.LostKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(new Action(CloseSuggestions));
        foreach (var strip in new Panel[] { TabStrip, SideStrip })
        {
            strip.MouseMove += TabStrip_MouseMove;
            strip.MouseLeftButtonUp += (_, _) => EndDrag();
            strip.LostMouseCapture += (_, _) => { if (_dragTab != null) EndDrag(); };
        }
    }

    // ---------- start ----------

    private CoreWebView2EnvironmentOptions MakeOptions() => new()
    {
        AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required --enable-smooth-scrolling --enable-gpu-rasterization --enable-zero-copy" + (S.BackgroundAudio ? " --disable-renderer-backgrounding --disable-background-timer-throttling --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion" : ""),
        AreBrowserExtensionsEnabled = true,
    };

    private async Task InitAsync()
    {
        try
        {
            _env ??= await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppData.Dir, "WebView2"), MakeOptions());
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Nie udało się uruchomić silnika WebView2.\nZainstaluj „WebView2 Runtime” od Microsoftu i spróbuj ponownie.\n\n" + ex.Message,
                "Glass Browser Ultimate", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            return;
        }

        var firstWindow = !_booted;
        _booted = true;
        if (firstWindow) _ = _blocker.LoadAsync(S.CustomRules);
        _sleepTimer.Tick += async (_, _) => await SleepTabsAsync();
        _sleepTimer.Start();
        _flushTimer.Tick += (_, _) => _store.FlushIfDirty();
        _flushTimer.Start();
        if (firstWindow) { Updater.CleanOld(); StartUpdateChecks(); StartReminderTimer(); }
        StartMediaTimer();

        if (firstWindow)
        foreach (var r in AppData.Load<DownloadFile>("downloads.json").Items.Take(60))
            _downloads.Add(new DownloadItem { Name = r.Name, Path = r.Path, Url = r.Url, Total = r.Size, Received = r.Size, State = r.State, Time = r.Time });
        UpdateDownloadsEmpty();
        RefreshBookmarksBar();
        await RestoreOrOpenAsync();
    }

    private async Task RestoreOrOpenAsync()
    {
        if (_startUrl != null || _privateWindow) { await AddTabAsync(_startUrl); AddressBox.Focus(); return; }
        if (!S.WelcomeDone) { await AddTabAsync("gb://welcome"); return; }

        if (S.Startup == "restore")
        {
            var ses = AppData.Load<SessionFile>("session.json");
            if (ses.Tabs.Count > 0)
            {
                foreach (var g in ses.Groups) _groups.Add(MakeGroup(g.Name, g.Color, g.Collapsed, g.Id));
                BrowserTab? first = null;
                foreach (var st in ses.Tabs)
                {
                    var t = await CreateTabAsync(false, string.IsNullOrEmpty(st.Profile) || (st.Profile != "main" && !S.Profiles.Any(p => p.Id == st.Profile)) ? "main" : st.Profile);
                    if (t?.View.CoreWebView2 == null) continue;
                    first ??= t;
                    t.View.CoreWebView2.Navigate(string.IsNullOrWhiteSpace(st.Url) ? NewTabUrl : st.Url);
                    if (!string.IsNullOrEmpty(st.Group)) SetTabGroup(t, _groups.FirstOrDefault(g => g.Id == st.Group) ?? _groups.FirstOrDefault(g => g.Name == st.Group), false);
                    if (st.Pinned) { t.SetPinned(true); }
                }
                if (first != null) { Select(first); RebuildStrip(); UpdateTabWidths(false); return; }
            }
        }

        if (S.Startup == "home" && !string.IsNullOrWhiteSpace(S.HomePage)) await AddTabAsync(S.HomePage);
        else { await AddTabAsync(null); AddressBox.Focus(); }
    }

    // ---------- karty ----------

    private async Task<BrowserTab?> CreateTabAsync(bool priv, string profile = "main")
    {
        priv |= _privateWindow;
        var env = priv ? await GetPrivEnvAsync() : profile == "main" ? _env : await GetProfileEnvAsync(profile);
        if (env == null) return null;

        var tab = new BrowserTab { Env = env, Private = priv, ProfileId = profile };
        tab.Header.Tag = tab;
        tab.ApplyStyle(S);
        tab.SetProfile(profile, S.Profiles.FirstOrDefault(p => p.Id == profile)?.Color);
        if (priv) tab.TitleText.Text = "Prywatna karta";
        tab.Header.MouseLeftButtonDown += (_, _) => { Select(tab); BeginDrag(tab); };
        tab.Header.MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) CloseTab(tab); };
        tab.Header.MouseRightButtonUp += (_, e) => { ShowTabMenu(tab); e.Handled = true; };
        tab.CloseBtn.Click += (_, _) => CloseTab(tab);
        tab.AudioBtn.Click += (_, _) => ToggleMute(tab);

        _tabs.Add(tab);
        WebHost.Children.Add(tab.View);
        Select(tab);
        RebuildStrip();
        if (S.Animations)
        {
            tab.Header.Width = 0;
            tab.Header.Opacity = 0;
            tab.Header.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220)));
            AnimateNewTab(tab.Header);
        }
        UpdateTabWidths(true);

        try
        {
            await tab.View.EnsureCoreWebView2Async(env);
        }
        catch
        {
            CloseTab(tab);
            return null;
        }

        WireTab(tab);
        return tab;
    }

    private async Task AddTabAsync(string? input, bool priv = false, string profile = "main")
    {
        var tab = await CreateTabAsync(priv, profile);
        if (tab?.View.CoreWebView2 == null) return;
        tab.View.CoreWebView2.Navigate(string.IsNullOrWhiteSpace(input) ? NewTabUrl : ToUrl(input));
    }

    private void Select(BrowserTab tab)
    {
        if (_ovLayer?.Visibility == Visibility.Visible) HideOverview();
        if (_current != null && _current != tab) _current.LastActive = DateTime.UtcNow;
        _current = tab;
        UpdateProfileButton();
        foreach (var t in _tabs)
        {
            var on = t == tab;
            t.View.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            t.SetSelected(on, S.Animations);
            try
            {
                if (t.View.CoreWebView2 is { } mc)
                    mc.MemoryUsageTargetLevel = on || t.Playing || DateTime.UtcNow - t.LastAudible < TimeSpan.FromMinutes(10) || (S.NoSleepMessengers && Sites.IsMessenger(t.TopHost))
                        ? CoreWebView2MemoryUsageTargetLevel.Normal : CoreWebView2MemoryUsageTargetLevel.Low;
            }
            catch { }
        }
        ApplySplit();
        tab.LastActive = DateTime.UtcNow;
        if (tab.Suspended && tab.View.CoreWebView2 != null)
        {
            try { tab.View.CoreWebView2.Resume(); } catch { }
            tab.Suspended = false;
        }
        if (_groups.Any(g => g.Collapsed)) { RebuildStrip(); UpdateTabWidths(false); }
        UpdateReloadIcon();
        UpdateAddress();
        UpdateNav();
        UpdateStar();
        UpdateShield();
        UpdateTranslateIcon();
        UpdateBmBarVisibility();
        SetLoadBar(tab.Loading);
    }

    private void CloseTab(BrowserTab tab)
    {
        var index = _tabs.IndexOf(tab);
        if (index < 0) return;

        if (!tab.Private && tab.View.CoreWebView2 is { } cw0 && cw0.Source.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            _closed.Push(cw0.Source);
            while (_closed.Count > 20) _closed.Pop();
        }

        _tabs.RemoveAt(index);
        WebHost.Children.Remove(tab.View);
        try { tab.View.Dispose(); } catch { }
        _focusHooked.Remove(tab);
        ApplySplit();

        if (tab.Group != null && !_tabs.Any(x => x.Group == tab.Group)) _groups.Remove(tab.Group);
        if (_tabs.Count == 0) { Close(); return; }
        if (tab == _current) Select(_tabs[Math.Min(index, _tabs.Count - 1)]);

        if (S.Animations && TabStrip.Children.Contains(tab.Header))
        {
            var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(160));
            anim.Completed += (_, _) => { RebuildStrip(); UpdateTabWidths(false); };
            tab.Header.BeginAnimation(WidthProperty, anim);
            tab.Header.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(160)));
            UpdateTabWidths(true);
        }
        else
        {
            RebuildStrip();
            UpdateTabWidths(false);
        }
    }

    private void RebuildStrip()
    {
        var side = S.TabLayout == "side";
        Panel panel = side ? SideStrip : TabStrip;
        TabStrip.Children.Clear();
        SideStrip.Children.Clear();
        TabGroup? last = null;
        foreach (var t in _tabs)
        {
            if (t.Group != null && t.Group != last) panel.Children.Add(t.Group.Chip);
            last = t.Group;
            if (t.Group?.Collapsed == true && t != _current) continue;
            panel.Children.Add(t.Header);
        }
        UpdateTabBarVisibility();
    }

    private void UpdateTabWidths(bool animate)
    {
        if (S.TabLayout == "side")
        {
            foreach (var t in _tabs) { t.Header.BeginAnimation(WidthProperty, null); t.Header.Width = double.NaN; }
            return;
        }
        var visible = TabStrip.Children.OfType<Border>().Select(b => b.Tag).OfType<BrowserTab>().Where(t => _tabs.Contains(t)).ToList();
        if (visible.Count == 0) return;
        var chips = TabStrip.Children.OfType<Border>().Where(b => b.Tag is TabGroup).Sum(b => (b.ActualWidth > 0 ? b.ActualWidth : 70) + 6);
        var pinned = visible.Count(t => t.Pinned);
        var normal = visible.Count - pinned;
        var available = RootGrid.ActualWidth - (S.UiStyle is "lumen" or "float" ? 70 : 252) - chips - pinned * 44;
        var max = S.UiStyle == "float" ? 200.0 : S.UiStyle == "lumen" ? 420.0 : S.TabWidth switch { "narrow" => 150.0, "wide" => 280.0, _ => 210.0 };
        var w = normal > 0 ? Math.Clamp(available / normal, 52, max) : max;

        foreach (var t in visible)
        {
            var target = t.Pinned ? 40.0 : w;
            if (animate && S.Animations)
                t.Header.BeginAnimation(WidthProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            else
            {
                t.Header.BeginAnimation(WidthProperty, null);
                t.Header.Width = target;
            }
        }
    }

    private async Task SleepTabsAsync()
    {
        foreach (var t in _tabs.ToList())
        {
            if (t == _current || t.Suspended || t.View.CoreWebView2 is not { } cw) continue;
            if (DateTime.UtcNow - t.LastActive < TimeSpan.FromMinutes(S.SleepMinutes) || cw.IsDocumentPlayingAudio || DateTime.UtcNow - t.LastAudible < TimeSpan.FromMinutes(10)) continue;
            if (S.NoSleepMessengers && Sites.IsMessenger(t.TopHost)) continue;
            try { t.Suspended = await cw.TrySuspendAsync(); } catch { }
        }
    }

    private void ToggleMute(BrowserTab tab)
    {
        if (tab.View.CoreWebView2 is not { } cw) return;
        tab.Muted = !tab.Muted;
        cw.IsMuted = tab.Muted;
        UpdateAudioIcon(tab);
    }

    private static void UpdateAudioIcon(BrowserTab tab)
    {
        tab.AudioBtn.Content = tab.Muted ? "🔇" : "🔊";
        tab.AudioBtn.Visibility = tab.Playing || tab.Muted ? Visibility.Visible : Visibility.Collapsed;
        tab.AudioBtn.ToolTip = tab.Muted ? "Włącz dźwięk" : "Wycisz kartę";
    }

    // ---------- adres i nawigacja ----------

    private string ToUrl(string input)
    {
        input = input.Trim();
        if (input.Length == 0) return NewTabUrl;
        if (input.StartsWith("gb://", StringComparison.OrdinalIgnoreCase)) return "https://gb.internal/" + input[5..].Trim('/');

        if (Uri.TryCreate(input, UriKind.Absolute, out var uri) &&
            (uri.Scheme == "http" || uri.Scheme == "https" || uri.Scheme == "file" || uri.Scheme == "about" || uri.Scheme == "edge"))
            return input;

        if (input.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) && !input.Contains(' ')) return "http://" + input;
        if (!input.Contains(' ') && input.Contains('.') && !input.EndsWith('.')) return "https://" + input;
        return S.SearchUrl(input);
    }

    private string _addrFull = "";

    private static string PrettyAddress(string url)
    {
        if ((url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) && Uri.TryCreate(url, UriKind.Absolute, out var u))
            return u.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? u.Host[4..] : u.Host;
        return url;
    }

    private void SetAddressText(string full)
    {
        _addrFull = full;
        AddressBox.Text = S.UiStyle == "lumen" ? PrettyAddress(full) : full;
    }

    private void UpdateAddress()
    {
        if (AddressBox.IsKeyboardFocusWithin) return;
        if (_current?.View.CoreWebView2 is not { } cw) { SetAddressText(""); return; }
        var src = cw.Source ?? "";
        if (src.StartsWith("https://gb.internal/", StringComparison.OrdinalIgnoreCase))
        {
            var p = src["https://gb.internal/".Length..].Trim('/');
            SetAddressText(p == "newtab" || p == "" ? "" : "gb://" + p);
        }
        else SetAddressText(src == "about:blank" ? "" : src);
    }

    private void UpdateNav()
    {
        var cw = _current?.View.CoreWebView2;
        BackBtn.IsEnabled = cw?.CanGoBack ?? false;
        FwdBtn.IsEnabled = cw?.CanGoForward ?? false;
    }

    private void UpdateReloadIcon()
    {
        Icons.Apply(ReloadBtn, S.IconPack, _current?.Loading == true ? "stop" : "reload");
    }

    private void Go(string? input)
    {
        var cw = _current?.View.CoreWebView2;
        if (cw == null) return;
        cw.Navigate(string.IsNullOrWhiteSpace(input) ? NewTabUrl : ToUrl(input));
    }

    private void AddressBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (_sugPopup?.IsOpen == true && (e.Key == Key.Down || e.Key == Key.Up)) { MoveSuggestion(e.Key == Key.Down ? 1 : -1); e.Handled = true; return; }
        if (e.Key == Key.Enter && _sugPopup?.IsOpen == true && _sugIndex >= 0 && _sugIndex < _sugItems.Count)
        {
            var picked = _sugItems[_sugIndex].Url;
            CloseSuggestions();
            Go(picked);
            _current?.View.Focus();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Enter || e.Key == Key.Escape) CloseSuggestions();
        if (e.Key == Key.Enter)
        {
            var text = AddressBox.Text;
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) _ = AddTabAsync(text); else Go(text);
            _current?.View.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            UpdateAddress();
            _current?.View.Focus();
            e.Handled = true;
        }
    }

    private void AddressBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (S.UiStyle == "lumen" && _addrFull.Length > 0 && AddressBox.Text != _addrFull) AddressBox.Text = _addrFull;
        Dispatcher.BeginInvoke(new Action(() => AddressBox.SelectAll()));
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e) { var cw = _current?.View.CoreWebView2; if (cw != null && cw.CanGoBack) cw.GoBack(); }
    private void FwdBtn_Click(object sender, RoutedEventArgs e) { var cw = _current?.View.CoreWebView2; if (cw != null && cw.CanGoForward) cw.GoForward(); }
    private void ReloadBtn_Click(object sender, RoutedEventArgs e)
    {
        var cw = _current?.View.CoreWebView2;
        if (cw == null) return;
        if (_current!.Loading) cw.Stop(); else cw.Reload();
    }
    private void HomeBtn_Click(object sender, RoutedEventArgs e) => Go(string.IsNullOrWhiteSpace(S.HomePage) ? null : S.HomePage);
    private void NewTabBtn_Click(object sender, RoutedEventArgs e) => _ = NewTabAndFocusAsync(false);

    private async Task NewTabAndFocusAsync(bool priv)
    {
        await AddTabAsync(null, priv);
        AddressBox.Focus();
    }

    // ---------- skróty klawiszowe ----------

    private static string? ComboOf(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var m = Keyboard.Modifiers;
        string name = key switch
        {
            Key.OemPlus or Key.Add => "plus",
            Key.OemMinus or Key.Subtract => "minus",
            Key.OemComma => "comma",
            >= Key.D0 and <= Key.D9 => ((int)key - (int)Key.D0).ToString(),
            _ => key.ToString().ToLowerInvariant(),
        };
        if (name.Contains("ctrl") || name.Contains("shift") || name.Contains("alt") || name.Contains("win") || name == "system" || name == "none") return null;
        return ((m & ModifierKeys.Control) != 0 ? "ctrl+" : "") + ((m & ModifierKeys.Alt) != 0 ? "alt+" : "") + ((m & ModifierKeys.Shift) != 0 ? "shift+" : "") + name;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var combo = ComboOf(e);
        if (combo == null) return;
        if (combo == "escape" && _ovLayer?.Visibility == Visibility.Visible) { HideOverview(); e.Handled = true; return; }
        if (combo == "escape" && _fs && _fsManual) { _fsManual = false; SetFullscreen(false); e.Handled = true; return; }
        if (combo == "escape" && FindBar.Visibility == Visibility.Visible) { CloseFind(); e.Handled = true; return; }
        // pola tekstowe (adres, wyszukiwanie) zachowują zwykłe skróty edycji
        if (HandleCombo(combo)) e.Handled = true;
    }

    private bool HandleCombo(string combo)
    {
        if (TryCustomShortcut(combo, out var customHandled)) return customHandled;
        var tab = _current;
        var cw = tab?.View.CoreWebView2;
        switch (combo)
        {
            case "ctrl+t": _ = NewTabAndFocusAsync(false); return true;
            case "ctrl+shift+a": ToggleOverview(); return true;
            case "ctrl+shift+p": case "ctrl+k": ShowPalette(); return true;
            case "f11": if (_fs) { _fsManual = false; SetFullscreen(false); } else { _fsManual = true; SetFullscreen(true); } return true;
            case "ctrl+n": OpenNewWindow(); return true;
            case "ctrl+shift+n": OpenNewWindow(null, true); return true;
            case "ctrl+shift+b": S.BookmarksBar = S.BookmarksBar == "never" ? "always" : "never"; SaveSettings(); foreach (var w in AllWindows()) w.UpdateBmBarVisibility(); return true;
            case "ctrl+w": if (tab != null) Dispatcher.BeginInvoke(new Action(() => CloseTab(tab))); return true;
            case "ctrl+shift+t": if (_closed.Count > 0) _ = AddTabAsync(_closed.Pop()); return true;
            case "ctrl+l": case "f6": case "alt+d": AddressBox.Focus(); return true;
            case "ctrl+r": case "f5": cw?.Reload(); return true;
            case "ctrl+shift+r": case "ctrl+f5": cw?.Reload(); return true;
            case "ctrl+tab": SwitchTab(1); return true;
            case "ctrl+shift+tab": SwitchTab(-1); return true;
            case "ctrl+d": ToggleBookmark(); return true;
            case "ctrl+shift+o": _ = AddTabAsync("gb://bookmarks"); return true;
            case "ctrl+h": _ = AddTabAsync("gb://history"); return true;
            case "ctrl+j": ShowDownloads(); return true;
            case "ctrl+f": OpenFind(); return true;
            case "ctrl+p": try { cw?.ShowPrintUI(CoreWebView2PrintDialogKind.Browser); } catch { } return true;
            case "f12": cw?.OpenDevToolsWindow(); return true;
            case "ctrl+plus": case "ctrl+shift+plus": Zoom(+0.1); return true;
            case "ctrl+minus": Zoom(-0.1); return true;
            case "ctrl+0": Zoom(0); return true;
            case "alt+left": if (cw != null && cw.CanGoBack) cw.GoBack(); return true;
            case "alt+right": if (cw != null && cw.CanGoForward) cw.GoForward(); return true;
            case "alt+home": Go(string.IsNullOrWhiteSpace(S.HomePage) ? null : S.HomePage); return true;
            case "ctrl+comma": _ = AddTabAsync("gb://settings"); return true;
            case "ctrl+shift+l": TranslateCurrent(); return true;
            case "ctrl+o": OpenLocalFile(); return true;
        }
        if (combo.StartsWith("ctrl+") && combo.Length == 6 && char.IsDigit(combo[5]))
        {
            var n = combo[5] - '0';
            if (n >= 1 && n <= 9 && _tabs.Count > 0) Select(n == 9 ? _tabs[^1] : _tabs[Math.Min(n - 1, _tabs.Count - 1)]);
            return true;
        }
        return false;
    }

    private void SwitchTab(int dir)
    {
        if (_tabs.Count < 2 || _current == null) return;
        var i = (_tabs.IndexOf(_current) + dir + _tabs.Count) % _tabs.Count;
        Select(_tabs[i]);
    }

    private void Zoom(double delta)
    {
        if (_current == null) return;
        var z = delta == 0 ? 1.0 : Math.Clamp(Math.Round(_current.View.ZoomFactor + delta, 2), 0.25, 5.0);
        _current.View.ZoomFactor = z;
    }

    // ---------- przesuwanie kart (przeciągnij i upuść) ----------

    private BrowserTab? _dragTab;
    private bool _dragging;
    private double _dragStart;
    private double _dragGrab;
    private double _dragShift;

    private bool Vert => S.TabLayout == "side";
    private Panel ActiveStrip => Vert ? SideStrip : TabStrip;

    private double Axis(Point p) => Vert ? p.Y : p.X;

    private void BeginDrag(BrowserTab tab)
    {
        _dragTab = tab;
        _dragging = false;
        _dragStart = Axis(Mouse.GetPosition(ActiveStrip));
        _dragGrab = Axis(Mouse.GetPosition(tab.Header));
        ActiveStrip.CaptureMouse();
    }

    private double Slot(FrameworkElement e)
    {
        if (Vert) return (double.IsNaN(e.Height) ? e.ActualHeight : e.Height) + e.Margin.Top + e.Margin.Bottom;
        return (double.IsNaN(e.Width) ? e.ActualWidth : e.Width) + e.Margin.Left + e.Margin.Right;
    }

    private double StartOf(FrameworkElement child)
    {
        double x = 0;
        foreach (var c in ActiveStrip.Children.OfType<FrameworkElement>())
        {
            if (c == child) return x + (Vert ? child.Margin.Top : child.Margin.Left);
            x += Slot(c);
        }
        return x;
    }

    private double MidOf(FrameworkElement c) => StartOf(c) + (Slot(c) - (Vert ? c.Margin.Top + c.Margin.Bottom : c.Margin.Left + c.Margin.Right)) / 2;

    private void TabStrip_MouseMove(object sender, MouseEventArgs e)
    {
        var tab = _dragTab;
        if (tab == null) return;
        if (e.LeftButton != MouseButtonState.Pressed) { EndDrag(); return; }

        var pos = Axis(e.GetPosition(ActiveStrip));
        if (!_dragging)
        {
            if (Math.Abs(pos - _dragStart) < 6) return;
            _dragging = true;
            Panel.SetZIndex(tab.Header, 10);
        }

        var h = tab.Header;
        var size = Vert ? (double.IsNaN(h.Height) ? h.ActualHeight : h.Height) : (double.IsNaN(h.Width) ? h.ActualWidth : h.Width);
        var want = Math.Max(0, pos - _dragGrab);
        var center = want + size / 2;

        for (var step = 0; step < 4; step++)
        {
            var kids = ActiveStrip.Children.OfType<FrameworkElement>().ToList();
            var i = kids.IndexOf(h);
            if (i < 0) break;
            var before = i > 0 ? kids[i - 1] : null;
            var after = i < kids.Count - 1 ? kids[i + 1] : null;

            if (before?.Tag is BrowserTab lt && center < MidOf(before)) { if (!SwapTabs(tab, lt)) break; }
            else if (after?.Tag is BrowserTab rt && center > MidOf(after)) { if (!SwapTabs(tab, rt)) break; }
            else if (before?.Tag is TabGroup lg && tab.Group == lg && center < MidOf(before)) { tab.SetGroup(null); RebuildStrip(); UpdateTabWidths(false); }
            else if (after?.Tag is TabGroup rg && tab.Group != rg && center > MidOf(after))
            {
                var first = _tabs.FirstOrDefault(t => t.Group == rg);
                if (first == null || !SwapTabs(tab, first)) break;
            }
            else break;
        }

        var shift = want - StartOf(h);
        _dragShift = shift;
        h.RenderTransform = Vert ? new TranslateTransform(0, shift) : new TranslateTransform(shift, 0);
    }

    private bool SwapTabs(BrowserTab tab, BrowserTab neighbour)
    {
        if (tab.Pinned != neighbour.Pinned) return false;
        var before = ActiveStrip.Children.OfType<FrameworkElement>().Where(c => c != tab.Header).ToDictionary(c => c, c => StartOf(c));
        var movingRight = _tabs.IndexOf(neighbour) > _tabs.IndexOf(tab);
        _tabs.Remove(tab);
        var n = _tabs.IndexOf(neighbour);
        _tabs.Insert(movingRight ? n + 1 : n, tab);

        var idx = _tabs.IndexOf(tab);
        var prev = idx > 0 ? _tabs[idx - 1] : null;
        var next = idx < _tabs.Count - 1 ? _tabs[idx + 1] : null;
        if (prev?.Group != null && prev.Group == next?.Group && tab.Group != prev.Group) tab.SetGroup(prev.Group);
        else if (tab.Group != null && prev?.Group != tab.Group && next?.Group != tab.Group) tab.SetGroup(null);
        foreach (var empty in _groups.Where(g => !_tabs.Any(t => t.Group == g)).ToList()) _groups.Remove(empty);

        RebuildStrip();
        UpdateTabWidths(false);
        if (S.Animations)
        {
            foreach (var kv in before)
            {
                var c = kv.Key;
                if (!ActiveStrip.Children.Contains(c)) continue;
                var delta = kv.Value - StartOf(c);
                if (Math.Abs(delta) < 1) continue;
                var tr = new TranslateTransform(Vert ? 0 : delta, Vert ? delta : 0);
                c.RenderTransform = tr;
                var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(190)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                anim.Completed += (_, _) => { if (ReferenceEquals(c.RenderTransform, tr)) c.RenderTransform = null; };
                tr.BeginAnimation(Vert ? TranslateTransform.YProperty : TranslateTransform.XProperty, anim);
            }
        }
        return true;
    }

    private void EndDrag()
    {
        var tab = _dragTab;
        _dragTab = null;
        var was = _dragging;
        _dragging = false;
        if (tab != null)
        {
            var h = tab.Header;
            if (was && S.Animations && Math.Abs(_dragShift) > 1)
            {
                var tr = new TranslateTransform(Vert ? 0 : _dragShift, Vert ? _dragShift : 0);
                h.RenderTransform = tr;
                var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(190)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                anim.Completed += (_, _) => { if (ReferenceEquals(h.RenderTransform, tr)) h.RenderTransform = null; Panel.SetZIndex(h, 0); };
                tr.BeginAnimation(Vert ? TranslateTransform.YProperty : TranslateTransform.XProperty, anim);
            }
            else { h.RenderTransform = null; Panel.SetZIndex(h, 0); }
        }
        TabStrip.ReleaseMouseCapture();
        SideStrip.ReleaseMouseCapture();
        if (was) { RebuildStrip(); UpdateTabWidths(false); }
    }
}
