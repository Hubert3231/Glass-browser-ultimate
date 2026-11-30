using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Wpf;

namespace GlassBrowserUltimate;

/// <summary>Jedna karta: przeglądarka (WebView2) + jej nagłówek na pasku kart.</summary>
internal sealed class BrowserTab
{
    public WebView2 View { get; } = new();
    public Border Header { get; }
    public TextBlock TitleText { get; }
    public Button CloseButton { get; }

    public DateTime LastActive { get; set; } = DateTime.UtcNow;
    public bool Suspended { get; set; }
    public bool Loading { get; set; }

    public BrowserTab()
    {
        TitleText = new TextBlock
        {
            Text = "Nowa karta",
            Foreground = new SolidColorBrush(Color.FromRgb(0xF2, 0xF6, 0xFC)),
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 4, 0),
            FontSize = 12.5,
        };

        CloseButton = new Button
        {
            Content = "\uE711",
            FontSize = 9,
            Width = 22,
            Height = 22,
            Margin = new Thickness(0, 0, 5, 0),
            Style = (Style)Application.Current.FindResource("IconButton"),
        };
        CloseButton.Width = 22;
        CloseButton.Height = 22;

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(CloseButton, 1);
        grid.Children.Add(TitleText);
        grid.Children.Add(CloseButton);

        Header = new Border
        {
            Height = 34,
            CornerRadius = new CornerRadius(11),
            Margin = new Thickness(2, 0, 2, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = grid,
            Cursor = Cursors.Arrow,
            Background = Brushes.Transparent,
        };
        WindowChrome.SetIsHitTestVisibleInChrome(Header, true);
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        Header.Background = new SolidColorBrush(selected
            ? Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)
            : Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF));
    }
}
