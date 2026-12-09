using System.Globalization;
using OpenIGI.Engine.Flow;
using OpenIGI.Engine.Level;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Tasks;
using OpenIGI.Engine.Time;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Modifiers;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Tests.Modifiers;

/// <summary>
/// The randomizers on a retail level (mission 1, the one every install holds): a layout is the seed's and the mission's
/// alone, so a save, a replay and a co-op client all lay the level out alike; another seed lays it out otherwise; what the
/// mission's own expressions read is never moved or rearmed; and with the randomizers off the level is as it shipped.
/// </summary>
public sealed class LevelRandomizerTests
{
    private const int Mission = 1;

    private static readonly MissionModifiers Shuffled = MissionModifiers.None with { Seed = 4821, GuardWeapons = true, GuardPosts = true, Pickups = true };

    [RequiresGameDataFact]
    public void The_same_seed_lays_the_level_out_the_same_way()
    {
        GameTask first = LoadLevelOne();
        LevelRewrite rewrite = Igi1LevelModifiers.Rewrite(first, Shuffled, Mission);
        GameTask second = LoadLevelOne();
        _ = Igi1LevelModifiers.Rewrite(second, Shuffled, Mission);

        // Each randomizer changes mission 1 on its own: none may find every guard or pickup protected.
        Assert.True(rewrite.GunsSwapped > 0 && rewrite.PostsMoved > 0 && rewrite.PickupsMoved > 0, $"A randomizer changed nothing: {rewrite}.");
        Assert.Equal(Layout(first), Layout(second));
    }

    [RequiresGameDataFact]
    public void Another_seed_lays_it_out_otherwise()
    {
        GameTask one = LoadLevelOne();
        _ = Igi1LevelModifiers.Rewrite(one, Shuffled, Mission);
        GameTask other = LoadLevelOne();
        _ = Igi1LevelModifiers.Rewrite(other, Shuffled with { Seed = 77 }, Mission);
        Assert.NotEqual(Layout(one), Layout(other));
    }

    [RequiresGameDataFact]
    public void What_the_mission_reads_stays_as_it_was()
    {
        GameTask level = LoadLevelOne();
        ProtectedTasks named = ProtectedTasks.Find(level);
        Assert.True(named.Count > 0, "Mission 1's expressions name no task.");
        string[] before = Layout(level, named.IsNamed);
        Assert.NotEmpty(before);

        _ = Igi1LevelModifiers.Rewrite(level, Shuffled, Mission);
        Assert.Equal(before, Layout(level, named.IsNamed));
    }

    [RequiresGameDataFact]
    public void Armed_differently_hands_the_guards_other_guns()
    {
        GameTask level = LoadLevelOne();
        string[] before = Guns(level);
        LevelRewrite rewrite = Igi1LevelModifiers.Rewrite(level, MissionModifiers.None with { Seed = 891328, GuardWeapons = true }, Mission);
        string[] after = Guns(level);
        Assert.True(rewrite.GunsSwapped > 0, $"No guard was handed another gun: {rewrite}.");
        Assert.NotEqual(before, after);
    }

    [RequiresGameDataFact]
    public void With_the_randomizers_off_the_level_is_as_it_shipped()
    {
        GameTask level = LoadLevelOne();
        string[] shipped = Layout(level);
        LevelRewrite rewrite = Igi1LevelModifiers.Rewrite(level, MissionModifiers.None with { Seed = 4821, OneHit = true }, Mission);
        Assert.Equal(default, rewrite);
        Assert.Equal(shipped, Layout(level));
    }

    // The guns the level's soldiers hold, soldier by soldier.
    private static string[] Guns(GameTask root) =>
    [
        .. root.Descendants().OfType<HumanSoldierTask>()
            .Select(static soldier => string.Join("+", PlayerLoadout.WeaponsOf(soldier).Select(static w => w.WeaponId))),
    ];

    // What a randomizer may change, task by task: a guard's post and facing, a gun's id, a pickup's place.
    private static string[] Layout(GameTask root, Func<GameTask, bool>? only = null) =>
    [
        .. root.Descendants()
            .Where(t => only is null || only(t))
            .Select(static t => t switch
            {
                HumanSoldierTask soldier => string.Create(CultureInfo.InvariantCulture, $"{t.Id} post {soldier.SpawnPosition} {soldier.SpawnGamma}"),
                DeclaredTask declared when declared.TryGetValue("ID", out object? id) && id is string gun && gun.StartsWith("WEAPON_ID_", StringComparison.Ordinal)
                    => string.Create(CultureInfo.InvariantCulture, $"{t.Id}/{t.Parent?.Id} gun {gun}"),
                DeclaredTask declared when declared.TryGetValue("Position", out object? at)
                    => string.Create(CultureInfo.InvariantCulture, $"{t.Id} at {at}"),
                _ => null,
            })
            .OfType<string>(),
    ];

    private static LevelTask LoadLevelOne()
    {
        VirtualFileSystem fs = new();
        fs.RegisterDevice(new LocalFileDevice(GameData.RequireRoot()));
        ResourceRegistry resources = new(fs);
        GameLoop loop = new(new ManualTimeSource());
        PlayerTaskTypes.RegisterAll(loop.Types);
        AiTaskTypes.RegisterAll(loop.Types);
        loop.Types.Register<CutSceneTask>(CutSceneTask.TypeName);
        OpenIGI.Game.Flow.Igi1LevelTaskTypes.Register(loop.Types);
        LevelTask root = (LevelTask)loop.Tasks.New(loop.Tasks.Root, loop.Types.Get(EngineTaskTypes.Level));
        MissionRegistry missions = new();
        missions.Register(loop.Natives);
        missions.Scan(fs, resources, loop.Natives);
        _ = new MissionLoader(missions, fs, resources, new LevelLoader(root, loop.TaskCommands, loop.Natives, resources)).Load(Mission);
        return root;
    }
}
