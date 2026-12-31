namespace Xena.Ubl25;

/// <summary>A kind of document read into the class <typeparamref name="T"/>.</summary>
/// <typeparam name="T">The class of the document.</typeparam>
public sealed class UblDocumentType<T> : UblDocumentType
    where T : UblObject
{
    private readonly Func<T> _factory;

    /// <summary>Makes the document type.</summary>
    /// <param name="localName">The local name of the root element.</param>
    /// <param name="namespaceUri">The namespace of the root element.</param>
    /// <param name="schema">The schema of the document (a <c>xena-schema:</c> URI).</param>
    /// <param name="factory">Makes an empty object of the class.</param>
    public UblDocumentType(string localName, string namespaceUri, string schema, Func<T> factory)
        : base(localName, namespaceUri, schema)
    {
        _factory = factory;
    }

    /// <inheritdoc/>
    public override Type ImplementationType => typeof(T);

    /// <inheritdoc/>
    public override UblObject CreateInstance() => _factory();

    /// <summary>Makes an empty object of the class.</summary>
    public T Create() => _factory();

    /// <inheritdoc/>
    public override UblObject Read(Stream stream, UblSchemaProvider schemas, bool useSchema = true) =>
        new UblMarshaller<T>(this, schemas) { UseSchema = useSchema }.Read(stream);

    /// <inheritdoc/>
    public override void Write(UblObject document, Stream stream, UblSchemaProvider schemas, bool useSchema = true) =>
        new UblMarshaller<T>(this, schemas) { UseSchema = useSchema }.Write((T)document, stream);
}
