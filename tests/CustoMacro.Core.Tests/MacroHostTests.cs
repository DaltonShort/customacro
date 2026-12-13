using CustoMacro.Core.Engine;
using CustoMacro.Core.Input;
using CustoMacro.Core.Model;
using Microsoft.Extensions.Time.Testing;

namespace CustoMacro.Core.Tests;

public sealed class MacroHostTests : IDisposable
{
    private readonly RecordingSink _sink = new();
    private readonly FakeShell _shell = new();
    private readonly FakeTimeProvider _time = new();
    private readonly MacroHost _host;
    private readonly Profile _profile = new() { Name = "Test" };

    public MacroHostTests()
    {
        _host = new MacroHost(_sink, _shell, _time);
        _host.SetProfiles([_profile]);
        _host.SetActiveProfile(_profile.Id);
    }

    public void Dispose() => _host.Dispose();

    private Macro AddMacro(string trigger, TriggerMode mode = TriggerMode.Once, params Step[] steps)
    {
        var macro = new Macro { Name = trigger, Trigger = KeyChord.Parse(trigger), Mode = mode, Steps = [.. steps] };
        _profile.Macros.Add(macro);
        _host.SetProfiles([_profile]);
        return macro;
    }

    private void Press(params Key[] keys)
    {
        foreach (var k in keys) _host.HandleInput(Ev.Down(k));
        foreach (var k in Enumerable.Reverse(keys)) _host.HandleInput(Ev.Up(k));
    }

    private void Advance(int ms) => _time.Advance(TimeSpan.FromMilliseconds(ms));

    [Fact]
    public async Task Once_FiresOnChord()
    {
        AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.H), new TypeTextStep("i"));
        Press(Key.F1);
        await Wait.Until(() => _sink.Log.Count == 3);
        Assert.Equal(["down H", "up H", "text i"], _sink.Log);
    }

    [Fact]
    public async Task Once_FiresEveryTime()
    {
        AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.H));
        for (var i = 0; i < 5; i++)
        {
            Press(Key.F1);
            await Wait.Until(() => _sink.Count("down H") == i + 1);
            await Wait.Until(() => _host.RunningMacroIds.Count == 0);
        }
    }

    [Fact]
    public async Task ModifierChord_ReleasesHeldModifiersBeforePlayback()
    {
        AddMacro("Ctrl+Shift+1", TriggerMode.Once, new KeyTapStep(Key.A));
        _host.HandleInput(Ev.Down(Key.LeftCtrl));
        _host.HandleInput(Ev.Down(Key.RightShift));
        _host.HandleInput(Ev.Down(Key.D1));
        await Wait.Until(() => _sink.Log.Count == 4);
        Assert.Equal(["up LeftCtrl", "up RightShift", "down A", "up A"], _sink.Log);
    }

    [Theory]
    [InlineData(new[] { Key.LeftCtrl, Key.D1 })]
    [InlineData(new[] { Key.LeftCtrl, Key.LeftShift, Key.LeftAlt, Key.D1 })]
    [InlineData(new[] { Key.D1 })]
    public async Task ModifiersMustMatchExactly(Key[] keys)
    {
        AddMacro("Ctrl+Shift+1", TriggerMode.Once, new KeyTapStep(Key.A));
        Press(keys);
        await Wait.Settle();
        Assert.Empty(_sink.Log);
    }

    [Fact]
    public async Task InjectedInput_IsIgnored()
    {
        AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        _host.HandleInput(Ev.Down(Key.F1, injected: true));
        _host.HandleInput(Ev.Up(Key.F1, injected: true));
        await Wait.Settle();
        Assert.Empty(_sink.Log);
    }

    [Fact]
    public async Task DisabledMacro_MasterSwitch_AndNoActiveProfile_DoNotFire()
    {
        var macro = AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        macro.Enabled = false;
        Press(Key.F1);

        macro.Enabled = true;
        _host.Settings = new AppSettings { MacrosEnabled = false };
        Press(Key.F1);

        _host.Settings = new AppSettings();
        _host.SetActiveProfile(null);
        Press(Key.F1);

        await Wait.Settle();
        Assert.Empty(_sink.Log);
    }

    [Fact]
    public async Task TapCount2_SinglePressDoesNotFire()
    {
        var m = AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        m.TapCount = 2;
        Press(Key.F1);
        Advance(400);
        Press(Key.F1);
        await Wait.Settle();
        Assert.Empty(_sink.Log);
    }

    [Fact]
    public async Task TapCount2_DoublePressWithinWindowFiresOnce()
    {
        var m = AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        m.TapCount = 2;
        Press(Key.F1);
        Advance(200);
        Press(Key.F1);
        await Wait.Until(() => _sink.Count("down A") == 1);
        Advance(100);
        Press(Key.F1);
        await Wait.Settle();
        Assert.Equal(1, _sink.Count("down A"));
    }

    [Fact]
    public async Task TapCount3_NeedsThreeQuickPresses()
    {
        var m = AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        m.TapCount = 3;
        Press(Key.F1);
        Advance(250);
        Press(Key.F1);
        await Wait.Settle();
        Assert.Empty(_sink.Log);
        Advance(250);
        Press(Key.F1);
        await Wait.Until(() => _sink.Count("down A") == 1);
    }

    [Fact]
    public async Task TapWindow_IsConfigurable()
    {
        _host.Settings = new AppSettings { TapWindowMs = 500 };
        var m = AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        m.TapCount = 2;
        Press(Key.F1);
        Advance(450);
        Press(Key.F1);
        await Wait.Until(() => _sink.Count("down A") == 1);
    }

    [Fact]
    public async Task AutoRepeat_IsNotATap()
    {
        var m = AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        m.TapCount = 2;
        _host.HandleInput(Ev.Down(Key.F1));
        _host.HandleInput(Ev.Down(Key.F1));
        _host.HandleInput(Ev.Down(Key.F1));
        await Wait.Settle();
        Assert.Empty(_sink.Log);
    }

    [Fact]
    public async Task RepeatN_RunsNTimes()
    {
        var m = AddMacro("F1", TriggerMode.RepeatN, new KeyTapStep(Key.A));
        m.RepeatCount = 3;
        Press(Key.F1);
        await Wait.Until(() => _host.RunningMacroIds.Count == 0 && _sink.Count("down A") == 3);
    }

    [Fact]
    public async Task Once_IgnoresTriggerWhileRunning()
    {
        AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A), new DelayStep(1000));
        Press(Key.F1);
        await Wait.Until(() => _sink.Count("down A") == 1);
        Press(Key.F1);
        Advance(1000);
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
        Assert.Equal(1, _sink.Count("down A"));
    }

    [Fact]
    public async Task DelayStep_WaitsForTime()
    {
        AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A), new DelayStep(500), new KeyTapStep(Key.B));
        Press(Key.F1);
        await Wait.Until(() => _sink.Count("down A") == 1);
        Advance(499);
        await Wait.Settle();
        Assert.Equal(0, _sink.Count("down B"));
        Advance(1);
        await Wait.Until(() => _sink.Count("down B") == 1);
    }

    [Fact]
    public async Task ToggleLoop_StartsAndStops()
    {
        AddMacro("F1", TriggerMode.ToggleLoop, new KeyTapStep(Key.A), new DelayStep(100));
        Press(Key.F1);
        await Wait.Until(() => _sink.Count("down A") == 1);
        for (var i = 2; i <= 4; i++)
        {
            Advance(100);
            await Wait.Until(() => _sink.Count("down A") == i);
        }

        Press(Key.F1);
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
        var count = _sink.Count("down A");
        Advance(1000);
        await Wait.Settle();
        Assert.Equal(count, _sink.Count("down A"));
    }

    [Fact]
    public async Task WhileHeld_LoopsUntilReleased()
    {
        AddMacro("F1", TriggerMode.WhileHeld, new KeyTapStep(Key.A), new DelayStep(100));
        _host.HandleInput(Ev.Down(Key.F1));
        await Wait.Until(() => _sink.Count("down A") == 1);
        Advance(100);
        await Wait.Until(() => _sink.Count("down A") == 2);
        _host.HandleInput(Ev.Down(Key.F1));
        Advance(100);
        await Wait.Until(() => _sink.Count("down A") == 3);
        _host.HandleInput(Ev.Up(Key.F1));
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
        Advance(1000);
        await Wait.Settle();
        Assert.Equal(3, _sink.Count("down A"));
    }

    [Fact]
    public async Task WhileHeld_StopsWhenChordModifierIsReleased()
    {
        AddMacro("Ctrl+F1", TriggerMode.WhileHeld, new KeyTapStep(Key.A), new DelayStep(100));
        _host.HandleInput(Ev.Down(Key.LeftCtrl));
        _host.HandleInput(Ev.Down(Key.F1));
        await Wait.Until(() => _host.RunningMacroIds.Count == 1);
        _host.HandleInput(Ev.Up(Key.LeftCtrl));
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
    }

    [Fact]
    public async Task WhileHeld_KeepsRunningWhileOtherSideModifierStillHeld()
    {
        AddMacro("Ctrl+F1", TriggerMode.WhileHeld, new KeyTapStep(Key.A), new DelayStep(100));
        _host.HandleInput(Ev.Down(Key.LeftCtrl));
        _host.HandleInput(Ev.Down(Key.RightCtrl));
        _host.HandleInput(Ev.Down(Key.F1));
        await Wait.Until(() => _host.RunningMacroIds.Count == 1);
        _host.HandleInput(Ev.Up(Key.LeftCtrl));
        await Wait.Settle();
        Assert.Single(_host.RunningMacroIds);
        _host.StopAll();
    }

    [Fact]
    public async Task WhileHeld_StopsOnReleaseEvenAfterProfileSwitch()
    {
        AddMacro("F1", TriggerMode.WhileHeld, new KeyTapStep(Key.A), new DelayStep(100));
        var other = new Profile { Name = "Other" };
        _host.SetProfiles([_profile, other]);
        _host.HandleInput(Ev.Down(Key.F1));
        await Wait.Until(() => _host.RunningMacroIds.Count == 1);
        _host.SetActiveProfile(other.Id);
        _host.HandleInput(Ev.Up(Key.F1));
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
    }

    [Fact]
    public async Task SetProfiles_StopsMacrosThatWereDisabledOrRemoved()
    {
        var a = AddMacro("F1", TriggerMode.ToggleLoop, new KeyTapStep(Key.A), new DelayStep(100));
        AddMacro("F2", TriggerMode.ToggleLoop, new KeyTapStep(Key.B), new DelayStep(100));
        Press(Key.F1);
        Press(Key.F2);
        await Wait.Until(() => _host.RunningMacroIds.Count == 2);

        a.Enabled = false;
        _host.SetProfiles([_profile]);
        await Wait.Until(() => _host.RunningMacroIds.Count == 1);

        _host.SetProfiles([]);
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
    }

    [Fact]
    public async Task SuspendTriggers_BlocksTriggersButNotPanic()
    {
        AddMacro("F1", TriggerMode.ToggleLoop, new KeyTapStep(Key.A), new DelayStep(100));
        Press(Key.F1);
        await Wait.Until(() => _host.RunningMacroIds.Count == 1);

        _host.SuspendTriggers = true;
        AddMacro("F2", TriggerMode.Once, new KeyTapStep(Key.B));
        Press(Key.F2);
        Press(Key.LeftCtrl, Key.LeftShift, Key.F12);
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
        Assert.Equal(0, _sink.Count("down B"));
    }

    [Fact]
    public async Task InfiniteLoopWithoutDelay_IsThrottled()
    {
        AddMacro("F1", TriggerMode.ToggleLoop, new KeyTapStep(Key.A));
        Press(Key.F1);
        await Wait.Until(() => _sink.Count("down A") == 1);
        await Wait.Settle();
        Assert.Equal(1, _sink.Count("down A"));
        Advance(MacroRunner.LoopGuardMs);
        await Wait.Until(() => _sink.Count("down A") == 2);
        _host.StopAll();
    }

    [Fact]
    public async Task PanicKey_StopsAllAndReleasesHeldKeysAndButtons()
    {
        AddMacro("F1", TriggerMode.ToggleLoop,
            new KeyDownStep(Key.LeftShift), new MouseDownStep(MouseButton.Left, 5, 5), new DelayStep(10_000));
        AddMacro("F2", TriggerMode.ToggleLoop, new KeyTapStep(Key.B), new DelayStep(100));
        Press(Key.F1);
        Press(Key.F2);
        await Wait.Until(() => _host.RunningMacroIds.Count == 2 && _sink.Log.Contains("mdown Left 5,5"));

        _host.HandleInput(Ev.Down(Key.LeftCtrl));
        _host.HandleInput(Ev.Down(Key.LeftShift));
        _host.HandleInput(Ev.Down(Key.F12));
        await Wait.Until(() => _host.RunningMacroIds.Count == 0);
        Assert.Contains("up LeftShift", _sink.Log);
        Assert.Contains("mup Left 5,5", _sink.Log);
    }

    [Fact]
    public async Task FinishedMacro_ReleasesKeysItLeftDown()
    {
        AddMacro("F1", TriggerMode.Once, new KeyDownStep(Key.W));
        Press(Key.F1);
        await Wait.Until(() => _host.RunningMacroIds.Count == 0 && _sink.Log.Count == 2);
        Assert.Equal(["down W", "up W"], _sink.Log);
    }

    [Fact]
    public async Task MouseAndShellSteps_AreExecuted()
    {
        AddMacro("F1", TriggerMode.Once,
            new MouseClickStep(MouseButton.Right, 10, 20),
            new MouseMoveStep(1, 2),
            new LaunchAppStep("notepad.exe", "a.txt"),
            new OpenUrlStep("https://example.com"),
            new RunCommandStep("echo hi"));
        Press(Key.F1);
        await Wait.Until(() => _shell.Calls.Count == 3);
        Assert.Equal(["mdown Right 10,20", "mup Right 10,20", "move 1,2"], _sink.Log);
        Assert.Equal(["launch notepad.exe a.txt", "url https://example.com", "cmd echo hi"], _shell.Calls);
    }

    [Fact]
    public async Task FailingStep_StopsRunAndReportsError()
    {
        var shell = new ThrowingShell();
        using var host = new MacroHost(_sink, shell, _time);
        var profile = new Profile
        {
            Macros = [new Macro { Name = "bad", Trigger = KeyChord.Parse("F1"), Steps = [new RunCommandStep("x"), new KeyTapStep(Key.A)] }],
        };
        host.SetProfiles([profile]);
        host.SetActiveProfile(profile.Id);
        string? error = null;
        host.MacroFailed += (_, message) => error = message;

        host.HandleInput(Ev.Down(Key.F1));
        await Wait.Until(() => error is not null && host.RunningMacroIds.Count == 0);
        Assert.Contains("boom", error);
        Assert.Empty(_sink.Log);
    }

    [Fact]
    public async Task RunningChanged_IsRaised()
    {
        var events = new List<(Guid, bool)>();
        _host.RunningChanged += (id, running) => { lock (events) events.Add((id, running)); };
        var m = AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.A));
        Press(Key.F1);
        await Wait.Until(() => { lock (events) return events.Count == 2; });
        Assert.Equal([(m.Id, true), (m.Id, false)], events);
    }

    [Fact]
    public async Task Recording_DisablesTriggersAndReturnsSteps()
    {
        AddMacro("F1", TriggerMode.Once, new KeyTapStep(Key.Z));
        IReadOnlyList<Step>? recorded = null;
        _host.RecordingFinished += steps => recorded = steps;

        _host.StartRecording();
        Assert.True(_host.IsRecording);
        Press(Key.F1);
        _host.HandleInput(Ev.Down(Key.Escape));
        Advance(1000);
        await Wait.Until(() => recorded is not null);

        Assert.False(_host.IsRecording);
        Assert.Equal([new KeyTapStep(Key.F1)], recorded);
        await Wait.Settle();
        Assert.Empty(_sink.Log);
    }

    [Fact]
    public void ForegroundChange_SwitchesProfile()
    {
        var game = new Profile { Name = "Game", ProcessNames = ["game.exe"] };
        var fallback = new Profile { Name = "Default", IsDefault = true };
        _host.SetProfiles([_profile, game, fallback]);
        Guid? changed = null;
        _host.ActiveProfileChanged += p => changed = p?.Id;

        _host.OnForegroundChanged("GAME.exe");
        Assert.Equal(game.Id, _host.ActiveProfile?.Id);
        Assert.Equal(game.Id, changed);

        _host.OnForegroundChanged("chrome.exe");
        Assert.Equal(fallback.Id, _host.ActiveProfile?.Id);
    }

    [Fact]
    public void ForegroundChange_IgnoredWhenAutoSwitchOff()
    {
        var game = new Profile { Name = "Game", ProcessNames = ["game.exe"] };
        _host.SetProfiles([_profile, game]);
        _host.Settings = new AppSettings { AutoSwitchProfiles = false };
        _host.OnForegroundChanged("game.exe");
        Assert.Equal(_profile.Id, _host.ActiveProfile?.Id);
    }

    private sealed class ThrowingShell : IShell
    {
        public void LaunchApp(string path, string arguments) => throw new InvalidOperationException("boom");
        public void OpenUrl(string url) => throw new InvalidOperationException("boom");
        public void RunCommand(string command) => throw new InvalidOperationException("boom");
    }
}
