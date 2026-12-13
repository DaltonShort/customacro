using CustoMacro.Core.Input;
using CustoMacro.Core.Model;
using CustoMacro.Core.Storage;

namespace CustoMacro.Core.Tests;

public sealed class ProfileStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "customacro-tests-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void EmptyStore_LoadsNoProfilesAndDefaultSettings()
    {
        var store = new ProfileStore(_root);
        Assert.Empty(store.LoadProfiles());
        Assert.Equal(500, store.LoadSettings().DefaultRecordedDelayMs);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsProfiles()
    {
        var store = new ProfileStore(_root);
        var a = new Profile { Name = "A" };
        var b = new Profile { Name = "B / weird:name?" };
        store.SaveProfile(a);
        store.SaveProfile(b);

        var loaded = new ProfileStore(_root).LoadProfiles();
        Assert.Equal(["A", "B / weird:name?"], loaded.Select(p => p.Name).Order());
    }

    [Fact]
    public void Rename_DoesNotDuplicateFile()
    {
        var store = new ProfileStore(_root);
        var p = new Profile { Name = "Old" };
        store.SaveProfile(p);
        p.Name = "New";
        store.SaveProfile(p);
        Assert.Equal("New", Assert.Single(store.LoadProfiles()).Name);
    }

    [Fact]
    public void Delete_RemovesProfile()
    {
        var store = new ProfileStore(_root);
        var p = new Profile { Name = "Gone" };
        store.SaveProfile(p);
        store.DeleteProfile(p.Id);
        Assert.Empty(store.LoadProfiles());
    }

    [Fact]
    public void CorruptFile_IsSkippedAndReported()
    {
        var store = new ProfileStore(_root);
        store.SaveProfile(new Profile { Name = "Good" });
        File.WriteAllText(Path.Combine(store.ProfilesDirectory, "bad.json"), "{ not json");

        var loaded = store.LoadProfiles();
        Assert.Equal("Good", Assert.Single(loaded).Name);
        Assert.Single(store.LastLoadErrors);
    }

    [Fact]
    public void Settings_RoundTrip()
    {
        var store = new ProfileStore(_root);
        var s = new AppSettings { TapWindowMs = 250, PanicKey = KeyChord.Parse("Ctrl+Alt+P"), ActiveProfileId = Guid.NewGuid() };
        store.SaveSettings(s);
        var loaded = new ProfileStore(_root).LoadSettings();
        Assert.Equal(250, loaded.TapWindowMs);
        Assert.Equal(KeyChord.Parse("Ctrl+Alt+P"), loaded.PanicKey);
        Assert.Equal(s.ActiveProfileId, loaded.ActiveProfileId);
    }
}
