using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace BarKeys.Interop;

/// <summary>Windows の COM オブジェクトの作成</summary>
internal static class ComFactory
{
    private const uint InProcessServer = 1;

    private static readonly Guid s_unknownId = new("00000000-0000-0000-C000-000000000046");
    private static readonly StrategyBasedComWrappers s_wrappers = new();

    public static T Create<T>(Guid classId)
    {
        Marshal.ThrowExceptionForHR(CoCreateInstance(classId, 0, InProcessServer, s_unknownId, out nint pointer));
        try
        {
            return (T)s_wrappers.GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None);
        }
        finally
        {
            Marshal.Release(pointer);
        }
    }

    [DllImport("ole32.dll")]
    private static extern int CoCreateInstance(in Guid classId, nint outer, uint context, in Guid interfaceId, out nint instance);
}
