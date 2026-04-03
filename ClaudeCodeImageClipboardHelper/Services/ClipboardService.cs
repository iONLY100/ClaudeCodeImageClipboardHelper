using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ClaudeCodeImageClipboardHelper.Services;

public static class ClipboardService
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(IntPtr hMem);

    private const uint CF_UNICODETEXT = 13;
    private const uint GMEM_MOVEABLE = 0x0002;

    /// <summary>
    /// 从剪贴板获取图片，使用 WPF Clipboard（自动管理生命周期）
    /// </summary>
    public static BitmapSource? GetClipboardImage()
    {
        try
        {
            if (Clipboard.ContainsImage())
            {
                var image = Clipboard.GetImage();
                return image as BitmapSource;
            }
        }
        catch (Exception ex)
        {
            LoggingService.Error("读取剪贴板图片失败", ex);
        }
        return null;
    }

    /// <summary>
    /// 从剪贴板获取文件路径列表（复制文件时触发）
    /// </summary>
    public static IReadOnlyList<string> GetClipboardFilePaths()
    {
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList();
                var list = new List<string>();
                foreach (string? file in files)
                {
                    if (!string.IsNullOrEmpty(file))
                        list.Add(file);
                }
                return list;
            }
        }
        catch (Exception ex)
        {
            LoggingService.Error("读取剪贴板文件路径失败", ex);
        }
        return Array.Empty<string>();
    }

    /// <summary>
    /// 清空剪贴板内容
    /// </summary>
    public static void ClearClipboard()
    {
        for (int retry = 0; retry < 10; retry++)
        {
            if (OpenClipboard(IntPtr.Zero))
            {
                try
                {
                    EmptyClipboard();
                    return;
                }
                finally
                {
                    CloseClipboard();
                }
            }
            Thread.Sleep(20);
        }
    }

    /// <summary>
    /// 将图片放回剪贴板（用于清空文本后恢复图片）
    /// </summary>
    public static void RestoreImage(BitmapSource image)
    {
        try
        {
            Thread.Sleep(50);
            for (int retry = 0; retry < 10; retry++)
            {
                try
                {
                    Clipboard.SetImage(image);
                    return;
                }
                catch
                {
                    Thread.Sleep(20);
                }
            }
        }
        catch (Exception ex)
        {
            LoggingService.Error("恢复图片到剪贴板失败", ex);
        }
    }

    /// <summary>
    /// 设置剪贴板文本，使用纯 Win32 API（避免 WPF Clipboard 隐式锁冲突）
    /// </summary>
    public static bool SetClipboardText(string text)
    {
        // 重试机制：剪贴板可能被其他程序短暂占用
        for (int retry = 0; retry < 10; retry++)
        {
            if (OpenClipboard(IntPtr.Zero))
            {
                try
                {
                    if (!EmptyClipboard())
                        return false;

                    // 使用 GlobalAlloc 分配内存
                    var bytes = Encoding.Unicode.GetBytes(text + '\0'); // 含 null 终止符
                    var hMem = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)bytes.Length);
                    if (hMem == IntPtr.Zero)
                        return false;

                    try
                    {
                        var pMem = GlobalLock(hMem);
                        if (pMem == IntPtr.Zero)
                            return false;

                        try
                        {
                            Marshal.Copy(bytes, 0, pMem, bytes.Length);
                        }
                        finally
                        {
                            GlobalUnlock(hMem);
                        }

                        if (SetClipboardData(CF_UNICODETEXT, hMem) == IntPtr.Zero)
                            return false;

                        return true;
                    }
                    finally
                    {
                        // hMem 由系统管理，SetClipboardData 成功后不要释放
                    }
                }
                finally
                {
                    CloseClipboard();
                }
            }
            Thread.Sleep(20); // 等待其他程序释放
        }
        return false;
    }
}
