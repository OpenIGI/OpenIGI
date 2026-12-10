using System.Net;
using System.Security.Cryptography;
using System.Text;
using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Mcp;

/// <summary>
/// The protocol over HTTP on this machine alone (the specification's "streamable HTTP", answering each request with one
/// JSON reply): how a client reaches a server that is already running, such as the editor inside the game.
/// </summary>
/// <remarks>
/// <para>
/// It listens on <c>localhost</c> only, and every request must carry the bearer token it was started with, so neither
/// another machine nor a web page the user has open can drive it. A request from a browser page (one with an
/// <c>Origin</c> that is not this machine) is refused outright.
/// </para>
/// </remarks>
public sealed class McpHttpTransport : IDisposable
{
    private const string SessionHeader = "Mcp-Session-Id";

    private readonly McpServer _server;
    private readonly IOpenIgiLogger _logger;
    private readonly HttpListener _listener = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly string _session = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
    private Task? _serving;

    /// <summary>Initializes a new instance of the <see cref="McpHttpTransport"/> class.</summary>
    /// <param name="server">What answers the messages.</param>
    /// <param name="port">The port to listen on.</param>
    /// <param name="token">The bearer token every request must carry; a fresh random one when <see langword="null"/>.</param>
    /// <param name="logger">Where failures are logged.</param>
    public McpHttpTransport(McpServer server, int port, string? token = null, IOpenIgiLogger? logger = null)
    {
        _server = server;
        _logger = logger ?? NullLogger.Instance;
        Port = port;
        Token = token ?? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        _listener.Prefixes.Add($"http://localhost:{port}/");
    }

    /// <summary>Gets the port.</summary>
    public int Port { get; }

    /// <summary>Gets the bearer token a client must send.</summary>
    public string Token { get; }

    /// <summary>Gets the address a client connects to.</summary>
    public string Endpoint => $"http://localhost:{Port}/mcp";

    /// <summary>Starts listening.</summary>
    /// <exception cref="HttpListenerException">The port is taken.</exception>
    public void Start()
    {
        _listener.Start();
        _serving = Task.Run(() => ServeAsync(_stopping.Token));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _stopping.Cancel();
        if (_listener.IsListening)
        {
            _listener.Stop();
        }

        _listener.Close();
        try
        {
            _serving?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // It stopped because it was told to.
        }

        _stopping.Dispose();
    }

    private async Task ServeAsync(CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (Exception error) when (error is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            _ = Task.Run(() => AnswerAsync(context, cancellation), cancellation);
        }
    }

    private async Task AnswerAsync(HttpListenerContext context, CancellationToken cancellation)
    {
        HttpListenerResponse response = context.Response;
        try
        {
            HttpListenerRequest request = context.Request;
            if (!IsLocalOrigin(request.Headers["Origin"]) || !HasToken(request.Headers["Authorization"]))
            {
                await RespondAsync(response, HttpStatusCode.Forbidden, "Forbidden.", cancellation).ConfigureAwait(false);
                return;
            }

            if (!request.Url!.AbsolutePath.TrimEnd('/').Equals("/mcp", StringComparison.OrdinalIgnoreCase))
            {
                await RespondAsync(response, HttpStatusCode.NotFound, "Not found.", cancellation).ConfigureAwait(false);
                return;
            }

            switch (request.HttpMethod)
            {
                case "POST":
                    break;
                case "DELETE":
                    await RespondAsync(response, HttpStatusCode.OK, string.Empty, cancellation).ConfigureAwait(false);
                    return;
                default:
                    // No stream of messages from the server: it never speaks first.
                    await RespondAsync(response, HttpStatusCode.MethodNotAllowed, "POST only.", cancellation).ConfigureAwait(false);
                    return;
            }

            string body;
            using (StreamReader reader = new(request.InputStream, Encoding.UTF8))
            {
                body = await reader.ReadToEndAsync(cancellation).ConfigureAwait(false);
            }

            string? reply = await _server.HandleAsync(body, cancellation).ConfigureAwait(false);
            response.Headers[SessionHeader] = _session;
            if (reply is null)
            {
                await RespondAsync(response, HttpStatusCode.Accepted, string.Empty, cancellation).ConfigureAwait(false);
                return;
            }

            response.ContentType = "application/json";
            await RespondAsync(response, HttpStatusCode.OK, reply, cancellation).ConfigureAwait(false);
        }
        catch (Exception error) when (error is HttpListenerException or IOException or ObjectDisposedException or OperationCanceledException)
        {
            _logger.Debug(McpServer.LogCategory, $"A request ended early: {error.Message}");
        }
        finally
        {
            response.Close();
        }
    }

    private bool HasToken(string? authorization)
    {
        const string Scheme = "Bearer ";
        if (authorization is null || !authorization.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        byte[] given = Encoding.UTF8.GetBytes(authorization[Scheme.Length..].Trim());
        byte[] expected = Encoding.UTF8.GetBytes(Token);
        return CryptographicOperations.FixedTimeEquals(given, expected);
    }

    private static bool IsLocalOrigin(string? origin) =>
        origin is null
        || (Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) && (uri.IsLoopback || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)));

    private static async Task RespondAsync(HttpListenerResponse response, HttpStatusCode status, string body, CancellationToken cancellation)
    {
        response.StatusCode = (int)status;
        byte[] bytes = Encoding.UTF8.GetBytes(body);
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes, cancellation).ConfigureAwait(false);
    }
}
