using OpenIGI.Core.Diagnostics;
using OpenIGI.Host.Dedicated;
using OpenIGI.Host.Multiplayer;
using Xunit;

namespace OpenIGI.Server.Tests;

public sealed class ServerStartupTests
{
    [Fact]
    public void Missing_explicit_configuration_cannot_start_a_public_example_server()
    {
        string missing = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        string[] args = ["-config", missing, "-mission", "1"];
        string path = ServerConfig.DefaultFileName;
        SessionArguments session = SessionArguments.Parse(ServerArguments.TakeConfig(args, ref path), out string[] rest);
        Assert.Equal(missing, path);
        Assert.Equal(1, ServerStartup.Parse(rest).Options.StartMission);
        var error = Assert.Throws<FileNotFoundException>(() =>
            ServerArguments.ReadSettings(path, session, args, NullLogger.Instance));
        Assert.Equal(path, error.FileName);
    }

    [Fact]
    public void Command_line_overrides_preserve_unlisted_server_settings()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllLines(path, ["public 0", "room 0", "password local", "port 24000", "map 11 coop"]);
            string[] args = ["-config", path, "-title", "igi2", "-port", "26002", "-console", "-lockstep", "-frames", "10"];
            string config = ServerConfig.DefaultFileName;
            SessionArguments session = SessionArguments.Parse(ServerArguments.TakeConfig(args, ref config), out string[] rest);
            ServerStartup startup = ServerStartup.Parse(rest);
            ServerConfig settings = ServerArguments.ReadSettings(config, session, args, NullLogger.Instance);
            Assert.Equal("igi2", startup.Options.Title);
            Assert.True(startup.Lockstep);
            Assert.Equal(10, startup.Limit);
            Assert.False(settings.Public);
            Assert.False(settings.Room);
            Assert.Equal("local", settings.Password);
            Assert.Equal(26002, settings.Port);
            Assert.Equal(new RotationEntry(11, "coop"), Assert.Single(settings.Rotation));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("-frames", "-1")]
    [InlineData("-frames", "many")]
    [InlineData("-invalid", "0")]
    public void Bad_server_options_are_rejected_before_binding_transport(string option, string value) =>
        Assert.Throws<ArgumentException>(() => ServerStartup.Parse([option, value]));
}
