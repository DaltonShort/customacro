using CustoMacro.Core.Input;

namespace CustoMacro.Core.Engine;

public enum InputKind
{
    KeyDown,
    KeyUp,
    MouseDown,
    MouseUp,
}

/// <summary>A physical (or injected) input event as seen by the global hooks. Mouse positions are screen pixels.</summary>
public sealed record InputEvent(
    InputKind Kind,
    Key Key = Key.None,
    MouseButton Button = MouseButton.Left,
    int X = 0,
    int Y = 0,
    bool IsInjected = false);

/// <summary>Sends synthetic input to the OS. Implementations must be thread-safe.</summary>
public interface IInputSink
{
    void KeyDown(Key key);
    void KeyUp(Key key);
    void TypeText(string text);
    void MouseMove(int x, int y);
    void MouseDown(MouseButton button, int x, int y);
    void MouseUp(MouseButton button, int x, int y);
}

public interface IShell
{
    void LaunchApp(string path, string arguments);
    void OpenUrl(string url);
    void RunCommand(string command);
}
