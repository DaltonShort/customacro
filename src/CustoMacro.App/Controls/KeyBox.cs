using System.Windows.Controls;
using System.Windows.Input;
using CustoMacro.Core.Input;
using CoreKey = CustoMacro.Core.Input.Key;

namespace CustoMacro.App.Controls;

/// <summary>Captures a single key (modifiers included) when the user presses it.</summary>
public sealed class KeyBox : TextBox
{
    private CoreKey _key = CoreKey.None;

    public KeyBox()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        Cursor = Cursors.Hand;
        ToolTip = "Click, then press a key";
        UpdateText();
    }

    public CoreKey Key
    {
        get => _key;
        set
        {
            _key = value;
            UpdateText();
        }
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        KeyCapture.SuppressTriggers(true);
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        KeyCapture.SuppressTriggers(false);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        var key = KeyCapture.FromEvent(e);
        if (key != CoreKey.None) Key = key;
    }

    private void UpdateText() => Text = _key == CoreKey.None ? "(press a key)" : KeyInfo.GetName(_key);
}
