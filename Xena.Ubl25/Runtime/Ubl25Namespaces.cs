namespace Xena.Ubl25;

/// <summary>The namespaces of UBL 2.5 and the prefixes written for them.</summary>
public static class Ubl25Namespaces
{
    /// <summary>Common aggregate components (cac).</summary>
    public const string Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    /// <summary>Common basic components (cbc).</summary>
    public const string Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>Common extension components (ext).</summary>
    public const string Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";

    /// <summary>Common signature components (sig).</summary>
    public const string Sig = "urn:oasis:names:specification:ubl:schema:xsd:CommonSignatureComponents-2";

    /// <summary>Signature aggregate components (sac).</summary>
    public const string Sac = "urn:oasis:names:specification:ubl:schema:xsd:SignatureAggregateComponents-2";

    /// <summary>Signature basic components (sbc).</summary>
    public const string Sbc = "urn:oasis:names:specification:ubl:schema:xsd:SignatureBasicComponents-2";

    /// <summary>Unqualified data types of the OASIS Business Document Naming and Design Rules (udt).</summary>
    public const string Udt = "urn:oasis:names:specification:bdndr:schema:xsd:UnqualifiedDataTypes-1";

    /// <summary>Qualified data types (qdt).</summary>
    public const string Qdt = "urn:oasis:names:specification:ubl:schema:xsd:QualifiedDataTypes-2";

    /// <summary>Core component types of UN/CEFACT (ccts-cct).</summary>
    public const string CctsCct = "urn:un:unece:uncefact:data:specification:CoreComponentTypeSchemaModule:2";

    /// <summary>XML Signature (ds).</summary>
    public const string Ds = "http://www.w3.org/2000/09/xmldsig#";

    /// <summary>XML Signature 1.1 (dsig11).</summary>
    public const string Dsig11 = "http://www.w3.org/2009/xmldsig11#";

    /// <summary>XAdES 1.3.2 (xades).</summary>
    public const string XAdES132 = "http://uri.etsi.org/01903/v1.3.2#";

    /// <summary>XAdES 1.4.1 (xades141).</summary>
    public const string XAdES141 = "http://uri.etsi.org/01903/v1.4.1#";

    /// <summary>The prefixes of the namespaces (prefix, namespace), declared on the root of every document written.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Prefixes { get; } =
    [
        new("cac", Cac),
        new("cbc", Cbc),
        new("ext", Ext),
    ];

    private static readonly Dictionary<string, string> PrefixByNamespace = new(StringComparer.Ordinal)
    {
        [Cac] = "cac",
        [Cbc] = "cbc",
        [Ext] = "ext",
        [Sig] = "sig",
        [Sac] = "sac",
        [Sbc] = "sbc",
        [Udt] = "udt",
        [Qdt] = "qdt",
        [CctsCct] = "ccts-cct",
        [Ds] = "ds",
        [Dsig11] = "dsig11",
        [XAdES132] = "xades",
        [XAdES141] = "xades141",
    };

    /// <summary>The prefix of a namespace of UBL 2.5, null for another one.</summary>
    public static string? PrefixOf(string namespaceUri) => PrefixByNamespace.GetValueOrDefault(namespaceUri);
}
