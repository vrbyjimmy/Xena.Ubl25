using System.Xml;

namespace Xena.Ubl25;

/// <summary>The XML read does not fit the classes of the schemas, or is not valid by the schemas.</summary>
public class UblReadException : Exception
{
    /// <summary>Makes the exception.</summary>
    public UblReadException(string message)
        : base(message)
    {
        Errors = [];
    }

    /// <summary>Makes the exception of the errors of a validation.</summary>
    public UblReadException(string message, IReadOnlyList<UblValidationError> errors)
        : base(message + Environment.NewLine + string.Join(Environment.NewLine, errors))
    {
        Errors = errors;
    }

    /// <summary>Makes the exception with its cause.</summary>
    public UblReadException(string message, Exception innerException)
        : base(message, innerException)
    {
        Errors = [];
    }

    /// <summary>The errors of the validation by the schemas, if that failed.</summary>
    public IReadOnlyList<UblValidationError> Errors { get; }

    internal static UblReadException At(XmlReader reader, string message) =>
        reader is IXmlLineInfo info && info.HasLineInfo()
            ? new UblReadException($"{message} (line {info.LineNumber}, position {info.LinePosition})")
            : new UblReadException(message);
}
