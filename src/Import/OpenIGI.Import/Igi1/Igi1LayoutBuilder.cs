using System.Globalization;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Import.Scene;

namespace OpenIGI.Import.Igi1;

/// <summary>Lays an imported map out for the multiplayer modes: its starts, its sites, its buy zones and its bounds.</summary>
/// <remarks>
/// <para>
/// Sides follow the round modes' roles: the side that plants (Counter-Strike's terrorists) is <see cref="TeamRoster.Good"/>,
/// <c>SearchAndDestroyMode.Attackers</c>; the side that defends is <see cref="TeamRoster.Bad"/>. A free-for-all start is
/// laid out for <see cref="MatchModes.FreeForAll"/> alone, so team modes keep the sides' starts and free-for-all keeps its
/// own (<see cref="MpLayout.ForMode"/>).
/// </para>
/// <para>
/// Sites and zones keep their boxes (<see cref="MpPoint.Box"/>), grown up and down by
/// <see cref="Igi1ImportOptions.ZoneSlackMetres"/> so a player standing on the floor is inside; their radius is the box's
/// half-width, for what draws a ring. Sites are lettered by the name the map gave them when it is a letter, else in order.
/// </para>
/// </remarks>
public static class Igi1LayoutBuilder
{
    /// <summary>Lays a map out.</summary>
    /// <param name="scene">The map.</param>
    /// <param name="frame">Where it stands in the level.</param>
    /// <param name="map">The level as sessions name it: its mission number.</param>
    /// <param name="options">How it is built.</param>
    /// <returns>The layout.</returns>
    public static MpLayout Build(ImportedScene scene, Igi1WorldFrame frame, string map, Igi1ImportOptions options)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        double[] Units(Vector3d metres)
        {
            Vector3d u = frame.ToUnits(metres);
            return [u.X, u.Y, u.Z];
        }

        MpSpawn[] spawns = [.. scene.Spawns.Select(s => new MpSpawn(
            Units(s.Feet),
            (float)Igi1WorldFrame.GammaDegrees(s.YawDegrees),
            s.IsDeathmatch ? -1 : TeamOf(s.Side),
            s.IsDeathmatch ? [MatchModes.FreeForAll] : null))];

        List<MpPoint> points = [];
        ImportedZone[] sites = [.. scene.Zones.Where(static z => z.Kind == ZoneKind.BombSite)];
        string[] letters = SiteLetters(sites);
        for (int i = 0; i < sites.Length; i++)
        {
            points.Add(Zone(sites[i], letters[i], MpPointKind.BombSite, TeamRoster.Bad));
        }

        int buy = 0;
        foreach (ImportedZone zone in scene.Zones.Where(static z => z.Kind == ZoneKind.BuyZone))
        {
            points.Add(Zone(zone, $"BUY{++buy}", MpPointKind.BuyZone, TeamOf(zone.Side)));
        }

        int rescue = 0;
        foreach (ImportedZone zone in scene.Zones.Where(static z => z.Kind == ZoneKind.HostageRescue))
        {
            points.Add(Zone(zone, $"R{++rescue}", MpPointKind.Rescue, TeamRoster.Bad));
        }

        for (int i = 0; i < scene.Hostages.Count; i++)
        {
            points.Add(new MpPoint($"H{i + 1}", MpPointKind.Hostage, Units(scene.Hostages[i]), WorldUnits.PerMetre, TeamRoster.Good));
        }

        (Vector3d min, Vector3d max) = scene.Bounds();
        double margin = options.BoundsMarginMetres;
        MpBox bounds = new(
            Units(new Vector3d(min.X - margin, min.Y - margin, min.Z - 3)),
            Units(new Vector3d(max.X + margin, max.Y + margin, max.Z + 10)));

        List<string> modes = [MatchModes.TeamDeathmatch, MatchModes.FreeForAll, MatchModes.Elimination];
        if (sites.Length > 0)
        {
            modes.Add(MatchModes.SearchAndDestroy);
        }

        return new MpLayout
        {
            Title = "igi1",
            Map = map,
            Name = scene.Name,
            Modes = [.. modes],
            Bounds = [bounds],
            Spawns = spawns,
            Points = [.. points],
        };

        MpPoint Zone(ImportedZone zone, string id, MpPointKind kind, int team)
        {
            Vector3d low = new(zone.Min.X, zone.Min.Y, zone.Min.Z - options.ZoneSlackMetres);
            Vector3d high = new(zone.Max.X, zone.Max.Y, zone.Max.Z + options.ZoneSlackMetres);
            double radius = Math.Max(zone.Max.X - zone.Min.X, zone.Max.Y - zone.Min.Y) * 0.5 * WorldUnits.PerMetre;
            return new MpPoint(id, kind, Units(zone.Centre), radius, team, new MpBox(Units(low), Units(high)));
        }
    }

    private static int TeamOf(TeamSide side) => side switch
    {
        TeamSide.Attackers => TeamRoster.Good,
        TeamSide.Defenders => TeamRoster.Bad,
        _ => -1,
    };

    // A site the map calls by a single letter keeps it; the rest take the letters left over, in order.
    private static string[] SiteLetters(ImportedZone[] sites)
    {
        string[] letters = new string[sites.Length];
        HashSet<string> taken = [];
        for (int i = 0; i < sites.Length; i++)
        {
            string? label = sites[i].Label?.Trim().ToUpperInvariant();
            if (label is { Length: 1 } && char.IsAsciiLetterUpper(label[0]) && taken.Add(label))
            {
                letters[i] = label;
            }
        }

        char next = 'A';
        for (int i = 0; i < sites.Length; i++)
        {
            if (letters[i] is null)
            {
                while (taken.Contains(next.ToString(CultureInfo.InvariantCulture)))
                {
                    next++;
                }

                letters[i] = next.ToString(CultureInfo.InvariantCulture);
                taken.Add(letters[i]);
            }
        }

        return letters;
    }
}
