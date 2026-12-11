namespace MnestixCore.Errors;

/// <summary>
/// Thrown when a request asks for more Blueprints than <c>AasGenerator:MaxPayloadLimit</c> allows.
/// No repository call has been made when this is thrown.
/// </summary>
public class PayloadLimitExceededException : AasGeneratorException
{
    /// <summary>The configured maximum number of Blueprints per request.</summary>
    public int Limit { get; }

    /// <inheritdoc />
    public override AasGeneratorErrorCode Code => AasGeneratorErrorCode.InvalidInput;

    /// <summary>Creates the exception for the given configured limit.</summary>
    public PayloadLimitExceededException(int limit)
        : base($"Too many blueprint IDs. Up to {limit} blueprints can be added at once.")
    {
        Limit = limit;
    }

    /// <inheritdoc />
    public override AasGeneratorErrorDto ToErrorDto() => new(Code, Message, null);
}
