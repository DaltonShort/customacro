using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CustoMacro.Core.Input;
using Key = CustoMacro.Core.Input.Key;

namespace CustoMacro.App.Controls;

/// <summary>Captures a hotkey combo (modifiers + key) when the user presses it.</summary>
public sealed class HotkeyBox : TextBox
{
    private KeyChord? _chord;

    public HotkeyBox()
    {
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        Cursor = Cursors.Hand;
        ToolTip = "Click, then press the key combo";
        UpdateText();
    }

    public event EventHandler? ChordChanged;

    public KeyChord? Chord
    {
        get => _chord;
        set
        {
            _chord = value;
            UpdateText();
        }
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        KeyCapture.SuppressTriggers(true);
        Text = "Press a key combo…";
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        KeyCapture.SuppressTriggers(false);
        UpdateText();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        var key = KeyCapture.FromEvent(e);
        var modifiers = KeyCapture.HeldModifiers();
        if (key == Key.None || KeyInfo.IsModifier(key))
        {
            Text = modifiers == Modifiers.None ? "Press a key combo…" : $"{modifiers.ToString().Replace(", ", "+")}+…";
            return;
        }

        Chord = new KeyChord(modifiers, key);
        ChordChanged?.Invoke(this, EventArgs.Empty);
        MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
    }

    private void UpdateText() => Text = _chord?.ToString() ?? "(none)";
}
