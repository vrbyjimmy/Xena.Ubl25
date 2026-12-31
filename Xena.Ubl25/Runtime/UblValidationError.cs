using System.Globalization;
using System.Xml.Schema;

namespace Xena.Ubl25;

/// <summary>An error or warning of the validation of a document by the XML schemas.</summary>
/// <param name="Severity">Error or warning.</param>
/// <param name="Message">The message of the validator.</param>
/// <param name="LineNumber">The line in the XML (0 when not known).</param>
/// <param name="LinePosition">The position in the line (0 when not known).</param>
public sealed record UblValidationError(XmlSeverityType Severity, string Message, int LineNumber, int LinePosition)
{
    /// <inheritdoc/>
    public override string ToString() =>
        LineNumber > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{Severity} at {LineNumber}:{LinePosition}: {Message}")
            : $"{Severity}: {Message}";
}
