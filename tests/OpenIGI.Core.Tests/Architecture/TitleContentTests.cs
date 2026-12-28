using System.Text.RegularExpressions;
using Xunit;

namespace OpenIGI.Core.Tests.Architecture;

/// <summary>Shared hosts and graphics code consume resolved pack keys and title metadata.</summary>
public sealed class TitleContentTests
{
    private static readonly Regex TitleMarker = new(
        @"LOCAL:|MISSION:|TASKTYPE_|WEAPON_ID_",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Each title owns its identifiers. The world and file system own resource naming.</summary>
    [Fact]
    public void Shared_clients_and_servers_do_not_embed_title_content()
    {
        string[] names = ["OpenIGI.Presentation", "OpenIGI.Host", "OpenIGI.Sessions", "OpenIGI.Composition", "OpenIGI.Simulation.Composition"];
        IEnumerable<ProjectInfo> projects = names.Select(name => RepositoryLayout.Projects[name])
            .Concat(RepositoryLayout.Projects.Values.Where(static project => project.IsRendering));
        string[] offenders = [.. projects.SelectMany(static project => project.Sources())
            .Where(static path => TitleMarker.IsMatch(File.ReadAllText(path)))
            .Select(static path => Path.GetRelativePath(RepositoryLayout.Root, path))];

        Assert.True(offenders.Length == 0, "Move title content or resource naming out of these files.\n  " + string.Join("\n  ", offenders));
    }
}
