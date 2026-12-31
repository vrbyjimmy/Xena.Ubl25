using System.Globalization;

namespace Xena.Ubl25;

/// <summary>Reads and writes the time zone part of the XML Schema dates and times.</summary>
internal static class XmlOffset
{
    public static (string Body, TimeSpan? Offset) Split(string value)
    {
        if (value.EndsWith('Z'))
        {
            return (value[..^1], TimeSpan.Zero);
        }

        if (value.Length > 6)
        {
            var sign = value[^6];
            if ((sign == '+' || sign == '-') && value[^3] == ':')
            {
                var hours = int.Parse(value.AsSpan(value.Length - 5, 2), NumberStyles.None, CultureInfo.InvariantCulture);
                var minutes = int.Parse(value.AsSpan(value.Length - 2, 2), NumberStyles.None, CultureInfo.InvariantCulture);
                var offset = new TimeSpan(hours, minutes, 0);
                return (value[..^6], sign == '-' ? -offset : offset);
            }
        }

        return (value, null);
    }

    public static string Format(TimeSpan? offset)
    {
        if (offset is not { } value)
        {
            return string.Empty;
        }

        if (value == TimeSpan.Zero)
        {
            return "Z";
        }

        var sign = value < TimeSpan.Zero ? '-' : '+';
        var abs = value.Duration();
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{abs.Hours:00}:{abs.Minutes:00}");
    }
}
