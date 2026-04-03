using System.Windows;
using System.Windows.Media.Imaging;

namespace ClaudeCodeImageClipboardHelper.Services;

/// <summary>
/// 剪贴板服务（Task 9 实现完整功能，当前为占位）
/// </summary>
public static class ClipboardService
{
    /// <summary>
    /// 获取剪贴板中的图片（如果有）
    /// </summary>
    public static BitmapSource? GetClipboardImage()
    {
        if (Clipboard.ContainsImage())
        {
            return Clipboard.GetImage();
        }
        return null;
    }

    /// <summary>
    /// 设置剪贴板文本
    /// </summary>
    public static void SetClipboardText(string text)
    {
        Clipboard.SetText(text);
    }
}
