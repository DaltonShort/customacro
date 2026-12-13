using System.Windows;
using System.Windows.Controls;
using CustoMacro.Core.Input;
using CustoMacro.Core.Model;
using Microsoft.Win32;
using CoreKey = CustoMacro.Core.Input.Key;

namespace CustoMacro.App;

public partial class StepDialog : Window
{
    private enum Kind { KeyTap, KeyDown, KeyUp, TypeText, Delay, MouseClick, MouseMove, MouseDown, MouseUp, LaunchApp, OpenUrl, RunCommand }

    private static readonly (Kind Kind, string Label)[] Kinds =
    [
        (Kind.KeyTap, "Press key"),
        (Kind.KeyDown, "Hold key down"),
        (Kind.KeyUp, "Release key"),
        (Kind.TypeText, "Type text"),
        (Kind.Delay, "Wait"),
        (Kind.MouseClick, "Mouse click"),
        (Kind.MouseMove, "Move mouse"),
        (Kind.MouseDown, "Mouse button down (start drag)"),
        (Kind.MouseUp, "Mouse button up (end drag)"),
        (Kind.LaunchApp, "Launch program"),
        (Kind.OpenUrl, "Open URL"),
        (Kind.RunCommand, "Run command"),
    ];

    private readonly TaskCompletionSource<Step?> _result = new();

    private StepDialog(Step? step)
    {
        InitializeComponent();
        TypeCombo.ItemsSource = Kinds.Select(k => k.Label).ToList();
        ButtonCombo.ItemsSource = Enum.GetValues<MouseButton>();
        ButtonCombo.SelectedItem = MouseButton.Left;
        DelayInput.Text = App.Current.Host.Settings.DefaultRecordedDelayMs.ToString();
        XInput.Text = "0";
        YInput.Text = "0";
        Load(step ?? new KeyTapStep(CoreKey.None));
        Closed += (_, _) => _result.TrySetResult(null);
    }

    /// <summary>Shows the dialog modelessly (so it can hide itself to pick a screen position).</summary>
    public static Task<Step?> ShowAsync(Window owner, Step? step)
    {
        var dialog = new StepDialog(step) { Owner = owner };
        owner.IsEnabled = false;
        dialog.Closed += (_, _) =>
        {
            owner.IsEnabled = true;
            owner.Activate();
        };
        dialog.Show();
        return dialog._result.Task;
    }

    private Kind SelectedKind => Kinds[Math.Max(TypeCombo.SelectedIndex, 0)].Kind;

    private void Load(Step step)
    {
        Kind kind;
        switch (step)
        {
            case KeyTapStep s: kind = Kind.KeyTap; KeyInput.Key = s.Key; break;
            case KeyDownStep s: kind = Kind.KeyDown; KeyInput.Key = s.Key; break;
            case KeyUpStep s: kind = Kind.KeyUp; KeyInput.Key = s.Key; break;
            case TypeTextStep s: kind = Kind.TypeText; TypedTextInput.Text = s.Text; break;
            case DelayStep s: kind = Kind.Delay; DelayInput.Text = s.Milliseconds.ToString(); break;
            case MouseClickStep s: kind = Kind.MouseClick; SetMouse(s.Button, s.X, s.Y); break;
            case MouseMoveStep s: kind = Kind.MouseMove; SetMouse(MouseButton.Left, s.X, s.Y); break;
            case MouseDownStep s: kind = Kind.MouseDown; SetMouse(s.Button, s.X, s.Y); break;
            case MouseUpStep s: kind = Kind.MouseUp; SetMouse(s.Button, s.X, s.Y); break;
            case LaunchAppStep s: kind = Kind.LaunchApp; PathInput.Text = s.Path; ArgsInput.Text = s.Arguments; break;
            case OpenUrlStep s: kind = Kind.OpenUrl; UrlInput.Text = s.Url; break;
            case RunCommandStep s: kind = Kind.RunCommand; CommandInput.Text = s.Command; break;
            default: kind = Kind.KeyTap; break;
        }
        TypeCombo.SelectedIndex = Array.FindIndex(Kinds, k => k.Kind == kind);
    }

    private void SetMouse(MouseButton button, int x, int y)
    {
        ButtonCombo.SelectedItem = button;
        XInput.Text = x.ToString();
        YInput.Text = y.ToString();
    }

    private void TypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var kind = SelectedKind;
        SetVisible(KeyPanel, kind is Kind.KeyTap or Kind.KeyDown or Kind.KeyUp);
        SetVisible(TextPanel, kind is Kind.TypeText);
        SetVisible(DelayPanel, kind is Kind.Delay);
        SetVisible(ButtonPanel, kind is Kind.MouseClick or Kind.MouseDown or Kind.MouseUp);
        SetVisible(PositionPanel, kind is Kind.MouseClick or Kind.MouseMove or Kind.MouseDown or Kind.MouseUp);
        SetVisible(AppPanel, kind is Kind.LaunchApp);
        SetVisible(UrlPanel, kind is Kind.OpenUrl);
        SetVisible(CommandPanel, kind is Kind.RunCommand);
        ErrorText.Text = "";
    }

    private static void SetVisible(UIElement panel, bool visible) =>
        panel.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private Step? Build(out string error)
    {
        error = "";
        var button = ButtonCombo.SelectedItem is MouseButton b ? b : MouseButton.Left;
        int.TryParse(XInput.Text, out var x);
        int.TryParse(YInput.Text, out var y);
        var kind = SelectedKind;

        if (kind is Kind.KeyTap or Kind.KeyDown or Kind.KeyUp && KeyInput.Key == CoreKey.None)
        {
            error = "Click the key box and press a key.";
            return null;
        }
        if (kind is Kind.MouseClick or Kind.MouseMove or Kind.MouseDown or Kind.MouseUp &&
            (!int.TryParse(XInput.Text, out _) || !int.TryParse(YInput.Text, out _)))
        {
            error = "X and Y must be whole numbers.";
            return null;
        }
        if (kind is Kind.Delay && !int.TryParse(DelayInput.Text, out _))
        {
            error = "Milliseconds must be a whole number.";
            return null;
        }

        Step step = kind switch
        {
            Kind.KeyTap => new KeyTapStep(KeyInput.Key),
            Kind.KeyDown => new KeyDownStep(KeyInput.Key),
            Kind.KeyUp => new KeyUpStep(KeyInput.Key),
            Kind.TypeText => new TypeTextStep(TypedTextInput.Text.Replace("\r\n", "\n")),
            Kind.Delay => new DelayStep(int.Parse(DelayInput.Text)),
            Kind.MouseClick => new MouseClickStep(button, x, y),
            Kind.MouseMove => new MouseMoveStep(x, y),
            Kind.MouseDown => new MouseDownStep(button, x, y),
            Kind.MouseUp => new MouseUpStep(button, x, y),
            Kind.LaunchApp => new LaunchAppStep(PathInput.Text.Trim(), ArgsInput.Text.Trim()),
            Kind.OpenUrl => new OpenUrlStep(UrlInput.Text.Trim()),
            _ => new RunCommandStep(CommandInput.Text.Trim()),
        };
        error = string.Join(" ", step.Validate());
        return error.Length == 0 ? step : null;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        var step = Build(out var error);
        if (step is null)
        {
            ErrorText.Text = error;
            return;
        }
        _result.TrySetResult(step);
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Programs (*.exe;*.bat;*.cmd;*.lnk)|*.exe;*.bat;*.cmd;*.lnk|All files (*.*)|*.*" };
        if (dialog.ShowDialog(this) == true) PathInput.Text = dialog.FileName;
    }

    private async void Pick_Click(object sender, RoutedEventArgs e)
    {
        var owner = Owner;
        Hide();
        owner?.Hide();
        var position = await PositionPicker.PickAsync();
        owner?.Show();
        Show();
        Activate();
        if (position is { } p)
        {
            XInput.Text = p.X.ToString();
            YInput.Text = p.Y.ToString();
        }
    }
}
