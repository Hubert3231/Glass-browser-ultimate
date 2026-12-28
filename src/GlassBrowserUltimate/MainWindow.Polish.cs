using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GlassBrowserUltimate;

// Wspólny wygląd okienek (menedżer zadań, hasła).
partial class MainWindow
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private const string FieldXaml = @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type TYPE}'>
 <Setter Property='Foreground' Value='{DynamicResource FgBrush}'/>
 <Setter Property='CaretBrush' Value='{DynamicResource FgBrush}'/>
 <Setter Property='Padding' Value='8,5'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type TYPE}'>
  <Border CornerRadius='9' BorderThickness='1' Background='{DynamicResource FieldBrush}' BorderBrush='{DynamicResource FieldBorderBrush}'>
   <ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}'/>
  </Border></ControlTemplate></Setter.Value></Setter></Style>";

    private const string ButtonXaml = @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Setter Property='Foreground' Value='{DynamicResource FgBrush}'/>
 <Setter Property='Cursor' Value='Hand'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
  <Border x:Name='B' CornerRadius='10' Padding='{TemplateBinding Padding}' Background='{DynamicResource FieldBrush}'>
   <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
  </Border>
  <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='{DynamicResource HoverBrush}'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter></Style>";

    private void ToggleGlassAll()
    {
        S.GlassAll = !S.GlassAll;
        if (S.GlassAll) S.Transparency = true;
        SaveSettings();
        ApplyThemeResources();
        ApplyBackdrop();
    }

    private void Polish(Window win)
    {
        win.Resources[typeof(TextBox)] = XamlReader.Parse(FieldXaml.Replace("TYPE", "TextBox"));
        win.Resources[typeof(PasswordBox)] = XamlReader.Parse(FieldXaml.Replace("TYPE", "PasswordBox"));
        win.Resources[typeof(Button)] = XamlReader.Parse(ButtonXaml);
        win.SourceInitialized += (_, _) =>
        {
            // Ciemny pasek tytułu przy ciemnym motywie.
            if (TryFindResource("WindowBrush") is not SolidColorBrush b) return;
            var dark = b.Color.R + b.Color.G + b.Color.B < 384 ? 1 : 0;
            var hwnd = new WindowInteropHelper(win).Handle;
            DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
            // Prawdziwe rozmycie w okienkach: tylko Windows 11 22H2+, inaczej zostaje pełne tło.
            if (S.GlassAll && S.Transparency && Dwm.SetBackdrop(hwnd, dark == 1, 3) && HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } target)
            {
                target.BackgroundColor = Colors.Transparent;
                win.Background = Brushes.Transparent;
            }
        };
        if (S.Animations && win.Content is UIElement content)
        {
            content.Opacity = 0;
            win.Loaded += (_, _) => content.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(180)));
        }
    }

    private void AnimateNewTab(FrameworkElement header)
    {
        if (header.RenderTransform != Transform.Identity) return;
        var move = new TranslateTransform(0, 10);
        header.RenderTransform = move;
        var anim = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        anim.Completed += (_, _) => { if (header.RenderTransform == move) header.RenderTransform = Transform.Identity; };
        move.BeginAnimation(TranslateTransform.YProperty, anim);
    }
}
