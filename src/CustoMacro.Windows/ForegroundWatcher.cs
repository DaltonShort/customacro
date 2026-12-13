using System.Diagnostics;
using System.Runtime.InteropServices;
using static CustoMacro.Windows.Native;

namespace CustoMacro.Windows;

/// <summary>Reports the executable name of the focused window. Must be started on a thread with a message loop (e.g. the UI thread).</summary>
public sealed class ForegroundWatcher : IDisposable
{
    private static ForegroundWatcher? s_instance;
    private nint _hook;

    public event Action<string>? ForegroundChanged;

    public unsafe void Start()
    {
        if (Interlocked.CompareExchange(ref s_instance, this, null) is not null)
            throw new InvalidOperationException("Only one ForegroundWatcher can run at a time.");

        _hook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, 0,
            (nint)(delegate* unmanaged<nint, uint, nint, int, int, uint, uint, void>)&WinEventProc, 0, 0,
            WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
    }

    public static string? CurrentProcessName() => ProcessNameOf(GetForegroundWindow());

    public void Dispose()
    {
        if (_hook != 0) UnhookWinEvent(_hook);
        _hook = 0;
        Interlocked.CompareExchange(ref s_instance, null, this);
    }

    private static string? ProcessNameOf(nint hwnd)
    {
        if (hwnd == 0) return null;
        GetWindowThreadProcessId(hwnd, out var pid);
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return process.ProcessName + ".exe";
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    [UnmanagedCallersOnly]
    private static void WinEventProc(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time)
    {
        var self = s_instance;
        if (self is null) return;
        var name = ProcessNameOf(hwnd);
        if (name is null) return;
        try
        {
            self.ForegroundChanged?.Invoke(name);
        }
        catch
        {
            // Exceptions must not cross the native boundary.
        }
    }
}
