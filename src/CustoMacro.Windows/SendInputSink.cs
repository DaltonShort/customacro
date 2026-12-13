using System.ComponentModel;
using System.Runtime.InteropServices;
using CustoMacro.Core.Engine;
using CustoMacro.Core.Input;
using static CustoMacro.Windows.Native;

namespace CustoMacro.Windows;

/// <summary>Sends input with <c>SendInput</c>: keys as scan codes (what DirectInput/raw-input games read),
/// text as Unicode, and mouse positions as absolute virtual-desktop coordinates.</summary>
public sealed unsafe class SendInputSink : IInputSink
{
    /// <summary>Tag placed in <c>dwExtraInfo</c> of every event we inject.</summary>
    public const nuint Signature = 0x43554D41;

    public void KeyDown(Key key) => Send(KeyInput(key, up: false));

    public void KeyUp(Key key) => Send(KeyInput(key, up: true));

    public void TypeText(string text)
    {
        var inputs = new List<INPUT>(text.Length * 2);
        foreach (var c in text)
        {
            if (c == '\r') continue;
            if (c == '\n')
            {
                inputs.Add(KeyInput(Key.Enter, up: false));
                inputs.Add(KeyInput(Key.Enter, up: true));
                continue;
            }

            inputs.Add(UnicodeInput(c, up: false));
            inputs.Add(UnicodeInput(c, up: true));
        }

        Send([.. inputs]);
    }

    public void MouseMove(int x, int y) => Send(MoveInput(x, y));

    public void MouseDown(MouseButton button, int x, int y) => Send(MoveInput(x, y), ButtonInput(button, up: false));

    public void MouseUp(MouseButton button, int x, int y) => Send(MoveInput(x, y), ButtonInput(button, up: true));

    private static INPUT KeyInput(Key key, bool up)
    {
        var scan = MapVirtualKeyW((uint)key, MAPVK_VK_TO_VSC_EX);
        var flags = up ? KEYEVENTF_KEYUP : 0;
        if (scan == 0)
        {
            return new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion { ki = new KEYBDINPUT { wVk = (ushort)key, dwFlags = flags, dwExtraInfo = Signature } },
            };
        }

        flags |= KEYEVENTF_SCANCODE;
        if ((scan & 0xFF00) is 0xE000 or 0xE100 || KeyInfo.IsExtended(key)) flags |= KEYEVENTF_EXTENDEDKEY;
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new InputUnion { ki = new KEYBDINPUT { wScan = (ushort)(scan & 0xFF), dwFlags = flags, dwExtraInfo = Signature } },
        };
    }

    private static INPUT UnicodeInput(char c, bool up) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion
        {
            ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0), dwExtraInfo = Signature },
        },
    };

    private static INPUT MoveInput(int x, int y)
    {
        var dx = ScreenMath.ToAbsolute(x, GetSystemMetrics(SM_XVIRTUALSCREEN), GetSystemMetrics(SM_CXVIRTUALSCREEN));
        var dy = ScreenMath.ToAbsolute(y, GetSystemMetrics(SM_YVIRTUALSCREEN), GetSystemMetrics(SM_CYVIRTUALSCREEN));
        return new INPUT
        {
            type = INPUT_MOUSE,
            u = new InputUnion
            {
                mi = new MOUSEINPUT
                {
                    dx = dx,
                    dy = dy,
                    dwFlags = MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK,
                    dwExtraInfo = Signature,
                },
            },
        };
    }

    private static INPUT ButtonInput(MouseButton button, bool up)
    {
        var (flags, data) = button switch
        {
            MouseButton.Left => (up ? MOUSEEVENTF_LEFTUP : MOUSEEVENTF_LEFTDOWN, 0u),
            MouseButton.Right => (up ? MOUSEEVENTF_RIGHTUP : MOUSEEVENTF_RIGHTDOWN, 0u),
            MouseButton.Middle => (up ? MOUSEEVENTF_MIDDLEUP : MOUSEEVENTF_MIDDLEDOWN, 0u),
            MouseButton.X1 => (up ? MOUSEEVENTF_XUP : MOUSEEVENTF_XDOWN, XBUTTON1),
            MouseButton.X2 => (up ? MOUSEEVENTF_XUP : MOUSEEVENTF_XDOWN, XBUTTON2),
            _ => throw new ArgumentOutOfRangeException(nameof(button)),
        };
        return new INPUT
        {
            type = INPUT_MOUSE,
            u = new InputUnion { mi = new MOUSEINPUT { mouseData = data, dwFlags = flags, dwExtraInfo = Signature } },
        };
    }

    private static void Send(params INPUT[] inputs)
    {
        if (inputs.Length == 0) return;
        fixed (INPUT* p = inputs)
        {
            var sent = SendInput((uint)inputs.Length, p, sizeof(INPUT));
            if (sent != inputs.Length)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(),
                    "Windows blocked the input. If the target app runs as administrator, run CustoMacro as administrator too.");
            }
        }
    }
}
