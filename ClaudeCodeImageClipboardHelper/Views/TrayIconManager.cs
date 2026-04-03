using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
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

    public string GetCurrentHotkey() => _config.Settings.Hotkey;

    public void Initialize()
    {
        _imageSaver = new ImageSaver(_config.Settings);

        _icon = new TaskbarIcon
        {
            ToolTipText = "Claude Code 图片剪贴板助手",
            Visibility = Visibility.Visible
        };

        // 使用程序内置图标
        _icon.Icon = new System.Drawing.Icon(
            Application.GetResourceStream(
                new Uri("pack://application:,,,/app.ico")).Stream);

        // 初始化通知服务
        NotificationService.Initialize((title, msg, iconType) =>
        {
            _icon?.ShowBalloonTip(title, msg, iconType);
        });

        // 加载图标资源
        var iconStream = Application.GetResourceStream(
            new Uri("pack://application:,,,/app.ico")).Stream;
        var appIcon = new System.Drawing.Icon(iconStream);

        var settingsIconStream = Application.GetResourceStream(
            new Uri("pack://application:,,,/settings.ico")).Stream;
        var settingsIcon = new System.Drawing.Icon(settingsIconStream);

        var exitIconStream = Application.GetResourceStream(
            new Uri("pack://application:,,,/exit.ico")).Stream;
        var exitIcon = new System.Drawing.Icon(exitIconStream);

        // 右键菜单
        var contextMenu = new ContextMenu();

        var settingsItem = new MenuItem
        {
            Header = "设置",
            Icon = new System.Windows.Controls.Image
            {
                Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    settingsIcon.Handle,
                    System.Windows.Int32Rect.Empty,
                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions())
            }
        };
        settingsItem.Click += (_, _) => OpenSettings();
        contextMenu.Items.Add(settingsItem);

        var exitItem = new MenuItem
        {
            Header = "退出",
            Icon = new System.Windows.Controls.Image
            {
                Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    exitIcon.Handle,
                    System.Windows.Int32Rect.Empty,
                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions())
            }
        };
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
        // Alt+V 热键：只在 WT 窗口生效
        if (!_windowDetector.IsWindowsTerminalActive())
        {
            LoggingService.Info("非 WT 窗口，静默忽略");
            return;
        }

        LoggingService.Info("Alt+V 触发，开始处理...");

        // 检测剪贴板内容优先级：图片 > 文件
        var image = ClipboardService.GetClipboardImage();
        string? savedPath = null;

        if (image != null)
        {
            LoggingService.Info("检测到剪贴板图片");
            try
            {
                savedPath = _imageSaver!.SaveImage(image);
                LoggingService.Info($"图片已保存: {savedPath}");
            }
            catch (Exception ex)
            {
                LoggingService.Error("保存图片失败", ex);
                NotificationService.ShowError($"保存失败: {ex.Message}");
                return;
            }
        }
        else
        {
            var filePaths = ClipboardService.GetClipboardFilePaths();
            if (filePaths.Count > 0)
            {
                LoggingService.Info($"检测到剪贴板文件: {filePaths[0]}");
                savedPath = filePaths[0];
            }
            else
            {
                LoggingService.Info("剪贴板无内容，静默忽略");
                return;
            }
        }

        // 写入路径到剪贴板
        Thread.Sleep(50);
        if (!ClipboardService.SetClipboardText(savedPath))
        {
            LoggingService.Error("路径写入剪贴板失败");
            NotificationService.ShowError("路径写入剪贴板失败");
            return;
        }

        // 发送右键单击（Terminal 会粘贴）
        LoggingService.Info("发送右键单击");
        InputTypingService.RightClickPaste();

        NotificationService.ShowSuccess($"已粘贴: {Path.GetFileName(savedPath)}");

        // 清理过期图片
        try { _imageSaver?.CleanupOldImages(); }
        catch { }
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
