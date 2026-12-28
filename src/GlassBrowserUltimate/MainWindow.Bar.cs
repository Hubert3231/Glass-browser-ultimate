using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    // ---------- pasek zakładek: wspólna kolejność folderów i zakładek ----------

    private string? _barDragKey;

    private List<string> EffectiveBarOrder()
    {
        var items = new List<string>();
        foreach (var f in _store.Folders) items.Add("f:" + f);
        foreach (var b in _store.Bookmarks.Where(x => string.IsNullOrEmpty(x.Folder))) items.Add("b:" + b.Id);
        var order = _store.BarOrder.Where(items.Contains).ToList();
        order.AddRange(items.Where(k => !order.Contains(k)));
        return order;
    }

    private void RefreshBookmarksBar()
    {
        UpdateBmBarVisibility();
        BmPanel.Children.Clear();
        foreach (var key in EffectiveBarOrder())
        {
            if (key.StartsWith("f:", StringComparison.Ordinal))
            {
                var folder = key[2..];
                var btn = new Button { Content = BmContent(Icons.Vector("folder", 15), folder), Style = (Style)FindResource("BmButton"), ToolTip = folder, Tag = key };
                btn.Click += (_, _) => ShowFolderMenu(folder, btn);
                btn.MouseRightButtonUp += (_, e) => { ShowFolderContextMenu(folder, btn); e.Handled = true; };
                AttachBarDrag(btn, key, folder);
                BmPanel.Children.Add(btn);
            }
            else
            {
                var id = key[2..];
                var bm = _store.Bookmarks.FirstOrDefault(x => x.Id == id);
                if (bm == null) continue;
                var title = string.IsNullOrWhiteSpace(bm.Title) ? bm.Url : bm.Title;
                var btn = new Button { Content = BmContent(BmIcon(bm.Url), title), Style = (Style)FindResource("BmButton"), ToolTip = bm.Url, Tag = key };
                btn.Click += (_, _) => Go(bm.Url);
                btn.MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) _ = AddTabAsync(bm.Url); };
                btn.MouseRightButtonUp += (_, e) => { ShowBookmarkMenu(bm, btn); e.Handled = true; };
                AttachBarDrag(btn, key, title);
                BmPanel.Children.Add(btn);
            }
        }
        RefreshSideBookmarks();
        FetchMissingFavicons(_store.Bookmarks.Select(x => FaviconCache.HostOf(x.Url)).Where(h => h.Length > 0 && !FaviconCache.Has(h)).Distinct().ToList());
    }

    private void AttachBarDrag(FrameworkElement source, string key, string title)
    {
        Point? from = null;
        source.PreviewMouseLeftButtonDown += (_, e) => from = e.GetPosition(null);
        source.PreviewMouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed || from is not { } f) return;
            var p = e.GetPosition(null);
            if (Math.Abs(p.X - f.X) < 6 && Math.Abs(p.Y - f.Y) < 6) return;
            from = null;
            StartBarDrag(source, key, title);
        };
    }

    private void StartBarDrag(FrameworkElement source, string key, string title)
    {
        _barDragKey = key;
        var ghost = new DragGhost(title);
        ghost.Show();
        GiveFeedbackEventHandler follow = (_, _) => ghost.MoveToCursor();
        source.GiveFeedback += follow;
        try { DragDrop.DoDragDrop(source, new DataObject("gb-bar", key), DragDropEffects.Move); }
        finally
        {
            source.GiveFeedback -= follow;
            ghost.Close();
            _barDragKey = null;
            ClearBarMarker();
        }
    }

    private List<FrameworkElement> BarItems() => BmPanel.Children.OfType<FrameworkElement>().Where(c => c.Tag is string).ToList();

    private (int Index, string? Folder) BarDropTarget(DragEventArgs e)
    {
        var pos = e.GetPosition(BmPanel);
        var items = BarItems();
        for (var i = 0; i < items.Count; i++)
        {
            var c = items[i];
            var tl = c.TranslatePoint(new Point(0, 0), BmPanel);
            var w = c.ActualWidth;
            if (pos.X >= tl.X && pos.X <= tl.X + w)
            {
                var key = (string)c.Tag;
                if (key.StartsWith("f:", StringComparison.Ordinal) && _barDragKey != key && _barDragKey?.StartsWith("b:", StringComparison.Ordinal) == true
                    && pos.X > tl.X + w * 0.28 && pos.X < tl.X + w * 0.72)
                    return (i, key[2..]);
                return (pos.X < tl.X + w / 2 ? i : i + 1, null);
            }
            if (pos.X < tl.X) return (i, null);
        }
        return (items.Count, null);
    }

    private void ShowBarMarker(int index, string? intoFolder)
    {
        var items = BarItems();
        foreach (var c in items) c.Opacity = 1;
        if (intoFolder != null)
        {
            BmMarker.Visibility = Visibility.Collapsed;
            var f = items.FirstOrDefault(c => (c.Tag as string) == "f:" + intoFolder);
            if (f != null) f.Opacity = 0.45;
            return;
        }
        if (items.Count == 0) { BmMarker.Visibility = Visibility.Collapsed; return; }
        double x;
        if (index >= items.Count) { var last = items[^1]; x = last.TranslatePoint(new Point(last.ActualWidth, 0), BmBar).X; }
        else x = items[index].TranslatePoint(new Point(0, 0), BmBar).X;
        Canvas.SetLeft(BmMarker, x - 1.5);
        Canvas.SetTop(BmMarker, 6);
        BmMarker.Visibility = Visibility.Visible;
    }

    private void ClearBarMarker()
    {
        BmMarker.Visibility = Visibility.Collapsed;
        foreach (var c in BarItems()) c.Opacity = 1;
    }

    private void BmBar_DragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("gb-bar")) { e.Effects = DragDropEffects.None; e.Handled = true; return; }
        var (index, folder) = BarDropTarget(e);
        ShowBarMarker(index, folder);
        e.Effects = DragDropEffects.Move;
        e.Handled = true;
    }

    private void BmBar_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData("gb-bar") is not string key) return;
        var (index, folder) = BarDropTarget(e);
        ClearBarMarker();
        if (folder != null && key.StartsWith("b:", StringComparison.Ordinal)) MoveBookmarkTo(key[2..], folder);
        else MoveBarItem(key, index);
        e.Handled = true;
    }

    private void MoveBarItem(string key, int index)
    {
        if (key.StartsWith("b:", StringComparison.Ordinal))
        {
            var b = _store.Bookmarks.FirstOrDefault(x => "b:" + x.Id == key);
            if (b == null) return;
            if (!string.IsNullOrEmpty(b.Folder)) b.Folder = "";
        }
        var order = EffectiveBarOrder();
        var cur = order.IndexOf(key);
        if (cur >= 0) { order.RemoveAt(cur); if (cur < index) index--; }
        index = Math.Clamp(index, 0, order.Count);
        order.Insert(index, key);
        _store.BarOrder.Clear();
        _store.BarOrder.AddRange(order);
        BookmarksChanged();
    }

    // ---------- zakładki na panelu bocznym (jak w Zen) ----------

    private Border SideTile(FrameworkElement icon, string tip)
    {
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        icon.VerticalAlignment = VerticalAlignment.Center;
        var tile = new Border { Width = 38, Height = 38, Margin = new Thickness(2), CornerRadius = new CornerRadius(12), Cursor = Cursors.Hand, ToolTip = tip, Child = icon };
        var rest = Application.Current.Resources["FieldBrush"] is SolidColorBrush fb ? fb.Color : Colors.Transparent;
        var hover = Application.Current.Resources["HoverBrush"] is SolidColorBrush hb ? hb.Color : rest;
        var bg = new SolidColorBrush(rest);
        tile.Background = bg;
        tile.MouseEnter += (_, _) => bg.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(hover, TimeSpan.FromMilliseconds(140)));
        tile.MouseLeave += (_, _) => bg.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(rest, TimeSpan.FromMilliseconds(220)));
        return tile;
    }

    private void RefreshSideBookmarks()
    {
        var show = S.TabLayout == "side" && S.SideBookmarks;
        SideBmPanel.Children.Clear();
        SideBmBox.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show) return;
        SideBmLabel.Visibility = S.SideCompact ? Visibility.Collapsed : Visibility.Visible;
        foreach (var key in EffectiveBarOrder())
        {
            if (key.StartsWith("f:", StringComparison.Ordinal))
            {
                var folder = key[2..];
                var tile = SideTile(Icons.Vector("folder", 17), folder);
                tile.MouseLeftButtonUp += (_, _) => ShowFolderMenu(folder, tile);
                tile.MouseRightButtonUp += (_, e) => { ShowFolderContextMenu(folder, tile); e.Handled = true; };
                SideBmPanel.Children.Add(tile);
            }
            else
            {
                var bm = _store.Bookmarks.FirstOrDefault(x => "b:" + x.Id == key);
                if (bm == null) continue;
                var tile = SideTile(BmIcon(bm.Url), string.IsNullOrWhiteSpace(bm.Title) ? bm.Url : bm.Title);
                tile.MouseLeftButtonUp += (_, _) => Go(bm.Url);
                tile.MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) _ = AddTabAsync(bm.Url); };
                tile.MouseRightButtonUp += (_, e) => { ShowBookmarkMenu(bm, tile); e.Handled = true; };
                SideBmPanel.Children.Add(tile);
            }
        }
        var plus = SideTile(Icons.Vector("newtab", 16), "Dodaj bieżącą stronę do zakładek");
        plus.MouseLeftButtonUp += (_, _) => ToggleBookmark();
        SideBmPanel.Children.Add(plus);
    }

    // ---------- pasek narzędzi: własny układ przycisków ----------

    private readonly Dictionary<string, Button> _toolBtns = new();
    private string _toolSig = "";

    private Button ToolButton(string key)
    {
        if (_toolBtns.TryGetValue(key, out var existing)) return existing;
        Button b;
        switch (key)
        {
            case "back": b = BackBtn; break;
            case "forward": b = FwdBtn; break;
            case "reload": b = ReloadBtn; break;
            case "home": b = HomeBtn; break;
            case "download": b = DownloadBtn; break;
            case "menu": b = MenuBtn; break;
            case "media": b = MediaBtn; break;
            case "focus":
                b = _focusBtn = new Button { Style = (Style)FindResource("IconButton") };
                { var anchor = b; b.Click += (_, _) => ShowFocusMenu(anchor); }
                UpdateFocusButton();
                break;
            case "sidebar":
                b = new Button { Style = (Style)FindResource("IconButton"), ToolTip = "Panel boczny", Content = Icons.Vector("sidebar", 18) };
                b.Click += (_, _) => { S.TabLayout = S.TabLayout == "side" ? "top" : "side"; SaveSettings(); ApplyEverywhere(); };
                break;
            case "overview":
                b = new Button { Style = (Style)FindResource("IconButton"), ToolTip = "Przegląd kart (Ctrl+Shift+A)", Content = Icons.Vector("overview", 18) };
                b.Click += (_, _) => ToggleOverview();
                break;
            case "share":
                b = new Button { Style = (Style)FindResource("IconButton"), ToolTip = "Udostępnij", Content = Icons.Vector("share", 18) };
                { var anchor = b; b.Click += (_, _) => ShowShareMenu(anchor); }
                break;
            case "readlist":
                b = new Button { Style = (Style)FindResource("IconButton"), ToolTip = "Lista czytelnicza", Content = Icons.Vector("readlist", 18) };
                { var anchor = b; b.Click += (_, _) => ShowReadMenu(anchor); }
                break;
            case "reader":
                b = new Button { Style = (Style)FindResource("IconButton"), ToolTip = "Widok czytnika", Content = Icons.Vector("reader", 18) };
                b.Click += (_, _) => ToggleReader();
                break;
            case "profile":
                b = _profileBtn = new Button { Style = (Style)FindResource("IconButton") };
                b.Click += (_, _) => ShowProfileMenu(b);
                break;
            default:
            {
                var (icon, tip, act) = key switch
                {
                    "bookmarks" => ("star", "Zakładki", (Action)(() => _ = AddTabAsync("gb://bookmarks"))),
                    "history" => ("history", "Historia", (Action)(() => _ = AddTabAsync("gb://history"))),
                    "settings" => ("settings", "Ustawienia", (Action)(() => _ = AddTabAsync("gb://settings"))),
                    "fullscreen" => ("max", "Pełny ekran (F11)", (Action)(() => { if (_fs) { _fsManual = false; SetFullscreen(false); } else { _fsManual = true; SetFullscreen(true); } })),
                    "newtab" => ("newtab", "Nowa karta", (Action)(() => _ = AddTabAsync(NewTabUrl))),
                    "palette" => ("find", "Paleta poleceń (Ctrl+Shift+P)", (Action)(() => ShowPalette())),
                    "screenshot" => ("camera", "Zrzut ekranu strony", (Action)(() => _ = ScreenshotAsync())),
                    "pip" => ("pip", "Obraz w obrazie", (Action)(() => TogglePip())),
                    _ => ("globe", "Nowe okno", (Action)(() => OpenNewWindow())),
                };
                b = new Button { Style = (Style)FindResource("IconButton"), ToolTip = tip, Content = Icons.Vector(icon, 18) };
                b.Click += (_, _) => act();
                break;
            }
        }
        _toolBtns[key] = b;
        return b;
    }

    private void ApplyToolbarLayout()
    {
        var sig = string.Join(",", S.ToolbarLeft) + "|" + string.Join(",", S.ToolbarRight);
        if (sig == _toolSig) return;
        _toolSig = sig;
        ToolLeft.Children.Clear();
        ToolRight.Children.Clear();
        foreach (var k in S.ToolbarLeft) ToolLeft.Children.Add(ToolButton(k));
        foreach (var k in S.ToolbarRight) ToolRight.Children.Add(ToolButton(k));
    }

    // ---------- animacja pola adresu ----------

    private Thickness? _abThickness;

    // W Float i Lumen pasek sam rośnie razem z oknem, a po kliknięciu jeszcze się rozszerza.
    private void FitAddress()
    {
        if (S.UiStyle is not ("lumen" or "float") || S.AddressWidth != "auto") return;
        if ((AddressBox.Parent as FrameworkElement)?.Parent is not Border ab) return;
        _abMax = Math.Clamp(ActualWidth * 0.52, 640, 900);
        ab.BeginAnimation(FrameworkElement.MaxWidthProperty, null);
        ab.MaxWidth = AddressBox.IsKeyboardFocused ? _abMax + 140 : _abMax;
    }

    private void AnimateAddress(bool focused)
    {
        AddressBox.TextAlignment = S.UiStyle is "lumen" or "float" && !focused ? TextAlignment.Center : TextAlignment.Left;
        if (S.UiStyle is "lumen" or "float" && S.Animations && !double.IsInfinity(_abMax) && (AddressBox.Parent as FrameworkElement)?.Parent is Border wide)
            wide.BeginAnimation(FrameworkElement.MaxWidthProperty, new DoubleAnimation(focused ? _abMax + 140 : _abMax, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        if (!S.Animations) return;
        if ((AddressBox.Parent as FrameworkElement)?.Parent is not Border ab) return;
        _abThickness ??= ab.BorderThickness;
        ab.BorderThickness = focused && S.UiStyle is "lumen" or "float" ? new Thickness(2) : _abThickness.Value;
        var accent = ((SolidColorBrush)Application.Current.Resources["AccentBrush"]).Color;
        var normal = ((SolidColorBrush)Application.Current.Resources["FieldBorderBrush"]).Color;
        var brush = new SolidColorBrush(focused ? normal : accent);
        ab.BorderBrush = brush;
        var colorAnim = new ColorAnimation(focused ? accent : normal, TimeSpan.FromMilliseconds(200));
        if (!focused) colorAnim.Completed += (_, _) => ab.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
        brush.BeginAnimation(SolidColorBrush.ColorProperty, colorAnim);
        var st = ab.RenderTransform as ScaleTransform;
        if (st == null || st.IsFrozen) { st = new ScaleTransform(1, 1); ab.RenderTransformOrigin = new Point(0.5, 0.5); ab.RenderTransform = st; }
        var scale = new DoubleAnimation(focused ? 1.012 : 1.0, TimeSpan.FromMilliseconds(170)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        st.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
    }

    // ---------- przypomnienia (budzik z powiadomieniem) ----------

    private readonly DispatcherTimer _remTimer = new() { Interval = TimeSpan.FromSeconds(15) };

    private void StartReminderTimer()
    {
        _remTimer.Tick += (_, _) => CheckReminders();
        _remTimer.Start();
        CheckReminders();
    }

    private void CheckReminders()
    {
        CheckFocus();
        var due = new List<ReminderInfo>();
        var now = DateTime.Now;
        foreach (var r in S.Reminders)
        {
            if (r.Done || !DateTime.TryParse(r.At, out var at) || at > now) continue;
            due.Add(r);
            if (r.Repeat == "daily")
            {
                while (at <= now) at = at.AddDays(1);
                r.At = at.ToString("yyyy-MM-ddTHH:mm");
            }
            else r.Done = true;
        }
        if (due.Count == 0) return;
        S.Reminders.RemoveAll(x => x.Done);
        SaveSettings();
        PushRemindersToPages();
        foreach (var r in due) ShowReminderToast(r.Text);
    }

    private void PushRemindersToPages()
    {
        var items = S.Reminders.Where(x => !x.Done).Select(x => new { x.Id, x.Text, x.At, x.Repeat }).ToList();
        foreach (var w in AllWindows()) w.PushToInternal(new { t = "rem", items });
    }

    private void ShowReminderToast(string text)
    {
        var toast = new ReminderToast(text, minutes =>
        {
            S.Reminders.Add(new ReminderInfo { Id = Guid.NewGuid().ToString("N")[..8], Text = text, At = DateTime.Now.AddMinutes(minutes).ToString("yyyy-MM-ddTHH:mm") });
            SaveSettings();
            PushRemindersToPages();
        });
        toast.Show();
    }
}
