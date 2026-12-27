using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Titles;
using OpenIGI.Frontend.Saves;
using OpenIGI.Frontend.Screens;
using OpenIGI.Frontend.Settings;
using OpenIGI.Game.Config;
using OpenIGI.Input;
using OpenIGI.UI;
using OpenIGI.UI.Kit;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Screens;
using OpenIGI.UI.Skia;
using OpenIGI.UI.Text;
using OpenIGI.UI.Widgets;
using SkiaSharp;
using Xunit;

namespace OpenIGI.Frontend.Tests;

/// <summary>
/// Draws every shell page to a PNG at a monitor's, a laptop's and a phone's size, so a page can be looked at without
/// starting the game. Not a test of anything: it runs only when <c>OPENIGI_SHELL_SHOTS</c> names a folder.
/// </summary>
/// <remarks>
/// <c>OPENIGI_SHELL_PAGES</c> narrows it to a comma-separated list of page names, and <c>OPENIGI_SHELL_GROUND</c> names a
/// picture to stand behind the pages in place of the drawn dusk -- a screenshot of a level, to judge them over one.
/// </remarks>
[Collection(ShellTestHarness.CollectionName)]
public sealed class ShellPageShots
{
    // As seen: a monitor, a small laptop, a 4:3 screen, and a phone held sideways.
    private static readonly (int Width, int Height, float Density)[] Sizes =
        [(1920, 1080, 1f), (1366, 768, 1f), (1024, 768, 1f), (844, 390, 1f)];

    private static readonly (string Name, Func<ShellContext, Screen> Create, bool InGame)[] Pages =
    [
        ("01-main-menu", static context => new MainMenuScreen(context), false),
        ("02-campaign", static context => new CampaignScreen(context), false),
        ("03-multiplayer-browse", static context => new MultiplayerScreen(context), false),
        ("04-multiplayer-host", static context => new MultiplayerScreen(context) { StartOnHost = true }, false),
        ("05-settings-graphics", static context => new SettingsScreen(context) { StartCategory = "graphics" }, false),
        ("05-settings-graphics-weapons-open", static context => new SettingsScreen(context) { StartCategory = "graphics" }, false),
        ("06-settings-display", static context => new SettingsScreen(context) { StartCategory = "display" }, false),
        ("07-settings-audio", static context => new SettingsScreen(context) { StartCategory = "audio" }, false),
        ("08-settings-controls", static context => new SettingsScreen(context) { StartCategory = "controls" }, false),
        ("09-settings-gameplay", static context => new SettingsScreen(context) { StartCategory = "gameplay" }, false),
        ("09-settings-gameplay-open", static context => new SettingsScreen(context) { StartCategory = "gameplay" }, false),
        ("09-settings-interface", static context => new SettingsScreen(context) { StartCategory = "interface" }, false),
        ("09-settings-interface-open", static context => new SettingsScreen(context) { StartCategory = "interface" }, false),
        ("07-settings-audio-open", static context => new SettingsScreen(context) { StartCategory = "audio" }, false),
        ("10-profile", static context => new ProfilesScreen(context), false),
        ("10-profile-waiting", static context => new ProfilesScreen(context), false),
        ("10-profile-signed-in", static context => new ProfilesScreen(context), false),
        ("11-extras", static context => new ExtrasScreen(context), false),
        ("12-pause", static context => new PauseScreen(context), true),
        ("13-maps", static context => new MapsScreen(context), false),
        ("14-replays", static context => new ReplaysScreen(context, new FakeReplays(), new MissionInfo(9, 9, "Missile Trainyard", string.Empty, "mission9.spr")), false),
        ("16-roguelite-pick", static context => new RunPerkScreen(context, OpenIGI.Game.Modifiers.RoguelikeRun.Start("igi1", 1234, [1, 2, 3, 4, 5, 6, 7, 8, 9], 1).Advance(8200).Pick("one-hit").Advance(9400).Pick("fast-feet").Advance(7100)), true),
        ("16-roguelite-done", static context => new RunPerkScreen(context, OpenIGI.Game.Modifiers.RoguelikeRun.Start("igi1", 1234, [1, 2, 3], 1).Advance(8200).Pick("one-hit").Advance(9400).Pick("fast-feet").Advance(7100)), true),
        ("17-mission-failed", static context => new MissionFailedScreen(context, "Spotted: zero tolerance."), true),
        ("15-mission-setup", static context => new MissionSetupScreen(context, new MissionInfo(9, 9, "Missile Trainyard", string.Empty, "mission9.spr"), 1), false),
        ("15-mission-setup-on", static context => new MissionSetupScreen(context, new MissionInfo(9, 9, "Missile Trainyard", string.Empty, "mission9.spr"), 1), false),
        ("02-campaign-on", static context => new CampaignScreen(context), false),
        ("12-pause-on", static context => new PauseScreen(context), true),
        ("17-mission-failed-on", static context => new MissionFailedScreen(context, "Spotted: zero tolerance."), true),
        ("18-daily-briefing", static context => new ChallengeBriefingScreen(context, DailyShot(), 1), false),
        ("19-hardcore-cleared", static context => new HardcoreRunScreen(context, Hardcore(3)), true),
        ("19-hardcore-done", static context => new HardcoreRunScreen(context, Hardcore(14)), true),
        ("19-hardcore-cleared-status", static context => new HardcoreRunScreen(context, Hardcore(3)), true),
        ("20-hardcore-briefing-status", static context => new ChallengeBriefingScreen(context, HardcoreBriefing.For(context, context.Host.HardcoreRuns!, Hardcore(3), static () => Hardcore(0))!, 1), false),
        ("20-hardcore-briefing-hc", static context => new ChallengeBriefingScreen(context, HardcoreBriefing.For(context, context.Host.HardcoreRuns!, Hardcore(3), static () => Hardcore(0))!, 1), false),
        ("20-hardcore-briefing-new", static context => new ChallengeBriefingScreen(context, HardcoreBriefing.For(context, context.Host.HardcoreRuns!, Hardcore(0), static () => Hardcore(0))!, 1), false),
        ("02-campaign-hc", static context => new CampaignScreen(context), false),
        ("12-pause-hc", static context => new PauseScreen(context), true),
        ("17-mission-failed-hc", static context => new MissionFailedScreen(context, "Hardcore run over: 3 of 14 missions cleared."), true),
    ];

    // A hardcore run so many missions in, each ended carrying a little less.
    private static OpenIGI.Game.Hardcore.HardcoreRun Hardcore(int cleared)
    {
        var run = OpenIGI.Game.Hardcore.HardcoreRun.Start("igi1", "modern", [.. Enumerable.Range(1, 14)], 1);
        for (int i = 0; i < cleared; i++)
        {
            run = run.Entering().Advance(
                FakeKitCatalogue.Sample(0.82f - (i * 0.05f)),
                9000 + (i * 1300));
        }

        return run;
    }

    // The account each profile page is drawn with: signed out, waiting on Discord, or signed in.
    private static FakeAccount AccountFor(string page) => page switch
    {
        _ when page.EndsWith("signed-in", StringComparison.Ordinal) => new FakeAccount().SignedInAs("Sh"),
        _ when page.EndsWith("waiting", StringComparison.Ordinal) => new FakeAccount
        {
            Status = AccountStatus.WaitingForBrowser,
            SignInUrl = "https://master.openigi.com/v1/auth/discord/start?code=NSTG5TWS",
        },
        _ => new FakeAccount(),
    };

    // The daily challenge of a fixed day, briefed as the campaign page opens it, for the briefing's picture.
    private static ChallengeBriefing DailyShot()
    {
        OpenIGI.Game.Modifiers.DailyChallenge daily = OpenIGI.Game.Modifiers.DailyChallenge.For(new DateOnly(2026, 12, 9), GameTitle.Igi1.Id);
        return new ChallengeBriefing(
            "Daily challenge · 9 Dec 2026",
            "daily",
            "Missile Trainyard",
            ["Mission 9, under today's modifiers. Everyone plays the same mission and set today, on a board of its own.", "Hold Tab in the mission to see the modifiers again."],
            daily.Modifiers,
            "Play",
            "Mission 9 · Hard",
            static () => { });
    }

    [Fact]
    public void Draw_every_page()
    {
        string? folder = Environment.GetEnvironmentVariable("OPENIGI_SHELL_SHOTS");
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        string[] only = (Environment.GetEnvironmentVariable("OPENIGI_SHELL_PAGES") ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? groundPath = Environment.GetEnvironmentVariable("OPENIGI_SHELL_GROUND");
        using SKBitmap? ground = !string.IsNullOrWhiteSpace(groundPath) && File.Exists(groundPath) ? SKBitmap.Decode(groundPath) : null;

        Directory.CreateDirectory(folder);
        using IgiTypography typography = IgiTypography.Load(MultiplayerScreenshots.LoadFont);
        using SkiaImageStore images = new();
        using OpenIGI.UI.Drawing.IconAtlas? icons = KitIconAtlas.Load(images);
        KitIcons.Baked = icons;
        using SkiaFontCache fonts = new();
        Dictionary<int, UiPicture?> pictures = [];
        var kit = new FakeKitCatalogue(images);

        foreach ((int width, int height, float density) in Sizes)
        {
            foreach ((string name, Func<ShellContext, Screen> create, bool inGame) in Pages)
            {
                if (only.Length > 0 && !only.Any(page => name.Contains(page, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var host = new FakeHost
                {
                    Coop = new MultiplayerScreenshots.FakeRooms { Listing = MultiplayerScreenshots.Games() },
                    Party = new MultiplayerScreenshots.FakeParty { Party = MultiplayerScreenshots.Squad() },
                    Pictures = mission => MultiplayerScreenshots.Picture(images, pictures, mission),
                    Kit = kit,
                    Maps = new FakeMaps(),
                    Replays = new FakeReplays(),
                    Account = AccountFor(name),
                    Scores = SampleScore,
                    RoguelikeRuns = new OpenIGI.Game.Modifiers.RoguelikeRunStore(Path.Combine(folder, "runs", name + ".json")),
                    HardcoreRuns = new OpenIGI.Game.Hardcore.HardcoreRunStore(Path.Combine(folder, "hardcore", name + ".json")),
                };

                if (name.EndsWith("-status", StringComparison.Ordinal))
                {
                    host.OffBoards = "a mission's start could not reach the OpenIGI servers";
                }

                // A page whose name ends "-hc" is drawn with a hardcore run three missions in, and over a mission, inside it.
                OpenIGI.Game.Hardcore.HardcoreCVars.Clear();
                if (name.EndsWith("-hc", StringComparison.Ordinal))
                {
                    host.HardcoreRuns.Save(Hardcore(3));
                    if (inGame)
                    {
                        OpenIGI.Game.Hardcore.HardcoreCVars.Apply(Hardcore(3));
                    }
                }

                // A page whose name ends "-on" is drawn with a preset in force, the others with every modifier off.
                OpenIGI.Game.Modifiers.MissionModifiers.None.Apply();
                if (name.EndsWith("-on", StringComparison.Ordinal))
                {
                    (OpenIGI.Game.Modifiers.ModifierPresets.All[1].Modifiers with { Seed = 4821, Frailty = OpenIGI.Game.Modifiers.RuleStep.One, Gravity = 0.75f }).Apply();
                    host.RoguelikeRuns.Save(OpenIGI.Game.Modifiers.RoguelikeRun.Start("igi1", 1234, [1, 2, 3, 4, 5, 6, 7, 8, 9], 1).Advance(8200).Pick("one-hit").Advance(9400));
                }
                GameConfig config = GameConfig.CreateDefault();
                if (config.Active is { } active)
                {
                    active.ActiveMission = 9;
                }

                host.Profile = config.Active;
                var context = new ShellContext(
                    typography.CreateTheme(icons),
                    host,
                    new ScreenStack { PointerSuppressed = true },
                    GameProfileResolver.BuildCatalogue(GameTitle.Igi1, "C:\\Games\\IGI", null, null),
                    GameTitle.Igi1.Id,
                    Campaign(),
                    Settings(),
                    GraphicsPresetRegistry.Default,
                    config,
                    new SaveSlotStore(Path.Combine(folder, "saves")))
                {
                    InGame = inGame,
                };
                var shell = new Shell(context);
                OpenPanels(context.Cvars, name.EndsWith("-open", StringComparison.Ordinal));
                context.Stack.Reset(create(context), animate: false);

                var layout = new LayoutContext(width, height, userScale: OpenIGI.Core.Graphics.UiScale.MenuBoost(width, height, density));
                UiFont.MinimumPixelHeight = OpenIGI.Core.Graphics.UiScale.MenuSmallestTextPixels * MathF.Max(1f, density);
                var input = new InputState();
                // OPENIGI_SHELL_SHOT_SECONDS stops the clock early, to see an entrance part-way through.
                int frames = float.TryParse(Environment.GetEnvironmentVariable("OPENIGI_SHELL_SHOT_SECONDS"), System.Globalization.CultureInfo.InvariantCulture, out float at)
                    ? Math.Max(1, (int)(at * 30f))
                    : 90;
                for (int frame = 0; frame < frames; frame++)
                {
                    input.BeginFrame();
                    shell.Update(layout, input, 1f / 30f);
                    if (frame == 10 && name == "05-settings-graphics-weapons-open")
                    {
                        var screen = context.Stack.Top!;
                        var picker = screen.Root!.Descendants().OfType<Dropdown>()
                            .Single(row => row.Label == "First-person models");
                        screen.Focus!.Focus(picker);
                        var scroll = screen.Root.Descendants().OfType<ScrollView>()
                            .First(view => view.Descendants().Contains(picker));
                        scroll.ScrollOffset = picker.Bounds.Y - scroll.Bounds.Y - (1.5f * picker.Bounds.Height);
                    }
                }

                using SKSurface surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
                if (ground is not null)
                {
                    using SKImage picture = SKImage.FromBitmap(ground);
                    surface.Canvas.DrawImage(picture, new SKRect(0f, 0f, width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                }
                else
                {
                    MultiplayerScreenshots.DrawGround(surface.Canvas, width, height);
                }

                using (SkiaUiRenderer renderer = new(surface.Canvas, images, fonts))
                {
                    var painter = new UiPainter(renderer, layout);
                    shell.DrawBackdrop(painter);
                    shell.Draw(painter);
                    renderer.Flush();
                }

                UiFont.MinimumPixelHeight = 0f;
                using SKImage image = surface.Snapshot();
                using SKData png = image.Encode(SKEncodedImageFormat.Png, 90);
                string sizeFolder = Path.Combine(folder, $"{width}x{height}");
                Directory.CreateDirectory(sizeFolder);
                using FileStream file = File.Create(Path.Combine(sizeFolder, $"{name}.png"));
                png.SaveTo(file);
            }
        }

        OpenIGI.Game.Modifiers.MissionModifiers.None.Apply();
    }

    // The game's own settings, so the settings page has its rows.
    private static CVarRegistry Settings()
    {
        OpenIGI.Rendering.Generated.CVarRegistrations.RegisterAll();
        OpenIGI.Game.Generated.CVarRegistrations.RegisterAll();
        OpenIGI.Audio.Generated.CVarRegistrations.RegisterAll();
        return CVarRegistry.Default;
    }

    // An "-open" page is drawn with every Advanced panel open and the settings that rows follow turned on, so the rows
    // they hide are drawn too; every other page with them as a fresh install has them.
    private static void OpenPanels(CVarRegistry cvars, bool open)
    {
        string expanded = open
            ? string.Join(',', SettingsMenus.Pages.SelectMany(page => page.Panels.Select(panel => $"{page.Page}/{panel.Title}")))
            : string.Empty;
        Set("ui_settings_expanded", expanded);
        Set("g_ragdoll", open ? "1" : "0");
        Set("g_modern_aim", open ? "1" : "0");
        Set("g_cheats_enabled", open ? "1" : "0");

        void Set(string name, string value)
        {
            if (cvars.TryGet(name, out ICVar? cvar) && cvar is not null)
            {
                cvar.TrySetText(value, out _);
            }
        }
    }

    // A best for each mission played up to the ninth: ranks of every kind before it, and the ninth begun but not yet completed.
    private static OpenIGI.Game.Scoring.MissionScoreCard? SampleScore(int missionId)
    {
        if (missionId > 9)
        {
            return null;
        }

        var requirements = OpenIGI.Game.Scoring.MissionRankRequirements.FromRows(
            [1500f, 5f, 3f, 20f, 10f], [900f, 2f, 1f, 50f, 25f], [600f, 0f, 0f, 80f, 40f]);
        OpenIGI.Game.Scoring.MissionScore score = missionId == 9
            ? OpenIGI.Game.Scoring.MissionScore.Fresh(missionId, 1)
            : new OpenIGI.Game.Scoring.MissionScore((uint)(30 * (400 + (missionId * 90))), missionId % 3, 95 - (missionId * 5), 120, (uint)(60 - (missionId * 4))) { Difficulty = 1, MissionId = missionId };
        return OpenIGI.Game.Scoring.MissionScoreCardBuilder.Build(requirements, score, OpenIGI.Game.Scoring.MissionScoreWords.InEnglish);
    }

    // The game's fourteen, as the campaign page lists them.
    private static List<MissionInfo> Campaign()
    {
        string[] names =
        [
            "Trainyard", "SAM Base", "Military Airbase", "GOD", "Radar Base", "Get Priboi", "Border Crossing",
            "Re-Supply", "Missile Trainyard", "Defend Priboi", "Eagle's Nest I", "Eagle's Nest II", "Nuclear Infiltration", "Finding the Bomb",
        ];
        return [.. names.Select(static (name, index) => new MissionInfo(index + 1, index + 1, name, "Get in unseen, find what was taken, and get out again.", $"mission{index + 1}.spr"))];
    }

    /// <summary>A mission's kept runs, for the replays page's picture: the best of each rules, a failure, one of another build.</summary>
    internal sealed class FakeReplays : IShellReplays
    {
        private static readonly DateTimeOffset Night = new(2026, 11, 24, 21, 40, 0, TimeSpan.Zero);

        public IReadOnlyList<ShellReplay> KeptOf(int missionId) =>
        [
            new("a", Night, "Hard", "Classic", "Completed", 512.4, Best: true, string.Empty, CanRace: true),
            new("b", Night.AddMinutes(-26), "Hard", "Classic", "Failed", 188.0, Best: false, string.Empty, CanRace: true),
            new("c", Night.AddDays(-1), "Hard", "Classic", "Completed", 574.9, Best: false, string.Empty, CanRace: true),
            new("d", Night.AddDays(-2), "Normal", "Modern", "Completed", 431.2, Best: true, string.Empty, CanRace: true),
            new("e", Night.AddDays(-9), "Easy", "Unranked", "Left", 62.5, Best: false, "Another build"),
        ];

        public string? Watch(string id) => null;

        public string? Race(string id) => null;

        public ShellRecord? RecordOf(int missionId, int difficulty) => new("0123456789abcdef0123456789abcdef", "Kestrel", 304.1, "Classic", 316.9, 5, 312);
    }

    /// <summary>A handful of community maps, one installed and one with a newer version out, for the Maps page's picture.</summary>
    private sealed class FakeMaps : IShellMaps
    {
        public IReadOnlyList<ShellMap> Maps() =>
        [
            new("night-raid", "Night Raid", "The trainyard by night: the train is in, the guards are tired, and the warhead is in the office.", "Kestrel", 3, 4.6, 41, 1280, 2_025_116, 3, Online: true),
            new("sam-sweep", "SAM Sweep", "Every launcher on the ridge, before the convoy comes through at dawn.", "Volkov", 2, 4.1, 17, 640, 5_400_000, 1, Online: true),
            new("airbase-silent", "Silent Airbase", "No alarms. Not one. The hangar codes are with the duty officer.", "Ana", 1, 3.8, 9, 312, 3_100_000, null, Online: true),
            new("border-run", "Border Run", "Two guard posts, one road, no night vision.", "Teo", 1, 0, 0, 44, 1_900_000, null, Online: true),
        ];

        public Task<string?> RefreshAsync() => Task.FromResult<string?>(null);

        public Task<string?> InstallAsync(string id) => Task.FromResult<string?>(null);

        public void Play(string id, int difficulty)
        {
        }

        public void Remove(string id)
        {
        }

        public Task<string?> RateAsync(string id, int stars) => Task.FromResult<string?>(null);

        public Task<string?> ReportAsync(string id, string reason) => Task.FromResult<string?>(null);
    }
}
