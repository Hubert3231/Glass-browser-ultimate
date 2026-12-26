using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

partial class MainWindow
{
    private Window? _tasks;

    private static long MemoryOf(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return p.PrivateMemorySize64 / 1048576; }
        catch { return 0; }
    }

    private void ShowTaskManager()
    {
        if (_tasks != null) { _tasks.Activate(); return; }
        var list = new StackPanel();
        var total = new TextBlock { FontSize = 18, Margin = new Thickness(0, 0, 0, 10) };
        total.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        var report = "";
        var copy = TaskButton("Kopiuj raport diagnostyczny", () => { try { Clipboard.SetText(report); } catch { } });
        var root = new DockPanel { Margin = new Thickness(16) };
        DockPanel.SetDock(total, Dock.Top);
        DockPanel.SetDock(copy, Dock.Bottom);
        root.Children.Add(total);
        root.Children.Add(copy);
        root.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var win = new Window { Title = "Menedżer zadań", Width = 560, Height = 480, Owner = this, Content = root, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        win.Resources.MergedDictionaries.Add(Resources);
        Polish(win);
        win.SetResourceReference(BackgroundProperty, "WindowBrush");
        win.SetResourceReference(ForegroundProperty, "FgBrush");

        var busy = false;
        async Task Refresh(bool force = false)
        {
            if (busy) return;
            busy = true;
            try
            {
                var procs = new Dictionary<int, long>();
                var byFrame = new Dictionary<uint, HashSet<int>>();
                foreach (var env in _tabs.Select(t => t.View.CoreWebView2?.Environment).Where(x => x != null).Distinct())
                {
                    foreach (var info in await env!.GetProcessExtendedInfosAsync())
                    {
                        var pid = info.ProcessInfo.ProcessId;
                        procs[pid] = MemoryOf(pid);
                        foreach (var f in info.AssociatedFrameInfos)
                        {
                            var top = f;
                            while (top.ParentFrameInfo != null) top = top.ParentFrameInfo;
                            if (!byFrame.TryGetValue(top.FrameId, out var set)) byFrame[top.FrameId] = set = new();
                            set.Add(pid);
                        }
                    }
                }
                var sum = procs.Values.Sum() + MemoryOf(Environment.ProcessId);
                total.Text = $"Razem: {sum} MB · karty: {_tabs.Count}";
                // Nie przestawiaj wierszy pod kursorem, gdy właśnie celujesz w przycisk.
                if (list.IsMouseOver && !force) return;
                list.Children.Clear();
                var rows = _tabs.Select(t => (Tab: t, Mb: t.View.CoreWebView2 is { } c && byFrame.TryGetValue(c.FrameId, out var s) ? s.Sum(i => procs[i]) : 0L));
                var sorted = rows.OrderByDescending(r => r.Mb).ToList();
                var max = Math.Max(1L, sorted.Select(r => r.Mb).DefaultIfEmpty(1L).Max());
                foreach (var (t, mb) in sorted)
                {
                    var row = new DockPanel();
                    var close = TaskButton("Zamknij", () => { CloseTab(t); _ = Refresh(true); });
                    var sleep = TaskButton(t.Suspended ? "Uśpiona" : "Uśpij", async () =>
                    {
                        if (t == _current || t.View.CoreWebView2 is not { } cw) return;
                        try { t.Suspended = await cw.TrySuspendAsync(); } catch { }
                        await Refresh(true);
                    });
                    sleep.IsEnabled = t != _current && !t.Suspended;
                    var size = new TextBlock { Text = mb > 0 ? mb + " MB" : "–", Width = 70, VerticalAlignment = VerticalAlignment.Center };
                    var name = new TextBlock { Text = string.IsNullOrWhiteSpace(t.TitleText.Text) ? "Nowa karta" : t.TitleText.Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                    size.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
                    name.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
                    foreach (var el in new FrameworkElement[] { close, sleep, size })
                    {
                        DockPanel.SetDock(el, Dock.Right);
                        row.Children.Add(el);
                    }
                    var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    info.Children.Add(name);
                    var bar = new Border { Height = 4, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 5, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, Width = 220.0 * mb / max };
                    bar.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
                    info.Children.Add(bar);
                    row.Children.Add(info);
                    var card = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = new Thickness(12, 7, 8, 7), Margin = new Thickness(0, 0, 4, 6), Child = row };
                    card.SetResourceReference(Border.BackgroundProperty, "FieldBrush");
                    card.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
                    list.Children.Add(card);
                }
                report = BuildReport(sum);
            }
            catch (Exception ex) { total.Text = "Nie udało się odczytać pamięci: " + ex.Message; report = BuildReport(0) + ex; }
            finally { busy = false; }
        }

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timer.Tick += async (_, _) => await Refresh();
        win.Closed += (_, _) => { timer.Stop(); _tasks = null; };
        _tasks = win;
        win.Show();
        timer.Start();
        _ = Refresh();
    }

    private Button TaskButton(string text, Action action)
    {
        var b = new Button { Content = text, Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(6, 0, 0, 0) };
        if (TryFindResource("IconButton") is Style s) b.Style = s;
        b.Width = double.NaN;
        b.Height = 30;
        b.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        b.FontSize = 12.5;
        b.SetResourceReference(Control.BackgroundProperty, "FieldBrush");
        b.SetResourceReference(Control.ForegroundProperty, "FgBrush");
        b.Click += (_, _) => action();
        return b;
    }

    private string BuildReport(long mb)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Glass Browser Ultimate " + Updater.Current.ToString(3) + (AppData.Portable ? " (portable)" : " (instalator)"));
        sb.AppendLine("Windows: " + Environment.OSVersion.Version);
        try { sb.AppendLine("WebView2: " + CoreWebView2Environment.GetAvailableBrowserVersionString()); } catch { }
        sb.AppendLine($"Karty: {_tabs.Count}, pamięć: {mb} MB");
        try
        {
            var log = Path.Combine(Path.GetTempPath(), "GlassBrowserUltimate-errors.log");
            if (File.Exists(log)) sb.AppendLine("Ostatnie błędy:").AppendLine(string.Join("\n", File.ReadLines(log).TakeLast(30)));
        }
        catch { }
        return sb.ToString();
    }
}
