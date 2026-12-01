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
        int? transportStatusCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        Details = details;
        TransportStatusCode = transportStatusCode;
    }

    /// <summary>
    /// Gets the transport-neutral failure classification.
    /// </summary>
    public AasGeneratorClientErrorCode ErrorCode { get; }

    /// <summary>
    /// Gets optional structured details suitable for programmatic inspection.
    /// </summary>
    public JToken? Details { get; }

    /// <summary>
    /// Gets an optional transport status retained for diagnostic and compatibility mapping.
    /// </summary>
    public int? TransportStatusCode { get; }
}
