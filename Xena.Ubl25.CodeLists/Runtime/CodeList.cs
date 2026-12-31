using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace Xena.Ubl25.CodeLists;

/// <summary>A code list: its identification, its columns and its rows.</summary>
public sealed class CodeList
{
    private readonly Dictionary<string, CodeListEntry> _byCode;

    private CodeList(CodeListInfo info, IReadOnlyList<string> columns, IReadOnlyList<CodeListEntry> entries)
    {
        Info = info;
        Columns = columns;
        Entries = entries;
        _byCode = new Dictionary<string, CodeListEntry>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            _byCode.TryAdd(entry.Code, entry);
        }
    }

    /// <summary>The identification of the list.</summary>
    public CodeListInfo Info { get; }

    /// <summary>The columns of the list (code, name, description…).</summary>
    public IReadOnlyList<string> Columns { get; }

    /// <summary>The rows of the list, in its order.</summary>
    public IReadOnlyList<CodeListEntry> Entries { get; }

    /// <summary>The row of the code, null if the code is not in the list.</summary>
    public CodeListEntry? Find(string? code) => code is null ? null : _byCode.GetValueOrDefault(code);

    /// <summary>Whether the code is in the list.</summary>
    public bool Contains(string? code) => code is not null && _byCode.ContainsKey(code);

    /// <inheritdoc/>
    public override string ToString() => $"{Info.ShortName} {Info.Version} ({Entries.Count} codes)";

    /// <summary>Reads a list from its compressed data embedded in an assembly.</summary>
    internal static CodeList Load(Assembly assembly, string resource, CodeListInfo info)
    {
        using var stream = assembly.GetManifestResourceStream(resource) ?? throw new InvalidOperationException($"The code list {resource} is not embedded.");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);
        var columns = reader.ReadLine()!.Split('\t');
        var entries = new List<CodeListEntry>();
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            var values = line.Split('\t');
            for (var i = 0; i < values.Length; i++)
            {
                values[i] = Unescape(values[i]);
            }

            entries.Add(new CodeListEntry(columns, values));
        }

        return new CodeList(info, columns, entries);
    }

    private static string Unescape(string value)
    {
        if (!value.Contains('\\', StringComparison.Ordinal))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length)
            {
                i++;
                sb.Append(value[i] switch { 't' => '\t', 'r' => '\r', 'n' => '\n', _ => value[i] });
            }
            else
            {
                sb.Append(value[i]);
            }
        }

        return sb.ToString();
    }
}
