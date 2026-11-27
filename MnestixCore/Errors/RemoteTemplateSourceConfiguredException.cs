namespace MnestixCore.Errors;

/// <summary>
/// Indicates that local template writes are disabled because a remote template source is configured.
/// </summary>
public sealed class RemoteTemplateSourceConfiguredException()
    : InvalidOperationException(
        "SubmodelTemplatesApiUrl is configured. Use the remote templates API instead.");
