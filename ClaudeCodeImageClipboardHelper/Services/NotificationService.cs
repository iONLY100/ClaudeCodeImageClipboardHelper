namespace ClaudeCodeImageClipboardHelper.Services;

/// <summary>
/// 托盘气泡通知服务（后续会由 TrayIconManager 初始化）
/// </summary>
public static class NotificationService
{
    private static Action<string, string, Hardcodet.Wpf.TaskbarNotification.BalloonIcon>? _showAction;

    public static void Initialize(Action<string, string, Hardcodet.Wpf.TaskbarNotification.BalloonIcon> showAction)
    {
        _showAction = showAction;
    }

    public static void ShowError(string message)
    {
        _showAction?.Invoke("错误", message, Hardcodet.Wpf.TaskbarNotification.BalloonIcon.Error);
    }

    public static void ShowSuccess(string message)
    {
        _showAction?.Invoke("已保存", message, Hardcodet.Wpf.TaskbarNotification.BalloonIcon.Info);
    }

    public static void ShowInfo(string title, string message)
    {
        _showAction?.Invoke(title, message, Hardcodet.Wpf.TaskbarNotification.BalloonIcon.Info);
    }
}
