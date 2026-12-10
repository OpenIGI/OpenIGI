using System.Collections.Concurrent;

namespace OpenIGI.Editor.Automation;

/// <summary>
/// The editor's own thread as somewhere work can be sent: work posted from any thread runs at the next frame, and what it
/// awaits comes back to a later frame, so a tool can wait for a mission to load while the editor keeps drawing.
/// </summary>
internal sealed class EditorThread : SynchronizationContext, IEditorThread
{
    private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _posted = new();

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object? state) => _posted.Enqueue((d, state));

    /// <inheritdoc/>
    public override void Send(SendOrPostCallback d, object? state) =>
        throw new NotSupportedException("Work is posted to the editor's thread, never sent: the caller would wait on a frame that waits on it.");

    /// <inheritdoc/>
    public override SynchronizationContext CreateCopy() => this;

    /// <inheritdoc/>
    public Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellation)
    {
        TaskCompletionSource<T> done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(
            _ =>
            {
                if (cancellation.IsCancellationRequested)
                {
                    done.TrySetCanceled(cancellation);
                    return;
                }

                Task<T> running;
                try
                {
                    running = work();
                }
                catch (Exception error)
                {
                    done.TrySetException(error);
                    return;
                }

                running.ContinueWith(
                    static (t, state) =>
                    {
                        TaskCompletionSource<T> completion = (TaskCompletionSource<T>)state!;
                        if (t.IsFaulted)
                        {
                            completion.TrySetException(t.Exception!.InnerExceptions);
                        }
                        else if (t.IsCanceled)
                        {
                            completion.TrySetCanceled();
                        }
                        else
                        {
                            completion.TrySetResult(t.Result);
                        }
                    },
                    done,
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            },
            null);
        return done.Task;
    }

    /// <summary>Runs what has been posted, on the editor's thread, as part of a frame.</summary>
    /// <param name="budget">How long it may take before the rest waits for the next frame.</param>
    public void Pump(TimeSpan budget)
    {
        if (_posted.IsEmpty)
        {
            return;
        }

        SynchronizationContext? previous = Current;
        SetSynchronizationContext(this);
        try
        {
            long until = Environment.TickCount64 + (long)budget.TotalMilliseconds;
            int count = _posted.Count;
            while (count-- > 0 && _posted.TryDequeue(out (SendOrPostCallback Callback, object? State) item))
            {
                item.Callback(item.State);
                if (Environment.TickCount64 > until)
                {
                    break;
                }
            }
        }
        finally
        {
            SetSynchronizationContext(previous);
        }
    }
}
