using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Graphics;
using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation;

/// <summary>Draws the HUD for a player whose gameplay is supplied by its title.</summary>
public interface ITitleHudPresenter : IDisposable
{
    /// <summary>Loads the title's sprites and fonts before drawing.</summary>
    /// <param name="files">The installed title data.</param>
    void Load(VirtualFileSystem files);

    /// <summary>Draws into an open sprite batch, with state read from the title's own player.</summary>
    /// <param name="batch">The open batch.</param>
    /// <param name="player">The playing title's player.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="requestedScale">
    /// The interface magnification the player asked for (<c>-uiscale</c>): <see cref="UiScale.Automatic"/> for the title to derive
    /// its own by the shared rule from the size its interface was laid out for (<see cref="UiScale.Resolve(int, int, int, int, int)"/>),
    /// or a whole number every title's interface is drawn at.
    /// </param>
    void Draw(SpriteBatch batch, OpenIGI.Game.Player.ITitlePlayer player, int screenWidth, int screenHeight, int requestedScale = UiScale.Automatic);

    /// <summary>
    /// Gives the display the status messages of the mission its player stands in, when that is another game's mission: they are
    /// shown with the display's own, in its own look. Set before each <see cref="Draw"/>; empty in a mission of the title's own.
    /// </summary>
    /// <param name="messages">The mission's messages as they stand.</param>
    void ShowMissionMessages(IReadOnlyList<OpenIGI.Game.World.StatusMessageDisplay> messages)
    {
    }

    /// <summary>
    /// Gives the display the camera the frame was drawn from, between ticks, so what it marks in the world is placed where the
    /// picture shows it. Set before each <see cref="Draw"/>.
    /// </summary>
    /// <param name="eye">The frame's camera, in metres.</param>
    /// <param name="horizontalTangent">The tangent of half the width the frame was projected through.</param>
    void ShowView(Camera3D eye, float horizontalTangent)
    {
    }
}

/// <summary>Draws a title's heads-up display, in the shape the original drew it.</summary>
/// <remarks>
/// <para>
/// Rule 3 of <c>docs/architecture.md</c> names a HUD element as title content outright, and this is why:
/// the ammunition counter, the health bar, the sniper scope and the action badge are one game's own
/// layout, drawn from one game's own font and sprite archives. Nothing about the shape of a status
/// screen carries to another game.
/// </para>
/// <para>
/// The two HUD presenters are alternatives, not layers: this one reproduces the original's, and
/// <see cref="IRemasteredHudPresenter"/> is the modern reskin the <c>r_hud_remastered</c> setting
/// selects between. <see cref="RemasteredHudPresentation"/> holds the predicates that choose, and is
/// title-agnostic because choosing between two styles is not itself a style.
/// </para>
/// </remarks>
public interface IHudPresenter : IDisposable
{
    /// <summary>Gets whether the archives loaded and the display can be drawn.</summary>
    bool IsReady { get; }

    /// <summary>Loads the fonts and sprites the display is drawn from.</summary>
    /// <param name="fileSystem">The file system the archives are read through.</param>
    /// <returns><see langword="false"/> when the installation ships none of them.</returns>
    bool Load(VirtualFileSystem fileSystem);

    /// <summary>Advances whatever in the display animates on its own.</summary>
    void Tick();

    /// <summary>Draws the weapon and ammunition panel.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="weapon">The weapon in hand, or null when empty-handed.</param>
    /// <param name="roundsInClip">Rounds left in the magazine.</param>
    /// <param name="reserve">Rounds left in reserve.</param>
    /// <param name="secondSubCounter">The second counter some weapons carry.</param>
    /// <param name="m203Reserve">Grenade rounds left for an under-barrel launcher.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="scale">The interface scale to draw at.</param>
    void Draw(
        SpriteBatch batch,
        WeaponType? weapon,
        int roundsInClip,
        int reserve,
        int secondSubCounter,
        int m203Reserve,
        int screenWidth,
        int screenHeight,
        int scale = UiScale.Native);

    /// <summary>Draws the health bar, the interaction ring and the mission clock.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="healthFraction">How much health is left, from zero to one.</param>
    /// <param name="interactionProgress">How far a held interaction has run, or null for none.</param>
    /// <param name="missionTimeRemainingTicks">Ticks left on a timed mission, or null when untimed.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="scale">The interface scale to draw at.</param>
    void DrawPlayerStatus(
        SpriteBatch batch,
        float healthFraction,
        float? interactionProgress,
        int? missionTimeRemainingTicks,
        int screenWidth,
        int screenHeight,
        int scale = UiScale.Native);

    /// <summary>Draws a mission modifier's clock in the original display's look: what is left of the time it allows.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="remainingTicks">Ticks left.</param>
    /// <param name="totalTicks">Ticks it allowed from the start.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="scale">The interface scale to draw at.</param>
    void DrawMissionClock(SpriteBatch batch, int remainingTicks, int totalTicks, int screenWidth, int screenHeight, int scale = UiScale.Native)
    {
    }

    /// <summary>Draws the sniper scope over the frame.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawSniperScope(SpriteBatch batch, int screenWidth, int screenHeight);

    /// <summary>Draws the binocular overlay and whatever it has picked out.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="targets">The boxes over spotted enemies, or null for none.</param>
    /// <param name="headingRadians">Where the player is looking, for the compass strip.</param>
    /// <param name="simulationTick">The tick, for anything that blinks.</param>
    /// <param name="rangeMetres">The range to what is centred, or null when nothing is.</param>
    void DrawBinocularOverlay(
        SpriteBatch batch,
        int screenWidth,
        int screenHeight,
        IReadOnlyList<EnemyOverlayBox>? targets = null,
        float headingRadians = 0f,
        int simulationTick = 0,
        float? rangeMetres = null);

    /// <summary>Draws the badge for the action available where the player is looking.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="spriteName">The sprite naming the action.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="scale">The interface scale to draw at.</param>
    void DrawAction(
        SpriteBatch batch,
        string spriteName,
        int screenWidth,
        int screenHeight,
        int scale = UiScale.Native);

    /// <summary>Draws the mission messages currently on screen.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="messages">The messages to show, in display order.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="scale">The interface scale to draw at.</param>
    void DrawStatusMessages(
        SpriteBatch batch,
        IEnumerable<StatusMessageDisplay> messages,
        int screenWidth,
        int screenHeight,
        float scale = 1f);

    /// <summary>Draws the recording timecode a cut-scene shot wears.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="frame">The shot being played.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawHandicamTimecode(SpriteBatch batch, CutsceneFrame frame, int screenWidth, int screenHeight);
}

/// <summary>Draws the modern reskin of a title's heads-up display.</summary>
/// <remarks>
/// A reskin in the strict sense: it shows the same facts, at the same moments, as
/// <see cref="IHudPresenter"/> — nothing here can make a message arrive earlier or a counter say
/// something different. It is still title content, because what it reskins is one game's display.
/// </remarks>
public interface IRemasteredHudPresenter : IDisposable
{
    /// <summary>Gets whether the fonts loaded and the display can be drawn.</summary>
    bool IsReady { get; }

    /// <summary>Gets how far below the top of a design-sized screen the message column starts.</summary>
    /// <remarks>
    /// On the interface because the host lays out its own message cards to the same inset, and a
    /// column that started somewhere else would read as two unrelated stacks of text.
    /// </remarks>
    float MessageTopInset { get; }

    /// <summary>Loads the fonts the display is drawn from.</summary>
    /// <returns><see langword="false"/> when they are unavailable.</returns>
    bool Load();

    /// <summary>Draws the display.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="snapshot">Everything the display shows this frame.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void Draw(SpriteBatch batch, in RemasteredHudSnapshot snapshot, int screenWidth, int screenHeight);

    /// <summary>Draws a session's scoreboard over the picture, while its key is held.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="board">The scoreboard.</param>
    /// <param name="localEntity">This end's own player's entity, whose line is marked, or <see langword="null"/>.</param>
    /// <param name="roomCode">The room's code, when the session is played through one.</param>
    /// <param name="place">Where it is played: the mission or map.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="controls">The host's hand on the board -- the players it may remove, and the pointer -- or <see langword="null"/> for a board only read.</param>
    /// <param name="relayed">Whether this player's connection goes through the TURN relay.</param>
    /// <param name="mode">The mode played, a <see cref="Game.Multiplayer.Modes.GameModes"/> id; empty for co-op.</param>
    /// <param name="besideVote">Whether it shares the screen with the vote for the next map, on its left, its rows fitted to the
    /// room under the match's card; otherwise it stands alone in the middle.</param>
    /// <param name="avatarOf">Each player's picture by its line's <see cref="Game.Multiplayer.DiscordAvatar"/> reference -- their
    /// Discord avatar, where they signed in and it has come down -- drawn on their row in place of their initial;
    /// <see langword="null"/> for initials only.</param>
    void DrawScoreboard(
        SpriteBatch batch,
        Game.Multiplayer.Scoreboard board,
        int? localEntity,
        string? roomCode,
        string place,
        int screenWidth,
        int screenHeight,
        ScoreboardControls? controls = null,
        bool relayed = false,
        string mode = "",
        bool besideVote = false,
        Func<string, UI.Kit.UiPicture?>? avatarOf = null)
    {
    }

    /// <summary>Gets where the last board drew each player's remove button, by entity, in pixels: what a host's click is tested against.</summary>
    IReadOnlyList<(int Entity, float X, float Y, float Width, float Height)> ScoreboardRemoveButtons => [];

    /// <summary>Draws the panel a fallen co-op player sees while it waits for a teammate: its revival so far.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="progress">How far the revival has gone, in <c>[0,1]</c>.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawDowned(SpriteBatch batch, float progress, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the match's banner across the top: its mode and clock, a decided match's result, a warning to get back in play.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="banner">What to show.</param>
    /// <param name="warning">A warning over everything else (out of bounds), or <see langword="null"/>.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawMatchBanner(SpriteBatch batch, Game.Multiplayer.Modes.MatchBanner banner, string? warning, int screenWidth, int screenHeight)
    {
    }

    /// <summary>
    /// Draws a completed mission's rank screen: what was achieved beside what the next rank asks, the rank earned, and in a co-op
    /// mission every player's result.
    /// </summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="card">What to show.</param>
    /// <param name="prompt">What its foot says: the key that goes on, and a co-op squad's countdown.</param>
    /// <param name="opacity">How far it has faded in, nought to one.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawMissionScore(SpriteBatch batch, Game.Scoring.MissionScoreCard card, MissionScorePrompt prompt, float opacity, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws a multiplayer mode's HUD: the score strip, the bomb, a plant or defuse under way, a decided round's card.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="hud">What to show.</param>
    /// <param name="warning">A warning over everything else (out of bounds), or <see langword="null"/>.</param>
    /// <param name="useKey">The use key's name, as its hints show it.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="buyKey">The buy menu's key's name.</param>
    void DrawMatchHud(SpriteBatch batch, Game.Multiplayer.Modes.MatchHud hud, string? warning, string useKey, int screenWidth, int screenHeight, string buyKey = "G")
    {
    }

    /// <summary>Draws a match's buy menu: what the armoury sells, each with its price, those the player cannot afford dimmed.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="items">What it sells.</param>
    /// <param name="money">The player's money, or <see langword="null"/> for a free loadout (a deathmatch's).</param>
    /// <param name="buyClock">The buy time left, as <c>0:14</c>, or <see langword="null"/> for a loadout picked at any time.</param>
    /// <param name="pointer">Where the pointer is, in pixels.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawBuyMenu(
        SpriteBatch batch,
        IReadOnlyList<Game.Multiplayer.Modes.ArmouryItem> items,
        int? money,
        string? buyClock,
        (float X, float Y) pointer,
        int screenWidth,
        int screenHeight)
    {
    }

    /// <summary>Draws a team match's team menu: a card for each side with its players, and one to be put on the fairer side.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="pick">The sides.</param>
    /// <param name="modeTitle">The mode's name, as the menu heads it.</param>
    /// <param name="key">The team menu's key's name, as its foot says to shut it.</param>
    /// <param name="pointer">Where the pointer is, in pixels.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawTeamMenu(
        SpriteBatch batch,
        Game.Multiplayer.Modes.TeamPick pick,
        string modeTitle,
        string key,
        (float X, float Y) pointer,
        int screenWidth,
        int screenHeight)
    {
    }

    /// <summary>Gets where the last team menu drew each choice's card, by its index in <see cref="Game.Multiplayer.Modes.TeamPick.Choices"/>.</summary>
    IReadOnlyList<(int Index, float X, float Y, float Width, float Height)> TeamMenuCards => [];

    /// <summary>Draws a race against a ghost: how far ahead of it or behind it the player is, and the splits so far.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="race">What it shows.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawRace(SpriteBatch batch, Hud.RaceHud race, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the mark over a race's ghost once it is far off: where it is, through walls, and how far.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="marker">Where the ghost stands, and how much of it is there.</param>
    /// <param name="eye">Where the world is seen from, for projecting the anchor.</param>
    /// <param name="horizontalTangent">The horizontal half-tangent of the view.</param>
    /// <param name="aspectRatio">The viewport's width divided by its height.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawRaceGhostMarker(
        SpriteBatch batch,
        Hud.RaceGhostMarker marker,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight)
    {
    }

    /// <summary>Draws the replay viewer's transport bar at the foot of the screen: what is watched, the run as a track, the keys.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="bar">What it shows.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawReplayBar(SpriteBatch batch, Hud.ReplayBar bar, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Gets where the last transport bar drew its track, in pixels, with room above and below for the pointer: what a click
    /// seeks along. Empty before one is drawn.</summary>
    (float X, float Y, float Width, float Height) ReplayTrack => default;

    /// <summary>Gets where the last buy menu drew each item's row, by its index, in pixels: what a click is tested against.</summary>
    IReadOnlyList<(int Index, float X, float Y, float Width, float Height)> BuyMenuRows => [];

    /// <summary>Draws the vote for the next map under a decided match's card: a card for each map offered, with its votes.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="vote">The vote, as the local player sees it.</param>
    /// <param name="clock">The time left to vote, as <c>0:12</c>, or <see langword="null"/>.</param>
    /// <param name="pointer">Where the pointer is, in pixels.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="besideBoard">Whether it shares the screen with the scoreboard, on its right, the maps in two columns; otherwise
    /// it stands alone across the middle.</param>
    void DrawMapVote(
        SpriteBatch batch, Game.Multiplayer.Modes.NextMapVote vote, string? clock, (float X, float Y) pointer, int screenWidth, int screenHeight, bool besideBoard = false)
    {
    }

    /// <summary>Gets where the last vote drew each map's card, by its index, in pixels: what a click is tested against.</summary>
    IReadOnlyList<(int Index, float X, float Y, float Width, float Height)> MapVoteCards => [];

    /// <summary>Draws whom a dead player watches, low in the middle of the screen, and how to watch the next: its killer, for
    /// the kill cam's moment, named in red with how far off it stood.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="watched">The watched player.</param>
    /// <param name="feed">The kill feed, whose newest kill of the player shows the killer's weapon and how it struck; or <see langword="null"/>.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawSpectating(
        SpriteBatch batch, Game.Multiplayer.Modes.SpectateTarget watched, Hud.Remastered.KillFeedView? feed, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the mission modifiers' strip at the left of the screen: their icons, opened out to every line in full.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="strip">What to show, and how far it has opened.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawModifierStrip(SpriteBatch batch, Hud.ModifierStrip strip, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the small reminder of the key held for the controls panel, where it keeps out of play's way.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="holdKey">The key, as its cap shows it.</param>
    /// <param name="opacity">How strongly: full as a match starts, faint once the player has had time to read it.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    /// <param name="requestedScale">The player's HUD scale, used to clear the inventory.</param>
    void DrawControlsHint(SpriteBatch batch, string holdKey, float opacity, int screenWidth, int screenHeight, int requestedScale = UiScale.Automatic)
    {
    }

    /// <summary>Draws the controls panel: what every key does, in columns, as the player has the keys bound.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="help">What to show.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawControls(SpriteBatch batch, Hud.ControlsHelp help, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the net graph: a few lines on the connection, on a plate at the right of the screen.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawNetGraph(SpriteBatch batch, IReadOnlyList<string> lines, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the local player's combat feedback round the crosshair: the hit marker, and where shots that struck it came from.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="hud">What to show.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawCombat(SpriteBatch batch, Game.Multiplayer.Modes.CombatHud hud, int screenWidth, int screenHeight)
    {
    }

    /// <summary>
    /// Draws the kills of late down the top right corner -- killer, weapon, how it struck, victim, each side in its colour as
    /// the player sees the sides -- and the player's own newest kill announced low in the middle.
    /// </summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="feed">The feed as the player sees it.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawKillFeed(SpriteBatch batch, Hud.Remastered.KillFeedView feed, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws other players' names over their heads, each standing in the level and turned to the eye.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="tags">The names and where they stand.</param>
    /// <param name="eye">Where the world is seen from.</param>
    /// <param name="horizontalTangent">The horizontal half-tangent of the view.</param>
    /// <param name="aspectRatio">The viewport's width divided by its height.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawNameTags(
        SpriteBatch batch,
        IReadOnlyList<Game.Ai.WorldNameTag> tags,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight)
    {
    }

    /// <summary>Draws co-op talk: the lines said, the one being typed, and the places marked, each with who and how far.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="chat">The lines to show, oldest first: those still up, or the whole history while a line is typed.</param>
    /// <param name="entry">The line being typed, or <see langword="null"/>.</param>
    /// <param name="warning">A word about this player's connection, or <see langword="null"/>.</param>
    /// <param name="talking">Who is talking now, by name.</param>
    /// <param name="marks">The places marked.</param>
    /// <param name="eye">Where the world is seen from.</param>
    /// <param name="horizontalTangent">The horizontal half-tangent of the view.</param>
    /// <param name="aspectRatio">The viewport's width divided by its height.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawCoopTalk(
        SpriteBatch batch,
        IReadOnlyList<HudChatLine> chat,
        HudChatEntry? entry,
        string? warning,
        IReadOnlyList<string> talking,
        IReadOnlyList<HudMark> marks,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight)
    {
    }

    /// <summary>Draws the player's own spawn protection while it lasts, under the crosshair.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="left">The seconds it has left.</param>
    /// <param name="total">The seconds it lasts in all.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawShield(SpriteBatch batch, float left, float total, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the line telling that a teammate has gone down, at the top of the screen.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="index">Its place among the lines up now, 0 the newest.</param>
    /// <param name="name">Who went down.</param>
    /// <param name="distanceMetres">How far they are.</param>
    /// <param name="opacity">How much of it is left to see.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawDownedAlert(SpriteBatch batch, int index, string name, double distanceMetres, float opacity, int screenWidth, int screenHeight)
    {
    }

    /// <summary>Draws the marker over a fallen teammate in co-op: where they lie, who they are, how far their revival has run.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="marker">The teammate, and where they lie.</param>
    /// <param name="eye">Where the world is seen from, for projecting the anchor.</param>
    /// <param name="horizontalTangent">The horizontal half-tangent of the view.</param>
    /// <param name="aspectRatio">The viewport's width divided by its height.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawReviveMarker(
        SpriteBatch batch,
        Game.Ai.ReviveMarker marker,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight)
    {
    }

    /// <summary>Draws the available combat actions at the bottom centre of the HUD.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="view">What the prompt offers and where it stands.</param>
    /// <param name="eye">Current camera for presenters that use world anchors.</param>
    /// <param name="horizontalTangent">The horizontal half-tangent of the view.</param>
    /// <param name="aspectRatio">The viewport's width divided by its height.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawCloseCombatPrompt(
        SpriteBatch batch,
        in CloseCombatPromptView view,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight)
    {
    }

    /// <summary>Draws the prompt for the action available where the player is looking.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="view">What the prompt should say and where it is anchored.</param>
    /// <param name="eye">Current camera for presenters that use world anchors.</param>
    /// <param name="horizontalTangent">The horizontal half-tangent of the view.</param>
    /// <param name="aspectRatio">The viewport's width divided by its height.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawInteractionPrompt(
        SpriteBatch batch,
        in InteractionPromptView view,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight);

    /// <summary>Draws the ring that fills while an interaction is held.</summary>
    /// <param name="batch">The batch to draw into.</param>
    /// <param name="progress">How far the interaction has run, from zero to one.</param>
    /// <param name="screenWidth">The target width in pixels.</param>
    /// <param name="screenHeight">The target height in pixels.</param>
    void DrawInteractionProgress(SpriteBatch batch, float progress, int screenWidth, int screenHeight);
}

/// <summary>What a title needs in order to build its heads-up display.</summary>
/// <param name="Device">The graphics device to upload through.</param>
/// <param name="Logger">Where load diagnostics go.</param>
public readonly record struct HudPresentationRequest(IGraphicsDevice Device, IOpenIgiLogger Logger)
{
    /// <summary>Gets the HUD sound output for this client, if available.</summary>
    public UI.IUiSoundSink? Sounds { get; init; }
}

/// <summary>Everything the remaster HUD needs for one draw, collected without mutable renderer state.</summary>
/// <remarks>
/// In the seam rather than beside the renderer that fills it, because it is what the interface
/// takes: a type a presenter names in its signature is part of the contract, not an implementation
/// detail of one title.
/// </remarks>
public readonly record struct RemasteredHudSnapshot(
    float HealthFraction,
    float HeadingRadians,
    WeaponType? Weapon,
    int RoundsInClip,
    int ReserveAmmo,
    HumanWeaponState WeaponState,
    string? ActionSprite,
    IReadOnlyList<MissionObjective> Objectives,
    bool SniperScoped,
    bool WorldInteractionPrompt);

/// <summary>A close-combat prompt as the display draws it.</summary>
/// <param name="AnchorMetres">Where it stands, in metres: over the soldier's head, or the body's hips.</param>
/// <param name="Opacity">The fade, in <c>[0,1]</c>.</param>
/// <param name="Pop">The eased entry animation, in <c>[0,1]</c>.</param>
/// <param name="Rows">The actions, the main one first.</param>
/// <param name="Seconds">Real-time clock in seconds for the timed input pulse.</param>
public readonly record struct CloseCombatPromptView(
    Vector3d AnchorMetres,
    float Opacity,
    float Pop,
    IReadOnlyList<CloseCombatPromptRowView> Rows,
    float Seconds);

/// <summary>One action of a close-combat prompt as the display draws it.</summary>
/// <param name="KeyLabel">The bound key, compacted, printed in the badge.</param>
/// <param name="Verb">What it does.</param>
/// <param name="Press">How it is given.</param>
/// <param name="Progress">The meter's fill in <c>[0,1]</c>, or <see langword="null"/> for none.</param>
public readonly record struct CloseCombatPromptRowView(string KeyLabel, string Verb, Game.CloseCombat.CloseCombatPress Press, float? Progress);

/// <summary>A world interaction and its current display state.</summary>
/// <param name="AnchorMetres">World point used to position the strip, in metres.</param>
/// <param name="Opacity">The fade, in <c>[0,1]</c>.</param>
/// <param name="Pop">The eased entry animation, in <c>[0,1]</c>.</param>
/// <param name="KeyLabel">What is printed inside the badge — the bound key, compacted.</param>
/// <param name="Title">The action, in sentence case.</param>
/// <param name="Detail">The qualifier line under the title, or empty.</param>
/// <param name="Progress">The meter's fill in <c>[0,1]</c>, or <see langword="null"/> for no meter.</param>
public readonly record struct InteractionPromptView(
    Vector3d AnchorMetres,
    float Opacity,
    float Pop,
    string KeyLabel,
    string Title,
    string Detail,
    float? Progress)
{
    /// <summary>Gets the action art borrowed from the title's HUD for this draw.</summary>
    public SpriteResource? Icon { get; init; }
}
