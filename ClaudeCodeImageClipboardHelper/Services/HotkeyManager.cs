using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace ClaudeCodeImageClipboardHelper.Services;

/// <summary>
/// 使用 Win32 API 注册全局热键，支持 SendInput 重新注入被消费的热键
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
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_SHIFT = 0x0004;
    private const uint MOD_WIN = 0x0008;

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const ushort VK_CONTROL = 0x11;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;
        [FieldOffset(0)]
        public KEYBDINPUT ki;
        [FieldOffset(0)]
        public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    private IntPtr _windowHandle;
    private Window? _helperWindow;
    private HwndSource? _source;
    private bool _isRegistered;
    private bool _disposed;
    private (uint mod, uint vk) _currentHotkeyRaw;
    private bool _skipReinject;

    public event EventHandler? HotkeyPressed;

    /// <summary>跳过下一次热键重新注入（用于图片等特殊处理场景）</summary>
    public void SkipReinjectForThisHotkey()
    {
        _skipReinject = true;
    }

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
        _currentHotkeyRaw = (mod, vk);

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

            // 不自动注入，由 TrayIconManager 决定何时注入
            // 如果 TrayIconManager 调用了 SkipReinjectForThisHotkey，则本次热键不注入
            if (_skipReinject)
            {
                LoggingService.Info("跳过重新注入（由 TrayIconManager 控制）");
                _skipReinject = false;
            }
        }
        return IntPtr.Zero;
    }

    /// <summary>供外部调用重新注入热键</summary>
    public void ReInjectKeyNow()
    {
        ReInjectKey();
    }

    /// <summary>重新注入当前热键，让前台应用继续处理（如粘贴）</summary>
    public void ReInjectKey()
    {
        try
        {
            var (mod, vk) = _currentHotkeyRaw;
            var inputs = new System.Collections.Generic.List<INPUT>();

            // KeyDown
            if ((mod & MOD_CONTROL) != 0)
                inputs.Add(MakeKeyInput(VK_CONTROL, true));
            inputs.Add(MakeKeyInput((ushort)vk, true));

            // KeyUp (反向)
            inputs.Add(MakeKeyInput((ushort)vk, false));
            if ((mod & MOD_CONTROL) != 0)
                inputs.Add(MakeKeyInput(VK_CONTROL, false));

            if (inputs.Count > 0)
                SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
        }
        catch (Exception ex)
        {
            LoggingService.Error("重新注入热键失败", ex);
        }
    }

    private static INPUT MakeKeyInput(ushort vk, bool keyDown)
    {
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new INPUTUNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = 0,
                    dwFlags = keyDown ? 0 : KEYEVENTF_KEYUP,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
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

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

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
