using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace BarKeys.Interop;

/// <summary>管理者権限の状態と、普段の権限での起動</summary>
internal static class Elevation
{
    private const uint TokenQuery = 0x0008;
    private const uint TokenForDuplicate = 0x000B;
    private const uint TokenForNewProcess = 0x018B;
    private const int ElevationTypeClass = 18;
    private const int PrimaryToken = 1;
    private const int ImpersonationLevel = 2;
    private const uint WaitTimeoutMs = 10_000;
    private const int StillActive = 259;

    /// <summary>CreateProcessWithTokenW の上限</summary>
    private const int MaxCommandLineLength = 1024;

    private enum ElevationType
    {
        Default = 1,
        Full = 2,
        Limited = 3,
    }

    public static bool IsElevated { get; } = Environment.IsPrivilegedProcess;

    /// <summary>同じアカウントのまま、確認画面で管理者になれるかどうか</summary>
    public static bool CanSwitch { get; } = GetElevationType() is ElevationType.Full or ElevationType.Limited;

    /// <summary>エクスプローラーと同じ普段の権限での起動</summary>
    /// <param name="arguments">先頭が実行ファイル</param>
    /// <param name="waitsForExit">終了の待機の有無</param>
    /// <returns>終了コード。待機しないときと、時間内に終わらないときは0</returns>
    public static int StartAsUser(IEnumerable<string> arguments, bool waitsForExit)
    {
        string commandLine = string.Join(' ', arguments.Select(Quote));
        if (commandLine.Length >= MaxCommandLineLength)
        {
            throw new InvalidOperationException("開く対象と引数が長すぎます。");
        }

        nint token = CreateUserToken();
        try
        {
            var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>() };
            var buffer = new StringBuilder(commandLine, MaxCommandLineLength);
            ThrowIfFailed(CreateProcessWithToken(token, 0, null, buffer, 0, 0, null, ref startup, out ProcessInfo process));
            try
            {
                return GetExitCode(process.Process, waitsForExit);
            }
            finally
            {
                NativeMethods.CloseHandle(process.Thread);
                NativeMethods.CloseHandle(process.Process);
            }
        }
        finally
        {
            NativeMethods.CloseHandle(token);
        }
    }

    /// <summary>Windows の規則に沿った引数の引用</summary>
    internal static string Quote(string argument)
    {
        var quoted = new StringBuilder("\"");
        int backslashCount = 0;
        foreach (char character in argument)
        {
            if (character == '\\')
            {
                backslashCount++;
                continue;
            }

            if (character == '"')
            {
                backslashCount = (backslashCount * 2) + 1;
            }

            quoted.Append('\\', backslashCount).Append(character);
            backslashCount = 0;
        }

        return quoted.Append('\\', backslashCount * 2).Append('"').ToString();
    }

    private static int GetExitCode(nint process, bool waitsForExit)
    {
        if (!waitsForExit)
        {
            return 0;
        }

        _ = WaitForSingleObject(process, WaitTimeoutMs);
        if (!GetExitCodeProcess(process, out int exitCode) || exitCode == StillActive)
        {
            return 0;
        }

        return exitCode;
    }

    private static nint CreateUserToken()
    {
        _ = NativeMethods.GetWindowThreadProcessId(GetShellWindow(), out uint processId);
        nint process = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, processId);
        ThrowIfFailed(process != 0);
        try
        {
            ThrowIfFailed(OpenProcessToken(process, TokenForDuplicate, out nint shellToken));
            try
            {
                ThrowIfFailed(DuplicateToken(shellToken, TokenForNewProcess, 0, ImpersonationLevel, PrimaryToken, out nint token));
                return token;
            }
            finally
            {
                NativeMethods.CloseHandle(shellToken);
            }
        }
        finally
        {
            NativeMethods.CloseHandle(process);
        }
    }

    private static ElevationType GetElevationType()
    {
        if (!OpenProcessToken(GetCurrentProcess(), TokenQuery, out nint token))
        {
            return ElevationType.Default;
        }

        try
        {
            if (!GetTokenInformation(token, ElevationTypeClass, out int type, sizeof(int), out _))
            {
                return ElevationType.Default;
            }

            return (ElevationType)type;
        }
        finally
        {
            NativeMethods.CloseHandle(token);
        }
    }

    private static void ThrowIfFailed(bool succeeded)
    {
        if (!succeeded)
        {
            throw new Win32Exception();
        }
    }

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();

    [DllImport("user32.dll")]
    private static extern nint GetShellWindow();

    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(nint handle, uint milliseconds);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(nint process, out int exitCode);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(nint process, uint access, out nint token);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(nint token, int informationClass, out int value, int size, out int returnedSize);

    [DllImport("advapi32.dll", SetLastError = true, EntryPoint = "DuplicateTokenEx")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DuplicateToken(nint token, uint access, nint attributes, int level, int type, out nint newToken);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "CreateProcessWithTokenW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessWithToken(
        nint token,
        uint logonFlags,
        string? applicationName,
        StringBuilder commandLine,
        uint creationFlags,
        nint environment,
        string? directory,
        ref StartupInfo startup,
        out ProcessInfo process);

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public nint Reserved;
        public nint Desktop;
        public nint Title;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int CharacterWidth;
        public int CharacterHeight;
        public int FillAttribute;
        public int Flags;
        public short ShowWindow;
        public short ReservedSize;
        public nint ReservedData;
        public nint StandardInput;
        public nint StandardOutput;
        public nint StandardError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public nint Process;
        public nint Thread;
        public int ProcessId;
        public int ThreadId;
    }
}
