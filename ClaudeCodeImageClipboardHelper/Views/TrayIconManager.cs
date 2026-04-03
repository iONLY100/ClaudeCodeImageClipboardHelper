using System;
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
    private ImageSaver? _imageSaver;
    private bool _disposed;

    public TrayIconManager()
    {
        _config = new ConfigService();
        _hotkeyManager = new HotkeyManager();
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
        // 检查剪贴板是否有图片
        var image = ClipboardService.GetClipboardImage();

        if (image != null)
        {
            LoggingService.Info("检测到剪贴板图片，正在保存...");
            try
            {
                var path = _imageSaver!.SaveImage(image);
                LoggingService.Info($"图片已保存: {path}");

                // 替换剪贴板为路径
                if (ClipboardService.SetClipboardText(path))
                {
                    LoggingService.Info("路径已写入剪贴板，SendInput 将粘贴路径");
                    NotificationService.ShowSuccess($"图片已保存，路径已复制\n{Path.GetFileName(path)}");
                    // 图片处理成功，跳过重新注入（剪贴板已是路径）
                    HotkeyManager.SkipReinjectForThisHotkey();
                }
                else
                {
                    LoggingService.Error("路径写入剪贴板失败");
                    NotificationService.ShowError("保存成功，但路径写入剪贴板失败");
                    HotkeyManager.SkipReinjectForThisHotkey();
                }
            }
            catch (Exception ex)
            {
                LoggingService.Error("保存异常", ex);
                NotificationService.ShowError($"保存失败: {ex.Message}");
                HotkeyManager.SkipReinjectForThisHotkey();
            }
        }
        else
        {
            LoggingService.Info("剪贴板无图片，继续正常粘贴");
            // 非图片，不跳过，让热键重新注入前台应用
        }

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
