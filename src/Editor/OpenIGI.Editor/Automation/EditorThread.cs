using System.Collections.Concurrent;

namespace OpenIGI.Editor.Automation;

/// <summary>
/// The editor's own thread as somewhere work can be sent: work posted from any thread runs at the next frame, and what it
/// awaits comes back to a later frame, so a tool can wait for a mission to load while the editor keeps drawing.
/// </summary>
internal sealed class EditorThread : SynchronizationContext, IEditorThread, IDisposable
{
    private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _posted = new();
    private readonly Lock _gate = new();
    private CancellationTokenSource? _lifetime = new();

    /// <inheritdoc/>
    public override void Post(SendOrPostCallback d, object? state)
    {
        lock (_gate)
        {
            if (_lifetime is not null)
            {
                _posted.Enqueue((d, state));
            }
        }
    }

    /// <inheritdoc/>
    public override void Send(SendOrPostCallback d, object? state) =>
        throw new NotSupportedException("Work is posted to the editor's thread, never sent: the caller would wait on a frame that waits on it.");

    /// <inheritdoc/>
    public override SynchronizationContext CreateCopy() => this;

    /// <inheritdoc/>
    public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellation)
    {
        using CancellationTokenSource call = BeginCall(cancellation);
        CancellationToken token = call.Token;
        token.ThrowIfCancellationRequested();

        // Start on the editor thread so awaits in the tool resume on subsequent frames. Closing the
        // editor must also release a caller waiting for a frame that will never arrive.
        TaskCompletionSource<Task<T>> started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(
            _ =>
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                try
                {
                    started.TrySetResult(work());
                }
                catch (Exception error)
                {
                    started.TrySetException(error);
                }
            },
            null);
        return await started.Task.Unwrap().WaitAsync(token).ConfigureAwait(false);
    }

    private CancellationTokenSource BeginCall(CancellationToken cancellation)
    {
        lock (_gate)
        {
            if (_lifetime is null)
            {
                throw new OperationCanceledException("The editor has closed.");
            }

            return CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token, cancellation);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        CancellationTokenSource? lifetime;
        lock (_gate)
        {
            lifetime = _lifetime;
            _lifetime = null;
            _posted.Clear();
        }

        lifetime?.Cancel();
        lifetime?.Dispose();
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
