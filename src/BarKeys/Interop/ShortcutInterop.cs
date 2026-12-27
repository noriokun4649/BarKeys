using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace BarKeys.Interop;

/// <summary>ショートカットの読み取りに使う COM の宣言</summary>
/// <remarks>使う関数より後ろの宣言は省略</remarks>
internal static partial class ShortcutInterop
{
    private const int MaxPathLength = 1024;

    private static readonly Guid s_shellLinkId = new("00021401-0000-0000-C000-000000000046");

    /// <returns>リンク先。アプリやファイル以外を指すときは空</returns>
    public static string GetTargetPath(string shortcutPath)
    {
        IShellLink link = ComFactory.Create<IShellLink>(s_shellLinkId);
        ((IPersistFile)link).Load(shortcutPath, 0);
        nint buffer = Marshal.AllocHGlobal(MaxPathLength * sizeof(char));
        try
        {
            Marshal.WriteInt16(buffer, 0);
            link.GetPath(buffer, MaxPathLength, 0, 0);
            return Marshal.PtrToStringUni(buffer) ?? string.Empty;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [GeneratedComInterface]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    internal partial interface IShellLink
    {
        void GetPath(nint path, int length, nint findData, uint flags);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("0000010B-0000-0000-C000-000000000046")]
    internal partial interface IPersistFile
    {
        void GetClassID(out Guid classId);

        void IsDirty();

        void Load(string path, uint mode);
    }
}
