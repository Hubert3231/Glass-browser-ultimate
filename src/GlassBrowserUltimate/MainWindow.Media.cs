using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    // Skrypt wstrzykiwany do każdej strony: wybiera właściwy element multimediów, zgłasza odtwarzanie/pauzę
    // oraz przechwytuje procedury „następny / poprzedni utwór”.
    private const string MediaHookJs = """
        (function(){try{
        if(!window.__gbPick){window.__gbPick=function(){var a=[].slice.call(document.querySelectorAll('video,audio'));
        return a.find(function(e){return !e.paused&&!e.ended;})||a.find(function(e){return e.readyState>0&&e.duration>0;})||a[0];};}
        if(!window.__gbEv){window.__gbEv=1;['play','pause','ended'].forEach(function(n){document.addEventListener(n,function(e){
        var t=e.target;if(!t||!t.tagName)return;var g=t.tagName.toLowerCase();if(g!=='video'&&g!=='audio')return;
        try{window.chrome.webview.postMessage('m:'+(n==='ended'?'end':n));}catch(x){}},true);});}
        var ms=navigator.mediaSession;if(ms&&!window.__gbMS){window.__gbMS={};var o=ms.setActionHandler.bind(ms);
        ms.setActionHandler=function(a,h){window.__gbMS[a]=h;return o(a,h);};}
        }catch(e){}})();
        """;

    private const string MediaInfoJs = """
        (function(){var v=window.__gbPick&&window.__gbPick();var ms=navigator.mediaSession,m=ms&&ms.metadata;var art='';
        if(m&&m.artwork&&m.artwork.length){art=m.artwork[m.artwork.length-1].src||'';}
        var h=window.__gbMS||{};
        return JSON.stringify({title:(m&&m.title)?m.title:(document.title||''),artist:m?m.artist:'',art:art,paused:v?v.paused:true,
        pos:v?v.currentTime:0,dur:(v&&isFinite(v.duration))?v.duration:0,next:!!h.nexttrack,prev:!!h.previoustrack,has:!!(m||v)});})()
        """;

    private const string PlayPauseJs = """
        (function(){var v=window.__gbPick&&window.__gbPick();if(v){if(v.paused)v.play();else v.pause();return;}
        var h=window.__gbMS;if(h){var f=h.pause||h.play;if(f)f({action:'pause'});}})()
        """;

    private const string NextJs = """
        (function(){var h=window.__gbMS;if(h&&h.nexttrack){h.nexttrack({action:'nexttrack'});return;}var b=document.querySelector('.ytp-next-button');if(b)b.click();})()
        """;

    private const string PrevJs = """
        (function(){var h=window.__gbMS;if(h&&h.previoustrack){h.previoustrack({action:'previoustrack'});return;}var v=window.__gbPick&&window.__gbPick();if(v)v.currentTime=0;})()
        """;

    private MediaInfo? _media;
    private BrowserTab? _mediaTab;
    private bool _mediaBusy, _lastMediaPlaying;
    private string _artUrl = "";
    private readonly DispatcherTimer _mediaTimer = new() { Interval = TimeSpan.FromMilliseconds(1200) };
    private Popup? _mediaPopup;
    private Image? _mArt;
    private TextBlock? _mTitle, _mArtist, _mHost, _mTime;
    private ProgressBar? _mBar;
    private Button? _mPlay;

    private void StartMediaTimer()
    {
        _mediaTimer.Tick += async (_, _) => await PollMediaAsync();
        _mediaTimer.Start();
    }

    private void MediaBtn_Click(object sender, RoutedEventArgs e) => ShowMedia();

    private void OnMediaMessage(BrowserTab tab, string kind)
    {
        if (kind != "play" && kind != "pause" && kind != "end") return;
        tab.MediaSeen = true;
        if (kind == "play") tab.MediaAt = DateTime.UtcNow;
        _ = PollMediaAsync();
    }

    private async Task PollMediaAsync()
    {
        if (_mediaBusy) return;
        _mediaBusy = true;
        try
        {
            var pick = _tabs.Where(t => t.MediaSeen && !t.Suspended && t.View.CoreWebView2 != null)
                            .OrderByDescending(t => t.MediaAt).FirstOrDefault();
            if (pick == null)
            {
                if (_mediaTab != null && !_tabs.Contains(_mediaTab)) SetMedia(null, null);
                return;
            }

            var raw = await pick.View.CoreWebView2!.ExecuteScriptAsync(MediaInfoJs);
            var json = JsonSerializer.Deserialize<string>(raw) ?? "";
            if (json.Length == 0) return;
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (!r.GetProperty("has").GetBoolean())
            {
                pick.MediaSeen = false;
                if (pick == _mediaTab) SetMedia(null, null);
                return;
            }
            var info = new MediaInfo
            {
                Title = r.GetProperty("title").GetString() ?? "",
                Artist = r.GetProperty("artist").GetString() ?? "",
                Art = r.GetProperty("art").GetString() ?? "",
                Pos = r.GetProperty("pos").GetDouble(),
                Dur = r.GetProperty("dur").GetDouble(),
                Playing = !r.GetProperty("paused").GetBoolean(),
            };
            if (string.IsNullOrWhiteSpace(info.Title)) info.Title = pick.TitleText.Text;
            if (info.Playing) pick.MediaAt = DateTime.UtcNow;
            SetMedia(pick, info);
        }
        catch { }
        finally { _mediaBusy = false; }
    }

    private void SetMedia(BrowserTab? tab, MediaInfo? info)
    {
        _mediaTab = tab;
        _media = info;
        MediaBtn.Visibility = tab != null && info != null ? Visibility.Visible : Visibility.Collapsed;
        if (info != null)
        {
            MediaBtn.ToolTip = info.Title;
            if (info.Playing != _lastMediaPlaying || MediaBtn.Content == null)
            {
                _lastMediaPlaying = info.Playing;
                MediaBtn.Content = Icons.Vector("music", 17, info.Playing);
            }
        }
        if (_mediaPopup?.IsOpen == true) UpdateMediaUi();
    }

    private static string Fmt(double sec)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, sec));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
    }

    private Button MediaButton(string key, double size, Func<Task> action)
    {
        var b = new Button { Style = (Style)FindResource("IconButton"), Width = size, Height = size, Margin = new Thickness(4, 0, 4, 0), Content = Icons.Vector(key, size * 0.5) };
        b.Click += async (_, _) => await action();
        return b;
    }

    private void EnsureMediaPopup()
    {
        if (_mediaPopup != null) return;
        _mediaPopup = new Popup { PlacementTarget = MediaBtn, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, HorizontalOffset = -300 };

        _mArt = new Image { Width = 84, Height = 84, Stretch = Stretch.UniformToFill, Visibility = Visibility.Collapsed, Clip = new RectangleGeometry(new Rect(0, 0, 84, 84), 16, 16) };
        var artBox = new Grid { Width = 84, Height = 84 };
        var artBg = new Border { CornerRadius = new CornerRadius(16), Opacity = 0.25 };
        artBg.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
        artBox.Children.Add(artBg);
        artBox.Children.Add(Icons.Vector("music", 34));
        artBox.Children.Add(_mArt);

        _mTitle = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 220 };
        _mArtist = new TextBlock { FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 220, Margin = new Thickness(0, 3, 0, 0) };
        _mHost = new TextBlock { FontSize = 11, Margin = new Thickness(0, 6, 0, 0) };
        _mTitle.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
        _mArtist.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
        _mHost.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
        var info = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(_mTitle); info.Children.Add(_mArtist); info.Children.Add(_mHost);
        var top = new DockPanel();
        DockPanel.SetDock(artBox, Dock.Left);
        top.Children.Add(artBox); top.Children.Add(info);

        _mBar = new ProgressBar { Height = 4, Maximum = 100, Margin = new Thickness(0, 18, 0, 5), BorderThickness = new Thickness(0), Background = new SolidColorBrush(Color.FromArgb(0x33, 0x80, 0x80, 0x80)) };
        _mBar.SetResourceReference(ProgressBar.ForegroundProperty, "AccentBrush");
        _mTime = new TextBlock { FontSize = 11, HorizontalAlignment = HorizontalAlignment.Right };
        _mTime.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");

        var prev = MediaButton("prev", 40, () => MediaCommandAsync("prev"));
        _mPlay = MediaButton("play", 46, () => MediaCommandAsync("play"));
        _mPlay.SetResourceReference(Control.BackgroundProperty, "HoverBrush");
        var next = MediaButton("next", 40, () => MediaCommandAsync("next"));
        var controls = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        controls.Children.Add(prev); controls.Children.Add(_mPlay); controls.Children.Add(next);

        var go = new Button { Content = "Przejdź do karty", Style = (Style)FindResource("TextButton"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(14, 6, 14, 6) };
        go.Click += (_, _) => { if (_mediaTab != null && _tabs.Contains(_mediaTab)) Select(_mediaTab); _mediaPopup!.IsOpen = false; };

        var panel = new StackPanel { Width = 340 };
        panel.Children.Add(top); panel.Children.Add(_mBar); panel.Children.Add(_mTime); panel.Children.Add(controls); panel.Children.Add(go);
        _mediaPopup.Child = PopupCard(panel);
    }

    private void ShowMedia()
    {
        EnsureMediaPopup();
        var popup = _mediaPopup!;
        PlaceSidePopup(popup, 396, MediaBtn);
        popup.IsOpen = !popup.IsOpen;
        if (popup.IsOpen) { UpdateMediaUi(); _ = PollMediaAsync(); }
    }

    private void UpdateMediaUi()
    {
        if (_mediaPopup == null || _media == null) return;
        var m = _media;
        _mTitle!.Text = m.Title;
        _mArtist!.Text = string.IsNullOrWhiteSpace(m.Artist) ? "—" : m.Artist;
        _mHost!.Text = _mediaTab?.TopHost ?? "";
        _mBar!.Value = m.Dur > 0 ? Math.Clamp(m.Pos / m.Dur * 100, 0, 100) : 0;
        _mTime!.Text = Fmt(m.Pos) + (m.Dur > 0 ? " / " + Fmt(m.Dur) : "");
        _mPlay!.Content = Icons.Vector(m.Playing ? "pause" : "play", 23);

        if (m.Art != _artUrl)
        {
            _artUrl = m.Art;
            _mArt!.Visibility = Visibility.Collapsed;
            if (Uri.TryCreate(m.Art, UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https"))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = u;
                    bmp.DecodePixelWidth = 168;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    _mArt.Source = bmp;
                    _mArt.Visibility = Visibility.Visible;
                }
                catch { }
            }
        }
    }

    private async Task MediaCommandAsync(string cmd)
    {
        if (_mediaTab?.View.CoreWebView2 is not { } cw) return;
        var js = cmd switch { "play" => PlayPauseJs, "next" => NextJs, "prev" => PrevJs, _ => "" };
        if (js.Length == 0) return;
        try { await cw.ExecuteScriptAsync(js); } catch { }
        await Task.Delay(300);
        await PollMediaAsync();
    }
}
