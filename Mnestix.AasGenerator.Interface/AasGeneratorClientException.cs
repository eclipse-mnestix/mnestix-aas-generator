using Newtonsoft.Json.Linq;

namespace Mnestix.AasGenerator.Interface;

/// <summary>
/// Represents a failed generator operation independently of its transport.
/// </summary>
public sealed class AasGeneratorClientException : Exception
{
    /// <summary>
    /// Initializes a generator client failure.
    /// </summary>
    public AasGeneratorClientException(
        AasGeneratorClientErrorCode errorCode,
        string message,
        JToken? details = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        Details = details;
    }

    /// <summary>
    /// Gets the transport-neutral failure classification.
    /// </summary>
    public AasGeneratorClientErrorCode ErrorCode { get; }

    /// <summary>
    /// Gets optional structured details suitable for programmatic inspection.
    /// </summary>
    public JToken? Details { get; }
}
