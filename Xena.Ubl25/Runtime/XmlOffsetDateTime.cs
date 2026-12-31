using System.Globalization;

namespace Xena.Ubl25;

/// <summary>An <c>xsd:dateTime</c>: a date and time with its optional time zone offset, as written in the XML.</summary>
/// <param name="DateTime">The date and time (of the kind Unspecified: the local time of the offset).</param>
/// <param name="Offset">The time zone offset, null if the XML has none.</param>
public readonly record struct XmlOffsetDateTime(DateTime DateTime, TimeSpan? Offset = null)
{
    private static readonly string[] Formats = ["yyyy'-'MM'-'dd'T'HH':'mm':'ss", "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'FFFFFFF"];

    /// <summary>Makes a date and time without a time zone (a UTC <see cref="System.DateTime"/> gets the offset 0).</summary>
    public static implicit operator XmlOffsetDateTime(DateTime dateTime) =>
        dateTime.Kind == DateTimeKind.Utc
            ? new XmlOffsetDateTime(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified), TimeSpan.Zero)
            : new XmlOffsetDateTime(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified));

    /// <summary>Makes a date and time with the offset of the <see cref="DateTimeOffset"/>.</summary>
    public static implicit operator XmlOffsetDateTime(DateTimeOffset dateTime) => new(dateTime.DateTime, dateTime.Offset);

    /// <summary>The <see cref="DateTimeOffset"/> of this value; a value without an offset is taken as UTC.</summary>
    public DateTimeOffset ToDateTimeOffset() => new(DateTime, Offset ?? TimeSpan.Zero);

    /// <summary>Reads the lexical form of <c>xsd:dateTime</c> (<c>2026-12-31T10:15:00</c>, with fractions of a second and an offset).</summary>
    public static XmlOffsetDateTime Parse(string text)
    {
        var value = text.Trim();
        var (body, offset) = XmlOffset.Split(value);
        var addDay = false;
        var t = body.IndexOf('T', StringComparison.Ordinal);
        if (t > 0 && body.AsSpan(t + 1).StartsWith("24:00:00", StringComparison.Ordinal))
        {
            body = body[..t] + "T00:00:00";
            addDay = true;
        }

        var fraction = body.IndexOf('.', StringComparison.Ordinal);
        if (fraction >= 0 && body.Length - fraction - 1 > 7)
        {
            body = body[..(fraction + 8)];
        }

        if (!System.DateTime.TryParseExact(body, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateTime))
        {
            throw new FormatException($"'{text}' is not an xsd:dateTime.");
        }

        return new XmlOffsetDateTime(addDay ? dateTime.AddDays(1) : dateTime, offset);
    }

    /// <summary>The lexical form of <c>xsd:dateTime</c>.</summary>
    public override string ToString() =>
        DateTime.ToString(DateTime.Ticks % TimeSpan.TicksPerSecond == 0 ? Formats[0] : Formats[1], CultureInfo.InvariantCulture)
        + XmlOffset.Format(Offset);
}
