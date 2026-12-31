using System.Xml;

namespace Xena.Ubl25;

/// <summary>The namespaces of XML itself and the prefixes written for the namespaces of the schemas.</summary>
internal static class XmlNamespaces
{
    public const string Xmlns = "http://www.w3.org/2000/xmlns/";
    public const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";
    public const string Xml = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The prefix to write for the namespace: the one in scope, else the one of <see cref="Ubl25Namespaces"/>.</summary>
    public static string? PrefixOf(string namespaceUri, XmlWriter writer)
    {
        if (namespaceUri.Length == 0)
        {
            return string.Empty;
        }

        var inScope = writer.LookupPrefix(namespaceUri);
        if (inScope is not null)
        {
            return inScope;
        }

        return Ubl25Namespaces.PrefixOf(namespaceUri);
    }
}
