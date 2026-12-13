using System.Diagnostics;
using CustoMacro.Core.Engine;

namespace CustoMacro.Windows;

public sealed class WindowsShell : IShell
{
    public void LaunchApp(string path, string arguments) =>
        Process.Start(new ProcessStartInfo(path, arguments) { UseShellExecute = true })?.Dispose();

    public void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();

    public void RunCommand(string command) =>
        Process.Start(new ProcessStartInfo("cmd.exe", ["/c", command]) { UseShellExecute = false, CreateNoWindow = true })?.Dispose();
}
