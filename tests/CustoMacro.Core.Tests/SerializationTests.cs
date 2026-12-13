using CustoMacro.Core.Input;
using CustoMacro.Core.Model;
using CustoMacro.Core.Storage;

namespace CustoMacro.Core.Tests;

public class SerializationTests
{
    private static Profile SampleProfile() => new()
    {
        Name = "ESO",
        IsDefault = false,
        ProcessNames = ["eso64.exe"],
        Macros =
        [
            new Macro
            {
                Name = "Everything",
                Trigger = KeyChord.Parse("Ctrl+Shift+1"),
                Mode = TriggerMode.Once,
                TapCount = 2,
                RepeatCount = 1,
                Steps =
                [
                    new KeyTapStep(Key.A),
                    new KeyDownStep(Key.LeftShift),
                    new KeyUpStep(Key.LeftShift),
                    new TypeTextStep("hello ✓"),
                    new DelayStep(500),
                    new MouseClickStep(MouseButton.Right, 100, -20),
                    new MouseMoveStep(5, 6),
                    new MouseDownStep(MouseButton.Left, 1, 2),
                    new MouseUpStep(MouseButton.Left, 3, 4),
                    new LaunchAppStep(@"C:\Windows\notepad.exe", "file.txt"),
                    new OpenUrlStep("https://example.com"),
                    new RunCommandStep("echo hi"),
                ],
            },
        ],
    };

    [Fact]
    public void Profile_RoundTripsAllStepTypes()
    {
        var original = SampleProfile();
        var json = JsonConfig.Serialize(original);
        var copy = JsonConfig.Deserialize<Profile>(json);

        Assert.Equal(original.Id, copy.Id);
        Assert.Equal("ESO", copy.Name);
        Assert.Equal(["eso64.exe"], copy.ProcessNames);
        var macro = Assert.Single(copy.Macros);
        Assert.Equal(original.Macros[0].Id, macro.Id);
        Assert.Equal(KeyChord.Parse("Ctrl+Shift+1"), macro.Trigger);
        Assert.Equal(2, macro.TapCount);
        Assert.Equal(original.Macros[0].Steps, macro.Steps);
    }

    [Fact]
    public void Json_IsHumanReadable()
    {
        var json = JsonConfig.Serialize(SampleProfile());
        Assert.Contains("\"trigger\": \"Ctrl+Shift+1\"", json);
        Assert.Contains("\"mode\": \"Once\"", json);
        Assert.Contains("\"type\": \"keyTap\"", json);
        Assert.Contains("\"key\": \"A\"", json);
    }

    [Fact]
    public void Settings_HaveRequirementDefaults()
    {
        var s = new AppSettings();
        Assert.Equal(KeyChord.Parse("Ctrl+Shift+F12"), s.PanicKey);
        Assert.Equal(KeyChord.Parse("Esc"), s.RecordStopChord);
        Assert.Equal(1000, s.RecordStopHoldMs);
        Assert.Equal(300, s.TapWindowMs);
        Assert.Equal(500, s.DefaultRecordedDelayMs);
        Assert.True(s.MacrosEnabled);
    }
}
