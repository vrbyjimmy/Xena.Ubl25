using System.Xml;
using System.Xml.Schema;

namespace Xena.Ubl.CodeGen;

/// <summary>Reads the compiled schemas into the classes to generate.</summary>
internal sealed class SchemaReader
{
    private static readonly XmlSchemaComplexType AnyType = XmlSchemaType.GetBuiltInComplexType(XmlTypeCode.Item)!;

    private readonly CodeGenConfig _config;
    private readonly XmlSchemaSet _set;
    private readonly Dictionary<XmlSchemaType, TypeModel> _types = [];
    private readonly Queue<(XmlSchemaComplexType Type, TypeModel Model)> _pending = new();
    private readonly HashSet<string> _classNames = [];

    private readonly HashSet<string> _documentNamespaces;

    public SchemaReader(CodeGenConfig config, XmlSchemaSet set, HashSet<string> documentNamespaces)
    {
        _config = config;
        _set = set;
        _documentNamespaces = documentNamespaces;
    }

    public List<TypeModel> Types { get; } = [];

    public List<DocumentModel> Documents { get; } = [];

    public void Read()
    {
        foreach (var type in _set.GlobalTypes.Values.OfType<XmlSchemaComplexType>().OrderBy(t => t.QualifiedName.Namespace).ThenBy(t => t.Name, StringComparer.Ordinal))
        {
            Register(type, type.QualifiedName, type.Name!);
        }

        foreach (var element in _set.GlobalElements.Values.OfType<XmlSchemaElement>().OrderBy(e => e.QualifiedName.Namespace).ThenBy(e => e.Name, StringComparer.Ordinal))
        {
            if (element.ElementSchemaType is XmlSchemaComplexType { QualifiedName.IsEmpty: true } anonymous)
            {
                Register(anonymous, element.QualifiedName, element.Name!);
            }
        }

        while (_pending.Count > 0)
        {
            var (type, model) = _pending.Dequeue();
            FillOnce(type, model);
        }

        foreach (var element in _set.GlobalElements.Values.OfType<XmlSchemaElement>().OrderBy(e => e.Name, StringComparer.Ordinal))
        {
            if (_documentNamespaces.Contains(element.QualifiedName.Namespace) && _types.TryGetValue(element.ElementSchemaType!, out var model))
            {
                Documents.Add(new DocumentModel(element.QualifiedName, model, Path.GetFileName(new Uri(element.SourceUri!).LocalPath)));
            }
        }
    }

    private TypeModel? Register(XmlSchemaComplexType type, XmlQualifiedName name, string className)
    {
        if (_types.TryGetValue(type, out var existing))
        {
            return existing;
        }

        var ns = name.Namespace;
        var external = _config.ExternalNamespaces.TryGetValue(ns, out var externalNs);
        if (!external && !_config.Namespaces.ContainsKey(ns))
        {
            return null;
        }

        var csNamespace = external ? externalNs! : _config.Namespaces[ns];
        var unique = className;
        if (!external)
        {
            while (!_classNames.Add(csNamespace + "." + unique))
            {
                unique += "Element";
            }
        }

        var model = new TypeModel { XmlName = name, ClassName = unique, CsNamespace = csNamespace, IsExternal = external };
        _types[type] = model;
        if (!external)
        {
            Types.Add(model);
            _pending.Enqueue((type, model));
        }

        return model;
    }

    private readonly HashSet<TypeModel> _filled = [];

    private void FillOnce(XmlSchemaComplexType type, TypeModel model)
    {
        if (!_filled.Add(model))
        {
            return;
        }

        if (type.BaseXmlSchemaType is XmlSchemaComplexType baseType && _types.TryGetValue(baseType, out var baseModel) && !baseModel.IsExternal)
        {
            FillOnce(baseType, baseModel);
        }

        Fill(type, model);
    }

    private void Fill(XmlSchemaComplexType type, TypeModel model)
    {
        model.Documentation = Documentation(type.Annotation);
        model.IsAbstract = type.IsAbstract;
        if (type.BaseXmlSchemaType is XmlSchemaComplexType baseType && baseType != AnyType)
        {
            model.Base = _types.GetValueOrDefault(baseType) ?? throw new InvalidOperationException($"The base {baseType.QualifiedName} of {model.XmlName} is not generated.");
        }

        // Attributes declared here (not by the base)
        var baseAttributes = (type.BaseXmlSchemaType as XmlSchemaComplexType)?.AttributeUses.Names.Cast<XmlQualifiedName>().ToHashSet() ?? [];
        var order = AttributeOrder(type);
        foreach (var use in type.AttributeUses.Values.Cast<XmlSchemaAttribute>()
            .Where(a => !baseAttributes.Contains(a.QualifiedName))
            .OrderBy(a => order.IndexOf(a.QualifiedName) is var i && i < 0 ? int.MaxValue : i)
            .ThenBy(a => a.QualifiedName.Name, StringComparer.Ordinal))
        {
            var value = ValueKind.Of(use.AttributeSchemaType!.Datatype!, _config.RuntimeNamespace);
            model.Attributes.Add(new AttributeModel(use.QualifiedName, Pascal(use.QualifiedName.Name), value, use.Use == XmlSchemaUse.Required, Documentation(use.Annotation)));
        }

        model.AnyAttribute = type.AttributeWildcard is not null && (type.BaseXmlSchemaType as XmlSchemaComplexType)?.AttributeWildcard is null;

        if (type.ContentModel is XmlSchemaSimpleContent)
        {
            var value = ValueKind.Of(type.Datatype!, _config.RuntimeNamespace);
            var inherited = model.Base?.EffectiveValue;
            if (inherited is null)
            {
                model.Kind = ContentKind.Simple;
                model.Value = value;
            }
            else if (inherited.CsType != value.CsType)
            {
                throw new InvalidOperationException($"{model.XmlName} changes the value type of its base.");
            }

            return;
        }

        XmlSchemaParticle? particle;
        if (type.ContentModel is XmlSchemaComplexContent complex)
        {
            particle = complex.Content switch
            {
                XmlSchemaComplexContentExtension extension => extension.Particle,
                _ => null,
            };
        }
        else
        {
            particle = type.Particle;
        }

        var baseKind = model.Base?.EffectiveKind ?? ContentKind.Empty;
        var mixed = type.IsMixed && (model.Base is null || !model.Base.IsMixed);
        var members = new List<MemberModel>();
        var flat = !mixed && Flatten(particle, false, members, model);
        if ((particle is null || Leaves(particle) == 0) && !mixed)
        {
            model.Kind = ContentKind.Empty;
            return;
        }

        if (baseKind == ContentKind.Simple)
        {
            throw new InvalidOperationException($"{model.XmlName} adds elements to a simple content.");
        }

        if (flat && baseKind != ContentKind.Ordered)
        {
            model.Kind = ContentKind.Elements;
        }
        else
        {
            if (baseKind == ContentKind.Elements)
            {
                throw new InvalidOperationException($"{model.XmlName} has an ordered content over a base of elements.");
            }

            members.Clear();
            Collect(particle, members, model);
            foreach (var member in members)
            {
                member.IsList = true;
            }

            model.Kind = ContentKind.Ordered;
            model.IsMixed = type.IsMixed;
        }

        model.Members.AddRange(Dedupe(members));
        NameMembers(model);
    }

    /// <summary>Flattens a content into properties; false if it can not be (a repeated group of several elements, a name used twice…).</summary>
    private bool Flatten(XmlSchemaParticle? particle, bool repeated, List<MemberModel> members, TypeModel owner)
    {
        switch (particle)
        {
            case null:
            case XmlSchemaGroupBase { Items.Count: 0 }:
                return true;
            case XmlSchemaElement element:
                var member = Member(element, owner, repeated || element.MaxOccurs > 1);
                if (member.XmlName is not null && members.Any(m => m.XmlName == member.XmlName))
                {
                    return false;
                }

                members.Add(member);
                return true;
            case XmlSchemaAny any:
                if (members.Any(m => m.IsWildcard))
                {
                    return false;
                }

                members.Add(Wildcard(any, repeated || any.MaxOccurs > 1));
                return true;
            case XmlSchemaGroupRef groupRef:
                return Flatten(groupRef.Particle, repeated || groupRef.MaxOccurs > 1, members, owner);
            case XmlSchemaChoice choice:
                if (choice.Items.Cast<XmlSchemaObject>().Any(i => i is not XmlSchemaElement and not XmlSchemaAny))
                {
                    return false;
                }

                if ((repeated || choice.MaxOccurs > 1) && choice.Items.Count > 1)
                {
                    return false;
                }

                return choice.Items.Cast<XmlSchemaParticle>().All(i => Flatten(i, repeated || choice.MaxOccurs > 1, members, owner));
            case XmlSchemaGroupBase group:
                if ((repeated || group.MaxOccurs > 1) && Leaves(group) > 1)
                {
                    return false;
                }

                return group.Items.Cast<XmlSchemaParticle>().All(i => Flatten(i, repeated || group.MaxOccurs > 1, members, owner));
            default:
                return false;
        }
    }

    private static int Leaves(XmlSchemaParticle? particle) => particle switch
    {
        null => 0,
        XmlSchemaGroupRef groupRef => Leaves(groupRef.Particle),
        XmlSchemaGroupBase group => group.Items.Cast<XmlSchemaParticle>().Sum(Leaves),
        _ => 1,
    };

    /// <summary>Collects every element and wildcard of an ordered content.</summary>
    private void Collect(XmlSchemaParticle? particle, List<MemberModel> members, TypeModel owner)
    {
        switch (particle)
        {
            case XmlSchemaElement element:
                members.Add(Member(element, owner, true));
                break;
            case XmlSchemaAny any:
                members.Add(Wildcard(any, true));
                break;
            case XmlSchemaGroupRef groupRef:
                Collect(groupRef.Particle, members, owner);
                break;
            case XmlSchemaGroupBase group:
                foreach (XmlSchemaParticle item in group.Items)
                {
                    Collect(item, members, owner);
                }

                break;
        }
    }

    private static IEnumerable<MemberModel> Dedupe(List<MemberModel> members)
    {
        var seen = new HashSet<string>();
        foreach (var member in members)
        {
            var key = member.IsWildcard ? "*" + member.WildcardNamespace : member.XmlName!.ToString();
            if (seen.Add(key))
            {
                yield return member;
            }
        }
    }

    private MemberModel Member(XmlSchemaElement element, TypeModel owner, bool isList)
    {
        XmlQualifiedName name;
        XmlSchemaType type;
        string? documentation;
        if (!element.RefName.IsEmpty)
        {
            var global = (XmlSchemaElement)_set.GlobalElements[element.RefName]!;
            name = element.RefName;
            type = global.ElementSchemaType!;
            documentation = Documentation(element.Annotation) ?? Documentation(global.Annotation);
        }
        else
        {
            name = element.QualifiedName;
            type = element.ElementSchemaType!;
            documentation = Documentation(element.Annotation);
        }

        if (type is XmlSchemaComplexType complex && complex != AnyType)
        {
            var model = _types.GetValueOrDefault(complex);
            if (model is null && complex.QualifiedName.IsEmpty)
            {
                var baseName = owner.ClassName.EndsWith("Type", StringComparison.Ordinal) ? owner.ClassName[..^4] : owner.ClassName;
                model = Register(complex, new XmlQualifiedName(baseName + name.Name, owner.XmlName.Namespace), baseName + name.Name);
            }

            if (model is null)
            {
                throw new InvalidOperationException($"The type {complex.QualifiedName} of {name} in {owner.XmlName} is not generated.");
            }

            return new MemberModel { PropertyName = name.Name, XmlName = name, Type = model, IsList = isList, Documentation = documentation };
        }

        if (type is XmlSchemaComplexType)
        {
            // xsd:anyType: any element held as it is
            return new MemberModel
            {
                PropertyName = name.Name,
                XmlName = name,
                Value = new ValueKind("global::System.Xml.XmlElement", false, "", "", "null!"),
                IsList = isList,
                Documentation = documentation,
            };
        }

        var value = ValueKind.Of(((XmlSchemaSimpleType)type).Datatype!, _config.RuntimeNamespace);
        return new MemberModel { PropertyName = name.Name, XmlName = name, Value = value, IsList = isList, Documentation = documentation };
    }

    private static MemberModel Wildcard(XmlSchemaAny any, bool isList) => new()
    {
        PropertyName = "Any",
        WildcardNamespace = string.IsNullOrEmpty(any.Namespace) ? "##any" : any.Namespace,
        WildcardTargetNamespace = TargetNamespace(any),
        IsList = isList,
    };

    private static string TargetNamespace(XmlSchemaObject obj)
    {
        for (var o = obj; o is not null; o = o.Parent)
        {
            if (o is XmlSchema schema)
            {
                return schema.TargetNamespace ?? string.Empty;
            }
        }

        return string.Empty;
    }

    private static readonly HashSet<string> Reserved =
    [
        "Value", "Content", "Any", "AnyAttributes", "Clone", "CloneObject", "Equals", "GetHashCode", "GetType", "ToString", "ReadXml", "WriteXml",
        "IsMixed", "MemberwiseClone",
    ];

    private void NameMembers(TypeModel model)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (var t = model.Base; t is not null; t = t.Base)
        {
            foreach (var m in t.Members)
            {
                used.Add(m.PropertyName);
            }

            foreach (var a in t.Attributes)
            {
                used.Add(a.PropertyName);
            }
        }

        foreach (var a in model.Attributes)
        {
            used.Add(a.PropertyName);
        }

        if (model.Kind == ContentKind.Ordered)
        {
            return;
        }

        foreach (var member in model.Members)
        {
            var name = member.IsWildcard ? "Any" : Pascal(member.XmlName!.Name);
            if (!member.IsWildcard && (name == model.ClassName || Reserved.Contains(name) || used.Contains(name)))
            {
                name += "Element";
            }

            while (!used.Add(name))
            {
                name += "_";
            }

            member.PropertyName = name;
        }
    }

    private List<XmlQualifiedName> AttributeOrder(XmlSchemaComplexType type)
    {
        var order = new List<XmlQualifiedName>();
        void Walk(XmlSchemaObjectCollection attributes)
        {
            foreach (var item in attributes)
            {
                switch (item)
                {
                    case XmlSchemaAttribute attribute:
                        order.Add(attribute.QualifiedName);
                        break;
                    case XmlSchemaAttributeGroupRef groupRef:
                        foreach (XmlSchema schema in _set.Schemas())
                        {
                            if (schema.AttributeGroups[groupRef.RefName] is XmlSchemaAttributeGroup group)
                            {
                                Walk(group.Attributes);
                                break;
                            }
                        }

                        break;
                }
            }
        }

        switch (type.ContentModel?.Content)
        {
            case XmlSchemaSimpleContentExtension e:
                Walk(e.Attributes);
                break;
            case XmlSchemaSimpleContentRestriction r:
                Walk(r.Attributes);
                break;
            case XmlSchemaComplexContentExtension e:
                Walk(e.Attributes);
                break;
            case XmlSchemaComplexContentRestriction r:
                Walk(r.Attributes);
                break;
            default:
                Walk(type.Attributes);
                break;
        }

        return order;
    }

    public static string Pascal(string name) => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    /// <summary>The definition of a CCTS annotation, else the text of the documentation.</summary>
    private static string? Documentation(XmlSchemaAnnotation? annotation)
    {
        if (annotation is null)
        {
            return null;
        }

        foreach (var item in annotation.Items.OfType<XmlSchemaDocumentation>())
        {
            if (item.Markup is null)
            {
                continue;
            }

            var definition = item.Markup.OfType<XmlElement>()
                .Select(e => e.LocalName == "Definition" ? e : e.SelectSingleNode(".//*[local-name()='Definition']") as XmlElement)
                .FirstOrDefault(e => e is not null);
            if (definition is not null)
            {
                return Normalize(definition.InnerText);
            }

            var text = string.Concat(item.Markup.OfType<XmlText>().Select(t => t.Value));
            if (!string.IsNullOrWhiteSpace(text))
            {
                return Normalize(text);
            }
        }

        return null;
    }

    private static string Normalize(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
