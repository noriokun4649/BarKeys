using System.ComponentModel;
using BarKeys.Model;

namespace BarKeys.Actions;

/// <summary>割り当てられた動作の実行</summary>
public sealed class ActionRunner(IInputSender sender, ISystemController system)
{
    private const int MaxReleaseAttempts = 3;

    private static readonly TimeSpan s_keyHoldDuration = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan s_releaseRetryInterval = TimeSpan.FromMilliseconds(30);

    /// <summary>待機のないマクロによる入力の詰まりの防止</summary>
    private static readonly TimeSpan s_endlessInterval = TimeSpan.FromMilliseconds(10);

    /// <summary>出力の混在防止用の排他制御</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);
    private CancellationTokenSource? _macroCancellation;

    /// <summary>実行の失敗。引数は利用者向けの説明</summary>
    public event Action<string>? Failed;

    /// <summary>実行結果の通知。引数は利用者向けの説明</summary>
    public event Action<string>? Notified;

    /// <summary>再生中のマクロの停止</summary>
    /// <returns>停止対象の有無</returns>
    public bool CancelMacro()
    {
        if (_macroCancellation is not { } cancellation)
        {
            return false;
        }

        cancellation.Cancel();
        return true;
    }

    public async Task RunAsync(KeyAction action)
    {
        var cancellation = new CancellationTokenSource();
        if (action.Type == ActionType.Macro)
        {
            _macroCancellation = cancellation;
        }

        try
        {
            await Task.Run(() => RunExclusivelyAsync(action, cancellation.Token));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Failed?.Invoke(exception.Message);
        }
        finally
        {
            Interlocked.CompareExchange(ref _macroCancellation, null, cancellation);
        }
    }

    private void Open(KeyAction action)
    {
        string target = Environment.ExpandEnvironmentVariables(action.Value.Trim().Trim('"'));
        if (target.Length == 0)
        {
            throw new FormatException("開く対象が設定されていません。");
        }

        if (action.Activate && system.TryActivate(target))
        {
            return;
        }

        try
        {
            ShellLauncher.Open(target, action.Arguments);
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"開けませんでした: {target}({exception.Message})", exception);
        }
    }

    private async Task RunExclusivelyAsync(KeyAction action, CancellationToken token)
    {
        await _gate.WaitAsync(CancellationToken.None);
        try
        {
            await ExecuteAsync(action, token);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ExecuteAsync(KeyAction action, CancellationToken token)
    {
        switch (action.Type)
        {
            case ActionType.Hotkey:
                PressHotkey(action.Value);
                break;
            case ActionType.Text:
                TypeText(action);
                break;
            case ActionType.Open:
                Open(action);
                break;
            case ActionType.Macro:
                await PlayMacroAsync(action, token);
                break;
            case ActionType.Microphone:
                ToggleMicrophone();
                break;
            case ActionType.AppVolume:
                Notified?.Invoke(system.ChangeAppVolume(ParseVolumeChange(action.Value)));
                break;
            case ActionType.AudioOutput:
                Notified?.Invoke($"音の出力先: {system.SwitchOutput(action.Value)}");
                break;
        }
    }

    private static AppVolumeChange ParseVolumeChange(string value)
    {
        if (!Enum.TryParse(value, out AppVolumeChange change) || !Enum.IsDefined(change))
        {
            throw new FormatException("音量の操作が設定されていません。");
        }

        return change;
    }

    private void ToggleMicrophone()
    {
        string message = "マイク: オン";
        if (system.ToggleMicrophone())
        {
            message = "マイク: オフ(ミュート中)";
        }

        Notified?.Invoke(message);
    }

    private void PressHotkey(string text)
    {
        if (!KeyNames.TryParse(text, out Hotkey hotkey))
        {
            throw new FormatException($"ショートカットを解釈できません: {text}");
        }

        Press(hotkey);
    }

    private void TypeText(KeyAction action)
    {
        SendText(action.Value);
        if (action.Enter)
        {
            Press(new Hotkey([], VirtualKeys.Enter));
        }
    }

    private void SendText(string text)
    {
        sender.Text(TextTemplate.Expand(text, DateTime.Now, system.ReadClipboard));
    }

    private void Press(Hotkey hotkey)
    {
        if (hotkey.AllKeys.Any(KeyNames.IsWin))
        {
            PressWithWin([.. hotkey.AllKeys]);
            return;
        }

        var heldKeys = new Stack<int>();
        try
        {
            foreach (int virtualKey in hotkey.AllKeys)
            {
                heldKeys.Push(virtualKey);
                sender.Key(virtualKey, true);
            }

            Thread.Sleep(s_keyHoldDuration);
        }
        finally
        {
            ReleaseAll(heldKeys);
        }
    }

    /// <summary>Win を含む同時押しの一括送信</summary>
    /// <remarks>キー3(F16)の割り込みによる Win+F16(終了画面)の防止</remarks>
    private void PressWithWin(IReadOnlyList<int> virtualKeys)
    {
        try
        {
            sender.Chord(virtualKeys);
        }
        catch (InvalidOperationException)
        {
            ReleaseAll(virtualKeys.Reverse());
            throw;
        }
    }

    private void ReleaseAll(IEnumerable<int> virtualKeys)
    {
        foreach (int virtualKey in virtualKeys)
        {
            Release(virtualKey);
        }
    }

    private void Release(int virtualKey)
    {
        for (int attempt = 0; attempt < MaxReleaseAttempts; attempt++)
        {
            try
            {
                sender.Key(virtualKey, false);
                return;
            }
            catch (InvalidOperationException)
            {
                Thread.Sleep(s_releaseRetryInterval);
            }
        }

        Failed?.Invoke($"{KeyNames.GetName(virtualKey)} キーを離せませんでした。キーボードで同じキーを一度押してください。");
    }

    private async Task PlayMacroAsync(KeyAction action, CancellationToken token)
    {
        IReadOnlyList<MacroStep> steps = MacroScript.Parse(action.Value);
        if (steps.Count == 0)
        {
            return;
        }

        int repeat = Math.Clamp(action.Repeat, KeyAction.MinRepeat, KeyAction.MaxRepeat);
        var heldKeys = new List<int>();
        try
        {
            for (int count = 0; action.Endless || count < repeat; count++)
            {
                foreach (MacroStep step in steps)
                {
                    token.ThrowIfCancellationRequested();
                    await PlayStepAsync(step, heldKeys, token);
                }

                if (action.Endless)
                {
                    await Task.Delay(s_endlessInterval, token);
                    count = 0;
                }
            }
        }
        finally
        {
            ReleaseAll(Enumerable.Reverse(heldKeys).Distinct());
        }
    }

    private async Task PlayStepAsync(MacroStep step, List<int> heldKeys, CancellationToken token)
    {
        int virtualKey = step.Hotkey.Key;
        switch (step.Kind)
        {
            case MacroStepKind.Press:
                Press(step.Hotkey);
                break;
            case MacroStepKind.Down:
                heldKeys.Add(virtualKey);
                sender.Key(virtualKey, true);
                break;
            case MacroStepKind.Up:
                sender.Key(virtualKey, false);
                heldKeys.RemoveAll(key => key == virtualKey);
                break;
            case MacroStepKind.Wait:
                await Task.Delay(step.Duration, token);
                break;
            case MacroStepKind.Text:
                SendText(step.Text);
                break;
            case MacroStepKind.Click:
                sender.Click(step.IsRightClick);
                break;
        }
    }
}
