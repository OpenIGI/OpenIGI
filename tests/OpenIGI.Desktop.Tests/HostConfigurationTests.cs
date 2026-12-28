using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Config;
using OpenIGI.Game.Igi1;
using OpenIGI.Game.Igi2;
using OpenIGI.Host.Configuration;
using Xunit;

namespace OpenIGI.Desktop.Tests;

public sealed class HostConfigurationTests
{
    [Fact]
    public void Only_a_compatible_installation_can_seed_the_shared_profile()
    {
        VirtualFileSystem files = Installation();

        // Both games ship a config.qvm. Give it a valid shared profile to detect even a silent second read.
        Assert.Equal("Retail", Load(files, new Igi1DataLayout()));
        Assert.Equal(GameConfig.DefaultProfileName, Load(files, new Igi2DataLayout()));
    }

    [Fact]
    public void Personal_profiles_take_precedence_in_both_titles()
    {
        VirtualFileSystem files = Installation();
        DirectoryInfo temp = Directory.CreateTempSubdirectory("openigi-profiles-");
        string path = Path.Combine(temp.FullName, HostConfiguration.FileName);
        try
        {
            Assert.Equal("Legacy", Load(files, new Igi1DataLayout(), path));
            Assert.Equal("Legacy", Load(files, new Igi2DataLayout(), path));
            Assert.False(File.Exists(path));

            File.WriteAllBytes(path, Profile("Personal"));
            Assert.Equal("Personal", Load(files, new Igi1DataLayout(), path));
            Assert.Equal("Personal", Load(files, new Igi2DataLayout(), path));
        }
        finally
        {
            File.Delete(path);
            temp.Delete();
        }
    }

    private static VirtualFileSystem Installation()
    {
        MemoryFileDevice local = new();
        local.Add("config.qvm", Profile("Retail"));
        local.Add(HostConfiguration.FileName, Profile("Legacy"));
        VirtualFileSystem files = new();
        files.RegisterDevice(local);
        return files;
    }

    private static byte[] Profile(string name)
    {
        GameConfig config = GameConfig.CreateDefault();
        config.Active!.Name = name;
        return ConfigScriptWriter.Write(config);
    }

    private static string Load(VirtualFileSystem files, ITitleDataLayout layout, string? playerFile = null) =>
        HostConfiguration.Load(files, layout, NullLogger.Instance, playerFile).Active!.Name;
}
