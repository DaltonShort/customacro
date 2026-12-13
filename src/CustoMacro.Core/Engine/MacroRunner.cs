using CustoMacro.Core.Input;
using CustoMacro.Core.Model;

namespace CustoMacro.Core.Engine;

/// <summary>Plays macro steps. Runs synchronously until the first wait, then continues on the timer thread.</summary>
public sealed class MacroRunner(IInputSink sink, IShell shell, TimeProvider time)
{
    /// <summary>Minimum pause between iterations of an endless loop that has no delay of its own.</summary>
    public const int LoopGuardMs = 10;

    /// <param name="iterations">Number of runs, or null to loop until cancelled.</param>
    /// <param name="releaseFirst">Physically held keys (e.g. trigger modifiers) to release before playing.</param>
    public async Task RunAsync(IReadOnlyList<Step> steps, int? iterations, IEnumerable<Key> releaseFirst, CancellationToken ct)
    {
        var heldKeys = new List<Key>();
        var heldButtons = new Dictionary<MouseButton, (int X, int Y)>();
        try
        {
            foreach (var key in releaseFirst) sink.KeyUp(key);

            for (var i = 0; iterations is null || i < iterations; i++)
            {
                var waited = false;
                foreach (var step in steps)
                {
                    ct.ThrowIfCancellationRequested();
                    waited |= await ExecuteAsync(step, heldKeys, heldButtons, ct).ConfigureAwait(false);
                }

                if (iterations is null && !waited)
                    await Task.Delay(TimeSpan.FromMilliseconds(LoopGuardMs), time, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            foreach (var key in heldKeys) sink.KeyUp(key);
            foreach (var (button, pos) in heldButtons) sink.MouseUp(button, pos.X, pos.Y);
        }
    }

    /// <returns>True if the step waited for time to pass.</returns>
    private async Task<bool> ExecuteAsync(Step step, List<Key> heldKeys, Dictionary<MouseButton, (int, int)> heldButtons, CancellationToken ct)
    {
        switch (step)
        {
            case KeyTapStep s:
                sink.KeyDown(s.Key);
                sink.KeyUp(s.Key);
                break;
            case KeyDownStep s:
                sink.KeyDown(s.Key);
                if (!heldKeys.Contains(s.Key)) heldKeys.Add(s.Key);
                break;
            case KeyUpStep s:
                sink.KeyUp(s.Key);
                heldKeys.Remove(s.Key);
                break;
            case TypeTextStep s:
                sink.TypeText(s.Text);
                break;
            case DelayStep s:
                if (s.Milliseconds <= 0) return false;
                await Task.Delay(TimeSpan.FromMilliseconds(s.Milliseconds), time, ct).ConfigureAwait(false);
                return true;
            case MouseClickStep s:
                sink.MouseDown(s.Button, s.X, s.Y);
                sink.MouseUp(s.Button, s.X, s.Y);
                break;
            case MouseMoveStep s:
                sink.MouseMove(s.X, s.Y);
                break;
            case MouseDownStep s:
                sink.MouseDown(s.Button, s.X, s.Y);
                heldButtons[s.Button] = (s.X, s.Y);
                break;
            case MouseUpStep s:
                sink.MouseUp(s.Button, s.X, s.Y);
                heldButtons.Remove(s.Button);
                break;
            case LaunchAppStep s:
                shell.LaunchApp(s.Path, s.Arguments);
                break;
            case OpenUrlStep s:
                shell.OpenUrl(s.Url);
                break;
            case RunCommandStep s:
                shell.RunCommand(s.Command);
                break;
            default:
                throw new NotSupportedException($"Unknown step type {step.GetType().Name}.");
        }

        return false;
    }
}
