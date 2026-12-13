using CustoMacro.Core.Input;
using CustoMacro.Core.Model;

namespace CustoMacro.Core.Engine;

/// <summary>
/// Records physical key and mouse-button input into steps. Holding the stop chord for the configured time ends
/// the recording; inputs still held at that moment (the stop chord itself) are left out.
/// </summary>
public sealed class Recorder(TimeProvider time, AppSettings settings)
{
    private const int ClickTolerancePx = 3;

    private readonly object _gate = new();
    private readonly KeyboardState _keys = new();
    private readonly HashSet<MouseButton> _buttons = [];
    private readonly List<InputEvent> _raw = [];
    private ITimer? _stopTimer;
    private int _generation;

    public event Action<IReadOnlyList<Step>>? Completed;

    public bool IsRecording { get; private set; }

    public void Start()
    {
        lock (_gate)
        {
            ResetLocked();
            IsRecording = true;
        }
    }

    public void Cancel()
    {
        lock (_gate)
        {
            ResetLocked();
            IsRecording = false;
        }
    }

    public void HandleInput(InputEvent e)
    {
        lock (_gate)
        {
            if (!IsRecording || e.IsInjected) return;

            switch (e.Kind)
            {
                case InputKind.KeyDown:
                    if (!_keys.Press(e.Key)) return;
                    var stop = settings.RecordStopChord;
                    if (e.Key == stop.Key && _keys.HeldModifiers(except: e.Key) == stop.Modifiers)
                        StartStopTimerLocked();
                    break;
                case InputKind.KeyUp:
                    if (!_keys.Release(e.Key)) return;
                    if (e.Key == settings.RecordStopChord.Key) CancelStopTimerLocked();
                    break;
                case InputKind.MouseDown:
                    if (!_buttons.Add(e.Button)) return;
                    break;
                case InputKind.MouseUp:
                    if (!_buttons.Remove(e.Button)) return;
                    break;
            }

            _raw.Add(e);
        }
    }

    private void StartStopTimerLocked()
    {
        CancelStopTimerLocked();
        var generation = _generation;
        _stopTimer = time.CreateTimer(_ => OnStopHeld(generation), null,
            TimeSpan.FromMilliseconds(settings.RecordStopHoldMs), Timeout.InfiniteTimeSpan);
    }

    private void CancelStopTimerLocked()
    {
        _stopTimer?.Dispose();
        _stopTimer = null;
        _generation++;
    }

    private void OnStopHeld(int generation)
    {
        IReadOnlyList<Step> steps;
        lock (_gate)
        {
            if (!IsRecording || generation != _generation) return;
            IsRecording = false;
            steps = Compile(_raw, settings.DefaultRecordedDelayMs);
            ResetLocked();
        }

        Completed?.Invoke(steps);
    }

    private void ResetLocked()
    {
        CancelStopTimerLocked();
        _keys.Clear();
        _buttons.Clear();
        _raw.Clear();
    }

    /// <summary>Turns raw events into steps: adjacent press/release pairs collapse into taps/clicks,
    /// presses without a release are dropped, and a delay is placed between consecutive steps.</summary>
    public static List<Step> Compile(IReadOnlyList<InputEvent> raw, int delayMs)
    {
        var releaseOf = new Dictionary<int, int>();
        var open = new Dictionary<(bool IsKey, int Code), int>();
        for (var i = 0; i < raw.Count; i++)
        {
            var e = raw[i];
            var id = (e.Kind is InputKind.KeyDown or InputKind.KeyUp, e.Kind is InputKind.KeyDown or InputKind.KeyUp ? (int)e.Key : (int)e.Button);
            if (e.Kind is InputKind.KeyDown or InputKind.MouseDown) open[id] = i;
            else if (open.Remove(id, out var downIndex)) releaseOf[downIndex] = i;
        }

        var steps = new List<Step>();
        for (var i = 0; i < raw.Count; i++)
        {
            var e = raw[i];
            Step? step = null;
            switch (e.Kind)
            {
                case InputKind.KeyDown when releaseOf.TryGetValue(i, out var up):
                    if (up == i + 1)
                    {
                        step = new KeyTapStep(e.Key);
                        i++;
                    }
                    else step = new KeyDownStep(e.Key);
                    break;
                case InputKind.KeyUp:
                    step = new KeyUpStep(e.Key);
                    break;
                case InputKind.MouseDown when releaseOf.TryGetValue(i, out var up):
                    var release = raw[up];
                    if (up == i + 1 && Math.Abs(release.X - e.X) <= ClickTolerancePx && Math.Abs(release.Y - e.Y) <= ClickTolerancePx)
                    {
                        step = new MouseClickStep(e.Button, e.X, e.Y);
                        i++;
                    }
                    else step = new MouseDownStep(e.Button, e.X, e.Y);
                    break;
                case InputKind.MouseUp:
                    step = new MouseUpStep(e.Button, e.X, e.Y);
                    break;
            }

            if (step is null) continue;
            if (steps.Count > 0) steps.Add(new DelayStep(delayMs));
            steps.Add(step);
        }

        return steps;
    }
}
