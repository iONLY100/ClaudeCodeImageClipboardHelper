namespace ClaudeCodeImageClipboardHelper.Models;

public record AppSettings
{
    public string SavePath { get; init; } = ".\\Images";
    public string Hotkey { get; init; } = "Alt+V";
    public int MaxAgeHours { get; init; } = 10;
    public bool StartMinimized { get; init; } = true;
}
