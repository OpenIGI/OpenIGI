using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Modifiers;

/// <summary>What the randomizers changed in a level, for the log and the tests.</summary>
/// <param name="GunsSwapped">How many guards were handed another gun.</param>
/// <param name="PostsMoved">How many guards start at another's post.</param>
/// <param name="PickupsMoved">How many pickups lie where another did.</param>
/// <param name="Protected">How many tasks the level's expressions name, which were left alone.</param>
public readonly record struct LevelRewrite(int GunsSwapped, int PostsMoved, int PickupsMoved, int Protected)
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"{GunsSwapped} guns swapped, {PostsMoved} posts moved, {PickupsMoved} pickups moved, {Protected} tasks protected";
}

/// <summary>
/// Rewrites a Project I.G.I. level's tree as the mission modifiers ask, before anything reads it: the guards' guns and
/// posts and where the level's pickups lie.
/// </summary>
/// <remarks>
/// <para>
/// A pure function of the tree, the seed and the mission: the same three make the same level every time it is built, so a
/// restart, a save read onto it and the checker's replay all meet the level the run met. Each randomizer draws its own stream
/// (<see cref="ModifierRandom"/>), in the tree's own order.
/// </para>
/// <para>
/// What the mission is built around is never touched (<see cref="ProtectedTasks"/>): a guard an objective names or one
/// carrying an item, a pickup an expression reads, a human a cutscene stages, a guard generator's template.
/// </para>
/// </remarks>
public static class Igi1LevelModifiers
{
    /// <summary>The guns a rifleman may be handed instead of his own: every two-handed automatic the guards carry in the
    /// campaign.</summary>
    public static IReadOnlyList<string> Rifles { get; } =
    [
        "WEAPON_ID_AK47", "WEAPON_ID_M16A2", "WEAPON_ID_MP5SD", "WEAPON_ID_UZI", "WEAPON_ID_SPAS12", "WEAPON_ID_MINIMI",
        "WEAPON_ID_JACKHAMMER",
    ];

    /// <summary>The guns a pistol guard may be handed instead of his own.</summary>
    public static IReadOnlyList<string> Pistols { get; } = ["WEAPON_ID_GLOCK", "WEAPON_ID_COLT", "WEAPON_ID_DESERTEAGLE"];

    /// <summary>Rewrites a level.</summary>
    /// <param name="root">The level's task tree.</param>
    /// <param name="modifiers">The modifiers in force.</param>
    /// <param name="missionId">The mission.</param>
    /// <returns>What was changed.</returns>
    public static LevelRewrite Rewrite(GameTask root, MissionModifiers modifiers, int missionId)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(modifiers);
        if (!modifiers.GuardWeapons && !modifiers.GuardPosts && !modifiers.Pickups)
        {
            return default;
        }

        ProtectedTasks named = ProtectedTasks.Find(root);
        List<HumanSoldierTask> guards = [.. Guards(root, named)];
        int guns = modifiers.GuardWeapons ? SwapGuns(guards, ModifierRandom.For(modifiers.Seed, missionId, ModifierDraw.GuardWeapons)) : 0;
        int posts = modifiers.GuardPosts ? MovePosts(guards, ModifierRandom.For(modifiers.Seed, missionId, ModifierDraw.GuardPosts)) : 0;
        int pickups = modifiers.Pickups ? MovePickups(root, named, ModifierRandom.For(modifiers.Seed, missionId, ModifierDraw.Pickups)) : 0;
        if (posts > 0 || pickups > 0)
        {
            root.PlacementsChanged();
        }

        return new LevelRewrite(guns, posts, pickups, named.Count);
    }

    /// <summary>Takes the medipacks out of a level's gun pickups, as though they had been picked up before it began.</summary>
    /// <param name="pickups">The level's gun pickups, just built.</param>
    /// <param name="modifiers">The modifiers in force.</param>
    public static void Withhold(IEnumerable<GunPickup> pickups, MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(pickups);
        ArgumentNullException.ThrowIfNull(modifiers);
        if (!modifiers.NoMedipacks)
        {
            return;
        }

        foreach (GunPickup pickup in pickups)
        {
            if (string.Equals(pickup.Weapon.ScriptId, "WEAPON_ID_MEDIPACK", StringComparison.Ordinal))
            {
                pickup.IsCollected = true;
            }
        }
    }

    /// <summary>
    /// Takes the medipack boxes out of a level's other pickups, and scales what each box of rounds holds, before any is taken.
    /// </summary>
    /// <param name="pickups">The level's generic and ammunition pickups, just built.</param>
    /// <param name="modifiers">The modifiers in force.</param>
    public static void Withhold(IEnumerable<GenericPickup> pickups, MissionModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(pickups);
        ArgumentNullException.ThrowIfNull(modifiers);
        if (!modifiers.NoMedipacks && modifiers.AmmoScale >= 1f)
        {
            return;
        }

        foreach (GenericPickup pickup in pickups)
        {
            if (!string.Equals(pickup.Task.Type.Name, "AmmoPickup", StringComparison.Ordinal)
                || !pickup.Task.TryGetValue("ID", out object? raw) || raw is not string id)
            {
                continue;
            }

            if (string.Equals(id, "AMMO_ID_MEDIPACK", StringComparison.Ordinal))
            {
                pickup.IsCollected |= modifiers.NoMedipacks;
                continue;
            }

            if (modifiers.AmmoScale < 1f && pickup.Task.TryGetValue("Ammo", out object? amount) && amount is IConvertible count)
            {
                int scaled = Igi1LoadoutModifiers.Scaled(count.ToInt32(System.Globalization.CultureInfo.InvariantCulture), modifiers.AmmoScale);
                pickup.Task.TrySetScriptValue("Ammo", Convert.ChangeType(scaled, amount.GetType(), System.Globalization.CultureInfo.InvariantCulture));
            }
        }
    }

    // The guards a randomizer may touch, in the tree's order.
    private static IEnumerable<HumanSoldierTask> Guards(GameTask root, ProtectedTasks named)
    {
        foreach (GameTask task in root.Descendants())
        {
            if (task is HumanSoldierTask soldier
                && !named.IsNamed(soldier)
                && !CinematicActor.IsStaged(soldier)
                && !soldier.Ancestors().Any(static a => a is GuardGeneratorTask)
                && !ProtectedTasks.CarriesItem(soldier, static child => child is HumanAiTask))
            {
                yield return soldier;
            }
        }
    }

    private static int SwapGuns(List<HumanSoldierTask> guards, IgiRandom random)
    {
        int swapped = 0;
        foreach (HumanSoldierTask guard in guards)
        {
            // Slot 0 is the gun in hand (PlayerLoadout.WeaponsOf), whatever Gun* type the level declares it as (Gun, GunMP5SD):
            // read through the task's own script values, which every type has; a grenade beside it stays.
            GameTask? gun = guard.Children.FirstOrDefault(static c =>
                c.TryGetScriptValue("ID", out object? raw) && raw is string id && id.StartsWith("WEAPON_ID_", StringComparison.Ordinal));
            if (gun is null || !gun.TryGetScriptValue("ID", out object? held) || held is not string current)
            {
                continue;
            }

            IReadOnlyList<string>? pool = Rifles.Contains(current) ? Rifles : Pistols.Contains(current) ? Pistols : null;
            if (pool is null)
            {
                // A sniper, a launcher, a mounted gun: a guard placed for what it carries keeps it.
                continue;
            }

            string chosen = ModifierRandom.Pick(random, pool);
            if (!string.Equals(chosen, current, StringComparison.Ordinal) && gun.TrySetScriptValue("ID", chosen))
            {
                swapped++;
            }
        }

        return swapped;
    }

    private static int MovePosts(List<HumanSoldierTask> guards, IgiRandom random)
    {
        int moved = 0;

        // Only among guards who walk one graph: a post on another graph is somewhere this guard's patrol cannot reach.
        foreach (IGrouping<int, HumanSoldierTask> graph in guards
            .Where(static g => g.Children.OfType<HumanAiTask>().Any())
            .GroupBy(static g => g.Children.OfType<HumanAiTask>().First().GraphId)
            .OrderBy(static g => g.Key))
        {
            List<HumanSoldierTask> members = [.. graph];
            if (members.Count < 2)
            {
                continue;
            }

            List<(Vector3d Position, float Gamma)> posts = [.. members.Select(static g => (g.SpawnPosition, g.SpawnGamma))];
            ModifierRandom.Shuffle(random, posts);
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].SpawnPosition != posts[i].Position)
                {
                    moved++;
                }

                members[i].SpawnPosition = posts[i].Position;
                members[i].SpawnGamma = posts[i].Gamma;
            }
        }

        return moved;
    }

    private static int MovePickups(GameTask root, ProtectedTasks named, IgiRandom random)
    {
        int moved = 0;

        // Guns and medipacks among themselves, boxes of rounds among themselves: each lies where one of its own kind lay, so
        // nothing is put where the level had no room for it.
        foreach (string kind in (string[])["GunPickup", "AmmoPickup"])
        {
            // The pickups have no class of their own: their parameters are read and written by name, as the level declares them.
            List<GameTask> pickups = [.. root.Descendants().Where(t =>
                string.Equals(t.Type.Name, kind, StringComparison.Ordinal) && !named.IsNamed(t) && t.TryGetScriptValue("Position", out _))];
            if (pickups.Count < 2)
            {
                continue;
            }

            List<(object? Position, object? Orientation)> places = [.. pickups.Select(static p =>
                (p.TryGetScriptValue("Position", out object? at) ? at : null, p.TryGetScriptValue("Orientation", out object? turn) ? turn : null))];
            ModifierRandom.Shuffle(random, places);
            for (int i = 0; i < pickups.Count; i++)
            {
                pickups[i].TryGetScriptValue("Position", out object? was);
                if (!Equals(was, places[i].Position))
                {
                    moved++;
                }

                pickups[i].TrySetScriptValue("Position", places[i].Position);
                if (places[i].Orientation is not null)
                {
                    pickups[i].TrySetScriptValue("Orientation", places[i].Orientation);
                }
            }
        }

        return moved;
    }
}
