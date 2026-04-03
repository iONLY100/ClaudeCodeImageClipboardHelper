using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace ClaudeCodeImageClipboardHelper.Services;

/// <summary>
/// 使用 Win32 API 注册全局热键
/// </summary>
public class HotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_ID = 9000;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;

    private IntPtr _windowHandle;
    private Window? _helperWindow;
    private HwndSource? _source;
    private bool _isRegistered;
    private bool _disposed;

    public event EventHandler? HotkeyPressed;

    public void Register(string hotkeyString)
    {
        Unregister();

        var (modifiers, key) = ParseHotkey(hotkeyString);
        if (key == Key.None)
            return;

        _helperWindow = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false
        };
        var helper = new WindowInteropHelper(_helperWindow);
        _windowHandle = helper.EnsureHandle();
        _source = HwndSource.FromHwnd(_windowHandle);
        _source?.AddHook(WndProc);

        uint mod = 0;
        if ((modifiers & ModifierKeys.Alt) != 0) mod |= MOD_ALT;
        if ((modifiers & ModifierKeys.Control) != 0) mod |= MOD_CONTROL;
        if ((modifiers & ModifierKeys.Shift) != 0) mod |= MOD_SHIFT;
        if ((modifiers & ModifierKeys.Windows) != 0) mod |= MOD_WIN;

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);

        if (!RegisterHotKey(_windowHandle, HOTKEY_ID, mod, vk))
        {
            LoggingService.Error($"热键注册失败: {hotkeyString}");
            Cleanup();
        }
        else
        {
            _isRegistered = true;
            LoggingService.Info($"热键注册成功: {hotkeyString}");
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
        {
            LoggingService.Info("热键触发");
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Unregister()
    {
        if (_isRegistered && _windowHandle != IntPtr.Zero)
        {
            UnregisterHotKey(_windowHandle, HOTKEY_ID);
            _isRegistered = false;
        }
        Cleanup();
    }

    private void Cleanup()
    {
        if (_source != null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }
        if (_windowHandle != IntPtr.Zero)
        {
            DestroyWindow(_windowHandle);
            _windowHandle = IntPtr.Zero;
        }
        if (_helperWindow != null)
        {
            _helperWindow.Close();
            _helperWindow = null;
        }
    }

    public static (ModifierKeys modifiers, Key key) ParseHotkey(string hotkeyString)
    {
        var parts = hotkeyString.Split('+', StringSplitOptions.RemoveEmptyEntries);
        var modifiers = ModifierKeys.None;
        var key = Key.None;

        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (trimmed.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Control", StringComparison.OrdinalIgnoreCase))
                modifiers |= ModifierKeys.Control;
            else if (trimmed.Equals("Alt", StringComparison.OrdinalIgnoreCase))
                modifiers |= ModifierKeys.Alt;
            else if (trimmed.Equals("Shift", StringComparison.OrdinalIgnoreCase))
                modifiers |= ModifierKeys.Shift;
            else if (trimmed.Equals("Win", StringComparison.OrdinalIgnoreCase))
                modifiers |= ModifierKeys.Windows;
            else
                key = (Key)Enum.Parse(typeof(Key), trimmed, true);
        }

        return (modifiers, key);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Unregister();
            _disposed = true;
        }
    }
}
