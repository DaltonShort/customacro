using System.Windows.Input;
using CustoMacro.Core.Input;
using CoreKey = CustoMacro.Core.Input.Key;
using WpfKey = System.Windows.Input.Key;

namespace CustoMacro.App.Controls;

internal static class KeyCapture
{
    public static CoreKey FromEvent(KeyEventArgs e)
    {
        var key = e.Key switch
        {
            WpfKey.System => e.SystemKey,
            WpfKey.ImeProcessed => e.ImeProcessedKey,
            _ => e.Key,
        };
        return (CoreKey)KeyInterop.VirtualKeyFromKey(key);
    }

    public static Modifiers HeldModifiers()
    {
        var m = Modifiers.None;
        var wpf = Keyboard.Modifiers;
        if (wpf.HasFlag(ModifierKeys.Control)) m |= Modifiers.Ctrl;
        if (wpf.HasFlag(ModifierKeys.Shift)) m |= Modifiers.Shift;
        if (wpf.HasFlag(ModifierKeys.Alt)) m |= Modifiers.Alt;
        if (wpf.HasFlag(ModifierKeys.Windows)) m |= Modifiers.Win;
        return m;
    }

    /// <summary>While a capture box has focus, key presses must not fire macros.</summary>
    public static void SuppressTriggers(bool suppress) =>
        App.Current.InputInterceptor = suppress ? e => e.Kind == Core.Engine.InputKind.KeyDown : null;
}
