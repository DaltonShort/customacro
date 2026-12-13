using CustoMacro.Core.Input;

namespace CustoMacro.Core.Model;

public sealed class AppSettings
{
    public bool MacrosEnabled { get; set; } = true;
    public Guid? ActiveProfileId { get; set; }
    public bool AutoSwitchProfiles { get; set; } = true;
    public KeyChord PanicKey { get; set; } = new(Modifiers.Ctrl | Modifiers.Shift, Key.F12);
    public KeyChord RecordStopChord { get; set; } = new(Modifiers.None, Key.Escape);
    public int RecordStopHoldMs { get; set; } = 1000;
    public int TapWindowMs { get; set; } = 300;
    public int DefaultRecordedDelayMs { get; set; } = 500;
}
