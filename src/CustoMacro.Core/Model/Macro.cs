using CustoMacro.Core.Input;

namespace CustoMacro.Core.Model;

public enum TriggerMode
{
    /// <summary>Run once after the trigger is tapped <see cref="Macro.TapCount"/> times.</summary>
    Once,
    /// <summary>Run <see cref="Macro.RepeatCount"/> times back to back.</summary>
    RepeatN,
    /// <summary>First trigger starts looping, next trigger stops.</summary>
    ToggleLoop,
    /// <summary>Loop while the trigger is held.</summary>
    WhileHeld,
}

public sealed class Macro
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New macro";
    public bool Enabled { get; set; } = true;
    public KeyChord? Trigger { get; set; }
    public TriggerMode Mode { get; set; } = TriggerMode.Once;
    public int TapCount { get; set; } = 1;
    public int RepeatCount { get; set; } = 1;
    public List<Step> Steps { get; set; } = [];

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Name)) errors.Add("Macro name is required.");
        if (TapCount is < 1 or > 3) errors.Add("Tap count must be 1, 2 or 3.");
        if (RepeatCount < 1) errors.Add("Repeat count must be at least 1.");
        errors.AddRange(Steps.SelectMany(s => s.Validate()));
        return errors;
    }

    public Macro Duplicate(string? name = null) => new()
    {
        Name = name ?? Name,
        Enabled = Enabled,
        Trigger = Trigger,
        Mode = Mode,
        TapCount = TapCount,
        RepeatCount = RepeatCount,
        Steps = [.. Steps],
    };
}
