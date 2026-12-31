using System.Xml;

namespace Xena.Ubl.CodeGen;

/// <summary>A document: a global element of a document namespace, its class and its schema file.</summary>
internal sealed record DocumentModel(XmlQualifiedName XmlName, TypeModel Type, string SchemaFile);
