using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using OpenIGI.Host.Content;
using Xunit;

namespace OpenIGI.Server.Tests;

public sealed class VerifierProcessTests
{
    private const string Accepted = """{"checked":true,"verified":true,"reason":""}""";
    private const string Rejected = """{"checked":true,"verified":false,"reason":"invalid"}""";

    [Theory]
    [InlineData("OpenIGI.Server", false)]
    [InlineData("OpenIGI.Server.exe", false)]
    [InlineData("dotnet", true)]
    [InlineData("dotnet.exe", true)]
    public void The_worker_relaunches_the_same_server_and_preserves_each_argument(string executable, bool framework)
    {
        const string assembly = "server folder/OpenIGI.Server.dll";
        var start = VerifierProcess.Command(executable, assembly, "-verify", "runs/one file.oigr");
        Assert.Equal(executable, start.FileName);
        Assert.True(start.RedirectStandardOutput && start.RedirectStandardError);
        Assert.False(start.UseShellExecute);
        string[] wanted = framework ? [assembly, "-verify", "runs/one file.oigr"] : ["-verify", "runs/one file.oigr"];
        Assert.Equal(wanted, start.ArgumentList);
    }

    [Theory]
    [InlineData(0, Accepted, true, true)]
    [InlineData(1, Rejected, false, true)]
    [InlineData(1, Accepted, true, false)]
    [InlineData(0, Rejected, true, false)]
    [InlineData(0, Accepted, false, false)]
    [InlineData(2, Rejected, false, false)]
    [InlineData(-1, Rejected, false, false)]
    [InlineData(1, "could not launch", false, false)]
    [InlineData(1, "{}", false, false)]
    [InlineData(1, """{"checked":false,"verified":false,"reason":"no game"}""", false, false)]
    public void Only_a_checked_verdict_consistent_with_the_exit_and_output_is_submitted(int exit, string json, bool replay, bool expected) =>
        Assert.Equal(expected, VerifierProcess.HasVerdict(exit, json, replay));

    [Fact]
    public void Fingerprints_require_the_current_build_and_installed_titles()
    {
        string files = $$"""{"version":"{{SessionContent.BuildVersion}}","titles":{"igi1":{"1":["abc"]} } }""";
        Assert.True(VerifierProcess.HasFingerprints(0, files));
        Assert.False(VerifierProcess.HasFingerprints(1, files));
        Assert.False(VerifierProcess.HasFingerprints(0, "could not load server"));
        Assert.False(VerifierProcess.HasFingerprints(0, files.Replace(SessionContent.BuildVersion, "other", StringComparison.Ordinal)));
        Assert.False(VerifierProcess.HasFingerprints(0, $$"""{"version":"{{SessionContent.BuildVersion}}","titles":{} }"""));
    }

    [Fact]
    public void The_result_keeps_the_json_length_and_optional_checked_replay_in_order()
    {
        byte[] replay = [42, 0, 7];
        byte[] body = VerifyWorker.VerdictBody(Accepted, replay);
        int length = BinaryPrimitives.ReadInt32LittleEndian(body);
        Assert.Equal(Encoding.UTF8.GetByteCount(Accepted), length);
        using var json = JsonDocument.Parse(body.AsMemory(4, length));
        Assert.True(json.RootElement.GetProperty("verified").GetBoolean());
        Assert.Equal(replay, body[(4 + length)..]);
    }
}
