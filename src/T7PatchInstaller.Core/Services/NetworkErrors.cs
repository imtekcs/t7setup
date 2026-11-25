namespace T7PatchInstaller.Core.Services;

public static class NetworkErrors
{
    public const string FriendlyMessage =
        "Could not reach GitHub. Check your internet connection and try again.";

    public static string? Describe(Exception ex)
    {
        for (var e = ex; e != null; e = e.InnerException)
        {
            if (e is HttpRequestException or System.Net.Sockets.SocketException)
                return FriendlyMessage;
            if (e is TaskCanceledException tce && !tce.CancellationToken.IsCancellationRequested)
                return FriendlyMessage;
        }
        return null;
    }
}
