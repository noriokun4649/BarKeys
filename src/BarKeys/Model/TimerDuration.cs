using System.Globalization;

namespace BarKeys.Model;

/// <summary>タイマーの時間の解析と表示</summary>
/// <example>3(3分)/ 1:30(1分30秒)</example>
public static class TimerDuration
{
    public const string Default = "3";

    private const char Separator = ':';
    private const string NoSeconds = "0";
    private const int MaxMinutes = 999;
    private const int SecondsPerMinute = 60;

    public static bool TryParse(string text, out TimeSpan duration)
    {
        duration = TimeSpan.Zero;
        (string minuteText, string secondText) = text.Trim().Split(Separator) switch
        {
            [string minutesOnly] => (minutesOnly, NoSeconds),
            [string first, string second] => (first, second),
            _ => (string.Empty, string.Empty),
        };
        if (!TryParseNumber(minuteText, out int minutes)
            || !TryParseNumber(secondText, out int seconds)
            || minutes > MaxMinutes
            || seconds >= SecondsPerMinute)
        {
            return false;
        }

        duration = new TimeSpan(0, minutes, seconds);
        return duration > TimeSpan.Zero;
    }

    /// <summary>「1分30秒」形式の表示</summary>
    public static string Display(TimeSpan duration)
    {
        string minutes = string.Empty;
        if (duration.TotalMinutes >= 1)
        {
            minutes = $"{(int)duration.TotalMinutes}分";
        }

        if (duration.Seconds == 0)
        {
            return minutes;
        }

        return $"{minutes}{duration.Seconds}秒";
    }

    /// <summary>残り時間の「分:秒」形式の表示。端数は切り上げ</summary>
    public static string DisplayRemaining(TimeSpan remaining)
    {
        int seconds = (int)Math.Ceiling(remaining.TotalSeconds);
        return $"{seconds / SecondsPerMinute}{Separator}{seconds % SecondsPerMinute:00}";
    }

    private static bool TryParseNumber(string text, out int number)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }
}
