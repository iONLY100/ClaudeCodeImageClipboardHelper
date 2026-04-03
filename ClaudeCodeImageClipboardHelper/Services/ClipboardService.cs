using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ClaudeCodeImageClipboardHelper.Services;

public static class ClipboardService
{
    [DllImport("user32.dll")]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    private static extern IntPtr GetClipboardData(uint uFormat);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();

    private const uint CF_DIB = 8;

    /// <summary>从剪贴板获取图片，读取后立即关闭剪贴板</summary>
    public static BitmapSource? GetClipboardImage()
    {
        if (!OpenClipboard(IntPtr.Zero))
            return null;

        try
        {
            IntPtr handle = GetClipboardData(CF_DIB);
            if (handle == IntPtr.Zero)
                return null;

            // 将 DIB 数据转换为 BitmapSource
            var bmp = BitmapFromDib(handle);
            return bmp;
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static BitmapSource? BitmapFromDib(IntPtr handle)
    {
        try
        {
            var bmi = Marshal.PtrToStructure<BITMAPINFO>(handle);
            // 简化的 DIB → BitmapSource 转换
            // 使用 System.Drawing.Bitmap 中转
            using var ms = new MemoryStream();
            var bptr = handle;
            // BITMAPINFOHEADER 从 bmi 开始
            var bmh = Marshal.PtrToStructure<BITMAPINFOHEADER>(handle);
            if (bmh.biSize != 40) return null;

            var width = bmh.biWidth;
            var height = Math.Abs(bmh.biHeight);
            var bitCount = (ushort)bmh.biBitCount;

            using var bmp = new System.Drawing.Bitmap(width, height,
                bitCount == 32 ? System.Drawing.Imaging.PixelFormat.Format32bppArgb : System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            // 直接用 SetPixel 逐行复制（简单可靠）
            var srcStride = ((width * bitCount + 31) / 32) * 4;
            var colorSize = 0u;
            if (bitCount <= 8) colorSize = (1u << bitCount) * 4;
            var bitsOffset = bmi.bmiHeader.biSize + colorSize;
            var srcPtr = IntPtr.Add(handle, (int)bitsOffset);

            // DIB 是从上到下存储的，需要翻转写入
            for (int y = 0; y < height; y++)
            {
                var dstY = height - 1 - y;
                for (int x = 0; x < width; x++)
                {
                    System.Drawing.Color pixel;
                    if (bitCount == 32)
                    {
                        var offset = y * srcStride + x * 4;
                        var px = Marshal.ReadInt32(srcPtr, offset);
                        pixel = System.Drawing.Color.FromArgb(
                            (px >> 0) & 0xFF,
                            (px >> 8) & 0xFF,
                            (px >> 16) & 0xFF,
                            (px >> 24) & 0xFF);
                    }
                    else if (bitCount == 24)
                    {
                        var offset = y * srcStride + x * 3;
                        pixel = System.Drawing.Color.FromArgb(
                            Marshal.ReadByte(srcPtr, offset + 2),
                            Marshal.ReadByte(srcPtr, offset + 1),
                            Marshal.ReadByte(srcPtr, offset));
                    }
                    else
                    {
                        var offset = y * srcStride + x;
                        var paletteIndex = Marshal.ReadByte(srcPtr, offset);
                        pixel = System.Drawing.Color.FromArgb(paletteIndex, paletteIndex, paletteIndex);
                    }
                    bmp.SetPixel(x, dstY, pixel);
                }
            }

            // GDI+ Bitmap → WPF BitmapSource
            using var gdiMs = new MemoryStream();
            bmp.Save(gdiMs, System.Drawing.Imaging.ImageFormat.Png);
            gdiMs.Position = 0;
            var decoder = BitmapDecoder.Create(gdiMs, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            return decoder.Frames[0];
        }
        catch
        {
            return null;
        }
    }

    [DllImport("kernel32.dll")]
    private static extern void CopyMemory(IntPtr dst, IntPtr src, uint len);

    private static void NativeCopyMemory(IntPtr dst, IntPtr src, uint len)
    {
        // kernel32.CopyMemory 在 64 位下安全
        CopyMemory(dst, src, len);
    }

    /// <summary>设置剪贴板文本（含重试）</summary>
    public static bool SetClipboardText(string text)
    {
        for (int i = 0; i < 5; i++)
        {
            if (OpenClipboard(IntPtr.Zero))
            {
                try
                {
                    EmptyClipboard();
                    Clipboard.SetText(text);
                    return true;
                }
                catch
                {
                    // ignore and retry
                }
                finally
                {
                    CloseClipboard();
                }
            }
            Thread.Sleep(30);
        }
        return false;
    }

    #region BITMAPINFO structures
    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFO
    {
        public BITMAPINFOHEADER bmiHeader;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
        public uint[] bmiColors;
    }
    #endregion
}