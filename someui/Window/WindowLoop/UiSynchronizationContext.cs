using System.Collections.Concurrent;

namespace someui;

public sealed class UiSynchronizationContext : SynchronizationContext
{
    private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _queue = new();
    private readonly int _uiThreadId = Environment.CurrentManagedThreadId;

    public bool IsOnUiThread => Environment.CurrentManagedThreadId == _uiThreadId;

    public override void Post(SendOrPostCallback d, object? state)
    {
        _queue.Enqueue((d, state));
        WindowLoop.Wake();
    }

    public override void Send(SendOrPostCallback d, object? state)
    {
        if (IsOnUiThread)
        {
            d(state);
            return;
        }

        using var done = new ManualResetEventSlim(false);
        Post(_ =>
        {
            try { d(state); }
            finally { done.Set(); }
        }, null);
        done.Wait();
    }

    public void ExecutePending()
    {
        while (_queue.TryDequeue(out var item))
            item.Callback(item.State);
    }
}