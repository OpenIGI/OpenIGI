using OpenIGI.Core.Titles;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Simulation.Composition;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>The multiplayer options, taken off a command line before the host's parser sees it.</summary>
public sealed class SessionArgumentsTests
{
    [Fact]
    public void Rooms_and_command_line_use_the_registered_games_model_and_mode_lists()
    {
        var first = SimulationCatalog.Igi1.Multiplayer;
        var second = SimulationCatalog.Igi2.Multiplayer;
        Assert.Equal([MatchModes.Coop, MatchModes.TeamDeathmatch, MatchModes.FreeForAll, MatchModes.Elimination, MatchModes.SearchAndDestroy], first.HostModes);
        Assert.Equal([MatchModes.Coop], second.HostModes);
        Assert.NotSame(first.Looks.Chosen, second.Looks.Chosen);

        SessionArguments session = SessionArguments.Parse(["-skin", "harrison"], out _);
        Assert.Equal("harrison", session.LookFor(first.Looks));
        Assert.Equal(second.Looks.Default.Id, session.LookFor(second.Looks));
        session = session with { Skin = "IGIAgent2" };
        Assert.Equal("igiagent2", session.LookFor(second.Looks));
        Assert.Equal(first.Looks.Default.Id, session.LookFor(first.Looks));
    }

    [Fact]
    public void TheMultiplayerOptionsAreTakenAndTheRestLeft()
    {
        SessionArguments session = SessionArguments.Parse(
            ["-title", "igi2", "-connect", "10.0.0.5:26010", "-name", "Anya", "-password", "x", "-mission", "5"], out string[] rest);

        Assert.Equal("10.0.0.5:26010", session.Connect);
        Assert.Equal("Anya", session.PlayerName);
        Assert.Equal("x", session.Password);
        Assert.False(session.Listen);
        Assert.Equal(["-title", "igi2", "-mission", "5"], rest);
    }

    [Fact]
    public void ADedicatedServersOptionsHaveTheirDefaults()
    {
        SessionArguments session = SessionArguments.Parse(["-listen", "-maxplayers", "99"], out string[] rest);

        Assert.True(session.Listen);
        Assert.Equal(SessionArguments.DefaultPort, session.Port);
        Assert.Equal(32, session.MaxPlayers);
        Assert.Equal(MatchModes.TeamDeathmatch, SessionArguments.Parse(["-mode", "TDM"], out _).Mode);
        Assert.Empty(rest);
    }

    [Theory]
    [InlineData("-port", "0")]
    [InlineData("-port", "bad")]
    [InlineData("-maxplayers", "9999999999999999")]
    [InlineData("-mode", "invalid")]
    [InlineData("-connect")]
    public void ABadOptionIsRefused(params string[] args) =>
        Assert.Throws<ArgumentException>(() => SessionArguments.Parse(args, out _));
}
