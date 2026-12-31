using System.IO.Compression;
using System.Security;
using System.Text;
using System.Xml.Linq;

namespace Xena.Ubl.CodeGen;

/// <summary>Makes enums and compressed data of genericode 1.0 code lists.</summary>
internal sealed class CodeListGenerator(CodeListConfig config, string baseDir, string header)
{
    private sealed record Column(string Id, string? Name);

    private sealed record ListModel(
        string ClassName,
        string File,
        XElement Identification,
        List<Column> Columns,
        List<Dictionary<string, string>> Rows);

    public int Run()
    {
        var output = Path.GetFullPath(Path.Combine(baseDir, config.OutputDirectory));
        var data = Path.GetFullPath(Path.Combine(baseDir, config.DataDirectory));
        foreach (var dir in new[] { output, data })
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }

            Directory.CreateDirectory(dir);
        }

        var lists = new List<ListModel>();
        foreach (var dir in config.Directories)
        {
            foreach (var file in Directory.GetFiles(Path.Combine(baseDir, dir), "*.gc").Order(StringComparer.Ordinal))
            {
                var name = Path.GetFileName(file);
                if (config.Skip.Any(s => s.EndsWith('*') ? name.StartsWith(s[..^1], StringComparison.Ordinal) : name == s))
                {
                    continue;
                }

                lists.Add(Read(file));
            }
        }

        foreach (var list in lists)
        {
            WriteData(list, Path.Combine(data, list.ClassName + ".tsv.gz"));
            if (list.Rows.Count <= config.MaxEnumRows)
            {
                File.WriteAllText(Path.Combine(output, list.ClassName + ".cs"), Enum(list));
                File.WriteAllText(Path.Combine(output, list.ClassName + "s.cs"), Helper(list));
            }
        }

        File.WriteAllText(Path.Combine(output, config.ClassName + ".cs"), All(lists));
        Console.WriteLine($"{lists.Count} code lists ({lists.Count(l => l.Rows.Count <= config.MaxEnumRows)} enums) -> {output}");
        return 0;
    }

    private ListModel Read(string file)
    {
        var doc = XDocument.Load(file);
        var root = doc.Root!;
        var identification = root.Element("Identification")!;
        var columns = root.Element("ColumnSet")!.Elements("Column")
            .Select(c => new Column(c.Attribute("Id")!.Value, c.Element("ShortName")?.Value))
            .ToList();
        var rows = new List<Dictionary<string, string>>();
        foreach (var row in root.Element("SimpleCodeList")!.Elements("Row"))
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var value in row.Elements("Value"))
            {
                values[value.Attribute("ColumnRef")!.Value] = value.Element("SimpleValue")?.Value.Trim() ?? string.Empty;
            }

            rows.Add(values);
        }

        var shortName = Path.GetFileNameWithoutExtension(file);
        var className = shortName.Replace(config.VersionSuffix, string.Empty, StringComparison.Ordinal);
        className = string.Concat(className.Split('-').Select(SchemaReader.Pascal));
        return new ListModel(className, Path.GetFileName(file), identification, columns, rows);
    }

    private static void WriteData(ListModel list, string path)
    {
        using var file = File.Create(path);
        using var gzip = new GZipStream(file, CompressionLevel.SmallestSize);
        using var writer = new StreamWriter(gzip, new UTF8Encoding(false)) { NewLine = "\n" };
        writer.WriteLine(string.Join('\t', list.Columns.Select(c => c.Id)));
        foreach (var row in list.Rows)
        {
            writer.WriteLine(string.Join('\t', list.Columns.Select(c => Escape(row.GetValueOrDefault(c.Id) ?? string.Empty))));
        }
    }

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\t", "\\t", StringComparison.Ordinal)
            .Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    private static string Identifier(string code)
    {
        var sb = new StringBuilder();
        foreach (var c in code)
        {
            sb.Append(char.IsAsciiLetterOrDigit(c) ? c : '_');
        }

        var id = sb.ToString();
        if (id.Length == 0 || char.IsAsciiDigit(id[0]))
        {
            id = "_" + id;
        }

        return Keywords.Contains(id) ? "@" + id : id;
    }

    private static readonly HashSet<string> Keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue", "decimal",
        "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
        "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object",
        "operator", "out", "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked",
        "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
    ];

    private static Dictionary<string, string> Members(ListModel list)
    {
        var members = new Dictionary<string, string>(StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in list.Rows)
        {
            var code = row["code"];
            if (members.ContainsKey(code))
            {
                continue;
            }

            var id = Identifier(code);
            while (!used.Add(id))
            {
                id += "_";
            }

            members[code] = id;
        }

        return members;
    }

    private string Begin()
    {
        var sb = new StringBuilder();
        foreach (var line in header.Split('\n'))
        {
            sb.Append("// ").Append(line.TrimEnd()).Append('\n');
        }

        sb.Append("// <auto-generated/>\n#nullable enable\n\nnamespace ").Append(config.Namespace).Append(";\n\n");
        return sb.ToString();
    }

    private static string Literal(string value) =>
        "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    private static string LongName(ListModel list) => list.Identification.Element("LongName")?.Value ?? list.ClassName;

    private string Enum(ListModel list)
    {
        var sb = new StringBuilder(Begin());
        sb.Append("/// <summary>").Append(SecurityElement.Escape(LongName(list))).Append(" (").Append(list.File)
            .Append("). The codes are in <see cref=\"").Append(list.ClassName).Append("s\"/>.</summary>\n");
        sb.Append("public enum ").Append(list.ClassName).Append("\n{\n");
        var members = Members(list);
        foreach (var row in list.Rows)
        {
            var code = row["code"];
            if (!members.TryGetValue(code, out var id))
            {
                continue;
            }

            members.Remove(code);
            var name = row.GetValueOrDefault("name");
            sb.Append("    /// <summary>").Append(SecurityElement.Escape(code))
                .Append(string.IsNullOrEmpty(name) ? string.Empty : ": " + SecurityElement.Escape(name)).Append("</summary>\n");
            sb.Append("    ").Append(id).Append(",\n\n");
        }

        sb.Length -= 2;
        sb.Append("}\n");
        return sb.ToString();
    }

    private string Helper(ListModel list)
    {
        var sb = new StringBuilder(Begin());
        var e = list.ClassName;
        var hasName = list.Columns.Any(c => c.Id == "name");
        sb.Append("/// <summary>The codes and names of <see cref=\"").Append(e).Append("\"/>.</summary>\n");
        sb.Append("public static class ").Append(e).Append("s\n{\n");
        sb.Append("    /// <summary>The code list with all its columns.</summary>\n");
        sb.Append("    public static global::Xena.Ubl25.CodeLists.CodeList List => ").Append(config.ClassName).Append('.').Append(e).Append(";\n\n");
        sb.Append("    /// <summary>The code of the value.</summary>\n");
        sb.Append("    public static string GetCode(this ").Append(e).Append(" value) => value switch\n    {\n");
        var members = Members(list);
        foreach (var (code, id) in members)
        {
            sb.Append("        ").Append(e).Append('.').Append(id).Append(" => ").Append(Literal(code)).Append(",\n");
        }

        sb.Append("        _ => throw new global::System.ArgumentOutOfRangeException(nameof(value)),\n    };\n\n");
        if (hasName)
        {
            sb.Append("    /// <summary>The name of the value (null if the list gives none).</summary>\n");
            sb.Append("    public static string? GetName(this ").Append(e).Append(" value) => List.Find(value.GetCode())?.Name;\n\n");
        }

        sb.Append("    /// <summary>The value of the code, null if the code is not in the list.</summary>\n");
        sb.Append("    public static ").Append(e).Append("? FromCodeOrNull(string? code) => code switch\n    {\n");
        foreach (var (code, id) in members)
        {
            sb.Append("        ").Append(Literal(code)).Append(" => ").Append(e).Append('.').Append(id).Append(",\n");
        }

        sb.Append("        _ => null,\n    };\n}\n");
        return sb.ToString();
    }

    private string All(List<ListModel> lists)
    {
        var sb = new StringBuilder(Begin());
        sb.Append("/// <summary>All the code lists, read from their data when first used.</summary>\n");
        sb.Append("public static partial class ").Append(config.ClassName).Append("\n{\n");
        foreach (var list in lists)
        {
            var id = list.Identification;
            string? V(string name) => id.Element(name)?.Value;
            var agency = id.Element("Agency");
            sb.Append("    private static readonly global::System.Lazy<global::Xena.Ubl25.CodeLists.CodeList> _").Append(list.ClassName)
                .Append(" = new(() => global::Xena.Ubl25.CodeLists.CodeList.Load(\n");
            sb.Append("        typeof(").Append(config.ClassName).Append(").Assembly, ").Append(Literal(config.ResourcePrefix + list.ClassName + ".tsv.gz")).Append(",\n");
            sb.Append("        new global::Xena.Ubl25.CodeLists.CodeListInfo(").Append(Literal(V("ShortName") ?? list.ClassName)).Append(", ")
                .Append(Literal(LongName(list))).Append(", ")
                .Append(Opt(V("Version"))).Append(", ")
                .Append(Opt(V("CanonicalUri"))).Append(", ")
                .Append(Opt(V("CanonicalVersionUri"))).Append(", ")
                .Append(Opt(V("LocationUri"))).Append(", ")
                .Append(Opt(agency?.Element("Identifier")?.Value)).Append(", ")
                .Append(Opt(agency?.Element("LongName")?.Value)).Append(")));\n\n");
            sb.Append("    /// <summary>").Append(SecurityElement.Escape(LongName(list))).Append(" (").Append(list.File).Append(", ")
                .Append(list.Rows.Count).Append(" codes).</summary>\n");
            sb.Append("    public static global::Xena.Ubl25.CodeLists.CodeList ").Append(list.ClassName).Append(" => _").Append(list.ClassName).Append(".Value;\n\n");
        }

        sb.Append("    /// <summary>All the code lists.</summary>\n");
        sb.Append("    public static global::System.Collections.Generic.IReadOnlyList<global::Xena.Ubl25.CodeLists.CodeList> All =>\n    [\n");
        foreach (var list in lists)
        {
            sb.Append("        ").Append(list.ClassName).Append(",\n");
        }

        sb.Append("    ];\n}\n");
        return sb.ToString();
    }

    private static string Opt(string? value) => value is null ? "null" : Literal(value);
}
