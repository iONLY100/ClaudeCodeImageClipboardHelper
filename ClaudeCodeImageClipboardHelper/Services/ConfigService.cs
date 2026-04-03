using System.IO;
using System.Text.Encodings.Web;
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
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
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
        // 原子写入：先写临时文件，再 rename，避免断电导致配置文件损坏
        var tempPath = _configPath + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _configPath, overwrite: true);
        Settings = settings;
    }

    /// <summary>展开环境变量，并将相对路径解析为程序目录</summary>
    public static string ExpandPath(string path)
    {
        var expanded = Environment.ExpandEnvironmentVariables(path);
        if (!Path.IsPathRooted(expanded))
            expanded = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, expanded);
        return expanded;
    }

    private static AppSettings NormalizePath(AppSettings s)
        => s with { SavePath = ExpandPath(s.SavePath) };
}