using OpenIGI.Game.Modifiers;

namespace OpenIGI.Presentation.Hud;

/// <summary>
/// The modifiers a mission is played under, as the in-game strip at the left of the screen shows them: an icon each while play
/// goes on, opened out to each one's name, setting and what it does while the strip's key is held. Not retail.
/// </summary>
/// <param name="Modifiers">The modifiers in force, in the catalog's order.</param>
/// <param name="Multiplier">What they multiply the run's points by.</param>
/// <param name="HoldKey">The key held to open the strip out, as its cap shows it; empty where none can be held (a touch screen).</param>
/// <param name="Open">How far the strip has opened, nought (icons only) to one (every line in full), already eased.</param>
/// <param name="ShowsClosed">Whether the icons stand while the strip is closed: not under the no-HUD modifier, which only the key
/// opens.</param>
public sealed record ModifierStrip(IReadOnlyList<ModifierInForce> Modifiers, float Multiplier, string HoldKey, float Open, bool ShowsClosed);
