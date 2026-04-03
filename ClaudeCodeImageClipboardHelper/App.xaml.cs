using System.Threading;
using System.Windows;
using ClaudeCodeImageClipboardHelper.Views;
using ClaudeCodeImageClipboardHelper.Services;

namespace ClaudeCodeImageClipboardHelper;

public partial class App : Application
{
    private TrayIconManager? _trayIconManager;
    private Mutex? _instanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        // 单实例检查
        _instanceMutex = new Mutex(true, "ClaudeCodeImageClipboardHelper_SingleInstance", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show("程序已在运行中。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            Environment.Exit(0);
        }

        LoggingService.Info("程序启动");
        LoggingService.Info($"版本: {typeof(LoggingService).Assembly.GetName().Version}");
        LoggingService.Info($"日志路径: {Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)}\\ClaudeCodeImageClipboardHelper\\logs");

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

        NotificationService.ShowInfo("Claude Code 图片剪贴板助手", $"热键: {_trayIconManager.GetCurrentHotkey()}\n已就绪，请在 Windows Terminal 中使用");

        this.DispatcherUnhandledException += (s, args) =>
        {
            var msg = $"程序异常: {args.Exception.Message}\n{args.Exception.StackTrace}";
            LoggingService.Error(msg);
            MessageBox.Show(msg, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LoggingService.Info("程序退出");
        _trayIconManager?.Dispose();
        base.OnExit(e);
    }
}