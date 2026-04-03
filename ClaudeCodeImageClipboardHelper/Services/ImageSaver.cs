using System.IO;
using System.Windows.Media.Imaging;
using ClaudeCodeImageClipboardHelper.Models;

namespace ClaudeCodeImageClipboardHelper.Services;

public class ImageSaver
{
    private readonly string _savePath;
    private readonly int _maxAgeHours;

    public ImageSaver(AppSettings settings)
    {
        _savePath = ConfigService.ExpandPath(settings.SavePath);
        _maxAgeHours = settings.MaxAgeHours;
        EnsureDirectoryExists();
        CleanupOldImages(); // 启动时清理一次
    }

    public string SaveImage(BitmapSource image)
    {
        var fileName = $"{DateTime.Now:yyyyMMdd_HHmmss}_{RandomHex(4)}.png";
        var fullPath = Path.Combine(_savePath, fileName);

        using var fileStream = new FileStream(fullPath, FileMode.Create);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(fileStream);

        return fullPath;
    }

    public void CleanupOldImages()
    {
        if (!Directory.Exists(_savePath))
            return;

        var cutoff = DateTime.Now.AddHours(-_maxAgeHours);
        var files = Directory.GetFiles(_savePath, "*.*")
            .Where(f => f.EndsWith(".png") || f.EndsWith(".jpg") || f.EndsWith(".bmp"));

        foreach (var file in files)
        {
            var lastWrite = File.GetLastWriteTime(file);
            if (lastWrite < cutoff)
            {
                try { File.Delete(file); }
                catch { /* 忽略被锁定的文件 */ }
            }
        }
    }

    private void EnsureDirectoryExists()
    {
        if (!Directory.Exists(_savePath))
            Directory.CreateDirectory(_savePath);
    }

    private static string RandomHex(int length)
    {
        var rng = Random.Shared;
        var bytes = new byte[length];
        rng.NextBytes(bytes);
        return Convert.ToHexString(bytes);
    }
}
