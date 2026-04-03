using System.Runtime.InteropServices;
using System.Text;

namespace ClaudeCodeImageClipboardHelper.Services;

/// <summary>使用 SendInput 模拟键盘输入文本</summary>
public static class InputTypingService
{
    [DllImport("user32.dll")]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_UNICODE = 0x0004;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
        [FieldOffset(0)] public MOUSEINPUT mi;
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

    /// <summary>直接在当前前台窗口输入文本（通过 SendInput）</summary>
    public static void TypeText(string text)
    {
        var inputs = new List<INPUT>();

        foreach (char c in text)
        {
            if (c == '\\')
            {
                // 反斜杠需要特殊处理，用键盘事件
                inputs.AddRange(TypeKeyDown(VK_OEM_5)); // \ key
                inputs.AddRange(TypeKeyUp(VK_OEM_5));
            }
            else if (c >= 32 && c < 127)
            {
                // 普通 ASCII 字符，用 VK + Shift 组合
                inputs.AddRange(TypeChar(c));
            }
            else
            {
                // 其他字符，用 Unicode 模式
                inputs.AddRange(TypeUnicodeChar(c));
            }
        }

        if (inputs.Count > 0)
            SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
    }

    private const ushort VK_SPACE = 0x20;
    private const ushort VK_OEM_5 = 0xDC; // \ and |

    private static List<INPUT> TypeChar(char c)
    {
        var inputs = new List<INPUT>();
        bool needsShift = char.IsUpper(c) || "!@#$%^&*()_+{}:\"<>?|".Contains(c);
        ushort vk = (ushort)char.ToUpper(c);

        if (needsShift)
        {
            inputs.Add(MakeKeyInput(VK_SHIFT, true));
        }
        inputs.Add(MakeKeyInput(vk, true));
        inputs.Add(MakeKeyInput(vk, false));
        if (needsShift)
        {
            inputs.Add(MakeKeyInput(VK_SHIFT, false));
        }
        return inputs;
    }

    private static List<INPUT> TypeUnicodeChar(char c)
    {
        // Unicode 字符：KeyDown (Unicode) + KeyUp
        return new List<INPUT>
        {
            MakeUnicodeKeyDown(c),
            MakeUnicodeKeyUp(c)
        };
    }

    private static List<INPUT> TypeKeyDown(ushort vk)
    {
        return new List<INPUT> { MakeKeyInput(vk, true) };
    }

    private static List<INPUT> TypeKeyUp(ushort vk)
    {
        return new List<INPUT> { MakeKeyInput(vk, false) };
    }

    private const ushort VK_SHIFT = 0x10;
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_MENU = 0x12; // Alt
    private const ushort VK_V = 0x56;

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

    private static INPUT MakeUnicodeKeyDown(char c)
    {
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new INPUTUNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = 0,
                    wScan = c,
                    dwFlags = KEYEVENTF_UNICODE,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
    }

    private static INPUT MakeUnicodeKeyUp(char c)
    {
        return new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new INPUTUNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = 0,
                    wScan = c,
                    dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
    }

    /// <summary>
    /// 使用 SendInput 直接发送 Ctrl+V 到前台窗口
    /// </summary>
    public static void TypeCtrlV()
    {
        var inputs = new List<INPUT>
        {
            MakeKeyInput(VK_CONTROL, true),
            MakeKeyInput(VK_V, true),
            MakeKeyInput(VK_V, false),
            MakeKeyInput(VK_CONTROL, false)
        };
        SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
        LoggingService.Info("已发送 Ctrl+V（通过 InputTypingService）");
    }
}
