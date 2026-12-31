using System.Globalization;

namespace Xena.Ubl25;

/// <summary>An <c>xsd:date</c>: a date with its optional time zone offset, as written in the XML.</summary>
/// <param name="Date">The date.</param>
/// <param name="Offset">The time zone offset, null if the XML has none.</param>
public readonly record struct XmlOffsetDate(DateOnly Date, TimeSpan? Offset = null)
{
    /// <summary>Makes a date without a time zone.</summary>
    public static implicit operator XmlOffsetDate(DateOnly date) => new(date);

    /// <summary>Makes a date from the date part of a <see cref="DateTime"/>, without a time zone.</summary>
    public static XmlOffsetDate FromDateTime(DateTime dateTime) => new(DateOnly.FromDateTime(dateTime));

    /// <summary>Reads the lexical form of <c>xsd:date</c> (<c>2026-12-31</c>, <c>2026-12-31Z</c>, <c>2026-12-31+01:00</c>).</summary>
    public static XmlOffsetDate Parse(string text)
    {
        var value = text.Trim();
        var (body, offset) = XmlOffset.Split(value);
        if (!DateOnly.TryParseExact(body, "yyyy'-'MM'-'dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new FormatException($"'{text}' is not an xsd:date.");
        }

        return new XmlOffsetDate(date, offset);
    }

    /// <summary>The lexical form of <c>xsd:date</c>.</summary>
    public override string ToString() =>
        Date.ToString("yyyy'-'MM'-'dd", CultureInfo.InvariantCulture) + XmlOffset.Format(Offset);
}
