using System.Windows;
using System.Windows.Interop;
using CustoMacro.Windows;

namespace CustoMacro.App;

/// <summary>Click-through banner shown at the top-center of the primary screen.</summary>
public partial class OverlayWindow : Window
{
    public OverlayWindow(string message)
    {
        InitializeComponent();
        MessageText.Text = message;
        SourceInitialized += (_, _) => WindowStyles.MakeOverlay(new WindowInteropHelper(this).Handle);
        Loaded += (_, _) =>
        {
            Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;
            Top = 16;
        };
    }
}
