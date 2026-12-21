using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace GlassBrowserUltimate;

internal sealed record PaletteItem(string Title, string Sub, string Kind, Action Run);

/// <summary>Paleta poleceń: jedno pole do szukania kart, zakładek, historii i poleceń.</summary>
internal sealed class PaletteWindow : Window
{
    private readonly TextBox _box;
    private readonly StackPanel _rows = new();
    private readonly Func<string, List<PaletteItem>> _search;
    private List<PaletteItem> _items = new();
    private readonly List<Border> _rowEls = new();
    private int _index;

    public PaletteWindow(Window owner, Func<string, List<PaletteItem>> search)
    {
        _search = search;
        Owner = owner;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.Height;
        Width = 680;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        if (owner.WindowState == WindowState.Maximized)
        {
            Left = Math.Max(0, (SystemParameters.PrimaryScreenWidth - 680) / 2);
            Top = 90;
        }
        else
        {
            Left = owner.Left + Math.Max(0, (owner.ActualWidth - 680) / 2);
            Top = owner.Top + 90;
        }

        _box = new TextBox
        {
            FontSize = 17, Height = 48, BorderThickness = new Thickness(0), Background = Brushes.Transparent,
            VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(18, 0, 18, 0),
        };
        _box.SetResourceReference(Control.ForegroundProperty, "FgBrush");
        _box.SetResourceReference(TextBox.CaretBrushProperty, "FgBrush");

        var sep = new Border { Height = 1, Opacity = 0.2 };
        sep.SetResourceReference(Border.BackgroundProperty, "FgBrush");

        var stack = new StackPanel();
        stack.Children.Add(_box);
        stack.Children.Add(sep);
        stack.Children.Add(_rows);

        var card = new Border
        {
            Margin = new Thickness(14), CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Child = stack,
            Effect = new DropShadowEffect { BlurRadius = 28, Opacity = 0.45, ShadowDepth = 6 },
        };
        card.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "FieldBorderBrush");
        Content = card;

        Loaded += (_, _) =>
        {
            _box.Focus();
            Refresh();
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        };
        Deactivated += (_, _) => { try { Close(); } catch { } };
        _box.TextChanged += (_, _) => { _index = 0; Refresh(); };
        PreviewKeyDown += OnKey;
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: Close(); e.Handled = true; break;
            case Key.Down: Move(1); e.Handled = true; break;
            case Key.Up: Move(-1); e.Handled = true; break;
            case Key.Enter: RunSelected(); e.Handled = true; break;
        }
    }

    private void Move(int d)
    {
        if (_items.Count == 0) return;
        _index = (_index + d + _items.Count) % _items.Count;
        Highlight();
    }

    private void RunSelected()
    {
        if (_index < 0 || _index >= _items.Count) return;
        var it = _items[_index];
        Close();
        Application.Current.Dispatcher.BeginInvoke(new Action(it.Run));
    }

    private void Highlight()
    {
        for (var i = 0; i < _rowEls.Count; i++)
        {
            if (i == _index) _rowEls[i].SetResourceReference(Border.BackgroundProperty, "HoverBrush");
            else _rowEls[i].Background = Brushes.Transparent;
        }
    }

    private void Refresh()
    {
        _items = _search(_box.Text);
        _rows.Children.Clear();
        _rowEls.Clear();
        for (var i = 0; i < _items.Count; i++)
        {
            var idx = i;
            var it = _items[i];
            var title = new TextBlock { Text = it.Title, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis };
            title.SetResourceReference(TextBlock.ForegroundProperty, "FgBrush");
            var sub = new TextBlock { Text = it.Sub, FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 1, 0, 0) };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
            var left = new StackPanel();
            left.Children.Add(title);
            if (it.Sub.Length > 0) left.Children.Add(sub);
            var kind = new TextBlock { Text = it.Kind, FontSize = 11, Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            kind.SetResourceReference(TextBlock.ForegroundProperty, "FgDimBrush");
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.Children.Add(left);
            Grid.SetColumn(kind, 1);
            grid.Children.Add(kind);
            var row = new Border { Padding = new Thickness(18, 8, 18, 8), Margin = new Thickness(6, 3, 6, 3), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, Child = grid, Cursor = Cursors.Hand };
            row.MouseEnter += (_, _) => { _index = idx; Highlight(); };
            row.MouseLeftButtonUp += (_, _) => { _index = idx; RunSelected(); };
            _rows.Children.Add(row);
            _rowEls.Add(row);
        }
        _rows.Margin = new Thickness(0, 3, 0, 6);
        Highlight();
    }
}
