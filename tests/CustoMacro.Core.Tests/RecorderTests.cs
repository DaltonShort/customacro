using CustoMacro.Core.Engine;
using CustoMacro.Core.Input;
using CustoMacro.Core.Model;
using Microsoft.Extensions.Time.Testing;

namespace CustoMacro.Core.Tests;

public class RecorderTests
{
    private readonly FakeTimeProvider _time = new();
    private IReadOnlyList<Step>? _result;

    private Recorder Start(AppSettings? settings = null)
    {
        var recorder = new Recorder(_time, settings ?? new AppSettings());
        recorder.Completed += steps => _result = steps;
        recorder.Start();
        return recorder;
    }

    private void HoldEscToStop(Recorder r)
    {
        r.HandleInput(Ev.Down(Key.Escape));
        _time.Advance(TimeSpan.FromMilliseconds(1000));
    }

    private static void Tap(Recorder r, Key key)
    {
        r.HandleInput(Ev.Down(key));
        r.HandleInput(Ev.Up(key));
    }

    [Fact]
    public async Task ClicksAndKeys_BecomeStepsWithDefaultDelays()
    {
        var r = Start();
        r.HandleInput(Ev.MDown(MouseButton.Left, 10, 20));
        r.HandleInput(Ev.MUp(MouseButton.Left, 10, 20));
        Tap(r, Key.A);
        HoldEscToStop(r);
        await Wait.Until(() => _result is not null);

        Assert.Equal<Step>([new MouseClickStep(MouseButton.Left, 10, 20), new DelayStep(500), new KeyTapStep(Key.A)], _result!);
    }

    [Fact]
    public async Task DefaultDelay_ComesFromSettings()
    {
        var r = Start(new AppSettings { DefaultRecordedDelayMs = 250 });
        Tap(r, Key.A);
        Tap(r, Key.B);
        HoldEscToStop(r);
        await Wait.Until(() => _result is not null);
        Assert.Equal<Step>([new KeyTapStep(Key.A), new DelayStep(250), new KeyTapStep(Key.B)], _result!);
    }

    [Fact]
    public async Task HeldModifier_BecomesDownAndUpSteps()
    {
        var r = Start();
        r.HandleInput(Ev.Down(Key.LeftShift));
        Tap(r, Key.A);
        r.HandleInput(Ev.Up(Key.LeftShift));
        HoldEscToStop(r);
        await Wait.Until(() => _result is not null);
        Assert.Equal<Step>(
            [new KeyDownStep(Key.LeftShift), new DelayStep(500), new KeyTapStep(Key.A), new DelayStep(500), new KeyUpStep(Key.LeftShift)],
            _result!);
    }

    [Fact]
    public async Task Drag_BecomesMouseDownAndUp()
    {
        var r = Start();
        r.HandleInput(Ev.MDown(MouseButton.Left, 1, 1));
        r.HandleInput(Ev.MUp(MouseButton.Left, 50, 60));
        HoldEscToStop(r);
        await Wait.Until(() => _result is not null);
        Assert.Equal<Step>([new MouseDownStep(MouseButton.Left, 1, 1), new DelayStep(500), new MouseUpStep(MouseButton.Left, 50, 60)], _result!);
    }

    [Fact]
    public async Task ReleasesOfInputsPressedBeforeRecording_AreDropped()
    {
        var r = Start();
        r.HandleInput(Ev.MUp(MouseButton.Left, 300, 300));
        r.HandleInput(Ev.Up(Key.LeftCtrl));
        Tap(r, Key.A);
        HoldEscToStop(r);
        await Wait.Until(() => _result is not null);
        Assert.Equal<Step>([new KeyTapStep(Key.A)], _result!);
    }

    [Fact]
    public async Task ShortEscTap_IsRecorded_HoldStops()
    {
        var r = Start();
        r.HandleInput(Ev.Down(Key.Escape));
        _time.Advance(TimeSpan.FromMilliseconds(900));
        r.HandleInput(Ev.Up(Key.Escape));
        _time.Advance(TimeSpan.FromMilliseconds(500));
        await Wait.Settle();
        Assert.Null(_result);
        Assert.True(r.IsRecording);

        HoldEscToStop(r);
        await Wait.Until(() => _result is not null);
        Assert.False(r.IsRecording);
        Assert.Equal<Step>([new KeyTapStep(Key.Escape)], _result!);
    }

    [Fact]
    public async Task StopHold_DoesNotFireEarly()
    {
        var r = Start();
        r.HandleInput(Ev.Down(Key.Escape));
        r.HandleInput(Ev.Down(Key.Escape));
        _time.Advance(TimeSpan.FromMilliseconds(999));
        await Wait.Settle();
        Assert.Null(_result);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        await Wait.Until(() => _result is not null);
        Assert.Empty(_result!);
    }

    [Fact]
    public async Task CustomStopChord_StripsItsModifiers()
    {
        var r = Start(new AppSettings { RecordStopChord = KeyChord.Parse("Ctrl+F12"), RecordStopHoldMs = 500 });
        Tap(r, Key.A);
        r.HandleInput(Ev.Down(Key.LeftCtrl));
        r.HandleInput(Ev.Down(Key.F12));
        _time.Advance(TimeSpan.FromMilliseconds(500));
        await Wait.Until(() => _result is not null);
        Assert.Equal<Step>([new KeyTapStep(Key.A)], _result!);
    }

    [Fact]
    public async Task InjectedAndAutoRepeatEvents_AreIgnored()
    {
        var r = Start();
        r.HandleInput(Ev.Down(Key.B, injected: true));
        r.HandleInput(Ev.Up(Key.B, injected: true));
        r.HandleInput(Ev.Down(Key.A));
        r.HandleInput(Ev.Down(Key.A));
        r.HandleInput(Ev.Up(Key.A));
        HoldEscToStop(r);
        await Wait.Until(() => _result is not null);
        Assert.Equal<Step>([new KeyTapStep(Key.A)], _result!);
    }

    [Fact]
    public async Task Cancel_EndsWithoutCompleting()
    {
        var r = Start();
        Tap(r, Key.A);
        r.Cancel();
        HoldEscToStop(r);
        await Wait.Settle();
        Assert.False(r.IsRecording);
        Assert.Null(_result);
    }
}
