namespace T7Setup.Core.Services;

/// <summary>
/// Thrown when a real install is requested in a folder that already has an install record.
/// </summary>
public sealed class ExistingInstallException : InvalidOperationException
{
    public ExistingInstallException(string message) : base(message)
    {
    }
}