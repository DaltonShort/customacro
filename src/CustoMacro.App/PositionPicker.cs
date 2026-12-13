using System.Windows;
using CustoMacro.Core.Engine;
using CoreKey = CustoMacro.Core.Input.Key;

namespace CustoMacro.App;

/// <summary>Waits for the next physical mouse click anywhere on screen and returns its position.</summary>
internal static class PositionPicker
{
    public static async Task<(int X, int Y)?> PickAsync()
    {
        var app = App.Current;
        var result = new TaskCompletionSource<(int X, int Y)?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var overlay = new OverlayWindow("Click the spot to use — Esc to cancel");

        await Task.Delay(250);
        app.Host.SuspendTriggers = true;
        app.InputObserver = e =>
        {
            if (e.IsInjected) return;
            if (e.Kind == InputKind.MouseDown) result.TrySetResult((e.X, e.Y));
            else if (e.Kind == InputKind.KeyDown && e.Key == CoreKey.Escape) result.TrySetResult(null);
        };
        overlay.Show();
        try
        {
            return await result.Task;
        }
        finally
        {
            app.InputObserver = null;
            app.Host.SuspendTriggers = false;
            overlay.Close();
            await Task.Delay(150);
        }
    }
}
