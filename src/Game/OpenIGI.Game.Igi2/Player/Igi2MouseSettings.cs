using OpenIGI.Core.Configuration;

namespace OpenIGI.Game.Igi2.Player;

/// <summary>Response to mouse counts while using the original I.G.I. 2 movement.</summary>
public enum Igi2MouseFilter
{
    /// <summary>Preserves the existing Smooth Motion preference.</summary>
    Auto,

    /// <summary>Uses the original turn cap and vertical filters.</summary>
    Retail,

    /// <summary>Retains the full range of mouse counts without averaging.</summary>
    Raw,
}

/// <summary>Client input options. The resulting command carries the choice through replay and multiplayer.</summary>
[CVarContainer]
public static class Igi2MouseSettings
{
    /// <summary>The mouse response for the original I.G.I. 2 movement.</summary>
    public static readonly EnumCVar<Igi2MouseFilter> Filter = CVar.Choice(
        "in_igi2_mouse_filter",
        Igi2MouseFilter.Auto,
        CVarOptions.Archive,
        "IGI 2 movement only. auto follows r_smooth, retail uses the original cap and pitch filters, raw uses unfiltered counts. Lockstep retains retail input.");

    /// <summary>Resolves the preference before recording a tick. Project I.G.I. movement keeps its own one-to-one response.</summary>
    public static bool UseUnfiltered(Igi2MouseFilter filter, Igi2PlayerMovement movement, bool smoothMotion) =>
        movement == Igi2PlayerMovement.Igi1 || filter == Igi2MouseFilter.Auto
            ? smoothMotion
            : filter == Igi2MouseFilter.Raw;
}
