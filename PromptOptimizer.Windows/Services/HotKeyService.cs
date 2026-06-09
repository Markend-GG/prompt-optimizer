using System.Windows.Interop;
using PromptOptimizer.Windows.Models;

namespace PromptOptimizer.Windows.Services;

public sealed class HotKeyService : IDisposable
{
    private const int HotKeyId = 0x504F;
    private HwndSource? _source;
    private bool _registered;

    public event EventHandler? HotKeyPressed;

    public void Register(IntPtr windowHandle, AppSettings settings)
    {
        Dispose();
        _source = HwndSource.FromHwnd(windowHandle);
        _source?.AddHook(WndProc);
        _registered = NativeMethods.RegisterHotKey(
            windowHandle,
            HotKeyId,
            settings.HotKeyModifiers,
            settings.HotKeyVirtualKey);
    }

    public void Dispose()
    {
        if (_source is not null)
        {
            if (_registered)
            {
                NativeMethods.UnregisterHotKey(_source.Handle, HotKeyId);
                _registered = false;
            }

            _source.RemoveHook(WndProc);
            _source = null;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmHotKey && wParam.ToInt32() == HotKeyId)
        {
            handled = true;
            HotKeyPressed?.Invoke(this, EventArgs.Empty);
        }

        return IntPtr.Zero;
    }
}
