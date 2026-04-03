using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Hardcodet.Wpf.TaskbarNotification;
using ClaudeCodeImageClipboardHelper.Services;

namespace ClaudeCodeImageClipboardHelper.Views;

public class TrayIconManager : IDisposable
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

    private const int WM_PASTE = 0x0302;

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
        // 获取当前热键配置
        var currentHotkey = _config.Settings.Hotkey;
        bool isCtrlV = currentHotkey.Equals("Ctrl+V", StringComparison.OrdinalIgnoreCase) ||
                       currentHotkey.Equals("Control+V", StringComparison.OrdinalIgnoreCase);

        if (isCtrlV)
        {
            // Ctrl+V：全局拦截，替换粘贴内容
            LoggingService.Info("Ctrl+V 热键触发，开始检测图片...");
            var image = ClipboardService.GetClipboardImage();

            if (image != null)
            {
                LoggingService.Info("检测到剪贴板图片，正在保存...");
                try
                {
                    var path = _imageSaver!.SaveImage(image);
                    LoggingService.Info($"图片已保存: {path}");

                    // 等待剪贴板稳定
                    Thread.Sleep(50);

                    if (ClipboardService.SetClipboardText(path))
                    {
                        LoggingService.Info("路径已写入剪贴板，准备注入 Ctrl+V");
                        NotificationService.ShowSuccess($"图片已保存，路径已复制\n{Path.GetFileName(path)}");

                        // 主动注入 Ctrl+V
                        _hotkeyManager.ReInjectKeyNow();
                    }
                    else
                    {
                        LoggingService.Error("路径写入剪贴板失败");
                        NotificationService.ShowError("保存成功，但路径写入剪贴板失败");
                    }
                }
                catch (Exception ex)
                {
                    LoggingService.Error("保存异常", ex);
                    NotificationService.ShowError($"保存失败: {ex.Message}");
                }
            }
            else
            {
                LoggingService.Info("剪贴板无图片，让热键继续传递");
                // 非图片，让热键继续传递 - 使用 PostMessage 发送粘贴命令到前台窗口
                var hwnd = GetForegroundWindow();
                if (hwnd != IntPtr.Zero)
                {
                    PostMessage(hwnd, WM_PASTE, IntPtr.Zero, IntPtr.Zero);
                }
            }
        }
        else
        {
            // 非 Ctrl+V 热键（如 Alt+V）：只在前台窗口是 WT 时触发
            if (!_windowDetector.IsWindowsTerminalActive())
            {
                LoggingService.Info("非 WT 窗口，静默忽略");
                return;
            }

            var image = ClipboardService.GetClipboardImage();
            if (image == null)
            {
                LoggingService.Info("剪贴板无图片，静默忽略");
                return;
            }

            try
            {
                var path = _imageSaver!.SaveImage(image);
                LoggingService.Info($"图片已保存: {path}");

                // 等待剪贴板稳定
                Thread.Sleep(50);

                ClipboardService.SetClipboardText(path);
                _imageSaver.CleanupOldImages();
                NotificationService.ShowSuccess($"图片已保存，路径已复制\n{Path.GetFileName(path)}");
            }
            catch (Exception ex)
            {
                LoggingService.Error("保存异常", ex);
                NotificationService.ShowError($"保存失败: {ex.Message}");
            }
        }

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
