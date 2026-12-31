using System.Globalization;

namespace Xena.Ubl25;

/// <summary>An <c>xsd:time</c>: a time of day with its optional time zone offset, as written in the XML.</summary>
/// <param name="Time">The time of day.</param>
/// <param name="Offset">The time zone offset, null if the XML has none.</param>
public readonly record struct XmlOffsetTime(TimeOnly Time, TimeSpan? Offset = null)
{
    private static readonly string[] Formats = ["HH':'mm':'ss", "HH':'mm':'ss'.'FFFFFFF"];

    /// <summary>Makes a time without a time zone.</summary>
    public static implicit operator XmlOffsetTime(TimeOnly time) => new(time);

    /// <summary>Reads the lexical form of <c>xsd:time</c> (<c>10:15:00</c>, <c>10:15:00.5Z</c>, <c>10:15:00+01:00</c>).</summary>
    public static XmlOffsetTime Parse(string text)
    {
        var value = text.Trim();
        var (body, offset) = XmlOffset.Split(value);
        if (body.StartsWith("24:00:00", StringComparison.Ordinal))
        {
            return new XmlOffsetTime(TimeOnly.MinValue, offset);
        }

        var fraction = body.IndexOf('.', StringComparison.Ordinal);
        if (fraction >= 0 && body.Length - fraction - 1 > 7)
        {
            body = body[..(fraction + 8)];
        }

        if (!TimeOnly.TryParseExact(body, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            throw new FormatException($"'{text}' is not an xsd:time.");
        }

        return new XmlOffsetTime(time, offset);
    }

    /// <summary>The lexical form of <c>xsd:time</c>.</summary>
    public override string ToString() =>
        Time.ToString(Time.Ticks % TimeSpan.TicksPerSecond == 0 ? Formats[0] : Formats[1], CultureInfo.InvariantCulture)
        + XmlOffset.Format(Offset);
}
