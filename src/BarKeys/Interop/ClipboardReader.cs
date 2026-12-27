using System.Runtime.InteropServices;

namespace BarKeys.Interop;

/// <summary>クリップボードの文字の読み取り</summary>
internal static class ClipboardReader
{
    private const uint UnicodeText = 13;
    private const int MaxAttempts = 10;
    private const int RetryIntervalMs = 50;

    /// <returns>文字がないときは空。ほかのアプリが使用中のときは null</returns>
    public static string? Read()
    {
        if (!TryOpen())
        {
            return null;
        }

        try
        {
            nint data = GetClipboardData(UnicodeText);
            nint text = 0;
            if (data != 0)
            {
                text = GlobalLock(data);
            }

            if (text == 0)
            {
                return string.Empty;
            }

            try
            {
                return Marshal.PtrToStringUni(text) ?? string.Empty;
            }
            finally
            {
                GlobalUnlock(data);
            }
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static bool TryOpen()
    {
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (OpenClipboard(0))
            {
                return true;
            }

            Thread.Sleep(RetryIntervalMs);
        }

        return false;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenClipboard(nint owner);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    private static extern nint GetClipboardData(uint format);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalLock(nint handle);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(nint handle);
}
