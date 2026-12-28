using System.Diagnostics;
using System.Text.Json;
using OpenIGI.Host.Content;

namespace OpenIGI.Server;

/// <summary>Starts the server's checker subprocess and validates the machine-readable output it produced.</summary>
internal static class VerifierProcess
{
    internal static ProcessStartInfo Command(string executable, string assembly, params string[] arguments)
    {
        ProcessStartInfo start = new(executable)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        // A framework-dependent deployment can be started as "dotnet OpenIGI.Server.dll".
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(assembly);
        }

        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        return start;
    }

    internal static async Task<(int ExitCode, string Output)> RunAsync(TimeSpan timeout, CancellationToken stop, params string[] arguments)
    {
        stop.ThrowIfCancellationRequested();
        ProcessStartInfo start = Command(Environment.ProcessPath ?? "OpenIGI.Server", Environment.GetCommandLineArgs()[0], arguments);
        using Process child = Process.Start(start) ?? throw new IOException("The checker process could not be started.");
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(timeout);
        Task<string> output = child.StandardOutput.ReadToEndAsync(CancellationToken.None);
        Task errors = child.StandardError.BaseStream.CopyToAsync(Stream.Null, CancellationToken.None);
        try
        {
            await child.WaitForExitAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
            }
            await child.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            await Task.WhenAll(output, errors).ConfigureAwait(false);
            stop.ThrowIfCancellationRequested();
            return (VerifyMode.Unchecked, "checker timeout");
        }

        await errors.ConfigureAwait(false);
        return (child.ExitCode, (await output.ConfigureAwait(false)).Trim());
    }

    internal static bool HasFingerprints(int exitCode, string output) =>
        exitCode == 0 && ValidObject(output, static root =>
            root.TryGetProperty("version", out JsonElement version) && version.ValueKind == JsonValueKind.String
            && version.GetString() == SessionContent.BuildVersion
            && root.TryGetProperty("titles", out JsonElement titles) && titles.ValueKind == JsonValueKind.Object
            && titles.EnumerateObject().Any());

    internal static bool HasVerdict(int exitCode, string output, bool hasReplay) =>
        (exitCode == VerifyMode.Refused || (exitCode == VerifyMode.Verified && hasReplay))
        && ValidObject(output, root =>
            root.TryGetProperty("checked", out JsonElement complete) && complete.ValueKind == JsonValueKind.True
            && root.TryGetProperty("verified", out JsonElement accepted)
            && accepted.ValueKind == (exitCode == VerifyMode.Verified ? JsonValueKind.True : JsonValueKind.False)
            && root.TryGetProperty("reason", out JsonElement reason) && reason.ValueKind == JsonValueKind.String);

    private static bool ValidObject(string output, Func<JsonElement, bool> validate)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(output);
            return document.RootElement.ValueKind == JsonValueKind.Object && validate(document.RootElement);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
