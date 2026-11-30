using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow : Window
{
    private readonly List<BrowserTab> _tabs = new();
    private BrowserTab? _current;
    private CoreWebView2Environment? _env;
    private readonly DispatcherTimer _sleepTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    private WindowState _stateBeforeFullscreen = WindowState.Normal;

    // Skrót wysyłany z wnętrza strony (WebView2 przechwytuje klawisze, więc przekazujemy je skryptem).
    private const string ShortcutScript = """
        window.addEventListener('keydown', function (e) {
          var k = (e.key || '').toLowerCase();
          if (e.ctrlKey && !e.shiftKey && !e.altKey && (k === 't' || k === 'w' || k === 'l' || k === 'r' || k === 'tab')) {
            e.preventDefault();
            window.chrome.webview.postMessage(k);
          } else if (e.key === 'F6') {
            e.preventDefault();
            window.chrome.webview.postMessage('l');
          }
        }, true);
        """;

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Loaded += async (_, _) => await InitAsync();
        StateChanged += OnStateChanged;
        SizeChanged += (_, _) => UpdateTabWidths();
        PreviewKeyDown += OnPreviewKeyDown;
    }

    // ---------- wygląd okna ----------

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (Dwm.TryApplyGlass(hwnd, dark: true))
        {
            Background = Brushes.Transparent;
            var source = HwndSource.FromHwnd(hwnd);
            if (source?.CompositionTarget != null)
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
        }
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        // Okno z WindowChrome po maksymalizacji wystaje poza ekran – kompensujemy marginesem.
        RootGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(8) : new Thickness(0);
        MaxBtn.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
    }

    private void MinBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaxBtn_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    // ---------- start ----------

    private async Task InitAsync()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GlassBrowserUltimate", "WebView2");
        try
        {
            var options = new CoreWebView2EnvironmentOptions
            {
                AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required",
            };
            _env = await CoreWebView2Environment.CreateAsync(null, dir, options);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Nie udało się uruchomić silnika WebView2.\nZainstaluj „WebView2 Runtime” od Microsoftu i spróbuj ponownie.\n\n" + ex.Message,
                "Glass Browser Ultimate", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }

        _sleepTimer.Tick += async (_, _) => await SleepTabsAsync();
        _sleepTimer.Start();

        await AddTabAsync(null);
        AddressBox.Focus();
    }

    // ---------- karty ----------

    /// <summary>Tworzy kartę i jej silnik, ale niczego w niej nie otwiera.</summary>
    private async Task<BrowserTab?> CreateTabAsync()
    {
        var tab = new BrowserTab();
        tab.Header.MouseLeftButtonDown += (_, _) => Select(tab);
        tab.Header.MouseDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Middle) CloseTab(tab);
        };
        tab.CloseButton.Click += (_, _) => CloseTab(tab);

        _tabs.Add(tab);
        TabStrip.Children.Add(tab.Header);
        WebHost.Children.Add(tab.View);
        Select(tab);
        UpdateTabWidths();

        try
        {
            await tab.View.EnsureCoreWebView2Async(_env);
        }
        catch
        {
            CloseTab(tab);
            return null;
        }

        WireTab(tab);
        return tab;
    }

    private async Task AddTabAsync(string? input)
    {
        var tab = await CreateTabAsync();
        if (tab?.View.CoreWebView2 == null) return;
        if (string.IsNullOrWhiteSpace(input)) tab.View.CoreWebView2.NavigateToString(StartPage.Html);
        else tab.View.CoreWebView2.Navigate(ToUrl(input));
    }

    private void WireTab(BrowserTab tab)
    {
        var cw = tab.View.CoreWebView2;
        cw.Settings.IsStatusBarEnabled = false;

        cw.DocumentTitleChanged += (_, _) =>
            tab.TitleText.Text = string.IsNullOrWhiteSpace(cw.DocumentTitle) ? "Nowa karta" : cw.DocumentTitle;

        cw.SourceChanged += (_, _) =>
        {
            if (tab == _current) UpdateAddress();
        };

        cw.HistoryChanged += (_, _) =>
        {
            if (tab == _current) UpdateNav();
        };

        cw.NavigationStarting += (_, _) =>
        {
            tab.Loading = true;
            if (tab == _current) ReloadBtn.Content = "\uE711";
        };

        cw.NavigationCompleted += (_, _) =>
        {
            tab.Loading = false;
            if (tab == _current) ReloadBtn.Content = "\uE72C";
        };

        // Okna otwierane przez strony (np. logowanie): nowa karta z zachowaniem powiązania ze stroną.
        cw.NewWindowRequested += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            try
            {
                var created = await CreateTabAsync();
                if (created?.View.CoreWebView2 != null)
                {
                    e.NewWindow = created.View.CoreWebView2;
                    e.Handled = true;
                }
            }
            finally
            {
                deferral.Complete();
            }
        };

        cw.WindowCloseRequested += (_, _) => CloseTab(tab);
        cw.ContainsFullScreenElementChanged += (_, _) => SetFullscreen(cw.ContainsFullScreenElement);
        cw.WebMessageReceived += (_, e) => HandleShortcut(tab, e.TryGetWebMessageAsString());

        _ = cw.AddScriptToExecuteOnDocumentCreatedAsync(ShortcutScript);
    }

    private void Select(BrowserTab tab)
    {
        if (_current != null) _current.LastActive = DateTime.UtcNow;
        _current = tab;

        foreach (var t in _tabs)
        {
            var on = t == tab;
            t.View.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            t.SetSelected(on);
        }

        tab.LastActive = DateTime.UtcNow;
        if (tab.Suspended && tab.View.CoreWebView2 != null)
        {
            tab.View.CoreWebView2.Resume();
            tab.Suspended = false;
        }

        ReloadBtn.Content = tab.Loading ? "\uE711" : "\uE72C";
        UpdateAddress();
        UpdateNav();
        tab.Header.BringIntoView();
    }

    private void CloseTab(BrowserTab tab)
    {
        var index = _tabs.IndexOf(tab);
        if (index < 0) return;

        _tabs.RemoveAt(index);
        TabStrip.Children.Remove(tab.Header);
        WebHost.Children.Remove(tab.View);
        tab.View.Dispose();

        if (_tabs.Count == 0)
        {
            Close();
            return;
        }

        if (tab == _current) Select(_tabs[Math.Min(index, _tabs.Count - 1)]);
        UpdateTabWidths();
    }

    private void UpdateTabWidths()
    {
        if (_tabs.Count == 0) return;
        // Miejsce na kartach = szerokość okna minus logo, przycisk „+” i przyciski okna.
        var available = ActualWidth - 56 - 44 - 150 - 40;
        var width = Math.Clamp(available / _tabs.Count, 60, 220);
        foreach (var t in _tabs) t.Header.Width = width;
    }

    private async Task SleepTabsAsync()
    {
        foreach (var t in _tabs.ToList())
        {
            if (t == _current || t.Suspended || t.View.CoreWebView2 is not { } cw) continue;
            if (DateTime.UtcNow - t.LastActive < TimeSpan.FromMinutes(5) || cw.IsDocumentPlayingAudio) continue;
            try
            {
                t.Suspended = await cw.TrySuspendAsync();
            }
            catch
            {
                // nie wszystkie strony da się uśpić – pomijamy
            }
        }
    }

    // ---------- pasek adresu i nawigacja ----------

    private static string ToUrl(string input)
    {
        input = input.Trim();
        if (input.Length == 0) return "about:blank";

        if (Uri.TryCreate(input, UriKind.Absolute, out var uri) &&
            (uri.Scheme == "http" || uri.Scheme == "https" || uri.Scheme == "file" || uri.Scheme == "about" || uri.Scheme == "edge"))
            return input;

        if (input.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) && !input.Contains(' '))
            return "http://" + input;

        if (!input.Contains(' ') && input.Contains('.'))
            return "https://" + input;

        return "https://www.google.com/search?q=" + Uri.EscapeDataString(input);
    }

    private void UpdateAddress()
    {
        if (AddressBox.IsKeyboardFocusWithin) return;
        if (_current?.View.CoreWebView2 is not { } cw)
        {
            AddressBox.Text = "";
            return;
        }

        var source = cw.Source ?? "";
        AddressBox.Text = source.StartsWith("data:", StringComparison.Ordinal) || source == "about:blank" ? "" : source;
    }

    private void UpdateNav()
    {
        var cw = _current?.View.CoreWebView2;
        BackBtn.IsEnabled = cw?.CanGoBack ?? false;
        FwdBtn.IsEnabled = cw?.CanGoForward ?? false;
    }

    private void Go(string? input)
    {
        var cw = _current?.View.CoreWebView2;
        if (cw == null) return;
        if (string.IsNullOrWhiteSpace(input)) cw.NavigateToString(StartPage.Html);
        else cw.Navigate(ToUrl(input));
    }

    private void AddressBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        Go(AddressBox.Text);
        _current?.View.Focus();
        e.Handled = true;
    }

    private void AddressBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        Dispatcher.BeginInvoke(new Action(() => AddressBox.SelectAll()));

    private void BackBtn_Click(object sender, RoutedEventArgs e)
    {
        var cw = _current?.View.CoreWebView2;
        if (cw != null && cw.CanGoBack) cw.GoBack();
    }

    private void FwdBtn_Click(object sender, RoutedEventArgs e)
    {
        var cw = _current?.View.CoreWebView2;
        if (cw != null && cw.CanGoForward) cw.GoForward();
    }

    private void ReloadBtn_Click(object sender, RoutedEventArgs e)
    {
        var cw = _current?.View.CoreWebView2;
        if (cw == null) return;
        if (_current!.Loading) cw.Stop();
        else cw.Reload();
    }

    private void HomeBtn_Click(object sender, RoutedEventArgs e) => Go(null);

    private void NewTabBtn_Click(object sender, RoutedEventArgs e) => _ = NewTabAndFocusAsync();

    private async Task NewTabAndFocusAsync()
    {
        await AddTabAsync(null);
        AddressBox.Focus();
    }

    // ---------- menu ----------

    private void MenuBtn_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = MenuBtn, Placement = PlacementMode.Bottom };

        void Add(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }

        Add("Strona startowa", () => Go(null));
        Add("Spotify", () => Go("https://open.spotify.com"));
        Add("Test Widevine (DRM)", () => Go("https://shaka-player-demo.appspot.com/"));
        Add("Informacje o silniku", () =>
            MessageBox.Show(
                "Glass Browser Ultimate 0.1\nSilnik WebView2: " + (_env?.BrowserVersionString ?? "brak"),
                "Informacje", MessageBoxButton.OK, MessageBoxImage.Information));

        menu.IsOpen = true;
    }

    // ---------- skróty klawiszowe ----------

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (ctrl && e.Key == Key.T) { HandleShortcut(_current, "t"); e.Handled = true; }
        else if (ctrl && e.Key == Key.W) { HandleShortcut(_current, "w"); e.Handled = true; }
        else if ((ctrl && e.Key == Key.L) || e.Key == Key.F6) { HandleShortcut(_current, "l"); e.Handled = true; }
        else if ((ctrl && e.Key == Key.R) || e.Key == Key.F5) { HandleShortcut(_current, "r"); e.Handled = true; }
        else if (ctrl && e.Key == Key.Tab) { HandleShortcut(_current, "tab"); e.Handled = true; }
    }

    private void HandleShortcut(BrowserTab? tab, string? key)
    {
        switch (key)
        {
            case "t":
                _ = NewTabAndFocusAsync();
                break;
            case "w":
                if (tab != null) CloseTab(tab);
                break;
            case "l":
                AddressBox.Focus();
                break;
            case "r":
                tab?.View.CoreWebView2?.Reload();
                break;
            case "tab":
                if (_tabs.Count > 1 && _current != null)
                    Select(_tabs[(_tabs.IndexOf(_current) + 1) % _tabs.Count]);
                break;
        }
    }

    // ---------- pełny ekran (np. wideo) ----------

    private void SetFullscreen(bool fullscreen)
    {
        TitleBar.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        ToolBarGrid.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
        WebHost.Margin = fullscreen ? new Thickness(0) : new Thickness(6, 0, 6, 6);

        if (fullscreen)
        {
            _stateBeforeFullscreen = WindowState;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowState = _stateBeforeFullscreen;
        }
    }
}
