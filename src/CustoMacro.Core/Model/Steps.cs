using System.Text.Json.Serialization;
using CustoMacro.Core.Input;

namespace CustoMacro.Core.Model;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(KeyTapStep), "keyTap")]
[JsonDerivedType(typeof(KeyDownStep), "keyDown")]
[JsonDerivedType(typeof(KeyUpStep), "keyUp")]
[JsonDerivedType(typeof(TypeTextStep), "typeText")]
[JsonDerivedType(typeof(DelayStep), "delay")]
[JsonDerivedType(typeof(MouseClickStep), "mouseClick")]
[JsonDerivedType(typeof(MouseMoveStep), "mouseMove")]
[JsonDerivedType(typeof(MouseDownStep), "mouseDown")]
[JsonDerivedType(typeof(MouseUpStep), "mouseUp")]
[JsonDerivedType(typeof(LaunchAppStep), "launchApp")]
[JsonDerivedType(typeof(OpenUrlStep), "openUrl")]
[JsonDerivedType(typeof(RunCommandStep), "runCommand")]
public abstract record Step
{
    public virtual IEnumerable<string> Validate() => [];
}

public sealed record KeyTapStep(Key Key) : Step
{
    public override string ToString() => $"Tap {KeyInfo.GetName(Key)}";
}

public sealed record KeyDownStep(Key Key) : Step
{
    public override string ToString() => $"Hold {KeyInfo.GetName(Key)}";
}

public sealed record KeyUpStep(Key Key) : Step
{
    public override string ToString() => $"Release {KeyInfo.GetName(Key)}";
}

public sealed record TypeTextStep(string Text) : Step
{
    public override string ToString() => $"Type \"{Text}\"";
}

public sealed record DelayStep(int Milliseconds) : Step
{
    public override IEnumerable<string> Validate()
    {
        if (Milliseconds < 0) yield return "Delay must be 0 ms or more.";
    }

    public override string ToString() => $"Wait {Milliseconds} ms";
}

public sealed record MouseClickStep(MouseButton Button, int X, int Y) : Step
{
    public override string ToString() => $"{Button} click at ({X}, {Y})";
}

public sealed record MouseMoveStep(int X, int Y) : Step
{
    public override string ToString() => $"Move mouse to ({X}, {Y})";
}

public sealed record MouseDownStep(MouseButton Button, int X, int Y) : Step
{
    public override string ToString() => $"{Button} button down at ({X}, {Y})";
}

public sealed record MouseUpStep(MouseButton Button, int X, int Y) : Step
{
    public override string ToString() => $"{Button} button up at ({X}, {Y})";
}

public sealed record LaunchAppStep(string Path, string Arguments = "") : Step
{
    public override IEnumerable<string> Validate()
    {
        if (string.IsNullOrWhiteSpace(Path)) yield return "Launch app needs a path.";
    }

    public override string ToString() => $"Launch {Path} {Arguments}".TrimEnd();
}

public sealed record OpenUrlStep(string Url) : Step
{
    public override IEnumerable<string> Validate()
    {
        if (!Uri.TryCreate(Url, UriKind.Absolute, out _)) yield return "Open URL needs an absolute URL.";
    }

    public override string ToString() => $"Open {Url}";
}

public sealed record RunCommandStep(string Command) : Step
{
    public override IEnumerable<string> Validate()
    {
        if (string.IsNullOrWhiteSpace(Command)) yield return "Run command needs a command.";
    }

    public override string ToString() => $"Run {Command}";
}
