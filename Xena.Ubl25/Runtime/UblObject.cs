using System.Xml;

namespace Xena.Ubl25;

/// <summary>
/// The base of every class made from a type of the schemas: reads and writes its XML, compares by value and makes deep copies.
/// </summary>
public abstract class UblObject : IEquatable<UblObject>
{
    /// <summary>Reads the attributes and the content of the element the reader is on, and moves past its end.</summary>
    public void ReadXml(XmlReader reader)
    {
        if (reader.MoveToFirstAttribute())
        {
            do
            {
                if (reader.NamespaceURI == XmlNamespaces.Xmlns || reader.NamespaceURI == XmlNamespaces.Xsi)
                {
                    continue;
                }

                if (!ReadAttribute(reader))
                {
                    throw UblReadException.At(reader, $"The attribute {{{reader.NamespaceURI}}}{reader.LocalName} is not known here.");
                }
            }
            while (reader.MoveToNextAttribute());

            reader.MoveToElement();
        }

        if (reader.IsEmptyElement)
        {
            reader.Read();
            ReadText(string.Empty);
            return;
        }

        reader.Read();
        string? text = null;
        while (true)
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    if (!ReadElement(reader))
                    {
                        throw UblReadException.At(reader, $"The element {{{reader.NamespaceURI}}}{reader.LocalName} is not known here.");
                    }

                    continue;
                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                case XmlNodeType.Whitespace:
                case XmlNodeType.SignificantWhitespace:
                    if (IsMixed)
                    {
                        // Whitespace between the elements of a mixed content is layout, not text: left out (the writer indents)
                        if (!string.IsNullOrWhiteSpace(reader.Value))
                        {
                            ReadMixedText(reader.Value);
                        }
                    }
                    else
                    {
                        text = text is null ? reader.Value : text + reader.Value;
                    }

                    reader.Read();
                    continue;
                case XmlNodeType.EndElement:
                    reader.Read();
                    if (!IsMixed)
                    {
                        ReadText(text ?? string.Empty);
                    }

                    return;
                case XmlNodeType.None:
                    throw new UblReadException("The XML ends inside an element.");
                default:
                    reader.Read();
                    continue;
            }
        }
    }

    /// <summary>Writes this object as the element of the given name: the start tag, the attributes, the content and the end tag.</summary>
    public void WriteXml(XmlWriter writer, string localName, string namespaceUri) => WriteXml(writer, localName, namespaceUri, []);

    /// <summary>
    /// Writes this object as the element of the given name, declaring the namespaces (prefix, namespace; an empty prefix
    /// declares the default namespace) on it.
    /// </summary>
    public void WriteXml(XmlWriter writer, string localName, string namespaceUri, IEnumerable<KeyValuePair<string, string>> namespaces)
    {
        var declared = namespaces.ToList();
        var prefix = declared.FirstOrDefault(d => d.Value == namespaceUri).Key ?? XmlNamespaces.PrefixOf(namespaceUri, writer);
        writer.WriteStartElement(prefix, localName, namespaceUri);
        foreach (var (declaredPrefix, uri) in declared)
        {
            if (declaredPrefix.Length == 0)
            {
                writer.WriteAttributeString("xmlns", uri);
            }
            else if (declaredPrefix != prefix)
            {
                writer.WriteAttributeString("xmlns", declaredPrefix, XmlNamespaces.Xmlns, uri);
            }
        }

        WriteAttributes(writer);
        WriteContent(writer);
        writer.WriteEndElement();
    }

    /// <summary>Whether text and elements are mixed in the content (the text then goes to the content list).</summary>
    protected virtual bool IsMixed => false;

    /// <summary>Reads the attribute the reader is on; false if the attribute is not one of this type.</summary>
    protected virtual bool ReadAttribute(XmlReader reader) => false;

    /// <summary>Reads the element the reader is on and moves past it; false (the reader not moved) if the element is not one of this type.</summary>
    protected virtual bool ReadElement(XmlReader reader) => false;

    /// <summary>Takes the text of the element (the value of a simple content; whitespace of an element-only content).</summary>
    protected virtual void ReadText(string text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            throw new UblReadException($"Text is not allowed in the element of {GetType().Name}.");
        }
    }

    /// <summary>Takes a piece of text of a mixed content.</summary>
    protected virtual void ReadMixedText(string text)
    {
    }

    /// <summary>Writes the attributes of this object.</summary>
    protected virtual void WriteAttributes(XmlWriter writer)
    {
    }

    /// <summary>Writes the content (the value or the child elements) of this object.</summary>
    protected virtual void WriteContent(XmlWriter writer)
    {
    }

    /// <summary>Whether the members of this object equal those of the other one, of the same type.</summary>
    protected virtual bool MembersEqual(UblObject other) => true;

    /// <summary>Adds the members of this object to the hash code.</summary>
    protected virtual void HashMembers(ref HashCode hash)
    {
    }

    /// <summary>Replaces the lists and objects of a memberwise copy by their own copies.</summary>
    protected virtual void CopyMembersDeep()
    {
    }

    /// <summary>Makes a deep copy of this object.</summary>
    public UblObject CloneObject()
    {
        var copy = (UblObject)MemberwiseClone();
        copy.CopyMembersDeep();
        return copy;
    }

    /// <inheritdoc/>
    public bool Equals(UblObject? other) =>
        ReferenceEquals(this, other) || (other is not null && other.GetType() == GetType() && MembersEqual(other));

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as UblObject);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        hash.Add(GetType());
        HashMembers(ref hash);
        return hash.ToHashCode();
    }
}
