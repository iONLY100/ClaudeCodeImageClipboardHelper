using ClaudeCodeImageClipboardHelper.Views;

namespace ClaudeCodeImageClipboardHelper.Services;

public static class NotificationService
{
    public static void ShowError(string message)
    {
        ShowToast("错误", message, ToastIcon.Error);
    }

    public static void ShowSuccess(string message)
    {
        ShowToast("已保存", message, ToastIcon.Success);
    }

    public static void ShowInfo(string title, string message)
    {
        ShowToast(title, message, ToastIcon.Info);
    }

    private static void ShowToast(string title, string message, ToastIcon icon)
    {
        try
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                new ToastWindow(title, message, icon);
            });
        }
        catch { }
    }
}
