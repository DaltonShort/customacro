namespace CustoMacro.Core.Model;

public sealed class Profile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New profile";

    /// <summary>Used when the focused app matches no other profile.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Executable names (e.g. <c>eso64.exe</c>) that auto-activate this profile.</summary>
    public List<string> ProcessNames { get; set; } = [];

    public List<Macro> Macros { get; set; } = [];

    public Profile Duplicate(string name) => new()
    {
        Name = name,
        ProcessNames = [.. ProcessNames],
        Macros = Macros.Select(m => m.Duplicate()).ToList(),
    };
}
