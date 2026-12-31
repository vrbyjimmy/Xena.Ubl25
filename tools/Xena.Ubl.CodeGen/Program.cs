using System.Text.Json;
using System.Xml;
using System.Xml.Schema;
using Xena.Ubl.CodeGen;

// Generates the C# classes of XML schemas (UBL and the schemas built on it).
// Usage: dotnet run --project tools/Xena.Ubl.CodeGen -- <config.json>
if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: Xena.Ubl.CodeGen <config.json>");
    return 1;
}

var configPath = Path.GetFullPath(args[0]);
var baseDir = Path.GetDirectoryName(configPath)!;
var config = JsonSerializer.Deserialize<CodeGenConfig>(File.ReadAllText(configPath))!;
var schemaDir = Path.GetFullPath(Path.Combine(baseDir, config.SchemaDirectory));
var outputDir = Path.GetFullPath(Path.Combine(baseDir, config.OutputDirectory));

if (config.CodeLists is not null)
{
    return new CodeListGenerator(config.CodeLists, baseDir, config.Header).Run();
}

var set = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
var errors = new List<string>();
set.ValidationEventHandler += (_, e) => errors.Add($"{e.Severity}: {e.Message} ({e.Exception?.SourceUri}:{e.Exception?.LineNumber})");
var readerSettings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = new XmlUrlResolver() };
IEnumerable<string> Expand(IEnumerable<string> patterns) => patterns.SelectMany<string, string>(p => p.EndsWith("/*", StringComparison.Ordinal)
    ? Directory.GetFiles(Path.Combine(schemaDir, p[..^2]), "*.xsd").Order(StringComparer.Ordinal)
    : [Path.Combine(schemaDir, p)]);

var documentNamespaces = new HashSet<string>();
foreach (var path in Expand(config.DocumentSchemas))
{
    using var reader = XmlReader.Create(path, readerSettings);
    var schema = set.Add(null, reader)!;
    documentNamespaces.Add(schema.TargetNamespace!);
    config.Namespaces[schema.TargetNamespace!] = config.DocumentsNamespace;
}

foreach (var path in Expand(config.Schemas))
{
    using var reader = XmlReader.Create(path, readerSettings);
    set.Add(null, reader);
}

set.Compile();
if (errors.Count > 0)
{
    errors.ForEach(Console.Error.WriteLine);
    if (errors.Any(e => e.StartsWith("Error", StringComparison.Ordinal)))
    {
        return 2;
    }
}

var schemaReader = new SchemaReader(config, set, documentNamespaces);
schemaReader.Read();

if (Directory.Exists(outputDir))
{
    Directory.Delete(outputDir, true);
}

var emitter = new Emitter(config);
foreach (var type in schemaReader.Types)
{
    var folder = Path.Combine(outputDir, type.CsNamespace.Split('.')[^1]);
    Directory.CreateDirectory(folder);
    File.WriteAllText(Path.Combine(folder, type.ClassName + ".cs"), emitter.Class(type));
}

if (schemaReader.Documents.Count > 0)
{
    var parts = emitter.Documents(schemaReader.Documents).Split('\u0000');
    File.WriteAllText(Path.Combine(outputDir, config.DocumentClassPrefix + "DocumentTypes.cs"), parts[0]);
    File.WriteAllText(Path.Combine(outputDir, config.DocumentClassPrefix + "Marshaller.cs"), parts[1]);
}

var byKind = schemaReader.Types.GroupBy(t => t.Kind).Select(g => $"{g.Key} {g.Count()}");
Console.WriteLine($"{schemaReader.Types.Count} classes ({string.Join(", ", byKind)}), {schemaReader.Documents.Count} documents -> {outputDir}");
foreach (var type in schemaReader.Types.Where(t => t.Kind == ContentKind.Ordered))
{
    Console.WriteLine($"  ordered: {type.CsNamespace}.{type.ClassName}");
}

return 0;
