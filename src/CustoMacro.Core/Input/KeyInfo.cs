namespace CustoMacro.Core.Input;

public static class KeyInfo
{
    private static readonly Dictionary<string, Key> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Esc"] = Key.Escape,
        ["Return"] = Key.Enter,
        ["Del"] = Key.Delete,
        ["Ins"] = Key.Insert,
        ["PgUp"] = Key.PageUp,
        ["PgDn"] = Key.PageDown,
        ["Back"] = Key.Backspace,
        ["Menu"] = Key.Apps,
        ["Ctrl"] = Key.Control,
        ["LCtrl"] = Key.LeftCtrl,
        ["RCtrl"] = Key.RightCtrl,
        ["LShift"] = Key.LeftShift,
        ["RShift"] = Key.RightShift,
        ["LAlt"] = Key.LeftAlt,
        ["RAlt"] = Key.RightAlt,
        ["Win"] = Key.LeftWin,
        ["LWin"] = Key.LeftWin,
        ["RWin"] = Key.RightWin,
    };

    public static Modifiers ModifierOf(Key key) => key switch
    {
        Key.Control or Key.LeftCtrl or Key.RightCtrl => Modifiers.Ctrl,
        Key.Shift or Key.LeftShift or Key.RightShift => Modifiers.Shift,
        Key.Alt or Key.LeftAlt or Key.RightAlt => Modifiers.Alt,
        Key.LeftWin or Key.RightWin => Modifiers.Win,
        _ => Modifiers.None,
    };

    public static bool IsModifier(Key key) => ModifierOf(key) != Modifiers.None;

    /// <summary>Keys that need the extended-key flag when sent as scan codes.</summary>
    public static bool IsExtended(Key key) => key is
        Key.RightCtrl or Key.RightAlt or Key.Insert or Key.Delete or Key.Home or Key.End or
        Key.PageUp or Key.PageDown or Key.Left or Key.Up or Key.Right or Key.Down or
        Key.NumLock or Key.Divide or Key.PrintScreen or Key.LeftWin or Key.RightWin or Key.Apps;

    public static string GetName(Key key) => key switch
    {
        Key.Escape => "Esc",
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        _ when !Enum.IsDefined(key) => $"VK_{(int)key:X2}",
        _ => key.ToString(),
    };

    public static bool TryParse(string? text, out Key key)
    {
        key = Key.None;
        if (string.IsNullOrWhiteSpace(text)) return false;
        text = text.Trim();

        if (text.Length == 1 && text[0] is >= '0' and <= '9')
        {
            key = (Key)((int)Key.D0 + (text[0] - '0'));
            return true;
        }

        if (Aliases.TryGetValue(text, out key)) return true;

        if (text.StartsWith("VK_", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(text.AsSpan(3), System.Globalization.NumberStyles.HexNumber, null, out var vk) &&
            vk is > 0 and < 0xFF)
        {
            key = (Key)vk;
            return true;
        }

        if (!char.IsDigit(text[0]) && Enum.TryParse(text, ignoreCase: true, out key) && Enum.IsDefined(key) && key != Key.None)
            return true;

        key = Key.None;
        return false;
    }

    public static Key Parse(string text) =>
        TryParse(text, out var key) ? key : throw new FormatException($"Unknown key '{text}'.");
}
