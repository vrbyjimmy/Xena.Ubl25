using System.Xml;

namespace Xena.Ubl25;

/// <summary>
/// One element of an ordered content (a repeated choice, a mixed content): its name and its value - an object of a schema type,
/// a simple value (string, decimal, byte[]…) or an <see cref="XmlElement"/> of a wildcard.
/// </summary>
/// <param name="Name">The name of the element.</param>
/// <param name="Value">The value of the element.</param>
public sealed record XmlChoiceItem(XmlQualifiedName Name, object Value);
