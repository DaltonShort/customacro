using CustoMacro.Core.Input;

namespace CustoMacro.Core.Engine;

/// <summary>Tracks which physical keys are held, in press order.</summary>
internal sealed class KeyboardState
{
    private readonly List<Key> _held = [];

    public IReadOnlyList<Key> Held => _held;

    public bool IsHeld(Key key) => _held.Contains(key);

    /// <returns>False if the key was already held (OS auto-repeat).</returns>
    public bool Press(Key key)
    {
        if (_held.Contains(key)) return false;
        _held.Add(key);
        return true;
    }

    /// <returns>False if the key was not known to be held.</returns>
    public bool Release(Key key) => _held.Remove(key);

    public Modifiers HeldModifiers(Key except = Key.None) =>
        _held.Where(k => k != except).Aggregate(Modifiers.None, (m, k) => m | KeyInfo.ModifierOf(k));

    public IEnumerable<Key> HeldModifierKeys => _held.Where(KeyInfo.IsModifier);

    public void Clear() => _held.Clear();
}
