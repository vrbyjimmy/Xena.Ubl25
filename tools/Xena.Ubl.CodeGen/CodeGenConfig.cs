namespace Xena.Ubl.CodeGen;

/// <summary>What one run of the generator makes (read from a JSON file).</summary>
internal sealed class CodeGenConfig
{
    /// <summary>The folder of the schemas (relative to the config file).</summary>
    public string SchemaDirectory { get; set; } = string.Empty;

    /// <summary>The schemas loaded (relative to <see cref="SchemaDirectory"/>); their imports are loaded too.</summary>
    public List<string> Schemas { get; set; } = [];

    /// <summary>The folder the C# files are written to (relative to the config file); emptied first.</summary>
    public string OutputDirectory { get; set; } = string.Empty;

    /// <summary>The C# namespace of the runtime (UblObject, UblXmlValue…).</summary>
    public string RuntimeNamespace { get; set; } = string.Empty;

    /// <summary>XML namespace -> C# namespace of the classes generated here.</summary>
    public Dictionary<string, string> Namespaces { get; set; } = [];

    /// <summary>XML namespace -> C# namespace of classes generated elsewhere (referred to, not generated).</summary>
    public Dictionary<string, string> ExternalNamespaces { get; set; } = [];

    /// <summary>The schemas of documents (relative to <see cref="SchemaDirectory"/>, a folder/* takes its .xsd files): their global elements are documents.</summary>
    public List<string> DocumentSchemas { get; set; } = [];

    /// <summary>The C# namespace of the classes of the document schemas.</summary>
    public string DocumentsNamespace { get; set; } = string.Empty;

    /// <summary>The class of the document types and marshallers made (e.g. Ubl25).</summary>
    public string DocumentClassPrefix { get; set; } = string.Empty;

    /// <summary>The C# namespace of the document types and marshallers.</summary>
    public string DocumentClassNamespace { get; set; } = string.Empty;

    /// <summary>The path of a document schema as the runtime loads it, with {0} for the file name (e.g. maindoc/{0}).</summary>
    public string DocumentSchemaPath { get; set; } = "{0}";

    /// <summary>The code lists to make (none if null).</summary>
    public CodeListConfig? CodeLists { get; set; }

    /// <summary>The header comment of every file written.</summary>
    public string Header { get; set; } = string.Empty;
}
