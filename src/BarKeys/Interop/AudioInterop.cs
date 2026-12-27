using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace BarKeys.Interop;

/// <summary>Core Audio API の宣言</summary>
/// <remarks>未使用の関数も、並び順の維持のために必要</remarks>
internal static partial class AudioInterop
{
    internal const uint DeviceStateActive = 1;
    internal const uint ClassContextAll = 0x17;
    internal const uint StorageModeRead = 0;

    internal static readonly Guid DeviceEnumeratorId = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
    internal static readonly Guid PolicyConfigId = new("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");

    internal static readonly PropertyKey FriendlyNameKey = new()
    {
        FormatId = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
        PropertyId = 14,
    };

    internal enum DataFlow
    {
        Render,
        Capture,
    }

    internal enum DeviceRole
    {
        Console,
        Multimedia,
        Communications,
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    internal partial interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(DataFlow flow, uint stateMask, out IMMDeviceCollection devices);

        void GetDefaultAudioEndpoint(DataFlow flow, DeviceRole role, out IMMDevice device);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    internal partial interface IMMDeviceCollection
    {
        void GetCount(out uint count);

        void Item(uint index, out IMMDevice device);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    internal partial interface IMMDevice
    {
        void Activate(
            ref Guid interfaceId,
            uint classContext,
            nint parameters,
            [MarshalAs(UnmanagedType.Interface)] out object instance);

        void OpenPropertyStore(uint accessMode, out IPropertyStore properties);

        void GetId(out string id);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    internal partial interface IPropertyStore
    {
        void GetCount(out uint count);

        void GetAt(uint index, out PropertyKey key);

        void GetValue(ref PropertyKey key, out PropVariant value);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    internal partial interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(nint callback);

        void UnregisterControlChangeNotify(nint callback);

        void GetChannelCount(out uint count);

        void SetMasterVolumeLevel(float level, ref Guid context);

        void SetMasterVolumeLevelScalar(float level, ref Guid context);

        void GetMasterVolumeLevel(out float level);

        void GetMasterVolumeLevelScalar(out float level);

        void SetChannelVolumeLevel(uint channel, float level, ref Guid context);

        void SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);

        void GetChannelVolumeLevel(uint channel, out float level);

        void GetChannelVolumeLevelScalar(uint channel, out float level);

        void SetMute([MarshalAs(UnmanagedType.Bool)] bool isMuted, ref Guid context);

        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool isMuted);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
    internal partial interface IAudioSessionManager2
    {
        void GetAudioSessionControl(nint sessionId, uint flags, out nint session);

        void GetSimpleAudioVolume(nint sessionId, uint flags, out nint volume);

        void GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
    internal partial interface IAudioSessionEnumerator
    {
        void GetCount(out int count);

        void GetSession(int index, out IAudioSessionControl2 session);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D")]
    internal partial interface IAudioSessionControl2
    {
        void GetState(out int state);

        void GetDisplayName(out nint name);

        void SetDisplayName(nint name, ref Guid context);

        void GetIconPath(out nint path);

        void SetIconPath(nint path, ref Guid context);

        void GetGroupingParam(out Guid groupingId);

        void SetGroupingParam(ref Guid groupingId, ref Guid context);

        void RegisterAudioSessionNotification(nint notification);

        void UnregisterAudioSessionNotification(nint notification);

        void GetSessionIdentifier(out nint identifier);

        void GetSessionInstanceIdentifier(out nint identifier);

        void GetProcessId(out uint processId);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
    internal partial interface ISimpleAudioVolume
    {
        void SetMasterVolume(float level, ref Guid context);

        void GetMasterVolume(out float level);

        void SetMute([MarshalAs(UnmanagedType.Bool)] bool isMuted, ref Guid context);

        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool isMuted);
    }

    /// <summary>既定の機器の変更(非公開 API)</summary>
    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    internal partial interface IPolicyConfig
    {
        void GetMixFormat(nint device, nint format);

        void GetDeviceFormat(nint device, int isDefault, nint format);

        void ResetDeviceFormat(nint device);

        void SetDeviceFormat(nint device, nint endpointFormat, nint mixFormat);

        void GetProcessingPeriod(nint device, int isDefault, nint defaultPeriod, nint minimumPeriod);

        void SetProcessingPeriod(nint device, nint period);

        void GetShareMode(nint device, nint mode);

        void SetShareMode(nint device, nint mode);

        void GetPropertyValue(nint device, int isStore, nint key, nint value);

        void SetPropertyValue(nint device, int isStore, nint key, nint value);

        void SetDefaultEndpoint(string deviceId, DeviceRole role);
    }

    [DllImport("ole32.dll")]
    internal static extern int PropVariantClear(ref PropVariant value);

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyKey
    {
        public Guid FormatId;
        public uint PropertyId;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropVariant
    {
        public ushort Type;
        public ushort Reserved1;
        public ushort Reserved2;
        public ushort Reserved3;
        public nint Pointer;
        public nint Extra;
    }
}
