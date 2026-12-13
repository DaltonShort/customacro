namespace CustoMacro.Core.Input;

/// <summary>A hotkey: zero or more modifiers plus one non-modifier key, e.g. <c>Ctrl+Shift+F1</c>.</summary>
public readonly record struct KeyChord
{
    public KeyChord(Modifiers modifiers, Key key)
    {
        if (key == Key.None || KeyInfo.IsModifier(key))
            throw new ArgumentException($"Chord key must be a non-modifier key, got {key}.", nameof(key));
        Modifiers = modifiers;
        Key = key;
    }

    public Modifiers Modifiers { get; }
    public Key Key { get; }

    public static KeyChord Parse(string text) =>
        TryParse(text, out var chord) ? chord : throw new FormatException($"Invalid hotkey '{text}'.");

    public static bool TryParse(string? text, out KeyChord chord)
    {
        chord = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = Modifiers.None;
        for (var i = 0; i < parts.Length - 1; i++)
        {
            var modifier = ParseModifier(parts[i]);
            if (modifier == Modifiers.None) return false;
            modifiers |= modifier;
        }

        if (!KeyInfo.TryParse(parts[^1], out var key) || KeyInfo.IsModifier(key)) return false;
        chord = new KeyChord(modifiers, key);
        return true;
    }

    private static Modifiers ParseModifier(string token) => token.ToLowerInvariant() switch
    {
        "ctrl" or "control" => Modifiers.Ctrl,
        "shift" => Modifiers.Shift,
        "alt" => Modifiers.Alt,
        "win" or "windows" => Modifiers.Win,
        _ => Modifiers.None,
    };

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(Modifiers.Ctrl)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(Modifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(Modifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(Modifiers.Win)) parts.Add("Win");
        parts.Add(KeyInfo.GetName(Key));
        return string.Join('+', parts);
    }
}
