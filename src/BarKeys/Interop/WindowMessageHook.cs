namespace BarKeys.Interop;

/// <summary>ウィンドウに届く通知の受け取り</summary>
internal sealed class WindowMessageHook : IDisposable
{
    private readonly nint _window;
    private readonly Handler _handler;

    /// <summary>GC による回収防止用の参照</summary>
    private readonly NativeMethods.SubclassProc _callback;

    public WindowMessageHook(nint window, Handler handler)
    {
        _window = window;
        _handler = handler;
        _callback = HandleMessage;
        NativeMethods.SetWindowSubclass(window, _callback, 0, 0);
    }

    /// <returns>標準の処理に代わる結果。null は標準の処理の実行</returns>
    public delegate nint? Handler(uint message, nint wParam, nint lParam);

    public void Dispose()
    {
        NativeMethods.RemoveWindowSubclass(_window, _callback, 0);
    }

    private nint HandleMessage(nint window, uint message, nint wParam, nint lParam, nuint id, nuint data)
    {
        return _handler(message, wParam, lParam) ?? NativeMethods.DefSubclassProc(window, message, wParam, lParam);
    }
}
