using System.Xml.Schema;

namespace Xena.Ubl.CodeGen;

/// <summary>How a simple value of the XML is held in C#.</summary>
internal sealed record ValueKind(string CsType, bool IsValueType, string Parse, string Format, string Default)
{
    public static ValueKind Of(XmlSchemaDatatype datatype, string runtime)
    {
        string R(string member) => $"global::{runtime}.UblXmlValue.{member}";
        ValueKind Struct(string type, string parse) => new(type, true, R(parse), R("Format"), "default");

        if (datatype.Variety != XmlSchemaDatatypeVariety.Atomic)
        {
            return new ValueKind("string", false, R("ParseString"), R("Format"), "string.Empty");
        }

        return datatype.TypeCode switch
        {
            XmlTypeCode.Boolean => Struct("bool", "ParseBoolean"),
            XmlTypeCode.Decimal => Struct("decimal", "ParseDecimal"),
            XmlTypeCode.Integer or XmlTypeCode.NonNegativeInteger or XmlTypeCode.PositiveInteger or XmlTypeCode.NonPositiveInteger
                or XmlTypeCode.NegativeInteger or XmlTypeCode.UnsignedLong => Struct("global::System.Numerics.BigInteger", "ParseInteger"),
            XmlTypeCode.Long or XmlTypeCode.UnsignedInt => Struct("long", "ParseLong"),
            XmlTypeCode.Int or XmlTypeCode.UnsignedShort => Struct("int", "ParseInt"),
            XmlTypeCode.Short or XmlTypeCode.UnsignedByte => Struct("short", "ParseShort"),
            XmlTypeCode.Byte => Struct("sbyte", "ParseByte"),
            XmlTypeCode.Float => Struct("float", "ParseFloat"),
            XmlTypeCode.Double => Struct("double", "ParseDouble"),
            XmlTypeCode.Date => Struct($"global::{runtime}.XmlOffsetDate", "ParseDate"),
            XmlTypeCode.Time => Struct($"global::{runtime}.XmlOffsetTime", "ParseTime"),
            XmlTypeCode.DateTime => Struct($"global::{runtime}.XmlOffsetDateTime", "ParseDateTime"),
            XmlTypeCode.Base64Binary => new ValueKind("byte[]", false, R("ParseBase64"), R("FormatBase64"), "[]"),
            XmlTypeCode.HexBinary => new ValueKind("byte[]", false, R("ParseHex"), R("FormatHex"), "[]"),
            _ => new ValueKind("string", false, R("ParseString"), R("Format"), "string.Empty"),
        };
    }
}
