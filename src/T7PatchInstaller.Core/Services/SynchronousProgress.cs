namespace T7PatchInstaller.Core.Services;

/// <summary>Reports progress on the calling thread, in order, with no thread-pool hop.</summary>
public sealed class SynchronousProgress<T> : IProgress<T>
{
    private readonly Action<T> _handler;
    private readonly object _lock = new();

    public SynchronousProgress(Action<T> handler) => _handler = handler;

    public void Report(T value)
    {
        lock (_lock)
            _handler(value);
    }
}
