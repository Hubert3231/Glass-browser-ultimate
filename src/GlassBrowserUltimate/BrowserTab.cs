using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace GlassBrowserUltimate;

internal sealed class TabGroup
{
    public string Id = Guid.NewGuid().ToString("N")[..8];
    public string Name = "Grupa";
    public string Color = "#4F8CFF";
    public bool Collapsed;
    public Border Chip = null!;
    public TextBlock ChipText = null!;
}

/// <summary>Jedna karta: przeglądarka (WebView2) + jej nagłówek na pasku kart.</summary>
internal sealed class BrowserTab
{
    public WebView2 View { get; } = new();
    public CoreWebView2Environment? Env;
    public bool Private;

    public Border Header { get; }
    public Image Favicon { get; }
    public TextBlock TitleText { get; }
    public Button AudioBtn { get; }
    public Button CloseBtn { get; }
    public Border GroupBar { get; }
    public Border GroupTint { get; }
    private bool _side;
    public SolidColorBrush Bg { get; } = new(Colors.Transparent);
    public Border ProfileDot { get; } = new()
    {
        Width = 8, Height = 8, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(5, 5, 0, 0), Visibility = Visibility.Collapsed, IsHitTestVisible = false,
    };
    public string ProfileId = "main";
    public string UpgradedFrom = "";

    public TabGroup? Group;
    public bool Pinned;
    public string TopHost = "";
    public int Blocked;
    public bool Loading, Suspended, Playing, Muted, NeedsTranslate, MediaSeen;
    public DateTime LastAudible = DateTime.MinValue;
    public string LastNavUrl = "";
    public string KeyScriptId = "";
    public ImageSource? Thumb;
    private bool _lumen;
    public DateTime MediaAt = DateTime.MinValue;
    public DateTime LastActive = DateTime.UtcNow;
    public List<string> ScriptIds = new();
    public string PendingUrl = "";

    private bool _selected;

    public BrowserTab()
    {
        Favicon = new Image { Width = 16, Height = 16, Margin = new Thickness(11, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
        TitleText = new TextBlock
        {
            Text = "Nowa karta", TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 4, 0), FontSize = 12.5,
        };
        TitleText.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");

        AudioBtn = new Button { Content = "🔊", FontFamily = new FontFamily("Segoe UI Emoji"), FontSize = 11, Width = 22, Height = 22, Visibility = Visibility.Collapsed, ToolTip = "Wycisz kartę" };
        AudioBtn.Style = (Style)Application.Current.FindResource("IconButton");
        AudioBtn.Width = 22; AudioBtn.Height = 22;

        CloseBtn = new Button { Content = "\uE711", FontSize = 9, Margin = new Thickness(0, 0, 5, 0) };
        CloseBtn.Style = (Style)Application.Current.FindResource("IconButton");
        CloseBtn.Width = 22; CloseBtn.Height = 22;

        GroupBar = new Border { Height = 3, VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Collapsed, IsHitTestVisible = false };
        GroupTint = new Border { Visibility = Visibility.Collapsed, IsHitTestVisible = false };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(TitleText, 1); Grid.SetColumn(AudioBtn, 2); Grid.SetColumn(CloseBtn, 3);
        Grid.SetColumnSpan(GroupBar, 4);
        Grid.SetColumnSpan(GroupTint, 4);
        Grid.SetColumnSpan(ProfileDot, 4);
        grid.Children.Add(GroupTint); grid.Children.Add(Favicon); grid.Children.Add(TitleText); grid.Children.Add(AudioBtn); grid.Children.Add(CloseBtn); grid.Children.Add(GroupBar); grid.Children.Add(ProfileDot);

        Header = new Border
        {
            Height = 34, Margin = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center, Child = grid,
            Background = Bg, ClipToBounds = true, Cursor = Cursors.Arrow,
        };
        WindowChrome.SetIsHitTestVisibleInChrome(Header, true);
    }

    public void ApplyStyle(Settings s)
    {
        _side = s.TabLayout == "side";
        if (s.TabLayout == "side")
        {
            Header.CornerRadius = new CornerRadius(14);
            Header.Height = 40;
            Header.VerticalAlignment = VerticalAlignment.Center;
            Header.HorizontalAlignment = HorizontalAlignment.Stretch;
            Header.Margin = new Thickness(5, 2, 5, 2);
            Header.BeginAnimation(FrameworkElement.WidthProperty, null);
            Header.Width = double.NaN;
            var compact = s.SideCompact;
            TitleText.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            CloseBtn.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            Grid.SetColumnSpan(Favicon, compact ? 4 : 1);
            Favicon.HorizontalAlignment = compact ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            Favicon.Margin = compact ? new Thickness(0) : new Thickness(11, 0, 0, 0);
            if (compact) Favicon.Visibility = Visibility.Visible;
        }
        else
        {
            Header.HorizontalAlignment = HorizontalAlignment.Left;
            Header.Margin = new Thickness(2, 0, 2, 0);
            Grid.SetColumnSpan(Favicon, 1);
            Favicon.HorizontalAlignment = Pinned ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            Favicon.Margin = Pinned ? new Thickness(0) : new Thickness(11, 0, 0, 0);
            TitleText.Visibility = Pinned ? Visibility.Collapsed : Visibility.Visible;
            CloseBtn.Visibility = Pinned ? Visibility.Collapsed : Visibility.Visible;
            _lumen = s.TabStyle is "lumen" or "float";
            TitleText.HorizontalAlignment = s.TabStyle == "lumen" ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            switch (s.TabStyle)
            {
                case "float":
                    Header.CornerRadius = new CornerRadius(14); Header.Height = 28; Header.VerticalAlignment = VerticalAlignment.Center; break;
                case "lumen":
                    Header.CornerRadius = new CornerRadius(8); Header.Height = 28; Header.VerticalAlignment = VerticalAlignment.Center; break;
                case "semi":
                    Header.CornerRadius = new CornerRadius(6); Header.Height = 34; Header.VerticalAlignment = VerticalAlignment.Center; break;
                case "classic":
                    Header.CornerRadius = new CornerRadius(10, 10, 0, 0); Header.Height = 36; Header.VerticalAlignment = VerticalAlignment.Bottom; break;
                case "pill":
                    Header.CornerRadius = new CornerRadius(17); Header.Height = 32; Header.VerticalAlignment = VerticalAlignment.Center; break;
                case "square":
                    Header.CornerRadius = new CornerRadius(0); Header.Height = 34; Header.VerticalAlignment = VerticalAlignment.Center; break;
                case "leaf":
                    Header.CornerRadius = new CornerRadius(14, 3, 14, 3); Header.Height = 34; Header.VerticalAlignment = VerticalAlignment.Center; break;
                case "tall":
                    Header.CornerRadius = new CornerRadius(16, 16, 0, 0); Header.Height = 40; Header.VerticalAlignment = VerticalAlignment.Bottom; break;
                case "mini":
                    Header.CornerRadius = new CornerRadius(4); Header.Height = 28; Header.VerticalAlignment = VerticalAlignment.Center; break;
                case "bubble":
                    Header.CornerRadius = new CornerRadius(20); Header.Height = 38; Header.VerticalAlignment = VerticalAlignment.Center; break;
                default:
                    Header.CornerRadius = new CornerRadius(14); Header.Height = 34; Header.VerticalAlignment = VerticalAlignment.Center; break;
            }
        }
        GroupTint.CornerRadius = Header.CornerRadius;
        if (_side) { _lumen = false; TitleText.HorizontalAlignment = HorizontalAlignment.Left; }
        HookCloseHover();
        UpdateGroupBar();
        ApplyIcons(s.IconPack);
        SetSelected(_selected, false);
    }

    private bool _closeHooked;

    private void HookCloseHover()
    {
        if (!_closeHooked)
        {
            _closeHooked = true;
            Header.MouseEnter += (_, _) => UpdateCloseVis();
            Header.MouseLeave += (_, _) => UpdateCloseVis();
        }
        UpdateCloseVis();
    }

    // w panelu bbocznym przycisk zamknięcia pojawia się dopiero po najechaniu (jak w Zen)
    private void UpdateCloseVis() => CloseBtn.Opacity = (_side || _lumen) && !_selected && !Header.IsMouseOver ? 0 : 1;

    private void UpdateGroupBar()
    {
        if (_side)
        {
            GroupBar.HorizontalAlignment = HorizontalAlignment.Left; GroupBar.VerticalAlignment = VerticalAlignment.Stretch;
            GroupBar.Width = 3; GroupBar.Height = double.NaN; GroupBar.Margin = new Thickness(0, 7, 0, 7);
        }
        else
        {
            GroupBar.HorizontalAlignment = HorizontalAlignment.Stretch; GroupBar.VerticalAlignment = VerticalAlignment.Bottom;
            GroupBar.Width = double.NaN; GroupBar.Height = 3; GroupBar.Margin = new Thickness(0);
        }
    }

    public void SetProfile(string id, string? color)
    {
        ProfileId = id;
        if (id == "main" || color == null) { ProfileDot.Visibility = Visibility.Collapsed; return; }
        ProfileDot.Background = new SolidColorBrush(Themes.Parse(color));
        ProfileDot.Visibility = Visibility.Visible;
    }

    public void ApplyIcons(string pack)
    {
        Icons.Apply(CloseBtn, pack, "close", 11);
    }

    public void SetPinned(bool pinned)
    {
        Pinned = pinned;
        TitleText.Visibility = pinned ? Visibility.Collapsed : Visibility.Visible;
        CloseBtn.Visibility = pinned ? Visibility.Collapsed : Visibility.Visible;
        Favicon.Margin = pinned ? new Thickness(0) : new Thickness(11, 0, 0, 0);
        Favicon.HorizontalAlignment = pinned ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        if (pinned) Favicon.Visibility = Visibility.Visible;
    }

    public void SetSelected(bool selected, bool animate)
    {
        _selected = selected;
        UpdateCloseVis();
        var key = selected ? "TabSelBrush" : "TabIdleBrush";
        var target = ((SolidColorBrush)Application.Current.Resources[key]).Color;
        if (animate)
            Bg.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(target, TimeSpan.FromMilliseconds(170)));
        else
        {
            Bg.BeginAnimation(SolidColorBrush.ColorProperty, null);
            Bg.Color = target;
        }
    }

    public void SetGroup(TabGroup? g)
    {
        Group = g;
        if (g == null) { GroupBar.Visibility = Visibility.Collapsed; GroupTint.Visibility = Visibility.Collapsed; return; }
        var c = Themes.Parse(g.Color);
        GroupBar.Background = new SolidColorBrush(c);
        GroupTint.Background = new SolidColorBrush(Color.FromArgb(0x26, c.R, c.G, c.B));
        UpdateGroupBar();
        GroupBar.Visibility = Visibility.Visible;
        GroupTint.Visibility = Visibility.Visible;
    }
}
