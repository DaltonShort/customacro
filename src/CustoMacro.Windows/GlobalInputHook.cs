using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using CustoMacro.Core.Engine;
using CustoMacro.Core.Input;
using static CustoMacro.Windows.Native;

namespace CustoMacro.Windows;

/// <summary>
/// Installs low-level keyboard and mouse hooks on a dedicated message-loop thread. Hook callbacks only enqueue
/// events (Windows removes hooks that respond slowly); <see cref="InputReceived"/> is raised on a worker thread.
/// Input is always passed through to other applications.
/// </summary>
public sealed class GlobalInputHook : IDisposable
{
    private static GlobalInputHook? s_instance;

    private readonly Channel<InputEvent> _queue = Channel.CreateUnbounded<InputEvent>(new() { SingleReader = true });
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Thread? _hookThread;
    private Task? _dispatcher;
    private uint _hookThreadId;
    private nint _keyboardHook;
    private nint _mouseHook;

    public event Action<InputEvent>? InputReceived;
    public event Action<Exception>? HandlerFailed;

    public void Start()
    {
        if (Interlocked.CompareExchange(ref s_instance, this, null) is not null)
            throw new InvalidOperationException("Only one GlobalInputHook can run at a time.");

        _dispatcher = Task.Run(DispatchAsync);
        _hookThread = new Thread(HookThread) { IsBackground = true, Name = "CustoMacro input hook" };
        _hookThread.Start();
        _started.Task.GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        if (_hookThreadId != 0) PostThreadMessageW(_hookThreadId, WM_QUIT, 0, 0);
        _hookThread?.Join(TimeSpan.FromSeconds(2));
        _queue.Writer.TryComplete();
        _dispatcher?.Wait(TimeSpan.FromSeconds(2));
        Interlocked.CompareExchange(ref s_instance, null, this);
    }

    private unsafe void HookThread()
    {
        _hookThreadId = GetCurrentThreadId();
        var module = GetModuleHandleW(null);
        _keyboardHook = SetWindowsHookExW(WH_KEYBOARD_LL, (nint)(delegate* unmanaged<int, nint, nint, nint>)&KeyboardProc, module, 0);
        _mouseHook = SetWindowsHookExW(WH_MOUSE_LL, (nint)(delegate* unmanaged<int, nint, nint, nint>)&MouseProc, module, 0);
        if (_keyboardHook == 0 || _mouseHook == 0)
        {
            _started.SetException(new Win32Exception(Marshal.GetLastPInvokeError(), "Failed to install input hooks."));
            return;
        }

        _started.SetResult();
        while (GetMessageW(out _, 0, 0, 0) > 0)
        {
        }

        UnhookWindowsHookEx(_keyboardHook);
        UnhookWindowsHookEx(_mouseHook);
    }

    private async Task DispatchAsync()
    {
        await foreach (var e in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                InputReceived?.Invoke(e);
            }
            catch (Exception ex)
            {
                HandlerFailed?.Invoke(ex);
            }
        }
    }

    [UnmanagedCallersOnly]
    private static unsafe nint KeyboardProc(int nCode, nint wParam, nint lParam)
    {
        var self = s_instance;
        if (nCode == HC_ACTION && self is not null)
        {
            var data = (KBDLLHOOKSTRUCT*)lParam;
            var kind = (int)wParam switch
            {
                WM_KEYDOWN or WM_SYSKEYDOWN => InputKind.KeyDown,
                WM_KEYUP or WM_SYSKEYUP => InputKind.KeyUp,
                _ => (InputKind?)null,
            };
            if (kind is { } k)
            {
                var injected = (data->flags & LLKHF_INJECTED) != 0;
                self._queue.Writer.TryWrite(new InputEvent(k, (Key)data->vkCode, IsInjected: injected));
            }
        }

        return CallNextHookEx(0, nCode, wParam, lParam);
    }

    [UnmanagedCallersOnly]
    private static unsafe nint MouseProc(int nCode, nint wParam, nint lParam)
    {
        var self = s_instance;
        if (nCode == HC_ACTION && self is not null)
        {
            var data = (MSLLHOOKSTRUCT*)lParam;
            var xButton = (data->mouseData >> 16) == XBUTTON2 ? MouseButton.X2 : MouseButton.X1;
            (InputKind Kind, MouseButton Button)? info = (int)wParam switch
            {
                WM_LBUTTONDOWN => (InputKind.MouseDown, MouseButton.Left),
                WM_LBUTTONUP => (InputKind.MouseUp, MouseButton.Left),
                WM_RBUTTONDOWN => (InputKind.MouseDown, MouseButton.Right),
                WM_RBUTTONUP => (InputKind.MouseUp, MouseButton.Right),
                WM_MBUTTONDOWN => (InputKind.MouseDown, MouseButton.Middle),
                WM_MBUTTONUP => (InputKind.MouseUp, MouseButton.Middle),
                WM_XBUTTONDOWN => (InputKind.MouseDown, xButton),
                WM_XBUTTONUP => (InputKind.MouseUp, xButton),
                _ => null,
            };
            if (info is { } i)
            {
                var injected = (data->flags & LLMHF_INJECTED) != 0;
                self._queue.Writer.TryWrite(new InputEvent(i.Kind, Button: i.Button, X: data->pt.X, Y: data->pt.Y, IsInjected: injected));
            }
        }

        return CallNextHookEx(0, nCode, wParam, lParam);
    }
}
