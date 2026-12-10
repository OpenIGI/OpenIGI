using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Mcp;

/// <summary>
/// The protocol over a pair of text streams, one JSON-RPC message per line: how a client that starts the server as a
/// process talks to it through its standard input and output.
/// </summary>
/// <remarks>
/// Requests are handled as they arrive, side by side, and each reply is written whole on its own line; nothing else may
/// write to the output, so a program serving this way logs to its standard error.
/// </remarks>
public sealed class McpStdioTransport : IDisposable
{
    private readonly McpServer _server;
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly IOpenIgiLogger _logger;
    private readonly SemaphoreSlim _writing = new(1, 1);

    /// <summary>Initializes a new instance of the <see cref="McpStdioTransport"/> class.</summary>
    /// <param name="server">What answers the messages.</param>
    /// <param name="input">Where they arrive.</param>
    /// <param name="output">Where the replies go.</param>
    /// <param name="logger">Where failures are logged.</param>
    public McpStdioTransport(McpServer server, TextReader input, TextWriter output, IOpenIgiLogger? logger = null)
    {
        _server = server;
        _input = input;
        _output = output;
        _logger = logger ?? NullLogger.Instance;
    }

    /// <inheritdoc/>
    public void Dispose() => _writing.Dispose();

    /// <summary>Serves until the input ends or the token is cancelled.</summary>
    /// <param name="cancellation">Stops serving.</param>
    /// <returns>When the input has ended and every request taken has been answered.</returns>
    public async Task RunAsync(CancellationToken cancellation)
    {
        List<Task> running = [];
        while (!cancellation.IsCancellationRequested)
        {
            string? line = await _input.ReadLineAsync(cancellation).ConfigureAwait(false);
            if (line is null)
            {
                break;
            }

            if (line.Length == 0)
            {
                continue;
            }

            running.RemoveAll(static t => t.IsCompleted);
            running.Add(AnswerAsync(line, cancellation));
        }

        await Task.WhenAll(running).ConfigureAwait(false);
    }

    private async Task AnswerAsync(string line, CancellationToken cancellation)
    {
        try
        {
            if (await _server.HandleAsync(line, cancellation).ConfigureAwait(false) is not { } reply)
            {
                return;
            }

            await _writing.WaitAsync(cancellation).ConfigureAwait(false);
            try
            {
                await _output.WriteLineAsync(reply).ConfigureAwait(false);
                await _output.FlushAsync(cancellation).ConfigureAwait(false);
            }
            finally
            {
                _writing.Release();
            }
        }
        catch (OperationCanceledException)
        {
            // Serving stopped; the client is gone.
        }
        catch (IOException error)
        {
            _logger.Warning(McpServer.LogCategory, "Could not write a reply.", error);
        }
    }
}
