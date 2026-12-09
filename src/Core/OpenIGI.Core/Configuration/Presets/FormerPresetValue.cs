namespace OpenIGI.Core.Configuration.Presets;

/// <summary>A value a preset set a variable to before the preset was retuned.</summary>
/// <param name="Preset">The preset that used to set it.</param>
/// <param name="Value">What it used to set it to.</param>
/// <remarks>
/// The settings file records only what differs from each variable's default, not the preset chosen, so a player's
/// preset is recognised again at every start by its values (<see cref="GraphicsPresetRegistry.Detect"/>). Retuning
/// one of them leaves every player who saved on that preset matching it no longer: they kept the old value and the
/// menu showed Custom. Declared next to the new values, the old ones let <see cref="GraphicsPresetRegistry.CatchUp"/>
/// tell the preset as it was from settings the player changed, and move the first onto the preset as it is.
/// </remarks>
public readonly record struct FormerPresetValue(GraphicsPreset Preset, string Value);
