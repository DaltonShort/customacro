using CustoMacro.Core.Model;

namespace CustoMacro.Core.Engine;

public static class ProfileSwitcher
{
    /// <summary>Picks the profile for a focused process: a profile listing it, else the default profile, else <paramref name="current"/>.</summary>
    public static Profile? Resolve(IEnumerable<Profile> profiles, string processName, Profile? current, IEnumerable<string>? ignored = null)
    {
        var name = Normalize(processName);
        if (ignored?.Any(i => Normalize(i) == name) == true) return current;

        var list = profiles as IReadOnlyCollection<Profile> ?? profiles.ToList();
        return list.FirstOrDefault(p => p.ProcessNames.Any(n => Normalize(n) == name))
            ?? list.FirstOrDefault(p => p.IsDefault)
            ?? current;
    }

    private static string Normalize(string processName)
    {
        var name = processName.Trim().ToLowerInvariant();
        return name.EndsWith(".exe", StringComparison.Ordinal) ? name[..^4] : name;
    }
}
