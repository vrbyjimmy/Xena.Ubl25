using System.Xml;

namespace Xena.Ubl.CodeGen;

/// <summary>How the content of a type is held.</summary>
internal enum ContentKind
{
    /// <summary>Neither text nor elements.</summary>
    Empty,

    /// <summary>A simple value (text) and attributes.</summary>
    Simple,

    /// <summary>Elements, each held by a property.</summary>
    Elements,

    /// <summary>Elements (and text, if mixed) held in order in one list.</summary>
    Ordered,
}

/// <summary>A class to generate (or one generated elsewhere).</summary>
internal sealed class TypeModel
{
    public required XmlQualifiedName XmlName { get; init; }

    public required string ClassName { get; init; }

    public required string CsNamespace { get; init; }

    public bool IsExternal { get; init; }

    public string FullName => $"global::{CsNamespace}.{ClassName}";

    public TypeModel? Base { get; set; }

    public ContentKind Kind { get; set; }

    public bool IsMixed { get; set; }

    /// <summary>The value of a simple content (declared by the first class of the hierarchy that has one).</summary>
    public ValueKind? Value { get; set; }

    public List<AttributeModel> Attributes { get; } = [];

    public bool AnyAttribute { get; set; }

    public List<MemberModel> Members { get; } = [];

    public string? Documentation { get; set; }

    public bool IsAbstract { get; set; }

    /// <summary>The value of the simple content anywhere in the hierarchy.</summary>
    public ValueKind? EffectiveValue => Value ?? Base?.EffectiveValue;

    public ContentKind EffectiveKind
    {
        get
        {
            for (var t = this; t is not null; t = t.Base)
            {
                if (t.Kind != ContentKind.Empty)
                {
                    return t.Kind;
                }
            }

            return ContentKind.Empty;
        }
    }
}

/// <summary>An attribute of a type.</summary>
internal sealed record AttributeModel(XmlQualifiedName XmlName, string PropertyName, ValueKind Value, bool Required, string? Documentation);

/// <summary>An element (or a wildcard) of the content of a type.</summary>
internal sealed class MemberModel
{
    public required string PropertyName { get; set; }

    /// <summary>The name of the element; null for a wildcard.</summary>
    public XmlQualifiedName? XmlName { get; init; }

    /// <summary>The class of the element, if it is of a complex type.</summary>
    public TypeModel? Type { get; init; }

    /// <summary>The simple value of the element, if it is of a simple type.</summary>
    public ValueKind? Value { get; init; }

    /// <summary>For a wildcard: the namespaces it takes (##any, ##other, ##local, ##targetNamespace or URIs).</summary>
    public string? WildcardNamespace { get; init; }

    public string? WildcardTargetNamespace { get; init; }

    public bool IsList { get; set; }

    public string? Documentation { get; init; }

    public bool IsWildcard => XmlName is null;
}
