namespace ClaudeCodeImageClipboardHelper.Models;

public record AppSettings
{
    public string SavePath { get; init; } = "%TEMP%\\ClaudeCodeImageClipboardHelper";
    public string Hotkey { get; init; } = "Alt+V";
    public int MaxAgeHours { get; init; } = 2;
    public bool StartMinimized { get; init; } = true;
}
