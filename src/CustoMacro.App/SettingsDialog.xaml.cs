using System.Windows;
using CustoMacro.Core.Model;
using CustoMacro.Core.Storage;

namespace CustoMacro.App;

public partial class SettingsDialog : Window
{
    public SettingsDialog(AppSettings current)
    {
        InitializeComponent();
        Result = JsonConfig.Deserialize<AppSettings>(JsonConfig.Serialize(current));
        PanicBox.Chord = Result.PanicKey;
        StopBox.Chord = Result.RecordStopChord;
        HoldBox.Text = Result.RecordStopHoldMs.ToString();
        DelayBox.Text = Result.DefaultRecordedDelayMs.ToString();
        TapBox.Text = Result.TapWindowMs.ToString();
    }

    public AppSettings Result { get; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (PanicBox.Chord is not { } panic || StopBox.Chord is not { } stop)
        {
            ErrorText.Text = "Set both the panic key and the stop-recording combo.";
            return;
        }
        if (!int.TryParse(HoldBox.Text, out var hold) || hold < 100 ||
            !int.TryParse(DelayBox.Text, out var delay) || delay < 0 ||
            !int.TryParse(TapBox.Text, out var tap) || tap < 50)
        {
            ErrorText.Text = "Hold must be at least 100 ms, delay 0 ms or more, and tap window at least 50 ms.";
            return;
        }
        Result.PanicKey = panic;
        Result.RecordStopChord = stop;
        Result.RecordStopHoldMs = hold;
        Result.DefaultRecordedDelayMs = delay;
        Result.TapWindowMs = tap;
        DialogResult = true;
    }
}
