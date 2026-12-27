using System.ComponentModel;
using BarKeys.Actions;
using BarKeys.Model;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace BarKeys;

/// <summary>起動の入口</summary>
public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var options = CommandLineOptions.Parse(args);
        if (options.OpenTarget is not null)
        {
            return Open(options.OpenTarget, options.OpenArguments);
        }

        if (options.RequestsExit)
        {
            SingleInstance.ExitRunning(options.IsTest);
            return 0;
        }

        if (options.PreviousProcessId is { } processId)
        {
            SingleInstance.WaitForExit(processId);
        }
        else if (TrySwitchToAdmin(options, args))
        {
            return 0;
        }

        using var instance = new SingleInstance(options.IsTest);
        if (instance.IsFirst)
        {
            Run(options, instance);
        }
        else
        {
            instance.ShowRunning();
        }

        return 0;
    }

    /// <summary>設定に合わせた、管理者としての起動し直し。起動済みの BarKeys があるときは対象外</summary>
    private static bool TrySwitchToAdmin(CommandLineOptions options, string[] args)
    {
        using (var instance = new SingleInstance(options.IsTest))
        {
            if (!instance.IsFirst)
            {
                return false;
            }
        }

        return new AdminMode(options.FolderPath).TrySwitchOnStart(args);
    }

    private static void Run(CommandLineOptions options, SingleInstance instance)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(parameters =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App(options, instance);
        });
    }

    /// <summary>管理者で実行中の BarKeys から頼まれた、普段の権限での起動</summary>
    /// <returns>Windows のエラー番号。成功は0</returns>
    private static int Open(string target, string arguments)
    {
        try
        {
            ShellLauncher.OpenDirectly(target, arguments);
            return 0;
        }
        catch (Win32Exception exception)
        {
            return exception.NativeErrorCode;
        }
    }
}
