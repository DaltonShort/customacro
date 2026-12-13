using CustoMacro.Core.Input;
using CustoMacro.Core.Model;

namespace CustoMacro.Core.Tests;

public class ModelValidationTests
{
    private static Macro Valid() => new() { Name = "m", Trigger = KeyChord.Parse("F1"), Steps = [new DelayStep(1)] };

    [Fact]
    public void ValidMacro_HasNoErrors() => Assert.Empty(Valid().Validate());

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void TapCount_MustBe1To3(int taps)
    {
        var m = Valid();
        m.TapCount = taps;
        Assert.Contains(m.Validate(), e => e.Contains("tap", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RepeatCount_MustBePositive()
    {
        var m = Valid();
        m.RepeatCount = 0;
        Assert.Contains(m.Validate(), e => e.Contains("repeat", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Name_Required()
    {
        var m = Valid();
        m.Name = " ";
        Assert.Contains(m.Validate(), e => e.Contains("name", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void NegativeDelay_IsInvalid()
    {
        var m = Valid();
        m.Steps = [new DelayStep(-1)];
        Assert.Contains(m.Validate(), e => e.Contains("delay", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Clone_IsDeepWithNewIds()
    {
        var p = new Profile { Name = "P", ProcessNames = ["a.exe"], Macros = [Valid()] };
        var c = p.Duplicate("P copy");
        Assert.NotEqual(p.Id, c.Id);
        Assert.Equal("P copy", c.Name);
        Assert.False(c.IsDefault);
        Assert.NotSame(p.Macros, c.Macros);
        Assert.NotEqual(p.Macros[0].Id, c.Macros[0].Id);
        Assert.Equal(p.Macros[0].Steps, c.Macros[0].Steps);
        c.ProcessNames.Add("b.exe");
        Assert.Single(p.ProcessNames);
    }
}
