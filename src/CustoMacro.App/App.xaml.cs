using System.Diagnostics;
using System.Windows;
using CustoMacro.Core.Engine;
using CustoMacro.Core.Model;
using CustoMacro.Core.Storage;
using CustoMacro.Windows;

namespace CustoMacro.App;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private GlobalInputHook? _hook;
    private ForegroundWatcher? _foreground;

    public static new App Current => (App)Application.Current;

    public ProfileStore Store { get; private set; } = null!;
    public MacroHost Host { get; private set; } = null!;
    public List<Profile> Profiles { get; } = [];

    /// <summary>When set, sees each physical input event first; returning true keeps it from the macro host.</summary>
    public Func<InputEvent, bool>? InputInterceptor { get; set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new Mutex(true, @"Local\CustoMacro.SingleInstance", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("CustoMacro is already running.", "CustoMacro", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        Store = new ProfileStore();
        var settings = Store.LoadSettings();
        Profiles.AddRange(Store.LoadProfiles());
        if (Profiles.Count == 0)
        {
            var profile = new Profile { Name = "Default", IsDefault = true };
            Profiles.Add(profile);
            Store.SaveProfile(profile);
        }

        Host = new MacroHost(new SendInputSink(), new WindowsShell(), TimeProvider.System)
        {
            Settings = settings,
            IgnoredProcessNames = [Process.GetCurrentProcess().ProcessName],
        };
        Host.SetProfiles(Profiles);
        var active = Profiles.FirstOrDefault(p => p.Id == settings.ActiveProfileId)
            ?? Profiles.FirstOrDefault(p => p.IsDefault)
            ?? Profiles[0];
        Host.SetActiveProfile(active.Id);

        try
        {
            _hook = new GlobalInputHook();
            _hook.InputReceived += OnInput;
            _hook.Start();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not install keyboard/mouse hooks:\n{ex.Message}", "CustoMacro", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        _foreground = new ForegroundWatcher();
        _foreground.ForegroundChanged += Host.OnForegroundChanged;
        _foreground.Start();
        if (ForegroundWatcher.CurrentProcessName() is { } current) Host.OnForegroundChanged(current);

        MainWindow = new MainWindow();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _foreground?.Dispose();
        _hook?.Dispose();
        Host?.Dispose();
        if (Host is not null) Store.SaveSettings(Host.Settings);
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    public void SaveProfile(Profile profile)
    {
        Store.SaveProfile(profile);
        Host.SetProfiles(Profiles);
    }

    public void SaveSettings(AppSettings settings)
    {
        Host.Settings = settings;
        Store.SaveSettings(settings);
    }

    private void OnInput(InputEvent e)
    {
        if (InputInterceptor?.Invoke(e) == true) return;
        Host.HandleInput(e);
    }
}
