using System.Text;
using System.Xml;
using System.Xml.Schema;

namespace Xena.Ubl25;

/// <summary>
/// Reads, writes and validates the documents of one kind (an Invoice, an Order…). A new marshaller per use, or one per thread:
/// its settings can be changed. The schema set is compiled once and shared.
/// </summary>
/// <typeparam name="T">The class of the document.</typeparam>
public class UblMarshaller<T>
    where T : UblObject
{
    /// <summary>Makes the marshaller of a document type, its schemas taken from the provider.</summary>
    public UblMarshaller(UblDocumentType<T> documentType, UblSchemaProvider schemas)
    {
        DocumentType = documentType;
        SchemaProvider = schemas;
        Namespaces = [new(string.Empty, documentType.NamespaceUri), .. Ubl25Namespaces.Prefixes];
    }

    /// <summary>The document read and written.</summary>
    public UblDocumentType<T> DocumentType { get; }

    /// <summary>The provider of the schemas.</summary>
    public UblSchemaProvider SchemaProvider { get; }

    /// <summary>Whether the XML is validated by the schemas when read and when written (default true).</summary>
    public bool UseSchema { get; set; } = true;

    /// <summary>Whether the XML written is indented (default true).</summary>
    public bool Indent { get; set; } = true;

    /// <summary>The encoding of the XML written to a stream or file (default UTF-8 without a byte order mark).</summary>
    public Encoding Encoding { get; set; } = new UTF8Encoding(false);

    /// <summary>
    /// The namespaces declared on the root element written (prefix, namespace): by default the namespace of the document as the
    /// default namespace, then cac, cbc and ext.
    /// </summary>
    public List<KeyValuePair<string, string>> Namespaces { get; }

    /// <summary>The compiled schemas of the document.</summary>
    public XmlSchemaSet Schemas => SchemaProvider.GetSchemaSet(DocumentType.Schema);

    /// <summary>Reads a document from a file.</summary>
    public T Read(string path)
    {
        using var stream = File.OpenRead(path);
        return Read(stream, new Uri(Path.GetFullPath(path)).AbsoluteUri);
    }

    /// <summary>Reads a document from a stream.</summary>
    public T Read(Stream stream) => Read(stream, null);

    private T Read(Stream stream, string? baseUri)
    {
        var errors = new List<UblValidationError>();
        using var reader = XmlReader.Create(stream, ReaderSettings(errors), baseUri);
        return Read(reader, errors);
    }

    /// <summary>Reads a document from a text reader.</summary>
    public T Read(TextReader textReader)
    {
        var errors = new List<UblValidationError>();
        using var reader = XmlReader.Create(textReader, ReaderSettings(errors));
        return Read(reader, errors);
    }

    /// <summary>Reads a document from a string of XML.</summary>
    public T ReadString(string xml) => Read(new StringReader(xml));

    /// <summary>Reads a document from bytes of XML.</summary>
    public T Read(byte[] xml) => Read(new MemoryStream(xml, false));

    /// <summary>Reads a document from a DOM node (a document or an element).</summary>
    public T Read(XmlNode node)
    {
        var errors = new List<UblValidationError>();
        using var nodeReader = new XmlNodeReader(node);
        using var reader = XmlReader.Create(nodeReader, ReaderSettings(errors));
        return Read(reader, errors);
    }

    /// <summary>Reads a document from an XML reader (validated if <see cref="UseSchema"/> and the reader does not validate itself).</summary>
    public T Read(XmlReader xmlReader)
    {
        var errors = new List<UblValidationError>();
        using var reader = XmlReader.Create(xmlReader, ReaderSettings(errors));
        return Read(reader, errors);
    }

    private T Read(XmlReader reader, List<UblValidationError> errors)
    {
        T result;
        try
        {
            reader.MoveToContent();
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != DocumentType.LocalName || reader.NamespaceURI != DocumentType.NamespaceUri)
            {
                throw UblReadException.At(reader, $"The root element is {{{reader.NamespaceURI}}}{reader.LocalName}, not {{{DocumentType.NamespaceUri}}}{DocumentType.LocalName}.");
            }

            result = DocumentType.Create();
            result.ReadXml(reader);
            while (reader.Read())
            {
            }
        }
        catch (Exception e) when (e is XmlException or FormatException or OverflowException or UblReadException)
        {
            // The validator reports a value or element it refuses before the reader fails on it: its errors say more
            if (errors.Any(r => r.Severity == XmlSeverityType.Error))
            {
                throw new UblReadException($"The {DocumentType.LocalName} is not valid by its schema.", errors);
            }

            if (e is UblReadException)
            {
                throw;
            }

            throw new UblReadException($"The {DocumentType.LocalName} can not be read: {e.Message}", e);
        }

        if (errors.Any(e => e.Severity == XmlSeverityType.Error))
        {
            throw new UblReadException($"The {DocumentType.LocalName} is not valid by its schema.", errors);
        }

        return result;
    }

    private XmlReaderSettings ReaderSettings(List<UblValidationError> errors)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true,
        };
        if (UseSchema)
        {
            settings.ValidationType = ValidationType.Schema;
            settings.Schemas = Schemas;
            settings.ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings;
            settings.ValidationEventHandler += (sender, e) => errors.Add(Error(e));
        }

        return settings;
    }

    private static UblValidationError Error(ValidationEventArgs e) =>
        new(e.Severity, e.Message, e.Exception?.LineNumber ?? 0, e.Exception?.LinePosition ?? 0);

    /// <summary>Validates the XML of a file by the schemas of the document; an empty list if it is valid.</summary>
    public IReadOnlyList<UblValidationError> Validate(string path)
    {
        using var stream = File.OpenRead(path);
        return Validate(stream);
    }

    /// <summary>Validates the XML of a stream by the schemas of the document; an empty list if it is valid.</summary>
    public IReadOnlyList<UblValidationError> Validate(Stream stream)
    {
        var errors = new List<UblValidationError>();
        try
        {
            using var reader = XmlReader.Create(stream, ValidationSettings(errors));
            CheckRoot(reader, errors);
            while (reader.Read())
            {
            }
        }
        catch (XmlException e)
        {
            errors.Add(new UblValidationError(XmlSeverityType.Error, e.Message, e.LineNumber, e.LinePosition));
        }

        return errors;
    }

    /// <summary>Validates the XML of a DOM node by the schemas of the document; an empty list if it is valid.</summary>
    public IReadOnlyList<UblValidationError> Validate(XmlNode node)
    {
        var errors = new List<UblValidationError>();
        using var nodeReader = new XmlNodeReader(node);
        using var reader = XmlReader.Create(nodeReader, ValidationSettings(errors));
        CheckRoot(reader, errors);
        while (reader.Read())
        {
        }

        return errors;
    }

    /// <summary>Validates a document (as it would be written) by its schemas; an empty list if it is valid.</summary>
    public IReadOnlyList<UblValidationError> Validate(T document)
    {
        var stream = new MemoryStream();
        WriteUnchecked(document, stream);
        stream.Position = 0;
        return Validate(stream);
    }

    private void CheckRoot(XmlReader reader, List<UblValidationError> errors)
    {
        reader.MoveToContent();
        if (reader.LocalName != DocumentType.LocalName || reader.NamespaceURI != DocumentType.NamespaceUri)
        {
            errors.Add(new UblValidationError(
                XmlSeverityType.Error,
                $"The root element is {{{reader.NamespaceURI}}}{reader.LocalName}, not {{{DocumentType.NamespaceUri}}}{DocumentType.LocalName}.",
                (reader as IXmlLineInfo)?.LineNumber ?? 0,
                (reader as IXmlLineInfo)?.LinePosition ?? 0));
        }
    }

    private XmlReaderSettings ValidationSettings(List<UblValidationError> errors)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            ValidationType = ValidationType.Schema,
            Schemas = Schemas,
            ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings,
        };
        settings.ValidationEventHandler += (sender, e) => errors.Add(Error(e));
        return settings;
    }

    /// <summary>Writes a document to a file.</summary>
    public void Write(T document, string path)
    {
        var bytes = WriteToBytes(document);
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>Writes a document to a stream.</summary>
    public void Write(T document, Stream stream)
    {
        var bytes = WriteToBytes(document);
        stream.Write(bytes);
    }

    /// <summary>Writes a document to a text writer.</summary>
    public void Write(T document, TextWriter textWriter) => textWriter.Write(WriteToString(document));

    /// <summary>Writes a document to an XML writer (as an element, without the XML declaration).</summary>
    public void Write(T document, XmlWriter xmlWriter) => WriteToDocument(document).DocumentElement!.WriteTo(xmlWriter);

    /// <summary>Writes a document to a string of XML (its declaration says the encoding UTF-8).</summary>
    public string WriteToString(T document) => new UTF8Encoding(false).GetString(WriteToBytes(document, new UTF8Encoding(false)));

    /// <summary>Writes a document to bytes of XML in <see cref="Encoding"/>.</summary>
    public byte[] WriteToBytes(T document) => WriteToBytes(document, Encoding);

    /// <summary>Writes a document to a DOM document.</summary>
    public XmlDocument WriteToDocument(T document)
    {
        var xml = new XmlDocument { PreserveWhitespace = true };
        xml.Load(new MemoryStream(WriteToBytes(document, new UTF8Encoding(false))));
        return xml;
    }

    private byte[] WriteToBytes(T document, Encoding encoding)
    {
        var stream = new MemoryStream();
        WriteUnchecked(document, stream, encoding);
        if (UseSchema)
        {
            stream.Position = 0;
            var errors = Validate(stream);
            if (errors.Any(e => e.Severity == XmlSeverityType.Error))
            {
                throw new UblWriteException($"The {DocumentType.LocalName} is not valid by its schema.", errors);
            }
        }

        return stream.ToArray();
    }

    private void WriteUnchecked(T document, Stream stream) => WriteUnchecked(document, stream, Encoding);

    private void WriteUnchecked(T document, Stream stream, Encoding encoding)
    {
        var settings = new XmlWriterSettings { Indent = Indent, Encoding = encoding, NewLineChars = "\n" };
        using var writer = XmlWriter.Create(stream, settings);
        writer.WriteStartDocument();
        document.WriteXml(writer, DocumentType.LocalName, DocumentType.NamespaceUri, Namespaces);
        writer.WriteEndDocument();
    }
}
