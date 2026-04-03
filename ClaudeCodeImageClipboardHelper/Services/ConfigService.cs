using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaudeCodeImageClipboardHelper.Models;

namespace ClaudeCodeImageClipboardHelper.Services;

public class ConfigService
{
    private const string ConfigFileName = "settings.json";
    private readonly string _configPath;
    private readonly JsonSerializerOptions _jsonOptions;

    public AppSettings Settings { get; private set; }

    public ConfigService()
    {
        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        _configPath = Path.Combine(baseDir, ConfigFileName);
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        Settings = LoadOrCreate();
    }

    private AppSettings LoadOrCreate()
    {
        if (File.Exists(_configPath))
        {
            var json = File.ReadAllText(_configPath);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
            if (loaded != null)
                return NormalizePath(loaded);
        }

        // 不存在则写入默认值
        var defaults = new AppSettings();
        Save(defaults);
        return defaults;
    }

    public void Save(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, _jsonOptions);
        File.WriteAllText(_configPath, json);
        Settings = settings;
    }

    /// <summary>展开环境变量，如 %TEMP% → C:\Users\xxx\AppData\Local\Temp</summary>
    public static string ExpandPath(string path)
    {
        return Environment.ExpandEnvironmentVariables(path);
    }

    private static AppSettings NormalizePath(AppSettings s)
        => s with { SavePath = ExpandPath(s.SavePath) };
}