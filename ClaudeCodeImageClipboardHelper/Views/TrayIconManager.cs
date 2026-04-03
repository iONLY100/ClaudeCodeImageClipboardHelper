using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Hardcodet.Wpf.TaskbarNotification;
using ClaudeCodeImageClipboardHelper.Services;

namespace ClaudeCodeImageClipboardHelper.Views;

public class TrayIconManager : IDisposable
{
    private TaskbarIcon? _icon;
    private readonly ConfigService _config;
    private readonly HotkeyManager _hotkeyManager;
    private readonly WindowDetector _windowDetector;
    private ImageSaver? _imageSaver;
    private bool _disposed;

    public TrayIconManager()
    {
        _config = new ConfigService();
        _hotkeyManager = new HotkeyManager();
        _windowDetector = new WindowDetector();
    }

    public void Initialize()
    {
        _imageSaver = new ImageSaver(_config.Settings);

        _icon = new TaskbarIcon
        {
            ToolTipText = "Claude Code 图片剪贴板助手",
            Visibility = Visibility.Visible
        };

        // 使用程序内置图标
        _icon.Icon = System.Drawing.SystemIcons.Application;

        // 初始化通知服务
        NotificationService.Initialize((title, msg, iconType) =>
        {
            _icon?.ShowBalloonTip(title, msg, iconType);
        });

        // 右键菜单
        var contextMenu = new ContextMenu();

        var settingsItem = new MenuItem { Header = "设置 (打开配置文件)" };
        settingsItem.Click += (_, _) => OpenSettings();
        contextMenu.Items.Add(settingsItem);

        contextMenu.Items.Add(new Separator());

        var exitItem = new MenuItem { Header = "退出" };
        exitItem.Click += (_, _) => Exit();
        contextMenu.Items.Add(exitItem);

        _icon.ContextMenu = contextMenu;
        _icon.TrayMouseDoubleClick += (_, _) => OpenSettings();

        // 注册热键
        _hotkeyManager.HotkeyPressed += OnHotkeyPressed;
        _hotkeyManager.Register(_config.Settings.Hotkey);
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        LoggingService.Info("Hotkey pressed, checking WT window...");
        // 检查前台窗口
        if (!_windowDetector.IsWindowsTerminalActive())
            return;

        // 读取剪贴板图片
        var image = ClipboardService.GetClipboardImage();
        if (image == null)
        {
            // 剪贴板无图片，静默忽略
            return;
        }

        LoggingService.Info($"Clipboard image: {(image != null)}");
        try
        {
            // 保存图片
            var path = _imageSaver!.SaveImage(image);
            LoggingService.Info($"Image saved: {path}");

            // 写入路径到剪贴板
            ClipboardService.SetClipboardText(path);

            // 清理过期图片
            _imageSaver.CleanupOldImages();

            // 通知
            NotificationService.ShowSuccess($"图片已保存，路径已复制\n{Path.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            LoggingService.Error("保存异常", ex);
            NotificationService.ShowError($"保存失败: {ex.Message}");
        }
    }

    private void OpenSettings()
    {
        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
        Process.Start(new ProcessStartInfo(configPath) { UseShellExecute = true });
    }

    private void Exit()
    {
        _hotkeyManager.Unregister();
        Dispose();
        Application.Current.Shutdown();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _hotkeyManager.Dispose();
            _icon?.Dispose();
            _disposed = true;
        }
    }
}
