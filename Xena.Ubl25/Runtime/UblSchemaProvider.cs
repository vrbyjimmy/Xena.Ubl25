using System.Collections.Concurrent;
using System.Reflection;
using System.Xml;
using System.Xml.Schema;

namespace Xena.Ubl25;

/// <summary>
/// Loads the XML schemas embedded in assemblies and compiles them into schema sets, kept for later use.
/// A schema is named by a URI <c>xena-schema://&lt;root&gt;/&lt;path&gt;</c>; each root is a folder of resources of an assembly.
/// </summary>
public class UblSchemaProvider
{
    /// <summary>The scheme of the URIs of the embedded schemas.</summary>
    public const string Scheme = "xena-schema";

    private readonly Dictionary<string, (Assembly Assembly, Dictionary<string, string> Resources)> _roots = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Lazy<XmlSchemaSet>> _sets = new(StringComparer.Ordinal);

    /// <summary>Makes a provider without roots.</summary>
    public UblSchemaProvider()
    {
    }

    /// <summary>Makes a provider with the roots of another one.</summary>
    public UblSchemaProvider(UblSchemaProvider other)
    {
        foreach (var root in other._roots)
        {
            _roots[root.Key] = root.Value;
        }
    }

    /// <summary>
    /// Adds a root: the embedded resources of the assembly whose logical names start with the prefix
    /// (the rest of the name, with '/' between the folders, is the path in the root).
    /// </summary>
    public UblSchemaProvider AddRoot(string root, Assembly assembly, string resourcePrefix)
    {
        var resources = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames())
        {
            var normalized = name.Replace('\\', '/');
            if (normalized.StartsWith(resourcePrefix, StringComparison.Ordinal))
            {
                resources[normalized[resourcePrefix.Length..].TrimStart('/')] = name;
            }
        }

        _roots[root] = (assembly, resources);
        return this;
    }

    /// <summary>The URI of a schema of a root.</summary>
    public static Uri SchemaUri(string root, string path) => new($"{Scheme}://{root}/{path}");

    /// <summary>Opens an embedded schema.</summary>
    public Stream OpenSchema(Uri uri)
    {
        if (uri.Scheme != Scheme || !_roots.TryGetValue(uri.Host, out var root))
        {
            throw new FileNotFoundException($"The schema {uri} is not embedded.");
        }

        var path = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        if (!root.Resources.TryGetValue(path, out var resource))
        {
            throw new FileNotFoundException($"The schema {uri} is not embedded.");
        }

        return root.Assembly.GetManifestResourceStream(resource)!;
    }

    /// <summary>The compiled schema set of the schemas (and those they import), made once and kept.</summary>
    public XmlSchemaSet GetSchemaSet(params Uri[] schemas)
    {
        var key = string.Join('|', schemas.Select(s => s.AbsoluteUri));
        return _sets.GetOrAdd(key, _ => new Lazy<XmlSchemaSet>(() => Compile(schemas))).Value;
    }

    private XmlSchemaSet Compile(Uri[] schemas)
    {
        var resolver = new EmbeddedResolver(this);
        var set = new XmlSchemaSet { XmlResolver = resolver };
        var errors = new List<string>();
        set.ValidationEventHandler += (_, e) =>
        {
            if (e.Severity == XmlSeverityType.Error)
            {
                errors.Add(e.Message);
            }
        };
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = resolver };
        foreach (var uri in schemas)
        {
            using var stream = OpenSchema(uri);
            using var reader = XmlReader.Create(stream, settings, uri.AbsoluteUri);
            set.Add(null, reader);
        }

        set.Compile();
        if (errors.Count > 0)
        {
            throw new XmlSchemaException("The embedded schemas do not compile: " + string.Join(Environment.NewLine, errors));
        }

        return set;
    }

    /// <summary>Resolves the URIs of the embedded schemas; refuses every other one (no file or network access).</summary>
    private sealed class EmbeddedResolver(UblSchemaProvider provider) : XmlResolver
    {
        public override object? GetEntity(Uri absoluteUri, string? role, Type? ofObjectToReturn) => provider.OpenSchema(absoluteUri);

        public override Uri ResolveUri(Uri? baseUri, string? relativeUri) =>
            baseUri is null ? new Uri(relativeUri!, UriKind.RelativeOrAbsolute) : new Uri(baseUri, relativeUri);
    }
}
