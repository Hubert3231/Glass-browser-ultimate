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
    public SolidColorBrush Bg { get; } = new(Colors.Transparent);

    public TabGroup? Group;
    public bool Pinned;
    public string TopHost = "";
    public int Blocked;
    public bool Loading, Suspended, Playing, Muted;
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

        GroupBar = new Border { Height = 3, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(12, 0, 12, 1), Visibility = Visibility.Collapsed, IsHitTestVisible = false };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(TitleText, 1); Grid.SetColumn(AudioBtn, 2); Grid.SetColumn(CloseBtn, 3);
        Grid.SetColumnSpan(GroupBar, 4);
        grid.Children.Add(Favicon); grid.Children.Add(TitleText); grid.Children.Add(AudioBtn); grid.Children.Add(CloseBtn); grid.Children.Add(GroupBar);

        Header = new Border
        {
            Height = 34, Margin = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center, Child = grid,
            Background = Bg, ClipToBounds = true, Cursor = Cursors.Arrow,
        };
        WindowChrome.SetIsHitTestVisibleInChrome(Header, true);
    }

    public void ApplyStyle(Settings s)
    {
        switch (s.TabStyle)
        {
            case "semi":
                Header.CornerRadius = new CornerRadius(6); Header.Height = 34; Header.VerticalAlignment = VerticalAlignment.Center; break;
            case "classic":
                Header.CornerRadius = new CornerRadius(10, 10, 0, 0); Header.Height = 36; Header.VerticalAlignment = VerticalAlignment.Bottom; break;
            default:
                Header.CornerRadius = new CornerRadius(14); Header.Height = 34; Header.VerticalAlignment = VerticalAlignment.Center; break;
        }
        ApplyIcons(s.IconPack);
        SetSelected(_selected, false);
    }

    public void ApplyIcons(string pack)
    {
        CloseBtn.FontFamily = Icons.Font(pack);
        CloseBtn.Content = Icons.Glyph(pack, "close");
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
        if (g == null) { GroupBar.Visibility = Visibility.Collapsed; return; }
        GroupBar.Background = new SolidColorBrush(Themes.Parse(g.Color));
        GroupBar.Visibility = Visibility.Visible;
    }
}
