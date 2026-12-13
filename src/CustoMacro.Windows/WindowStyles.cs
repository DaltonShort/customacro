using static CustoMacro.Windows.Native;

namespace CustoMacro.Windows;

public static class WindowStyles
{
    /// <summary>Makes a window click-through, unfocusable and hidden from Alt+Tab.</summary>
    public static void MakeOverlay(nint hwnd)
    {
        var style = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, style | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
    }
}
