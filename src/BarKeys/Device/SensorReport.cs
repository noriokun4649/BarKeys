using System.Buffers.Binary;

namespace BarKeys.Device;

/// <summary>独自HIDのセンサー報告</summary>
/// <param name="Touched">キー1〜5の接触状態</param>
/// <param name="Led">LEDの光り方の番号</param>
public sealed record SensorReport(IReadOnlyList<bool> Touched, int Led)
{
    /// <summary>キー信号の直後の、接触前の測定値を除外する時間</summary>
    public const int SettleMs = 60;

    private const int ReportLength = 65;
    private const int FirstChannelOffset = 1;
    private const int ChannelLength = 7;
    private const int MeasuredOffset = 1;
    private const int BaselineOffset = 3;
    private const int LedOffset = 41;
    private const int TouchThreshold = 40;

    public static SensorReport? Parse(ReadOnlySpan<byte> report)
    {
        if (report.Length != ReportLength)
        {
            return null;
        }

        bool[] touched = new bool[BarKeyMap.KeyCount];
        for (int channel = 0; channel < touched.Length; channel++)
        {
            ReadOnlySpan<byte> data = report.Slice(FirstChannelOffset + (channel * ChannelLength), ChannelLength);
            if (data[0] != channel)
            {
                return null;
            }

            int measured = BinaryPrimitives.ReadUInt16BigEndian(data[MeasuredOffset..]);
            int baseline = BinaryPrimitives.ReadUInt16BigEndian(data[BaselineOffset..]);

            // キーと逆順のチャンネル番号
            touched[^(channel + 1)] = measured - baseline > TouchThreshold;
        }

        return new SensorReport(touched, report[LedOffset]);
    }
}
