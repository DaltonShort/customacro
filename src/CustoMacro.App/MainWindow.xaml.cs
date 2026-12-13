using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CustoMacro.Core.Model;
using CustoMacro.Core.Storage;

namespace CustoMacro.App;

public partial class MainWindow : Window
{
    private static App App => App.Current;
    private bool _loading;
    private List<StepRow> _stepRows = [];

    /// <summary>Wraps a step so equal-valued steps are still distinct rows in the list.</summary>
    private sealed class StepRow(Step step)
    {
        public Step Step { get; } = step;
        public override string ToString() => Step.ToString();
    }

    public MainWindow()
    {
        InitializeComponent();

        App.Host.RunningChanged += (_, _) => Dispatcher.BeginInvoke(UpdateStatus);
        App.Host.ActiveProfileChanged += _ => Dispatcher.BeginInvoke(UpdateStatus);
        App.Host.MacroFailed += (macro, error) => Dispatcher.BeginInvoke(() => SetStatus($"\"{macro.Name}\" failed: {error}"));

        EnabledCheck.IsChecked = App.Host.Settings.MacrosEnabled;
        AutoSwitchCheck.IsChecked = App.Host.Settings.AutoSwitchProfiles;
        ProfileList.ItemsSource = App.Profiles;
        ProfileList.SelectedItem = App.Host.ActiveProfile ?? App.Profiles.FirstOrDefault();
        LoadMacroEditor();
        UpdateStatus();

        if (App.Store.LastLoadErrors.Count > 0)
            SetStatus("Some profiles could not be loaded: " + string.Join("; ", App.Store.LastLoadErrors));
    }

    private Profile? SelectedProfile => ProfileList.SelectedItem as Profile;
    private Macro? SelectedMacro => MacroList.SelectedItem as Macro;

    private void SetStatus(string text) => StatusText.Text = text;

    private void UpdateStatus()
    {
        var active = App.Host.ActiveProfile;
        ActiveProfileText.Text = $"Active profile: {active?.Name ?? "(none)"}";
        PanicText.Text = $"Panic key: {App.Host.Settings.PanicKey}";
        var running = App.Profiles.SelectMany(p => p.Macros).Where(m => App.Host.RunningMacroIds.Contains(m.Id)).Select(m => m.Name).ToList();
        if (running.Count > 0) SetStatus("Running: " + string.Join(", ", running));
        else if (StatusText.Text.StartsWith("Running:", StringComparison.Ordinal)) SetStatus("Idle");
    }

    private void CommitOnEnter(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is UIElement element)
            element.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
    }

    // ---- Global toggles ----

    private void EnabledCheck_Click(object sender, RoutedEventArgs e)
    {
        App.Host.Settings.MacrosEnabled = EnabledCheck.IsChecked == true;
        if (!App.Host.Settings.MacrosEnabled) App.Host.StopAll();
        App.SaveSettings(App.Host.Settings);
    }

    private void AutoSwitchCheck_Click(object sender, RoutedEventArgs e)
    {
        App.Host.Settings.AutoSwitchProfiles = AutoSwitchCheck.IsChecked == true;
        App.SaveSettings(App.Host.Settings);
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsDialog(App.Host.Settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            App.SaveSettings(dialog.Result);
            UpdateStatus();
        }
    }

    // ---- Profiles ----

    private void ProfileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var profile = SelectedProfile;
        ProfileEditor.IsEnabled = profile is not null;
        _loading = true;
        ProfileNameBox.Text = profile?.Name ?? "";
        ProfileAppsBox.Text = profile is null ? "" : string.Join(", ", profile.ProcessNames);
        ProfileDefaultCheck.IsChecked = profile?.IsDefault == true;
        _loading = false;
        MacroList.ItemsSource = profile?.Macros;
        MacroList.SelectedIndex = profile?.Macros.Count > 0 ? 0 : -1;
        LoadMacroEditor();
    }

    private void SaveProfile(Profile profile)
    {
        App.SaveProfile(profile);
        SetStatus($"Saved \"{profile.Name}\"");
    }

    private void AddProfile(Profile profile)
    {
        App.Profiles.Add(profile);
        ProfileList.Items.Refresh();
        ProfileList.SelectedItem = profile;
        SaveProfile(profile);
        ProfileNameBox.Focus();
        ProfileNameBox.SelectAll();
    }

    private void NewProfile_Click(object sender, RoutedEventArgs e) =>
        AddProfile(new Profile { Name = "New profile" });

    private void DuplicateProfile_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is not { } source) return;
        var copy = JsonConfig.Deserialize<Profile>(JsonConfig.Serialize(source));
        copy.Id = Guid.NewGuid();
        copy.Name = source.Name + " (copy)";
        copy.IsDefault = false;
        foreach (var m in copy.Macros) m.Id = Guid.NewGuid();
        AddProfile(copy);
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is not { } profile) return;
        if (App.Profiles.Count == 1)
        {
            SetStatus("You need at least one profile.");
            return;
        }
        if (MessageBox.Show(this, $"Delete profile \"{profile.Name}\" and its {profile.Macros.Count} macro(s)?", "Delete profile",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        App.Profiles.Remove(profile);
        App.Store.DeleteProfile(profile.Id);
        App.Host.SetProfiles(App.Profiles);
        if (App.Host.ActiveProfile is null)
            App.Host.SetActiveProfile((App.Profiles.FirstOrDefault(p => p.IsDefault) ?? App.Profiles[0]).Id);
        ProfileList.Items.Refresh();
        ProfileList.SelectedIndex = 0;
        UpdateStatus();
    }

    private void ProfileNameBox_Commit(object sender, RoutedEventArgs e)
    {
        if (_loading || SelectedProfile is not { } profile) return;
        var name = ProfileNameBox.Text.Trim();
        if (name.Length == 0 || name == profile.Name) return;
        profile.Name = name;
        ProfileList.Items.Refresh();
        SaveProfile(profile);
        UpdateStatus();
    }

    private void ProfileAppsBox_Commit(object sender, RoutedEventArgs e)
    {
        if (_loading || SelectedProfile is not { } profile) return;
        profile.ProcessNames = [.. ProfileAppsBox.Text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
        SaveProfile(profile);
    }

    private void ProfileDefaultCheck_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is not { } profile) return;
        var makeDefault = ProfileDefaultCheck.IsChecked == true;
        foreach (var other in App.Profiles.Where(p => p != profile && p.IsDefault && makeDefault))
        {
            other.IsDefault = false;
            App.Store.SaveProfile(other);
        }
        profile.IsDefault = makeDefault;
        SaveProfile(profile);
    }

    private void ActivateProfile_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is not { } profile) return;
        App.Host.SetActiveProfile(profile.Id);
        App.Host.Settings.ActiveProfileId = profile.Id;
        App.SaveSettings(App.Host.Settings);
        UpdateStatus();
    }

    // ---- Macros ----

    private void MacroList_SelectionChanged(object sender, SelectionChangedEventArgs e) => LoadMacroEditor();

    private void LoadMacroEditor()
    {
        var macro = SelectedMacro;
        MacroEditor.IsEnabled = macro is not null;
        _loading = true;
        MacroNameBox.Text = macro?.Name ?? "";
        TriggerBox.Chord = macro?.Trigger;
        ModeCombo.SelectedIndex = (int)(macro?.Mode ?? TriggerMode.Once);
        TapCombo.SelectedIndex = Math.Clamp((macro?.TapCount ?? 1) - 1, 0, 2);
        RepeatBox.Text = (macro?.RepeatCount ?? 1).ToString();
        RebuildStepRows(macro);
        _loading = false;
        UpdateModePanels();
    }

    private void UpdateModePanels()
    {
        var mode = (TriggerMode)Math.Max(ModeCombo.SelectedIndex, 0);
        TapPanel.Visibility = mode == TriggerMode.Once ? Visibility.Visible : Visibility.Collapsed;
        RepeatPanel.Visibility = mode == TriggerMode.RepeatN ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SaveMacro()
    {
        if (SelectedProfile is not { } profile || SelectedMacro is not { } macro) return;
        App.SaveProfile(profile);
        var errors = macro.Validate();
        SetStatus(errors.Count == 0 ? $"Saved \"{macro.Name}\"" : $"\"{macro.Name}\": {string.Join("; ", errors)}");
    }

    private void RefreshMacroList()
    {
        var selected = SelectedMacro;
        MacroList.Items.Refresh();
        MacroList.SelectedItem = selected;
    }

    private void AddMacro(Macro macro)
    {
        if (SelectedProfile is not { } profile) return;
        profile.Macros.Add(macro);
        MacroList.Items.Refresh();
        MacroList.SelectedItem = macro;
        SaveMacro();
        MacroNameBox.Focus();
        MacroNameBox.SelectAll();
    }

    private void NewMacro_Click(object sender, RoutedEventArgs e) => AddMacro(new Macro());

    private void DuplicateMacro_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMacro is not { } source) return;
        var copy = JsonConfig.Deserialize<Macro>(JsonConfig.Serialize(source));
        copy.Id = Guid.NewGuid();
        copy.Name = source.Name + " (copy)";
        copy.Trigger = null;
        AddMacro(copy);
    }

    private void DeleteMacro_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is not { } profile || SelectedMacro is not { } macro) return;
        if (MessageBox.Show(this, $"Delete macro \"{macro.Name}\"?", "Delete macro", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        var index = MacroList.SelectedIndex;
        profile.Macros.Remove(macro);
        SaveProfile(profile);
        MacroList.Items.Refresh();
        MacroList.SelectedIndex = Math.Min(index, profile.Macros.Count - 1);
    }

    private void MacroEnabled_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedProfile is { } profile) SaveProfile(profile);
    }

    private void MacroNameBox_Commit(object sender, RoutedEventArgs e)
    {
        if (_loading || SelectedMacro is not { } macro) return;
        var name = MacroNameBox.Text.Trim();
        if (name.Length == 0 || name == macro.Name) return;
        macro.Name = name;
        RefreshMacroList();
        SaveMacro();
    }

    private void TriggerBox_ChordChanged(object? sender, EventArgs e)
    {
        if (_loading || SelectedMacro is not { } macro) return;
        var chord = TriggerBox.Chord;
        if (chord is { } c && c.Equals(App.Host.Settings.PanicKey))
        {
            TriggerBox.Chord = macro.Trigger;
            SetStatus($"{c} is the panic key. Pick a different hotkey.");
            return;
        }
        macro.Trigger = chord;
        RefreshMacroList();
        SaveMacro();
        var clash = SelectedProfile?.Macros.FirstOrDefault(m => m != macro && m.Trigger.Equals(chord) && chord is not null);
        if (clash is not null) SetStatus($"Warning: \"{clash.Name}\" uses the same hotkey.");
    }

    private void ClearTrigger_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMacro is not { } macro) return;
        TriggerBox.Chord = null;
        macro.Trigger = null;
        RefreshMacroList();
        SaveMacro();
    }

    private void ModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateModePanels();
        if (_loading || SelectedMacro is not { } macro || ModeCombo.SelectedIndex < 0) return;
        macro.Mode = (TriggerMode)ModeCombo.SelectedIndex;
        SaveMacro();
    }

    private void TapCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || SelectedMacro is not { } macro || TapCombo.SelectedIndex < 0) return;
        macro.TapCount = TapCombo.SelectedIndex + 1;
        SaveMacro();
    }

    private void RepeatBox_Commit(object sender, RoutedEventArgs e)
    {
        if (_loading || SelectedMacro is not { } macro) return;
        if (int.TryParse(RepeatBox.Text, out var n) && n >= 1)
        {
            macro.RepeatCount = n;
            SaveMacro();
        }
        else
        {
            RepeatBox.Text = macro.RepeatCount.ToString();
            SetStatus("Times to run must be a whole number of 1 or more.");
        }
    }

    // ---- Steps ----

    private void RebuildStepRows(Macro? macro)
    {
        _stepRows = macro is null ? [] : [.. macro.Steps.Select(s => new StepRow(s))];
        StepList.ItemsSource = _stepRows;
    }

    private List<int> SelectedStepIndexes() =>
        [.. StepList.SelectedItems.Cast<StepRow>().Select(r => _stepRows.IndexOf(r)).Where(i => i >= 0).Distinct().Order()];

    private void ReloadSteps(Macro macro, IEnumerable<int> select)
    {
        RebuildStepRows(macro);
        foreach (var i in select.Where(i => i >= 0 && i < _stepRows.Count))
            StepList.SelectedItems.Add(_stepRows[i]);
        SaveMacro();
    }

    private async void AddStep_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMacro is not { } macro) return;
        var step = await StepDialog.ShowAsync(this, null);
        if (step is null) return;
        var indexes = SelectedStepIndexes();
        var at = indexes.Count > 0 ? indexes[^1] + 1 : macro.Steps.Count;
        macro.Steps.Insert(at, step);
        ReloadSteps(macro, [at]);
    }

    private async void EditStep_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMacro is not { } macro || StepList.SelectedItem is not StepRow row) return;
        var index = _stepRows.IndexOf(row);
        var step = await StepDialog.ShowAsync(this, row.Step);
        if (step is null || index < 0) return;
        macro.Steps[index] = step;
        ReloadSteps(macro, [index]);
    }

    private void DuplicateStep_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMacro is not { } macro) return;
        var indexes = SelectedStepIndexes();
        if (indexes.Count == 0) return;
        var copies = indexes.Select(i => macro.Steps[i]).ToList();
        var at = indexes[^1] + 1;
        macro.Steps.InsertRange(at, copies);
        ReloadSteps(macro, Enumerable.Range(at, copies.Count));
    }

    private void DeleteStep_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMacro is not { } macro) return;
        var indexes = SelectedStepIndexes();
        if (indexes.Count == 0) return;
        foreach (var i in Enumerable.Reverse(indexes)) macro.Steps.RemoveAt(i);
        ReloadSteps(macro, [Math.Min(indexes[0], macro.Steps.Count - 1)]);
    }

    private void MoveStepUp_Click(object sender, RoutedEventArgs e) => MoveSteps(-1);

    private void MoveStepDown_Click(object sender, RoutedEventArgs e) => MoveSteps(1);

    private void MoveSteps(int direction)
    {
        if (SelectedMacro is not { } macro) return;
        var indexes = SelectedStepIndexes();
        if (indexes.Count == 0) return;
        if (direction < 0 && indexes[0] == 0) return;
        if (direction > 0 && indexes[^1] == macro.Steps.Count - 1) return;
        var order = direction < 0 ? indexes : Enumerable.Reverse(indexes).ToList();
        foreach (var i in order)
            (macro.Steps[i], macro.Steps[i + direction]) = (macro.Steps[i + direction], macro.Steps[i]);
        ReloadSteps(macro, indexes.Select(i => i + direction));
    }

    // ---- Recording ----

    private void Record_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedMacro is not { } macro || App.Host.IsRecording) return;

        var append = false;
        if (macro.Steps.Count > 0)
        {
            var answer = MessageBox.Show(this,
                "This macro already has steps.\n\nYes = replace them\nNo = add the recording to the end",
                "Record", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Cancel) return;
            append = answer == MessageBoxResult.No;
        }

        var settings = App.Host.Settings;
        var seconds = settings.RecordStopHoldMs / 1000.0;
        var overlay = new OverlayWindow($"Recording — hold {settings.RecordStopChord} for {seconds:0.#}s to stop");

        void OnFinished(IReadOnlyList<Core.Model.Step> steps)
        {
            App.Host.RecordingFinished -= OnFinished;
            Dispatcher.BeginInvoke(() =>
            {
                overlay.Close();
                if (!append) macro.Steps.Clear();
                macro.Steps.AddRange(steps);
                Show();
                Activate();
                if (SelectedMacro == macro) RebuildStepRows(macro);
                SaveMacro();
                SetStatus($"Recorded {steps.Count} step(s) into \"{macro.Name}\".");
            });
        }

        App.Host.RecordingFinished += OnFinished;
        Hide();
        overlay.Show();
        App.Host.StartRecording();
    }
}
