using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;

namespace BarKeys;

/// <summary>二重起動の防止と、起動済みのアプリへの指示</summary>
public sealed class SingleInstance : IDisposable
{
    private const string ShowSignalName = "BarKeys.Show";
    private const string ExitSignalName = "BarKeys.Exit";
    private const string TestSuffix = ".Test";

    private static readonly TimeSpan s_exitTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan s_exitCheckInterval = TimeSpan.FromMilliseconds(50);

    private readonly EventWaitHandle _showSignal;
    private readonly EventWaitHandle _exitSignal;

    /// <param name="isTest">常用のアプリとの分離の有無</param>
    public SingleInstance(bool isTest)
    {
        _showSignal = CreateSignal(ShowSignalName, isTest, out bool isFirst);
        _exitSignal = CreateSignal(ExitSignalName, isTest, out _);
        IsFirst = isFirst;
    }

    public bool IsFirst { get; }

    /// <summary>起動済みのアプリの終了と完了の待機</summary>
    public static void ExitRunning(bool isTest)
    {
        if (!EventWaitHandle.TryOpenExisting(GetSignalName(ExitSignalName, isTest), out EventWaitHandle? signal))
        {
            return;
        }

        using (signal)
        {
            signal.Set();
        }

        WaitForOtherProcesses();
    }

    /// <summary>終了の待機。管理者で実行中の相手も待てるよう、存在の確認による方式</summary>
    public static void WaitForExit(int processId)
    {
        var elapsed = Stopwatch.StartNew();
        while (IsRunning(processId) && elapsed.Elapsed < s_exitTimeout)
        {
            Thread.Sleep(s_exitCheckInterval);
        }
    }

    public void ShowRunning()
    {
        _showSignal.Set();
    }

    public void Listen(Action show, Action exit)
    {
        Register(_showSignal, show);
        Register(_exitSignal, exit);
    }

    public void Dispose()
    {
        _showSignal.Dispose();
        _exitSignal.Dispose();
    }

    private static string GetSignalName(string name, bool isTest)
    {
        if (isTest)
        {
            return name + TestSuffix;
        }

        return name;
    }

    private static EventWaitHandle CreateSignal(string name, bool isTest, out bool isNew)
    {
        // 管理者で実行中でも、普段の権限からの指示を受け取るための許可
        using var identity = WindowsIdentity.GetCurrent();
        var security = new EventWaitHandleSecurity();
        security.AddAccessRule(new EventWaitHandleAccessRule(
            identity.User!,
            EventWaitHandleRights.FullControl,
            AccessControlType.Allow));
        return EventWaitHandleAcl.Create(
            false,
            EventResetMode.AutoReset,
            GetSignalName(name, isTest),
            out isNew,
            security);
    }

    private static void Register(EventWaitHandle signal, Action action)
    {
        ThreadPool.RegisterWaitForSingleObject(
            signal,
            (_, _) => action(),
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);
    }

    private static void WaitForOtherProcesses()
    {
        using var current = Process.GetCurrentProcess();
        List<int> processIds = [];
        foreach (Process process in Process.GetProcessesByName(current.ProcessName))
        {
            using (process)
            {
                if (process.Id != current.Id && process.SessionId == current.SessionId)
                {
                    processIds.Add(process.Id);
                }
            }
        }

        processIds.ForEach(WaitForExit);
    }

    private static bool IsRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
