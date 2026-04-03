using System.Windows;
using ClaudeCodeImageClipboardHelper.Views;

namespace ClaudeCodeImageClipboardHelper;

public partial class App : Application
{
    private TrayIconManager? _trayIconManager;

    protected override void OnStartup(StartupEventArgs e)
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

        this.DispatcherUnhandledException += (s, args) =>
        {
            MessageBox.Show($"程序异常: {args.Exception.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIconManager?.Dispose();
        base.OnExit(e);
    }
}