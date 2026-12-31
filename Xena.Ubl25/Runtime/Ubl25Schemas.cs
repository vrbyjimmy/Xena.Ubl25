namespace Xena.Ubl25;

/// <summary>The OASIS UBL 2.5 schemas embedded in this library (root <c>ubl25</c>: folders <c>common</c> and <c>maindoc</c>).</summary>
public static class Ubl25Schemas
{
    /// <summary>The name of the root of the UBL 2.5 schemas.</summary>
    public const string Root = "ubl25";

    /// <summary>The provider of the UBL 2.5 schemas.</summary>
    public static UblSchemaProvider Instance { get; } =
        new UblSchemaProvider().AddRoot(Root, typeof(Ubl25Schemas).Assembly, "Xena.Ubl25.Schemas/");

    /// <summary>The URI of a UBL 2.5 schema, e.g. <c>common/UBL-CommonAggregateComponents-2.5.xsd</c>.</summary>
    public static Uri SchemaUri(string path) => UblSchemaProvider.SchemaUri(Root, path);

    /// <summary>The schema of the common aggregate components.</summary>
    public static Uri CommonAggregateComponents => SchemaUri("common/UBL-CommonAggregateComponents-2.5.xsd");

    /// <summary>The schema of the common basic components.</summary>
    public static Uri CommonBasicComponents => SchemaUri("common/UBL-CommonBasicComponents-2.5.xsd");

    /// <summary>The schema of the common extension components.</summary>
    public static Uri CommonExtensionComponents => SchemaUri("common/UBL-CommonExtensionComponents-2.5.xsd");

    /// <summary>The schema of the common signature components (the UBL signature extension).</summary>
    public static Uri CommonSignatureComponents => SchemaUri("common/UBL-CommonSignatureComponents-2.5.xsd");

    /// <summary>The schema of the unqualified data types.</summary>
    public static Uri UnqualifiedDataTypes => SchemaUri("common/BDNDR-UnqualifiedDataTypes-1.1.xsd");

    /// <summary>The schema of the qualified data types.</summary>
    public static Uri QualifiedDataTypes => SchemaUri("common/UBL-QualifiedDataTypes-2.5.xsd");
}
