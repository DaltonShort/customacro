using CustoMacro.Core.Input;
using CustoMacro.Core.Model;

namespace CustoMacro.Core.Engine;

/// <summary>
/// The app's entry point into Core: receives input events and focus changes, fires macro triggers,
/// handles the panic key, and owns recording. Thread-safe; events may be raised on any thread.
/// </summary>
public sealed class MacroHost : IDisposable
{
    private readonly object _gate = new();
    private readonly MacroRunner _runner;
    private readonly TimeProvider _time;
    private readonly KeyboardState _keys = new();
    private readonly Dictionary<Guid, CancellationTokenSource> _running = [];
    private readonly Dictionary<Guid, (int Count, long Last)> _taps = [];
    private IReadOnlyList<Profile> _profiles = [];
    private Guid? _activeProfileId;
    private Recorder? _recorder;

    public MacroHost(IInputSink sink, IShell shell, TimeProvider time)
    {
        _time = time;
        _runner = new MacroRunner(sink, shell, time);
    }

    public event Action<Guid, bool>? RunningChanged;
    public event Action<Macro, string>? MacroFailed;
    public event Action<Profile?>? ActiveProfileChanged;
    public event Action<IReadOnlyList<Step>>? RecordingFinished;

    public AppSettings Settings { get; set; } = new();

    /// <summary>Process names whose focus never changes the active profile (e.g. CustoMacro itself).</summary>
    public IReadOnlyCollection<string> IgnoredProcessNames { get; set; } = [];

    public IReadOnlyList<Profile> Profiles => _profiles;

    public Profile? ActiveProfile => _profiles.FirstOrDefault(p => p.Id == _activeProfileId);

    public bool IsRecording => _recorder?.IsRecording == true;

    public IReadOnlyCollection<Guid> RunningMacroIds
    {
        get { lock (_gate) return [.. _running.Keys]; }
    }

    public void SetProfiles(IEnumerable<Profile> profiles) => _profiles = [.. profiles];

    public void SetActiveProfile(Guid? id)
    {
        if (_activeProfileId == id) return;
        _activeProfileId = id;
        ActiveProfileChanged?.Invoke(ActiveProfile);
    }

    public void OnForegroundChanged(string processName)
    {
        if (!Settings.AutoSwitchProfiles) return;
        var next = ProfileSwitcher.Resolve(_profiles, processName, ActiveProfile, IgnoredProcessNames);
        SetActiveProfile(next?.Id);
    }

    public void HandleInput(InputEvent e)
    {
        if (e.IsInjected) return;

        var recorder = _recorder;
        if (recorder?.IsRecording == true)
        {
            recorder.HandleInput(e);
            return;
        }

        if (e.Kind == InputKind.KeyDown) OnKeyDown(e.Key);
        else if (e.Kind == InputKind.KeyUp) OnKeyUp(e.Key);
    }

    public void StartRecording()
    {
        StopAll();
        var recorder = new Recorder(_time, Settings);
        recorder.Completed += steps =>
        {
            if (ReferenceEquals(_recorder, recorder)) _recorder = null;
            RecordingFinished?.Invoke(steps);
        };
        _recorder = recorder;
        recorder.Start();
    }

    public void CancelRecording()
    {
        _recorder?.Cancel();
        _recorder = null;
    }

    public void StopAll()
    {
        List<CancellationTokenSource> toCancel;
        lock (_gate) toCancel = [.. _running.Values];
        foreach (var cts in toCancel) TryCancel(cts);
    }

    public void Dispose()
    {
        CancelRecording();
        StopAll();
    }

    private void OnKeyDown(Key key)
    {
        Modifiers modifiers;
        Key[] heldModifierKeys;
        lock (_gate)
        {
            if (!_keys.Press(key) || KeyInfo.IsModifier(key)) return;
            modifiers = _keys.HeldModifiers(except: key);
            heldModifierKeys = [.. _keys.HeldModifierKeys];
        }

        var chord = new KeyChord(modifiers, key);
        if (chord == Settings.PanicKey)
        {
            StopAll();
            return;
        }

        var profile = ActiveProfile;
        if (!Settings.MacrosEnabled || profile is null) return;

        foreach (var macro in profile.Macros.ToArray())
        {
            if (macro.Enabled && macro.Trigger == chord) OnTriggered(macro, heldModifierKeys);
        }
    }

    private void OnKeyUp(Key key)
    {
        lock (_gate) _keys.Release(key);

        var profile = ActiveProfile;
        if (profile is null) return;
        foreach (var macro in profile.Macros.ToArray())
        {
            if (macro.Mode == TriggerMode.WhileHeld && macro.Trigger?.Key == key) Stop(macro.Id);
        }
    }

    private void OnTriggered(Macro macro, Key[] heldModifierKeys)
    {
        switch (macro.Mode)
        {
            case TriggerMode.Once:
                if (RegisterTap(macro)) Start(macro, 1, heldModifierKeys);
                break;
            case TriggerMode.RepeatN:
                Start(macro, macro.RepeatCount, heldModifierKeys);
                break;
            case TriggerMode.ToggleLoop:
                if (!Stop(macro.Id)) Start(macro, null, heldModifierKeys);
                break;
            case TriggerMode.WhileHeld:
                Start(macro, null, heldModifierKeys);
                break;
        }
    }

    /// <returns>True when the macro's tap count has been reached within the tap window.</returns>
    private bool RegisterTap(Macro macro)
    {
        var now = _time.GetTimestamp();
        lock (_gate)
        {
            var count = 1;
            if (_taps.TryGetValue(macro.Id, out var tap) &&
                _time.GetElapsedTime(tap.Last, now).TotalMilliseconds <= Settings.TapWindowMs)
            {
                count = tap.Count + 1;
            }

            if (count >= macro.TapCount)
            {
                _taps.Remove(macro.Id);
                return true;
            }

            _taps[macro.Id] = (count, now);
            return false;
        }
    }

    private void Start(Macro macro, int? iterations, Key[] releaseFirst)
    {
        var cts = new CancellationTokenSource();
        lock (_gate)
        {
            if (_running.ContainsKey(macro.Id))
            {
                cts.Dispose();
                return;
            }

            _running[macro.Id] = cts;
        }

        RunningChanged?.Invoke(macro.Id, true);
        _ = RunAsync(macro, [.. macro.Steps], iterations, releaseFirst, cts);
    }

    private async Task RunAsync(Macro macro, Step[] steps, int? iterations, Key[] releaseFirst, CancellationTokenSource cts)
    {
        try
        {
            await _runner.RunAsync(steps, iterations, releaseFirst, cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            MacroFailed?.Invoke(macro, ex.Message);
        }
        finally
        {
            lock (_gate)
            {
                if (_running.TryGetValue(macro.Id, out var current) && current == cts) _running.Remove(macro.Id);
            }

            cts.Dispose();
            RunningChanged?.Invoke(macro.Id, false);
        }
    }

    private bool Stop(Guid macroId)
    {
        CancellationTokenSource? cts;
        lock (_gate)
        {
            if (!_running.TryGetValue(macroId, out cts)) return false;
        }

        TryCancel(cts);
        return true;
    }

    private static void TryCancel(CancellationTokenSource cts)
    {
        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
