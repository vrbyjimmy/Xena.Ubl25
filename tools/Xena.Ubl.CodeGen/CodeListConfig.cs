namespace Xena.Ubl.CodeGen;

/// <summary>Which genericode code lists are made into enums and data (part of <see cref="CodeGenConfig"/>).</summary>
internal sealed class CodeListConfig
{
    /// <summary>The folders of the .gc files (relative to the config file).</summary>
    public List<string> Directories { get; set; } = [];

    /// <summary>File name patterns left out (a * at the end matches the rest).</summary>
    public List<string> Skip { get; set; } = [];

    /// <summary>The folder of the C# files (relative to the config file); emptied first.</summary>
    public string OutputDirectory { get; set; } = string.Empty;

    /// <summary>The folder of the compressed data of the lists (relative to the config file); emptied first.</summary>
    public string DataDirectory { get; set; } = string.Empty;

    /// <summary>The C# namespace of the enums and of the class of all lists.</summary>
    public string Namespace { get; set; } = string.Empty;

    /// <summary>The class of all lists (e.g. Ubl25CodeLists).</summary>
    public string ClassName { get; set; } = string.Empty;

    /// <summary>The prefix of the logical names of the data resources.</summary>
    public string ResourcePrefix { get; set; } = string.Empty;

    /// <summary>A list with more rows than this gets no enum, only its data.</summary>
    public int MaxEnumRows { get; set; } = 4000;

    /// <summary>The suffix of the file names left out of the class names (e.g. -2.1).</summary>
    public string VersionSuffix { get; set; } = string.Empty;
}
