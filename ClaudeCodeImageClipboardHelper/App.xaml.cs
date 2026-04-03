using System.Windows;
using ClaudeCodeImageClipboardHelper.Views;

namespace ClaudeCodeImageClipboardHelper;

public partial class App : Application
{
    private TrayIconManager? _trayIconManager;

    private void OnStartup(object sender, StartupEventArgs e)
    {
        MainWindow = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false
        };
        MainWindow.Hide();

        _trayIconManager = new TrayIconManager();
        _trayIconManager.Initialize();
    }
}