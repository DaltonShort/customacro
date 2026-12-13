using CustoMacro.Core.Engine;
using CustoMacro.Core.Input;

namespace CustoMacro.Core.Tests;

internal sealed class RecordingSink : IInputSink
{
    private readonly List<string> _log = [];

    public IReadOnlyList<string> Log
    {
        get { lock (_log) return [.. _log]; }
    }

    public int Count(string entry) => Log.Count(e => e == entry);

    private void Add(string entry)
    {
        lock (_log) _log.Add(entry);
    }

    public void KeyDown(Key key) => Add($"down {KeyInfo.GetName(key)}");
    public void KeyUp(Key key) => Add($"up {KeyInfo.GetName(key)}");
    public void TypeText(string text) => Add($"text {text}");
    public void MouseMove(int x, int y) => Add($"move {x},{y}");
    public void MouseDown(MouseButton button, int x, int y) => Add($"mdown {button} {x},{y}");
    public void MouseUp(MouseButton button, int x, int y) => Add($"mup {button} {x},{y}");
}

internal sealed class FakeShell : IShell
{
    public List<string> Calls { get; } = [];
    public void LaunchApp(string path, string arguments) => Calls.Add($"launch {path} {arguments}");
    public void OpenUrl(string url) => Calls.Add($"url {url}");
    public void RunCommand(string command) => Calls.Add($"cmd {command}");
}

internal static class Ev
{
    public static InputEvent Down(Key key, bool injected = false) => new(InputKind.KeyDown, key, IsInjected: injected);
    public static InputEvent Up(Key key, bool injected = false) => new(InputKind.KeyUp, key, IsInjected: injected);
    public static InputEvent MDown(MouseButton b, int x, int y) => new(InputKind.MouseDown, Button: b, X: x, Y: y);
    public static InputEvent MUp(MouseButton b, int x, int y) => new(InputKind.MouseUp, Button: b, X: x, Y: y);
}

internal static class Wait
{
    public static async Task Until(Func<bool> condition, int timeoutMs = 2000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("Condition not met in time.");
            await Task.Delay(5);
        }
    }

    /// <summary>Lets background runs catch up after a time advance, so "nothing happened" assertions are meaningful.</summary>
    public static Task Settle() => Task.Delay(50);
}
