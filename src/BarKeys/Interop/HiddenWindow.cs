using System.ComponentModel;

namespace BarKeys.Interop;

/// <summary>通知の受信専用の、画面に出ないウィンドウ</summary>
internal sealed class HiddenWindow : IDisposable
{
    private const string ClassName = "Static";

    private readonly WindowMessageHook _hook;

    /// <param name="name">ウィンドウの名前</param>
    /// <param name="handler">通知の処理</param>
    public HiddenWindow(string name, WindowMessageHook.Handler handler)
    {
        Handle = NativeMethods.CreateWindowEx(0, ClassName, name, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        if (Handle == 0)
        {
            throw new Win32Exception();
        }

        _hook = new WindowMessageHook(Handle, handler);
    }

    public nint Handle { get; }

    public void Dispose()
    {
        _hook.Dispose();
        NativeMethods.DestroyWindow(Handle);
    }
}
