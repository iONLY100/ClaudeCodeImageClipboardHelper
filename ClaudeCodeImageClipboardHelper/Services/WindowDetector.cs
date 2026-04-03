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
        catch
        {
            return false;
        }
    }
}