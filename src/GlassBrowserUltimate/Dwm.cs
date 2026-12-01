using System.Runtime.InteropServices;

namespace GlassBrowserUltimate;

/// <summary>Efekty okna Windows 11: przezroczyste szkło (akryl) pod interfejsem.</summary>
internal static class Dwm
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
    }

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

    /// <summary>Ustawia tło okna: 1 = brak, 2 = mika, 3 = akryl. Zwraca true, gdy efekt szkła jest aktywny (Windows 11 22H2+).</summary>
    public static bool SetBackdrop(IntPtr hwnd, bool dark, int type)
    {
        try
        {
            if (Environment.OSVersion.Version.Build < 22621) return false;

            int darkValue = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkValue, sizeof(int));

            var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            DwmExtendFrameIntoClientArea(hwnd, ref margins);

            int backdrop = type;
            var ok = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int)) == 0;
            return ok && type != 1;
        }
        catch
        {
            return false;
        }
    }
}
