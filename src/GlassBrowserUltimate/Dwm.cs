using System.Runtime.InteropServices;

namespace GlassBrowserUltimate;

/// <summary>Efekty okna Windows 11: przezroczyste szkło (akryl) pod interfejsem.</summary>
internal static class Dwm
{
    /// <summary>Opis ostatnio zastosowanego efektu szkła (pokazywany w Ustawieniach do diagnostyki).</summary>
    public static string LastInfo = "";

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

    // ---------- efekt szkła przez „accent policy” (działa też w Windows 10) ----------

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinCompAttrData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WinCompAttrData data);

    /// <summary>Stany: 0 wyłączony, 2 całkowicie przezroczysty, 3 rozmycie, 4 akryl (Windows 10 1803+). Kolor w formacie ABGR.</summary>
    public static bool SetAccent(IntPtr hwnd, int state, uint abgr)
    {
        var ptr = IntPtr.Zero;
        try
        {
            var policy = new AccentPolicy { AccentState = state, AccentFlags = 2, GradientColor = unchecked((int)abgr) };
            var size = Marshal.SizeOf(policy);
            ptr = Marshal.AllocHGlobal(size);
            Marshal.StructureToPtr(policy, ptr, false);
            var data = new WinCompAttrData { Attribute = 19, Data = ptr, SizeOfData = size };
            return SetWindowCompositionAttribute(hwnd, ref data) != 0;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (ptr != IntPtr.Zero) Marshal.FreeHGlobal(ptr);
        }
    }

    public static void Extend(IntPtr hwnd)
    {
        try
        {
            var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            DwmExtendFrameIntoClientArea(hwnd, ref margins);
        }
        catch { }
    }

    // ---------- granice monitora (prawdziwy pełny ekran) ----------

    [StructLayout(LayoutKind.Sequential)]
    private struct RectNative { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public RectNative Monitor; public RectNative Work; public uint Flags; }

    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    /// <summary>Granice monitora, na którym jest okno (w pikselach urządzenia).</summary>
    public static System.Windows.Rect? MonitorBounds(IntPtr hwnd)
    {
        try
        {
            var m = MonitorFromWindow(hwnd, 2);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (m == IntPtr.Zero || !GetMonitorInfo(m, ref info)) return null;
            return new System.Windows.Rect(info.Monitor.Left, info.Monitor.Top, info.Monitor.Right - info.Monitor.Left, info.Monitor.Bottom - info.Monitor.Top);
        }
        catch { return null; }
    }

    /// <summary>Czy w Windows włączone są efekty przezroczystości (Personalizacja → Kolory).</summary>
    public static bool TransparencyEnabled()
    {
        try
        {
            var o = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1);
            return !(o is int v && v == 0);
        }
        catch { return true; }
    }

    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr rgn, uint flags);

    /// <summary>Usuwa styl WS_SYSMENU, przez co Windows 11 nie rysuje własnych przycisków minimalizacji/zamknięcia (mamy swoje).</summary>
    public static void HideSystemButtons(IntPtr hwnd)
    {
        try
        {
            var style = GetWindowLong(hwnd, -16);
            if ((style & 0x00080000) == 0) return;
            SetWindowLong(hwnd, -16, style & ~0x00080000);
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);
        }
        catch { }
    }

    /// <summary>Wymusza odświeżenie ramki i zawartości, żeby Windows od razu pokazał zmieniony efekt szkła.</summary>
    public static void Refresh(IntPtr hwnd)
    {
        try
        {
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);
            RedrawWindow(hwnd, IntPtr.Zero, IntPtr.Zero, 0x0001 | 0x0080 | 0x0400);
        }
        catch { }
    }
}
