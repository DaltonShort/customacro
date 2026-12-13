using CustoMacro.Core.Model;

namespace CustoMacro.Core.Storage;

/// <summary>Stores each profile as <c>profiles/{id}.json</c> and settings as <c>settings.json</c> under a root folder.</summary>
public sealed class ProfileStore
{
    private readonly string _settingsPath;
    private readonly List<string> _lastLoadErrors = [];

    public ProfileStore(string? rootDirectory = null)
    {
        RootDirectory = rootDirectory ?? DefaultRoot;
        ProfilesDirectory = Path.Combine(RootDirectory, "profiles");
        _settingsPath = Path.Combine(RootDirectory, "settings.json");
        Directory.CreateDirectory(ProfilesDirectory);
    }

    public static string DefaultRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CustoMacro");

    public string RootDirectory { get; }
    public string ProfilesDirectory { get; }

    /// <summary>Files that failed to load during the last <see cref="LoadProfiles"/> call.</summary>
    public IReadOnlyList<string> LastLoadErrors => _lastLoadErrors;

    public List<Profile> LoadProfiles()
    {
        _lastLoadErrors.Clear();
        var profiles = new List<Profile>();
        foreach (var path in Directory.EnumerateFiles(ProfilesDirectory, "*.json").Order())
        {
            try
            {
                profiles.Add(JsonConfig.Deserialize<Profile>(File.ReadAllText(path)));
            }
            catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or UnauthorizedAccessException)
            {
                _lastLoadErrors.Add($"{Path.GetFileName(path)}: {ex.Message}");
            }
        }

        return profiles;
    }

    public void SaveProfile(Profile profile) => WriteAtomic(ProfilePath(profile.Id), JsonConfig.Serialize(profile));

    public void DeleteProfile(Guid id)
    {
        var path = ProfilePath(id);
        if (File.Exists(path)) File.Delete(path);
    }

    public AppSettings LoadSettings()
    {
        if (!File.Exists(_settingsPath)) return new AppSettings();
        try
        {
            return JsonConfig.Deserialize<AppSettings>(File.ReadAllText(_settingsPath));
        }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException)
        {
            return new AppSettings();
        }
    }

    public void SaveSettings(AppSettings settings) => WriteAtomic(_settingsPath, JsonConfig.Serialize(settings));

    private string ProfilePath(Guid id) => Path.Combine(ProfilesDirectory, $"{id:N}.json");

    private static void WriteAtomic(string path, string content)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, content);
        File.Move(temp, path, overwrite: true);
    }
}
