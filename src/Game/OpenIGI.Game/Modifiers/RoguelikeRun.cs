using System.Text.Json;

namespace OpenIGI.Game.Modifiers;

/// <summary>A choice a roguelite run offers between missions: a curse that makes the run harder and worth more, or a boon.</summary>
/// <param name="Id">Its id, which a run keeps it by: picked again, it is kept again.</param>
/// <param name="Name">Its name, as the card says it.</param>
/// <param name="Description">What it does.</param>
/// <param name="Curse">Whether it is a curse; otherwise a boon.</param>
/// <param name="Modifier">The catalog modifier it turns (<see cref="ModifierCatalog"/>), which says the games that read it and
/// its icon; <see langword="null"/> for none.</param>
/// <param name="Turn">How it turns the run's modifiers, once for each time it is picked.</param>
public sealed record RunPick(string Id, string Name, string Description, bool Curse, string? Modifier, Func<MissionModifiers, MissionModifiers> Turn)
{
    /// <summary>Gets how many times a run may pick it: one that only goes further each time is offered again until it is spent.</summary>
    public int MaxTimes { get; init; } = 1;

    /// <summary>Gets the pick a run must already hold before this is offered, the step it builds on; <see langword="null"/> for none.</summary>
    public string? Requires { get; init; }

    /// <summary>Gets the picks this is never offered beside or after: the ones it would undo, or that would undo it.</summary>
    public IReadOnlyList<string> Clashes { get; init; } = [];

    /// <summary>Gets how many times it has been picked to make this card: one for its first step, two for its second.</summary>
    public int Step { get; init; } = 1;

    /// <summary>Gets a value indicating whether it is the run's stand-in when nothing is left to offer: no rule at all.</summary>
    public bool IsPass => Id == RoguelikeRun.PassId;

    /// <summary>Gets its name with its step: "Body armour II" for the second time it is picked.</summary>
    public string Title => Step switch
    {
        <= 1 => Name,
        2 => Name + " II",
        3 => Name + " III",
        _ => Name + " " + Step.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>Gets the name of its icon in the interface kit's atlas: the modifier it turns on's own, or a curse's or a boon's.</summary>
    public string Icon => IsPass ? "roguelite" : Modifier is { } id ? "mod-" + (Id == "weak-guards" ? "weak-guards" : id) : Curse ? "curse" : "boon";
}

/// <summary>
/// A roguelite run through a game's campaign: its missions one after another under modifiers that build up, a choice between
/// each -- two curses and a boon, drawn from the run's seed -- and one failure the end of it. Not retail.
/// </summary>
/// <remarks>
/// <para>
/// Every mission of a run is laid out afresh: its guards' guns and posts and the level's pickups shuffled by a seed of its own,
/// drawn from the run's. What it has picked on the way is added on top, so the run is the sum of its choices. A mission's
/// modifiers are a pure function of the run's seed, its place and its picks (<see cref="ModifiersFor"/>), so its replays play
/// back and rank as any run under those modifiers does.
/// </para>
/// <para>
/// The run carries its points from mission to mission; a failure ends it where it stands.
/// </para>
/// </remarks>
/// <param name="TitleId">The game it is played in, by title id.</param>
/// <param name="Seed">The seed every mission's layout and every offer is drawn from.</param>
/// <param name="Missions">Its missions, by id, in the order they are played.</param>
/// <param name="Index">How many of them are done: the one being played next.</param>
/// <param name="Picks">What it has picked, by id, in the order picked.</param>
/// <param name="Points">The points earned so far.</param>
/// <param name="Difficulty">The difficulty it is played at.</param>
public sealed record RoguelikeRun(string TitleId, int Seed, IReadOnlyList<int> Missions, int Index, IReadOnlyList<string> Picks, int Points, int Difficulty)
{
    /// <summary>The run's file in the user directory.</summary>
    public const string FileName = "roguelike-run.json";

    /// <summary>How many choices each offer holds.</summary>
    public const int OfferSize = 3;

    /// <summary>The id of the stand-in offered when the run has run out of rules of a kind: it adds none.</summary>
    public const string PassId = "steady";

    /// <summary>Gets the stand-in offered when too few rules are left to fill a choice: the run goes on as it is.</summary>
    public static RunPick Pass { get; } = new(PassId, "Steady on", "No new rule: the run goes on as it stands.", false, null, static m => m)
    {
        MaxTimes = int.MaxValue,
    };

    /// <summary>Gets every pick a run can be offered: the curses, then the boons.</summary>
    /// <remarks>
    /// A pick that goes further each time (less ammunition, tougher guards, faster feet) is offered again until spent, so a
    /// campaign's run of a pick a mission never runs dry; past that the stand-in (<see cref="Pass"/>) fills a choice.
    /// </remarks>
    public static IReadOnlyList<RunPick> AllPicks { get; } =
    [
        // Curses.
        new("one-hit", "Glass jaw", "One hit and you're down.", true, "one-hit", static m => m with { OneHit = true }),
        new("no-medipacks", "No field medic", "No medipacks, carried or found.", true, "no-medipacks", static m => m with { NoMedipacks = true }),
        new("scarce", "Short rations", "A quarter less ammunition, carried and found.", true, "ammo",
            static m => m with { Ammo = m.Ammo == AmmoSupply.Normal ? AmmoSupply.Lean : AmmoSupply.Scarce })
        {
            MaxTimes = 2,
            Clashes = ["infinite-ammo"],
        },
        new("sharp-guards", "Veterans", "The guards fight as the hardest do, and better.", true, "sharp-guards", static m => m with { SharpGuards = true }),
        new("tough-guards", "Body armour", "The guards take a fifth more to bring down.", true, "guard-health",
            static m => m with { GuardHealth = MathF.Round(Math.Min(4f, m.GuardHealth + 0.2f), 2) })
        {
            MaxTimes = 3,
            Clashes = ["weak-guards"],
        },
        new("alarm-fail", "Zero tolerance", "An alarm ends the mission.", true, "fail-on",
            static m => m with { FailOn = m.FailOn == FailRule.Off ? FailRule.Alarm : m.FailOn }),
        new("spotted-fail", "Ghost", "Being seen ends the mission, not only an alarm.", true, "fail-on", static m => m with { FailOn = FailRule.Spotted })
        {
            Requires = "alarm-fail",
        },
        new("scavenger", "Scavenger", "Start each mission with a sidearm only.", true, "loadout", static m => m with { Loadout = LoadoutRandomizer.Scavenger }),
        new("no-hud", "Blind", "Nothing drawn over the view: no map, no ammunition count, no health.", true, "no-hud", static m => m with { NoHud = true }),
        new("thin-skin", "Thin skin", "Your maximum health is 15% lower.", true, "frailty", static m => m with { Frailty = Up(m.Frailty) })
        {
            MaxTimes = 2,
        },
        new("glass-bones", "Glass bones", "You take 15% more damage.", true, "damage-taken", static m => m with { DamageTaken = Up(m.DamageTaken) })
        {
            MaxTimes = 2,
        },
        new("sharp-ears", "Sharp ears", "Guards hear your shots 20% further.", true, "guard-hearing", static m => m with { GuardHearing = Up(m.GuardHearing) })
        {
            MaxTimes = 2,
        },
        new("against-the-clock", "Against the clock", "Run past one and a half times the top rank's time and the mission fails.", true, "time-limit",
            static m => m with { TimeLimit = true }),
        new("lean-pickings", "Lean pickings", "The guns guards drop hold half a magazine; the second time, none.", true, "drops",
            static m => m with { Drops = m.Drops == DropSupply.Half ? DropSupply.Empty : DropSupply.Half })
        {
            MaxTimes = 2,
            Clashes = ["scrounger"],
        },
        new("endless-waves", "Endless waves", "Guard generators send one guard more, and replace the dead sooner.", true, "waves",
            static m => m with { Waves = Up(m.Waves) })
        {
            MaxTimes = 2,
        },

        // Boons.
        new("fast-feet", "Fast feet", "Move 10% faster.", false, "speed",
            static m => m with { Speed = MathF.Round(Math.Min(2f, m.Speed + 0.1f), 2) })
        {
            MaxTimes = 3,
        },
        new("low-gravity", "Moon boots", "Jump higher, fall slower.", false, "gravity", static m => m with { Gravity = 0.75f }),
        new("explosive", "Hot loads", "Your rounds burst where they land.", false, "explosive-rounds", static m => m with { ExplosiveRounds = true }),
        new("infinite-ammo", "Bottomless", "Your magazines never run dry.", false, "infinite-ammo", static m => m with { InfiniteAmmo = true })
        {
            Clashes = ["scarce"],
        },
        new("weak-guards", "Conscripts", "The guards go down 15% easier.", false, "guard-health",
            static m => m with { GuardHealth = MathF.Round(Math.Max(0.25f, m.GuardHealth - 0.15f), 2) })
        {
            MaxTimes = 2,
            Clashes = ["tough-guards"],
        },
        new("deadeye", "Deadeye", "A headshot slows time for a moment.", false, "headshot-slowmo", static m => m with { HeadshotSlowMotion = true }),
        new("second-wind", "Second wind", "Five seconds unhurt and your health creeps back: 1% every two seconds.", false, "regen",
            static m => m with { Regeneration = Up(m.Regeneration) })
        {
            MaxTimes = 2,
        },
        new("steady-aim", "Steady aim", "Your recoil and spread are 15% lower.", false, "steady-aim", static m => m with { SteadyAim = Up(m.SteadyAim) })
        {
            MaxTimes = 2,
        },
        new("scrounger", "Scrounger", "The guns guards drop hold a quarter more than a magazine; the second time, half more.", false, "drops",
            static m => m with { Drops = m.Drops == DropSupply.Extra ? DropSupply.Plenty : DropSupply.Extra })
        {
            MaxTimes = 2,
            Clashes = ["lean-pickings"],
        },
        new("bounty", "Bounty", "Headshots and silent kills earn 20% more points.", false, "bounty", static m => m with { Bounty = Up(m.Bounty) })
        {
            MaxTimes = 2,
        },
    ];

    // A stepped modifier one step further, as far as two.
    private static RuleStep Up(RuleStep step) => step == RuleStep.Off ? RuleStep.One : RuleStep.Two;

    /// <summary>Finds a pick by its id, the stand-in included.</summary>
    /// <param name="id">The id.</param>
    /// <returns>The pick, or <see langword="null"/>.</returns>
    public static RunPick? Find(string id) => id == PassId ? Pass : AllPicks.FirstOrDefault(p => p.Id == id);

    /// <summary>Gets the mission played next, or <see langword="null"/> once every one is done.</summary>
    public int? Current => Index < Missions.Count ? Missions[Index] : null;

    /// <summary>Gets whether every mission is done.</summary>
    public bool IsFinished => Index >= Missions.Count;

    /// <summary>Starts a run.</summary>
    /// <param name="titleId">The game, by title id.</param>
    /// <param name="seed">The seed.</param>
    /// <param name="missions">The missions, in the order to play them.</param>
    /// <param name="difficulty">The difficulty.</param>
    /// <returns>The run, nothing done.</returns>
    public static RoguelikeRun Start(string titleId, int seed, IReadOnlyList<int> missions, int difficulty)
    {
        ArgumentException.ThrowIfNullOrEmpty(titleId);
        ArgumentNullException.ThrowIfNull(missions);
        return new RoguelikeRun(titleId, seed, [.. missions], 0, [], 0, Math.Clamp(difficulty, 0, 2));
    }

    /// <summary>
    /// The run with its opening hand dealt: one curse and one boon drawn from its seed, in force from the first mission, so no
    /// two runs begin alike. Only a first step is dealt, never one that builds on another, and never two that clash.
    /// </summary>
    /// <returns>The run, its hand among its picks; unchanged once anything has been picked or played.</returns>
    public RoguelikeRun DealOpeningHand()
    {
        if (Index != 0 || Picks.Count != 0)
        {
            return this;
        }

        // Drawn apart from the missions' seeds and the offers, so the hand says nothing of either.
        var draw = ModifierRandom.For(Seed, OpeningStream, ModifierDraw.Run);
        List<RunPick> curses = [.. AllPicks.Where(p => p.Curse && CanPick(p))];
        List<RunPick> boons = [.. AllPicks.Where(p => !p.Curse && CanPick(p))];
        ModifierRandom.Shuffle(draw, curses);
        ModifierRandom.Shuffle(draw, boons);
        RoguelikeRun dealt = this;
        foreach (RunPick? card in (RunPick?[])[curses.FirstOrDefault(), boons.FirstOrDefault(b => curses.Count == 0 || !Clash(b, curses[0]))])
        {
            if (card is not null)
            {
                dealt = dealt.Pick(card.Id);
            }
        }

        return dealt;
    }

    private static bool Clash(RunPick a, RunPick b) => a.Clashes.Contains(b.Id) || b.Clashes.Contains(a.Id);

    /// <summary>The modifiers the mission played next is played under: its own layout, and everything picked so far.</summary>
    /// <returns>The modifiers.</returns>
    public MissionModifiers ModifiersFor()
    {
        MissionModifiers set = MissionModifiers.None with { Seed = MissionSeed(), GuardWeapons = true, GuardPosts = true, Pickups = true };
        foreach (string id in Picks)
        {
            if (Find(id) is { } pick)
            {
                set = pick.Turn(set);
            }
        }

        return set;
    }

    /// <summary>
    /// What the run offers after the mission just done: two curses and a boon it may still pick, drawn from its seed. Where a
    /// kind has run short the other fills in, and past that the stand-in (<see cref="Pass"/>); the offer is never empty.
    /// </summary>
    /// <returns>The choices, each at the step picking it would take it to.</returns>
    public IReadOnlyList<RunPick> Offer()
    {
        // Drawn apart from the missions' seeds (ModifiersFor), so what is offered says nothing of how the next is laid out.
        var draw = ModifierRandom.For(Seed, OfferStream + Index, ModifierDraw.Run);
        List<RunPick> curses = [.. AllPicks.Where(p => p.Curse && CanPick(p))];
        List<RunPick> boons = [.. AllPicks.Where(p => !p.Curse && CanPick(p))];
        ModifierRandom.Shuffle(draw, curses);
        ModifierRandom.Shuffle(draw, boons);

        List<RunPick> offer = [.. curses.Take(OfferSize - 1), .. boons.Take(1)];
        foreach (RunPick spare in curses.Skip(OfferSize - 1).Concat(boons.Skip(1)))
        {
            if (offer.Count >= OfferSize)
            {
                break;
            }

            offer.Add(spare);
        }

        // Two that clash never sit side by side: the later gives way, to a spare if there is one.
        for (int i = offer.Count - 1; i > 0; i--)
        {
            if (offer.Take(i).Any(o => o.Clashes.Contains(offer[i].Id) || offer[i].Clashes.Contains(o.Id)))
            {
                offer.RemoveAt(i);
            }
        }

        foreach (RunPick spare in curses.Concat(boons))
        {
            if (offer.Count >= OfferSize)
            {
                break;
            }

            if (!offer.Contains(spare) && !offer.Any(o => o.Clashes.Contains(spare.Id) || spare.Clashes.Contains(o.Id)))
            {
                offer.Add(spare);
            }
        }

        if (offer.Count < OfferSize)
        {
            offer.Add(Pass);
        }

        // Curses first, as the page lays them out; each at the step this pick would make it.
        return [.. offer.OrderByDescending(static p => p.Curse).Select(p => p with { Step = Times(p.Id) + 1 })];
    }

    /// <summary>How many times the run has picked something.</summary>
    /// <param name="id">The pick, by id.</param>
    /// <returns>The count.</returns>
    public int Times(string id) => Picks.Count(p => p == id);

    /// <summary>What the run holds, a line a rule: each at the step it has reached, in the order first picked; the stand-in left out.</summary>
    /// <returns>The rules in force.</returns>
    public IReadOnlyList<RunPick> InForce() =>
        [.. Picks.Distinct().Where(static id => id != PassId).Select(Find).OfType<RunPick>().Select(p => p with { Step = Times(p.Id) })];

    // Whether a pick may still be offered: not spent, the step it builds on held, nothing it clashes with held, and read by the game.
    private bool CanPick(RunPick pick) =>
        Times(pick.Id) < pick.MaxTimes
        && (pick.Requires is null || Picks.Contains(pick.Requires))
        && !pick.Clashes.Any(Picks.Contains)
        && (pick.Modifier is null || ModifierCatalog.Find(pick.Modifier)?.IsOfferedIn(TitleId) != false);

    /// <summary>The run with the mission played next done.</summary>
    /// <param name="points">The points it earned.</param>
    /// <returns>The run, on to the one after.</returns>
    public RoguelikeRun Advance(int points) => this with { Index = Index + 1, Points = Points + Math.Max(0, points) };

    /// <summary>The run with a choice picked.</summary>
    /// <param name="id">The pick, by id.</param>
    /// <returns>The run.</returns>
    public RoguelikeRun Pick(string id) =>
        Find(id) is { } pick && Times(id) < pick.MaxTimes ? this with { Picks = [.. Picks, id] } : this;

    /// <summary>Writes the run as its file holds it.</summary>
    /// <returns>The JSON.</returns>
    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", 1);
            writer.WriteString("title", TitleId);
            writer.WriteNumber("seed", Seed);
            writer.WriteNumber("index", Index);
            writer.WriteNumber("points", Points);
            writer.WriteNumber("difficulty", Difficulty);
            writer.WriteStartArray("missions");
            foreach (int mission in Missions)
            {
                writer.WriteNumberValue(mission);
            }

            writer.WriteEndArray();
            writer.WriteStartArray("picks");
            foreach (string pick in Picks)
            {
                writer.WriteStringValue(pick);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Reads a run from its file's JSON.</summary>
    /// <param name="json">The JSON.</param>
    /// <returns>The run, or <see langword="null"/> where it is not one.</returns>
    public static RoguelikeRun? FromJson(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            return new RoguelikeRun(
                root.GetProperty("title").GetString() ?? string.Empty,
                root.GetProperty("seed").GetInt32(),
                [.. root.GetProperty("missions").EnumerateArray().Select(static m => m.GetInt32())],
                root.GetProperty("index").GetInt32(),
                [.. root.GetProperty("picks").EnumerateArray().Select(static p => p.GetString() ?? string.Empty)],
                root.GetProperty("points").GetInt32(),
                root.GetProperty("difficulty").GetInt32());
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    // Where the offers' draws begin, past any run's missions.
    private const int OfferStream = 1 << 16;

    // The opening hand's own stream, past every offer's.
    private const int OpeningStream = 1 << 17;

    // The mission's own seed: the run's, mixed with its place, never nought.
    private int MissionSeed() => 1 + (int)(ModifierRandom.For(Seed, Index, ModifierDraw.Run).NextRaw() % 1_000_000u);
}

/// <summary>Where a roguelite run is kept between sessions: one file, the run in progress or none.</summary>
/// <param name="path">The file.</param>
public sealed class RoguelikeRunStore(string path)
{
    /// <summary>Gets the file.</summary>
    public string Path { get; } = path ?? throw new ArgumentNullException(nameof(path));

    /// <summary>Reads the run in progress.</summary>
    /// <param name="titleId">The game being played: another game's run is not this one's.</param>
    /// <returns>The run, or <see langword="null"/> for none, a finished one, or one that cannot be read.</returns>
    public RoguelikeRun? Load(string titleId)
    {
        try
        {
            return File.Exists(Path) && RoguelikeRun.FromJson(File.ReadAllText(Path)) is { IsFinished: false } run && run.TitleId == titleId ? run : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Keeps a run.</summary>
    /// <param name="run">The run.</param>
    /// <returns>Whether it was kept: a file that cannot be written leaves the run to this session alone.</returns>
    public bool Save(RoguelikeRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path) ?? ".");
            File.WriteAllText(Path, run.ToJson());
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Lets the run go: it is over.</summary>
    /// <returns>Whether it is gone.</returns>
    public bool Clear()
    {
        try
        {
            File.Delete(Path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
