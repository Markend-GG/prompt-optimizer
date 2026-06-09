using System.ComponentModel;
using System.Runtime.InteropServices;

namespace PromptOptimizer.Windows.Services;

public sealed class ClipboardAutomationService
{
    private const uint ClipboardCantOpen = 0x800401D0;

    public async Task<string> CopySelectedTextAsync()
    {
        await WaitForModifierKeysReleasedAsync();
        await ClearClipboardAsync();
        SendCtrlShortcut(NativeMethods.VkC);

        for (var i = 0; i < 10; i++)
        {
            await Task.Delay(80);
            var text = await GetClipboardTextAsync();
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text;
            }
        }

        return "";
    }

    public async Task PasteTextAsync(string text)
    {
        await SetClipboardTextAsync(text);
        await Task.Delay(220);
        await WaitForModifierKeysReleasedAsync();
        SendCtrlShortcut(NativeMethods.VkV);
        await Task.Delay(360);
    }

    public string GetClipboardText()
    {
        try
        {
            return GetClipboardTextAsync().GetAwaiter().GetResult();
        }
        catch
        {
            return "";
        }
    }

    public async Task<string> GetClipboardTextAsync()
    {
        return await RetryClipboardAsync(() =>
            System.Windows.Clipboard.ContainsText()
                ? System.Windows.Clipboard.GetText()
                : "");
    }

    public void SetClipboardText(string text)
    {
        SetClipboardTextAsync(text).GetAwaiter().GetResult();
    }

    public async Task SetClipboardTextAsync(string text)
    {
        await RetryClipboardAsync(() =>
        {
            System.Windows.Clipboard.SetText(text);
            return true;
        });
    }

    private static async Task ClearClipboardAsync()
    {
        await RetryClipboardAsync(() =>
        {
            System.Windows.Clipboard.Clear();
            return true;
        });
    }

    private static async Task<T> RetryClipboardAsync<T>(Func<T> action)
    {
        Exception? last = null;

        for (var i = 0; i < 12; i++)
        {
            try
            {
                return action();
            }
            catch (COMException ex) when ((uint)ex.ErrorCode == ClipboardCantOpen)
            {
                last = ex;
                await Task.Delay(40 + i * 30);
            }
        }

        throw new InvalidOperationException("剪贴板正被其他程序占用，请稍后重试。", last);
    }

    private static void SendCtrlShortcut(byte key)
    {
        var inputs = new[]
        {
            KeyboardInput(NativeMethods.VkControl, false),
            KeyboardInput(key, false),
            KeyboardInput(key, true),
            KeyboardInput(NativeMethods.VkControl, true)
        };

        var sent = NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        if (sent == inputs.Length)
        {
            return;
        }

        ReleaseModifierKeys();
        var errorCode = Marshal.GetLastWin32Error();
        var systemMessage = errorCode == 0 ? "系统没有返回具体错误码。" : new Win32Exception(errorCode).Message;
        throw new InvalidOperationException(
            $"无法发送键盘快捷键。Windows 错误码：{errorCode}。{systemMessage} " +
            "请检查目标窗口权限、远程桌面/安全桌面、输入法或安全软件拦截。");
    }

    private static NativeMethods.INPUT KeyboardInput(byte key, bool keyUp) => new()
    {
        type = NativeMethods.InputKeyboard,
        u = new NativeMethods.InputUnion
        {
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = key,
                dwFlags = keyUp ? NativeMethods.KeyEventFKeyUp : 0
            }
        }
    };

    private static async Task WaitForModifierKeysReleasedAsync()
    {
        for (var i = 0; i < 24; i++)
        {
            if (!IsKeyDown(NativeMethods.VkControl) &&
                !IsKeyDown(NativeMethods.VkShift) &&
                !IsKeyDown(NativeMethods.VkAlt) &&
                !IsKeyDown(NativeMethods.VkLeftWin))
            {
                return;
            }

            await Task.Delay(25);
        }
    }

    private static bool IsKeyDown(byte key) => (NativeMethods.GetAsyncKeyState(key) & 0x8000) != 0;

    private static void ReleaseModifierKeys()
    {
        var inputs = new[]
        {
            KeyboardInput(NativeMethods.VkControl, true),
            KeyboardInput(NativeMethods.VkShift, true),
            KeyboardInput(NativeMethods.VkAlt, true),
            KeyboardInput(NativeMethods.VkLeftWin, true)
        };
        NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
    }
}
