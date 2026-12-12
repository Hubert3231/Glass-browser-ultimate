using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    private bool _gripDown;
    private Button? _profileBtn;
    private ImageSource? _defIcon, _defLogo;

    private void InitMoreUi()
    {
        // uchwyt zmiany szerokości panelu bocznego
        SideGrip.MouseEnter += (_, _) => SideGrip.Background = (Brush)Application.Current.Resources["HoverBrush"];
        SideGrip.MouseLeave += (_, _) => { if (!_gripDown) SideGrip.Background = Brushes.Transparent; };
        SideGrip.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) { S.SideCompact = !S.SideCompact; SaveSettings(); ApplyAll(); e.Handled = true; return; }
            _gripDown = true;
            SideGrip.CaptureMouse();
            e.Handled = true;
        };
        SideGrip.MouseMove += (_, e) =>
        {
            if (!_gripDown) return;
            SideCol.Width = new GridLength(Math.Clamp(e.GetPosition(BodyGrid).X, 64, 420));
        };
        SideGrip.MouseLeftButtonUp += (_, e) =>
        {
            if (!_gripDown) return;
            _gripDown = false;
            SideGrip.ReleaseMouseCapture();
            SideGrip.Background = Brushes.Transparent;
            var x = e.GetPosition(BodyGrid).X;
            if (x < 120) S.SideCompact = true;
            else { S.SideCompact = false; S.SideWidth = (int)Math.Clamp(x, 170, 420); }
            SaveSettings();
            ApplyAll();
        };

        // upuszczenie linku na „+” otwiera go w nowej karcie
        HookNewTabDrop(NewTabBtn);
        HookNewTabDrop(SideNewBtn);
    }

    private static string? DroppedText(IDataObject d)
    {
        try
        {
            if (d.GetDataPresent(DataFormats.UnicodeText) && d.GetData(DataFormats.UnicodeText) is string t1 && !string.IsNullOrWhiteSpace(t1))
                return t1.Split('\n')[0].Trim();
            if (d.GetDataPresent(DataFormats.Text) && d.GetData(DataFormats.Text) is string t2 && !string.IsNullOrWhiteSpace(t2))
                return t2.Split('\n')[0].Trim();
        }
        catch { }
        return null;
    }

    private void HookNewTabDrop(UIElement el)
    {
        el.AllowDrop = true;
        el.DragOver += (_, e) => { e.Effects = DroppedText(e.Data) != null ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        el.Drop += (_, e) =>
        {
            var t = DroppedText(e.Data);
            if (t != null) _ = AddTabAsync(ToUrl(t));
            e.Handled = true;
        };
    }

    // ---------- ikona aplikacji ----------

    private void ApplyAppIcon()
    {
        _defIcon ??= Icon;
        _defLogo ??= LogoImg.Source;
        var img = AppIcons.Render(S.AppIcon, 256);
        Icon = img ?? _defIcon;
        LogoImg.Source = img ?? _defLogo;
    }

    // ---------- profile na pasku narzędzi ----------

    private void UpdateProfileButton()
    {
        if (_profileBtn == null) return;
        var pid = _current?.ProfileId ?? "main";
        var prof = S.Profiles.FirstOrDefault(p => p.Id == pid);
        var color = prof != null ? Themes.Parse(prof.Color) : ((SolidColorBrush)Application.Current.Resources["AccentBrush"]).Color;
        var name = prof?.Name ?? "Główny";
        _profileBtn.Content = new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(color),
            Child = new TextBlock
            {
                Text = name.Length > 0 ? name[..1].ToUpperInvariant() : "?", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            },
        };
        _profileBtn.ToolTip = "Profil tej karty: " + name;
    }

    private void ShowProfileMenu(FrameworkElement anchor)
    {
        var m = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.Bottom };
        AddItem(m, "Nowa karta: Główny", () => _ = AddTabAsync(null, false, "main"));
        foreach (var p in S.Profiles.ToList())
        {
            var id = p.Id;
            AddItem(m, "Nowa karta: " + p.Name, () => _ = AddTabAsync(null, false, id));
        }
        m.Items.Add(new Separator());
        AddItem(m, "Nowa karta prywatna", () => _ = NewTabAndFocusAsync(true));
        AddItem(m, "Dodaj lub zarządzaj profilami…", () => _ = AddTabAsync("gb://settings#profile"));
        m.IsOpen = true;
    }
}
