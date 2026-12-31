namespace Xena.Ubl25;

/// <summary>The XML written is not valid by the schemas.</summary>
public class UblWriteException : Exception
{
    /// <summary>Makes the exception of the errors of the validation.</summary>
    public UblWriteException(string message, IReadOnlyList<UblValidationError> errors)
        : base(message + Environment.NewLine + string.Join(Environment.NewLine, errors))
    {
        Errors = errors;
    }

    /// <summary>The errors of the validation by the schemas.</summary>
    public IReadOnlyList<UblValidationError> Errors { get; }
}
