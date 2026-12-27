using System.Runtime.InteropServices;
using BarKeys.Device;
using BarKeys.Interop;
using BarKeys.Model;
using static BarKeys.Interop.AudioInterop;

namespace BarKeys.Actions;

/// <summary>音の入出力機器とアプリの音量の操作</summary>
internal static class AudioDevices
{
    private const float VolumeStep = 0.05f;
    private const int PercentScale = 100;

    private static readonly DeviceRole[] s_allRoles = [DeviceRole.Console, DeviceRole.Multimedia, DeviceRole.Communications];

    /// <summary>使用できる出力先の一覧</summary>
    public static IReadOnlyList<AudioDevice> GetOutputs()
    {
        return
        [
            .. GetActiveDevices(DataFlow.Render)
                .Select(device => new AudioDevice(GetId(device), GetName(device)))
                .OrderBy(device => device.Name, StringComparer.CurrentCulture)
                .ThenBy(device => device.Id, StringComparer.Ordinal),
        ];
    }

    public static string SwitchOutput(string deviceId)
    {
        IReadOnlyList<AudioDevice> outputs = GetOutputs();
        if (outputs.Count == 0)
        {
            throw new InvalidOperationException("音の出力先が見つかりません。");
        }

        AudioDevice next = SelectOutput(outputs, GetDefaultOutputId(), deviceId)
            ?? throw new InvalidOperationException("設定した音の出力先が接続されていません。");

        // 非公開 API。Windows の更新による動作変更の可能性
        try
        {
            IPolicyConfig policy = ComFactory.Create<IPolicyConfig>(PolicyConfigId);
            foreach (DeviceRole role in s_allRoles)
            {
                policy.SetDefaultEndpoint(next.Id, role);
            }
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException)
        {
            throw new InvalidOperationException("この Windows では音の出力先を切り替えられませんでした。", exception);
        }

        return next.Name;
    }

    /// <summary>切替先の決定</summary>
    /// <returns>切替先。未接続の場合は null</returns>
    public static AudioDevice? SelectOutput(IReadOnlyList<AudioDevice> outputs, string currentId, string deviceId)
    {
        if (deviceId.Length > 0)
        {
            return outputs.FirstOrDefault(output => output.Id == deviceId);
        }

        return outputs.SkipWhile(output => output.Id != currentId).Skip(1).Concat(outputs).FirstOrDefault();
    }

    /// <summary>全マイクのミュートの切替</summary>
    /// <remarks>会議アプリが既定以外のマイクを使う場合の消し忘れ防止</remarks>
    public static bool ToggleMicrophones()
    {
        List<IAudioEndpointVolume> microphones =
            [.. GetActiveDevices(DataFlow.Capture).Select(Activate<IAudioEndpointVolume>)];
        if (microphones.Count == 0)
        {
            throw new InvalidOperationException("マイクが見つかりません。");
        }

        bool isMuted = microphones.Any(microphone => !IsMuted(microphone));
        Guid context = Guid.Empty;
        foreach (IAudioEndpointVolume microphone in microphones)
        {
            microphone.SetMute(isMuted, ref context);
        }

        return isMuted;
    }

    public static string ChangeAppVolume(string app, AppVolumeChange change)
    {
        List<ISimpleAudioVolume> volumes = [.. GetSessionVolumes(app)];
        if (volumes.Count == 0)
        {
            throw new InvalidOperationException($"{app} の音は見つかりません。音を鳴らしてからお試しください。");
        }

        Guid context = Guid.Empty;
        if (change == AppVolumeChange.Mute)
        {
            volumes[0].GetMute(out bool wasMuted);
            volumes.ForEach(volume => volume.SetMute(!wasMuted, ref context));
            return DescribeMute(app, !wasMuted);
        }

        volumes[0].GetMasterVolume(out float current);
        float level = GetNextLevel(current, change);
        volumes.ForEach(volume => volume.SetMasterVolume(level, ref context));
        return $"{app} の音量: {MathF.Round(level * PercentScale)}%";
    }

    public static float GetNextLevel(float current, AppVolumeChange change)
    {
        float step = VolumeStep;
        if (change == AppVolumeChange.Down)
        {
            step = -VolumeStep;
        }

        return Math.Clamp(current + step, 0, 1);
    }

    private static string DescribeMute(string app, bool isMuted)
    {
        if (isMuted)
        {
            return $"{app} をミュートしました";
        }

        return $"{app} のミュートを解除しました";
    }

    private static IEnumerable<ISimpleAudioVolume> GetSessionVolumes(string app)
    {
        foreach (IMMDevice device in GetActiveDevices(DataFlow.Render))
        {
            Activate<IAudioSessionManager2>(device).GetSessionEnumerator(out IAudioSessionEnumerator sessions);
            sessions.GetCount(out int count);
            for (int index = 0; index < count; index++)
            {
                sessions.GetSession(index, out IAudioSessionControl2 session);
                session.GetProcessId(out uint processId);
                if (string.Equals(ForegroundWatcher.GetProcessName(processId), app, StringComparison.OrdinalIgnoreCase))
                {
                    yield return (ISimpleAudioVolume)session;
                }
            }
        }
    }

    private static IEnumerable<IMMDevice> GetActiveDevices(DataFlow flow)
    {
        CreateEnumerator().EnumAudioEndpoints(flow, DeviceStateActive, out IMMDeviceCollection devices);
        devices.GetCount(out uint count);
        for (uint index = 0; index < count; index++)
        {
            devices.Item(index, out IMMDevice device);
            yield return device;
        }
    }

    private static IMMDeviceEnumerator CreateEnumerator()
    {
        return ComFactory.Create<IMMDeviceEnumerator>(DeviceEnumeratorId);
    }

    private static string GetDefaultOutputId()
    {
        CreateEnumerator().GetDefaultAudioEndpoint(DataFlow.Render, DeviceRole.Multimedia, out IMMDevice device);
        return GetId(device);
    }

    private static string GetId(IMMDevice device)
    {
        device.GetId(out string id);
        return id;
    }

    private static string GetName(IMMDevice device)
    {
        device.OpenPropertyStore(StorageModeRead, out IPropertyStore properties);
        PropertyKey key = FriendlyNameKey;
        properties.GetValue(ref key, out PropVariant value);
        try
        {
            return Marshal.PtrToStringUni(value.Pointer) ?? string.Empty;
        }
        finally
        {
            PropVariantClear(ref value);
        }
    }

    private static bool IsMuted(IAudioEndpointVolume volume)
    {
        volume.GetMute(out bool isMuted);
        return isMuted;
    }

    private static T Activate<T>(IMMDevice device)
    {
        Guid interfaceId = typeof(T).GUID;
        device.Activate(ref interfaceId, ClassContextAll, 0, out object instance);
        return (T)instance;
    }
}
