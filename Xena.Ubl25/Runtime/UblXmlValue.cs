using System.ComponentModel;
using System.Globalization;
using System.Numerics;
using System.Xml;

namespace Xena.Ubl25;

/// <summary>Reads and writes the simple values of the XML (used by the generated classes).</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class UblXmlValue
{
    public static bool ParseBoolean(string text) => text.Trim() switch
    {
        "true" or "1" => true,
        "false" or "0" => false,
        _ => throw new FormatException($"'{text}' is not an xsd:boolean."),
    };

    public static string Format(bool value) => value ? "true" : "false";

    public static decimal ParseDecimal(string text) =>
        decimal.Parse(text.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    public static string Format(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    public static BigInteger ParseInteger(string text) =>
        BigInteger.Parse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

    public static string Format(BigInteger value) => value.ToString(CultureInfo.InvariantCulture);

    public static long ParseLong(string text) => XmlConvert.ToInt64(text.Trim());

    public static string Format(long value) => XmlConvert.ToString(value);

    public static int ParseInt(string text) => XmlConvert.ToInt32(text.Trim());

    public static string Format(int value) => XmlConvert.ToString(value);

    public static short ParseShort(string text) => XmlConvert.ToInt16(text.Trim());

    public static string Format(short value) => XmlConvert.ToString(value);

    public static sbyte ParseByte(string text) => XmlConvert.ToSByte(text.Trim());

    public static string Format(sbyte value) => XmlConvert.ToString(value);

    public static double ParseDouble(string text) => XmlConvert.ToDouble(text.Trim());

    public static string Format(double value) => XmlConvert.ToString(value);

    public static float ParseFloat(string text) => XmlConvert.ToSingle(text.Trim());

    public static string Format(float value) => XmlConvert.ToString(value);

    public static byte[] ParseBase64(string text)
    {
        var compact = string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
        return Convert.FromBase64String(compact);
    }

    public static string FormatBase64(byte[] value) => Convert.ToBase64String(value);

    public static byte[] ParseHex(string text) => Convert.FromHexString(text.Trim());

    public static string FormatHex(byte[] value) => Convert.ToHexString(value);

    public static XmlOffsetDate ParseDate(string text) => XmlOffsetDate.Parse(text);

    public static string Format(XmlOffsetDate value) => value.ToString();

    public static XmlOffsetTime ParseTime(string text) => XmlOffsetTime.Parse(text);

    public static string Format(XmlOffsetTime value) => value.ToString();

    public static XmlOffsetDateTime ParseDateTime(string text) => XmlOffsetDateTime.Parse(text);

    public static string Format(XmlOffsetDateTime value) => value.ToString();

    public static string ParseString(string text) => text;

    public static string Format(string value) => value;

    /// <summary>Reads the text of a simple element the reader is on and moves past its end.</summary>
    public static string ReadElementText(XmlReader reader)
    {
        if (reader.MoveToFirstAttribute())
        {
            do
            {
                if (reader.NamespaceURI != XmlNamespaces.Xmlns && reader.NamespaceURI != XmlNamespaces.Xsi)
                {
                    throw UblReadException.At(reader, $"The attribute {{{reader.NamespaceURI}}}{reader.LocalName} is not known here.");
                }
            }
            while (reader.MoveToNextAttribute());

            reader.MoveToElement();
        }

        return reader.ReadElementContentAsString();
    }

    /// <summary>Reads the element the reader is on as an <see cref="XmlElement"/> and moves past its end.</summary>
    public static XmlElement ReadAnyElement(XmlReader reader)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        return (XmlElement)document.ReadNode(reader)!;
    }

    /// <summary>Writes an element of a simple value.</summary>
    public static void WriteElement(XmlWriter writer, string localName, string namespaceUri, string value)
    {
        writer.WriteStartElement(XmlNamespaces.PrefixOf(namespaceUri, writer), localName, namespaceUri);
        writer.WriteString(value);
        writer.WriteEndElement();
    }

    /// <summary>Writes an attribute.</summary>
    public static void WriteAttribute(XmlWriter writer, string localName, string namespaceUri, string value)
    {
        if (namespaceUri.Length == 0)
        {
            writer.WriteAttributeString(localName, value);
        }
        else
        {
            writer.WriteAttributeString(XmlNamespaces.PrefixOf(namespaceUri, writer), localName, namespaceUri, value);
        }
    }

    /// <summary>Reads the element the reader is on into the object and moves past its end.</summary>
    public static T ReadObject<T>(T value, XmlReader reader)
        where T : UblObject
    {
        value.ReadXml(reader);
        return value;
    }

    /// <summary>Adds a member to a hash code (byte arrays and XML nodes, compared by content, are left out).</summary>
    public static void AddHash<T>(ref HashCode hash, T value)
    {
        if (value is not byte[] and not XmlNode)
        {
            hash.Add(value);
        }
    }

    public static bool ListsEqual<T>(List<T> left, List<T> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            if (!ValuesEqual(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    public static bool ValuesEqual<T>(T left, T right) => (object?)left switch
    {
        null => right is null,
        byte[] bytes => right is byte[] other && bytes.AsSpan().SequenceEqual(other),
        XmlNode node => right is XmlNode other && node.OuterXml == other.OuterXml,
        XmlChoiceItem item => right is XmlChoiceItem other && item.Name == other.Name && ValuesEqual(item.Value, other.Value),
        _ => EqualityComparer<T>.Default.Equals(left, right),
    };

    public static List<T> CopyList<T>(List<T> list) => list.ConvertAll(CopyValue);

    public static T CopyValue<T>(T value) => (object?)value switch
    {
        UblObject obj => (T)(object)obj.CloneObject(),
        byte[] bytes => (T)(object)bytes.ToArray(),
        XmlNode node => (T)(object)node.CloneNode(true),
        XmlChoiceItem item => (T)(object)(item with { Value = CopyValue(item.Value) }),
        _ => value,
    };
}
