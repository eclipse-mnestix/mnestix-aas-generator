namespace Mnestix.AasGenerator.Interface;

/// <summary>
/// Classifies failures consistently for in-process and HTTP implementations.
/// </summary>
public enum AasGeneratorClientErrorCode
{
    InvalidInput,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    ValidationFailed,
    DependencyFailure,
    InternalFailure
}
