using OpenIGI.Core.Titles;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Flow;
using OpenIGI.Game.Igi2.Flow;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.Igi2.Pickups;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Vehicles;
using OpenIGI.Game.Igi2.Weapons;
using Xunit;

namespace OpenIGI.TestSupport.Scenarios;

/// <summary>
/// Assisted routes through the installed campaign. Exercise the mission's task handlers and wait
/// for its own scripts to decide the result. These are deliberately outside the ranked input path.
/// </summary>
internal sealed class SequelCampaign(Igi2TitlePlayer player, Action<int> step, Func<bool?> outcome)
{
    public static TheoryData<int> Missions
    {
        get
        {
            TheoryData<int> cases = new();
            foreach (var mission in GameTitle.Igi2.CampaignMissions)
            {
                cases.Add(mission.Id);
            }

            return cases;
        }
    }

    private static readonly int[] LabGuards = [467, 469, 468, 474, 471, 472, 473, 470, 1297, 4069, 1228, 1226];

    private readonly ILookup<int, GameTask> _tasks = player.LevelTasks().ToLookup(t => t.Id);

    private T Task<T>(int id) where T : GameTask => _tasks[id].OfType<T>().Single();

    private void Enter(int id)
    {
        var area = Task<AreaActivateTask>(id);
        var point = area.Position;
        if (!player.TryPlace(point, 0))
        {
            Assert.True(player.TryPlace(new(point.X, point.Y, point.Z + area.Dimensions.Z), 0), $"Cannot enter area {id}");
        }
        step(12);
    }

    private void Press(int id)
    {
        Task<Igi2SwitchTask>(id).Press(0);
        step(6);
    }

    private void Hack(int id)
    {
        Task<Igi2TerminalTask>(id).Finish();
        step(6);
    }

    private void Work(int id)
    {
        Igi2GenericTbaTask task = Task<Igi2GenericTbaTask>(id);
        task.Activate(0);
        task.Finish();
        step(6);
        Assert.True(task.IsFinished, $"Timed action {id} did not finish");
    }

    private void Take(int id)
    {
        Igi2GenericPickupTask pickup = Task<Igi2GenericPickupTask>(id);
        pickup.Offer(pickup.Position);
        step(6);
        Assert.True(pickup.IsPickedUp);
    }

    private void Clear(params int[] ids)
    {
        foreach (int id in ids)
        {
            var body = Task<Igi2HumanSoldierTask>(id).Body!;
            body.SetDeadLatch(true);
            if (body.Mind is Game.Igi2.Ai.Runtime.Igi2HumanAi mind)
            {
                mind.IsDead = true;
            }
        }

        step(10);
    }

    private void Designate(int id)
    {
        Igi2LaserDesignatorState laser = player.Weapons!.Firing.LaserDesignator!;
        laser.HitTask = laser.TaskById(id);
        Assert.NotNull(laser.HitTask);
        laser.TickFirstHit = laser.LevelTick();
        step(610);
        laser.LoseLock();
    }

    // The recorder and both campaign paths use the same timed interactions.
    internal static void IslandAssault(Action<int> press, Action<int> work)
    {
        press(3596);
        press(3591);
        work(3544);
        work(3440);
    }

    public void Play(int mission)
    {
        if (mission == 22)
        {
            PrisonEscape.Play(player, step, outcome);
            return;
        }

        Assert.Same(Assert.Single(player.LevelTasks().OfType<Igi2LevelFlowTask>()), player.Level!.LevelFlow);
        step(90);
        switch (mission)
        {
            case 11: // Infiltration
                Enter(152);
                Enter(166);
                Press(3429);
                Press(270);
                var lift = Task<Igi2LiftTask>(3593);
                for (int tick = 0; lift.IsMoving && tick < 1200; tick++)
                {
                    step(1);
                }

                Assert.False(lift.IsMoving);
                Assert.Equal(1, Task<EditVariableTask>(271).Value);
                Assert.True(player.TryPlace(new(lift.CurrentPosition.X, lift.CurrentPosition.Y, lift.CurrentPosition.Z + 8192), 0));
                Press(272);
                Assert.Equal(2, Task<EditVariableTask>(271).Value);
                break;
            case 12: // Deep in the Mines
                Enter(1201);
                Hack(130);
                Work(250);
                Press(163);
                step(2450);
                Enter(1002);
                Work(4034);
                break;
            case 13: // The Weather Station
                Take(3530);
                Take(3950);
                Hack(110);
                Take(3951);
                Work(353);
                break;
            case 14: // Bridge Across the Dnestr
                Take(1500);
                Take(1504);
                for (int id = 1200; id <= 1203; id++)
                {
                    Work(id);
                }
                break;
            case 15: // Ambush
                Task<Igi2CarTask>(1300).HitZoneDestroyed();
                step(90);
                Take(1810);
                Enter(1504);
                break;
            case 16: // Production Facility
                Hack(110);
                Take(312);
                Press(200);
                Press(201);
                Hack(300);
                Enter(1110);
                Assert.Equal(1, Task<EditVariableTask>(1111).Value);
                Enter(1103);
                break;
            case 17: // Border Crossing
                Clear(470, 471);
                Work(750);
                Enter(359);
                break;
            case 21: // Libyan Rendezvous
                Enter(1210);
                Enter(1200);
                Hack(130);
                Take(150);
                Work(3474);
                step(480);
                Enter(1214);
                step(30);
                Clear(422);
                Enter(3496);
                break;
            case 23: // Priboi's Villa
                Hack(3810);
                Take(3812);
                Enter(151);
                var door = Task<Igi2DoorTask>(3784);
                door.ToggleOpen(player.Human.Position);
                step(150);
                Assert.True(Task<Igi2DoorTask>(3784).IsOpen, $"Garage area {Task<AreaActivateTask>(151).Active}");
                break;
            case 24: // The Airfield
                Enter(153);
                Work(350);
                Take(1150);
                Press(351);
                var pump = Task<Igi2SwitchTask>(352);
                var timer = Task<LevelTimerTask>(354);
                for (int pass = 0; pass < 240 && timer.Tick <= 180 * 30 && outcome() is null; pass++)
                {
                    if (!pump.IsOn)
                    {
                        Press(352);
                    }

                    step(30);
                }
                break;
            case 25: // Zaleb's Stronghold
                Clear(401);
                Take(1950);
                // The helicopter starts with Jones locked to its door gun. Its path crosses
                // the landing area that unlocks the gun and starts the extraction.
                step(30 * 120);
                break;
            case 26: // Showdown at the Docks
                Work(750);
                Press(752);
                Press(3615);
                step(180);
                Work(751);
                Clear(446, 445, 444, 442, 443, 490, 491);
                Enter(357);
                break;
            case 31: // Island Assault
                IslandAssault(Press, Work);
                break;
            case 32: // Air-Strike
                Designate(3793);
                Enter(350);
                Designate(3746);
                Take(3118);
                break;
            case 33: // The Ancient Temple
                Clear(408, 409, 410, 411, 448, 449);
                Enter(302);
                Hack(110);
                Work(860);
                Work(3932);
                break;
            case 34: // Secret Weapons Lab
                foreach (int id in new[] { 2978, 3146, 3274 })
                {
                    Task<Igi2CabinetTask>(id).Searched();
                }
                step(10);
                Work(3271);
                Work(808);
                step(180);
                Assert.Equal(1, Task<EditVariableTask>(1052).Value);
                Clear(LabGuards);
                break;
            case 35: // Mission Control
                Work(1333);
                Work(1202);
                Enter(1334);
                Take(1201);
                Hack(1200);
                Hack(1204);
                Task<Igi2WireTask>(4035).Activate(0);
                break;
            case 36: // The Launch Pad
                Work(2615);
                Work(2616);
                Work(1402);
                Work(1401);
                Work(1400);
                Work(1403);
                Work(3924);
                step(250);
                Work(4062);
                Press(3740);
                Press(1407);
                step(250);
                Press(2541);
                Press(3444);
                Press(3593);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mission));
        }

        step(30 * 120);
        string states = string.Join(", ", player.ComputerObjectives!.Objectives.Select(o => o.State));
        Assert.True(outcome() == true, $"Mission {mission} ended as {player.Outcome}. Objectives {states}. Player at {player.Human.Position}");
    }
}
