using System.Windows;
using Hardcodet.Wpf.TaskbarNotification;

namespace ClaudeCodeImageClipboardHelper.Views;

public class TrayIconManager
{
    private TaskbarIcon? _taskbarIcon;

    public void Initialize()
    {
        _taskbarIcon = new TaskbarIcon
        {
            ToolTipText = "Image Clipboard Helper",
            Visibility = Visibility.Visible
        };
    }

    public void ShowNotification(string title, string message)
    {
        _taskbarIcon?.ShowBalloonTip(title, message, BalloonIcon.Info);
    }

    public void Dispose()
    {
        _taskbarIcon?.Dispose();
    }
}