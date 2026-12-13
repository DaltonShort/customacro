using CustoMacro.Core.Engine;
using CustoMacro.Core.Model;

namespace CustoMacro.Core.Tests;

public class ProfileSwitcherTests
{
    private readonly Profile _eso = new() { Name = "ESO", ProcessNames = ["eso64.exe"] };
    private readonly Profile _browser = new() { Name = "Web", ProcessNames = ["chrome"] };
    private readonly Profile _default = new() { Name = "Default", IsDefault = true };
    private readonly Profile _other = new() { Name = "Other" };

    [Theory]
    [InlineData("eso64.exe", "ESO")]
    [InlineData("ESO64.EXE", "ESO")]
    [InlineData("eso64", "ESO")]
    [InlineData("chrome.exe", "Web")]
    [InlineData("notepad.exe", "Default")]
    public void Resolve_MatchesProcessOrFallsBackToDefault(string process, string expected)
    {
        var result = ProfileSwitcher.Resolve([_eso, _browser, _default], process, current: _other);
        Assert.Equal(expected, result?.Name);
    }

    [Fact]
    public void Resolve_KeepsCurrentWhenNoMatchAndNoDefault()
    {
        Assert.Same(_other, ProfileSwitcher.Resolve([_eso, _other], "notepad.exe", current: _other));
    }

    [Fact]
    public void Resolve_KeepsCurrentForIgnoredProcesses()
    {
        Assert.Same(_eso, ProfileSwitcher.Resolve([_eso, _default], "CustoMacro.exe", current: _eso, ignored: ["customacro"]));
    }
}
