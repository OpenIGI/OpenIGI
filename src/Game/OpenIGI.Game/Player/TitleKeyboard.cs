using OpenIGI.Input;

namespace OpenIGI.Game.Player;

/// <summary>Number-row keys shared by live input, mission scripts and recorded commands.</summary>
public static class TitleKeyboard
{
    /// <summary>Maps a physical key to its raw command flag. Unrelated keys return zero.</summary>
    /// <param name="key">The input device key code.</param>
    /// <returns>The corresponding digit flag.</returns>
    public static TitleRawKeys Digit(KeyCode key) => key switch
    {
        KeyCode.D0 => TitleRawKeys.Digit0,
        >= KeyCode.D1 and <= KeyCode.D9 => (TitleRawKeys)((int)TitleRawKeys.Digit1 << (key - KeyCode.D1)),
        _ => TitleRawKeys.None,
    };

    /// <summary>Captures the same physical number row a script sees, independently of action bindings.</summary>
    /// <param name="keyboard">The current input source.</param>
    /// <returns>All held digit flags.</returns>
    public static TitleRawKeys Digits(KeyboardState keyboard)
    {
        ArgumentNullException.ThrowIfNull(keyboard);
        TitleRawKeys held = TitleRawKeys.None;
        // DirectInput assigns consecutive codes in keyboard order, 1 through 9 followed by 0.
        for (KeyCode key = KeyCode.D1; key <= KeyCode.D0; key++)
        {
            if (keyboard.IsDown(key))
            {
                held |= Digit(key);
            }
        }

        return held;
    }
}
