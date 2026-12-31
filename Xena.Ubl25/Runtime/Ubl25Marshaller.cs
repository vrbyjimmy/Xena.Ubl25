namespace Xena.Ubl25;

/// <summary>Reads and writes the documents of UBL 2.5.</summary>
public static partial class Ubl25Marshaller
{
    /// <summary>A new marshaller of an XML Signature (<c>ds:Signature</c>) as its own document.</summary>
    public static UblMarshaller<XmlDsig.SignatureType> XmlSignature() => new(Ubl25DocumentTypes.XmlSignature, Ubl25Schemas.Instance);

    /// <summary>A new marshaller of the signatures of a UBL document (<c>sig:UBLDocumentSignatures</c>).</summary>
    public static UblMarshaller<CommonSignatureComponents.UBLDocumentSignaturesType> DocumentSignatures() =>
        new(Ubl25DocumentTypes.DocumentSignatures, Ubl25Schemas.Instance);

    /// <summary>
    /// Reads a UBL 2.5 document of any type, found by its root element (cast the result to the class of the document,
    /// e.g. <see cref="Documents.InvoiceType"/>).
    /// </summary>
    /// <exception cref="UblReadException">The root element is not of a UBL 2.5 document, or the document can not be read.</exception>
    public static UblObject ReadAny(Stream stream, bool useSchema = true)
    {
        var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        buffer.Position = 0;
        var root = UblDocumentType.ReadRootElement(buffer);
        var type = Ubl25DocumentTypes.FromRootElement(root.Name, root.Namespace)
            ?? throw new UblReadException($"{{{root.Namespace}}}{root.Name} is not the root element of a UBL 2.5 document.");
        buffer.Position = 0;
        return type.Read(buffer, Ubl25Schemas.Instance, useSchema);
    }

    /// <summary>Reads a UBL 2.5 document of any type from a file.</summary>
    public static UblObject ReadAny(string path, bool useSchema = true)
    {
        using var stream = File.OpenRead(path);
        return ReadAny(stream, useSchema);
    }

    /// <summary>Writes a UBL 2.5 document of any type to a stream.</summary>
    public static void WriteAny(UblObject document, Stream stream, bool useSchema = true)
    {
        var type = Ubl25DocumentTypes.FromImplementationType(document.GetType())
            ?? throw new ArgumentException($"{document.GetType()} is not the class of a UBL 2.5 document.", nameof(document));
        type.Write(document, stream, Ubl25Schemas.Instance, useSchema);
    }
}
