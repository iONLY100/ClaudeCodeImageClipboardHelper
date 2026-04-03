using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ClaudeCodeImageClipboardHelper.Services;

public class WindowDetector
{
    private const string WindowsTerminalProcessName = "WindowsTerminal";

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    /// <summary>判断当前前台窗口是否为 Windows Terminal</summary>
    public bool IsWindowsTerminalActive()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return false;

        GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid == 0)
            return false;

        try
        {
            var process = Process.GetProcessById((int)pid);
            return process.ProcessName.Equals(WindowsTerminalProcessName,
                StringComparison.OrdinalIgnoreCase);
        }
        catch (InvalidOperationException)
        {
            // 进程可能在 GetProcessById 和访问 ProcessName 之间退出
            return false;
        }
        catch (Exception ex)
        {
            LoggingService.Error("检测 WT 窗口异常", ex);
            return false;
        }
    }
}