namespace OpenIGI.Game.Config;

/// <summary>
/// Everything the configuration screens read and write: the profile list and the few global settings.
/// </summary>
/// <remarks>
/// <para>
/// The original holds this as one block of statics — the profile count at <c>0xBC2380</c>, the active
/// index at <c>0xBC2384</c>, and sixteen 1380-byte records from <c>0xBC2388</c>. The save file is
/// <c>config.qvm</c>, a compiled script whose whole body is calls into the <c>GO*</c> loaders; see
/// <c>ConfigScript</c>.
/// </para>
/// <para>
/// Only the content-control password is global. Everything else is per profile, including the
/// graphics and sound settings.
/// </para>
/// </remarks>
public sealed class GameConfig
{
    /// <summary>The most profiles the original will hold.</summary>
    /// <remarks><c>Config_CreateNewPlayerProfile</c> refuses at sixteen.</remarks>
    public const int MaxProfiles = 16;

    /// <summary>The name the default profile is created with.</summary>
    /// <remarks><c>Config_ResetToDefaults</c> (<c>0x405300</c>) writes it literally.</remarks>
    public const string DefaultProfileName = "Joe";

    private readonly List<PlayerProfile> _profiles = [];
    private int _activeIndex;

    /// <summary>Gets the profiles, in the order the save file lists them.</summary>
    public IReadOnlyList<PlayerProfile> Profiles => _profiles;

    /// <summary>Gets or sets the profile the menus are acting on.</summary>
    /// <remarks>Clamped rather than validated, which is what indexing the original's array amounts to.</remarks>
    public int ActiveIndex
    {
        get => _activeIndex;
        set => _activeIndex = _profiles.Count == 0 ? 0 : Math.Clamp(value, 0, _profiles.Count - 1);
    }

    /// <summary>Gets the profile currently being edited, or <see langword="null"/> when there are none.</summary>
    /// <remarks>This is <c>Config_GetActiveProfile</c> (<c>0x406220</c>).</remarks>
    public PlayerProfile? Active =>
        _activeIndex >= 0 && _activeIndex < _profiles.Count ? _profiles[_activeIndex] : null;

    /// <summary>Gets or sets the content-control password.</summary>
    /// <remarks>
    /// <c>GOContentControlPW</c>, and the one setting that is <em>not</em> per profile — it gates the
    /// blood option for the whole installation. An empty string means content control is off. The
    /// original stores it in the clear, and so does this: it is a parental lock on a menu, not a
    /// credential, and hashing it would make the two save files mutually unreadable.
    /// </remarks>
    public string ContentControlPassword { get; set; } = string.Empty;

    /// <summary>The controls revision a configuration's profiles have been brought up to.</summary>
    /// <remarks>
    /// OpenIGI's own, written as <c>GOControlsVersion</c> into <c>openigi-config.qvm</c>; the retail
    /// <c>config.qvm</c> has no such call, so anything read from it is revision nought.
    /// </remarks>
    public int ControlsVersion { get; set; }

    /// <summary>The revision <see cref="MigrateControls"/> brings a configuration to.</summary>
    /// <remarks>
    /// One: the modern WASD layout with the mouse not inverted, for profiles never rebound. Two: the sight on the right mouse
    /// button, the weapons on the wheel, and leaning out and the zoom on keys a laptop has, for profiles that never moved them.
    /// Three: reload on R, use on F, crouch on the left Ctrl, the flashlight on T and modern aim's leans on Q and E -- each
    /// action moved on its own, where it still sits on an older default (<see cref="PlayerProfile.AdoptCurrentLayout"/>).
    /// </remarks>
    public const int CurrentControlsVersion = 3;

    /// <summary>Moves every profile still on the original's controls onto the modern ones, once.</summary>
    /// <returns><see langword="true"/> when anything was migrated, so the caller knows to save.</returns>
    /// <remarks>
    /// <para>
    /// A new player's profiles come from the retail <c>config.qvm</c> when there is no OpenIGI file yet,
    /// and that carries the original's arrow-key layout -- and, in the file an installation ships, the
    /// mouse inverted. A profile whose every original action is still on the original's key was never
    /// rebound, so it is given the modern layout and the mouse the right way up. One that was rebound is
    /// left exactly as its player set it, inversion included.
    /// </para>
    /// <para>
    /// Once, by revision: afterwards a player who chooses the arrow keys again keeps them.
    /// </para>
    /// </remarks>
    public bool MigrateControls()
    {
        if (ControlsVersion >= CurrentControlsVersion)
        {
            return false;
        }

        bool changed = false;

        foreach (PlayerProfile profile in _profiles)
        {
            if (ControlsVersion < 1 && profile.HasRetailDefaultControls())
            {
                profile.AdoptModernControls();
                changed = true;
            }

            if (ControlsVersion < 2)
            {
                changed |= profile.AdoptReachableControls();
            }

            changed |= profile.AdoptCurrentLayout();
        }

        ControlsVersion = CurrentControlsVersion;
        return changed;
    }

    /// <summary>Gets or sets a value indicating whether this is the German build.</summary>
    /// <remarks>
    /// <c>Config_IsGermany</c>. In the original it is decided at start-up from the machine's locale,
    /// and it forces difficulty 5 and blood off. The menu reads it to hide the blood toggle.
    /// </remarks>
    public bool IsGermany { get; set; }

    /// <summary>Adds a profile.</summary>
    /// <param name="profile">The profile to add.</param>
    /// <exception cref="ArgumentNullException"><paramref name="profile"/> is <see langword="null"/>.</exception>
    public void Add(PlayerProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _profiles.Add(profile);
    }

    /// <summary>Creates a profile, as <c>Config_CreateNewPlayerProfile</c> (<c>0x4050A0</c>) does.</summary>
    /// <param name="name">The name, which is trimmed of trailing spaces and tabs.</param>
    /// <param name="difficulty">The difficulty constant.</param>
    /// <returns><see langword="false"/> when the list is full, the name is empty, or the name is taken.</returns>
    /// <remarks>
    /// The new profile inherits the <em>active</em> one's settings and key bindings rather than the defaults,
    /// starts every campaign at its first mission, and then becomes active itself. The first profile in an
    /// empty list is the exception: there is nothing to copy, so it takes the defaults.
    /// </remarks>
    public bool CreateProfile(string? name, int difficulty)
    {
        if (_profiles.Count >= MaxProfiles)
        {
            return false;
        }

        string trimmed = (name ?? string.Empty).TrimEnd(' ', '\t');
        if (trimmed.Length == 0)
        {
            return false;
        }

        if (_profiles.Exists(p => string.Equals(p.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        PlayerProfile created = Active?.CopySettingsForNewPlayer() ?? PlayerProfile.CreateDefault();
        created.Name = Truncate(trimmed);
        created.Difficulty = difficulty;

        _profiles.Add(created);
        _activeIndex = _profiles.Count - 1;
        return true;
    }

    /// <summary>Gives a profile another name.</summary>
    /// <param name="index">The profile to rename.</param>
    /// <param name="name">Its new name. Trailing blanks are dropped and it is cut to the original's buffer.</param>
    /// <returns><see langword="false"/> when there is no such profile, the name is empty, or another profile has it.</returns>
    /// <remarks>
    /// Names are told apart without regard to case, as when a profile is made, so a profile may change the case of its
    /// own name but not take another's. What is kept under the old name elsewhere -- its save slots -- is the caller's to move.
    /// </remarks>
    public bool RenameProfile(int index, string? name)
    {
        if (index < 0 || index >= _profiles.Count)
        {
            return false;
        }

        string trimmed = (name ?? string.Empty).TrimEnd(' ', '\t');
        if (trimmed.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < _profiles.Count; i++)
        {
            if (i != index && string.Equals(_profiles[i].Name, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        _profiles[index].Name = Truncate(trimmed);
        return true;
    }

    /// <summary>Removes a profile.</summary>
    /// <param name="index">The profile to remove.</param>
    /// <returns><see langword="false"/> when there is no such profile.</returns>
    public bool DeleteProfile(int index)
    {
        if (index < 0 || index >= _profiles.Count)
        {
            return false;
        }

        _profiles.RemoveAt(index);
        _activeIndex = _profiles.Count == 0 ? 0 : Math.Clamp(_activeIndex, 0, _profiles.Count - 1);
        return true;
    }

    /// <summary>Repairs profiles produced by older builds that omitted their default bindings.</summary>
    public void RestoreMissingProfileBindings()
    {
        foreach (PlayerProfile profile in _profiles)
        {
            profile.RestoreMissingDefaultBindings();
        }
    }

    /// <summary>Builds the configuration the original starts from when there is no save file.</summary>
    /// <returns>A configuration holding one default profile.</returns>
    /// <remarks>
    /// <c>Config_ResetToDefaults</c> (<c>0x405300</c>): one profile named Joe, difficulty 1, with
    /// <c>GOActiveMission</c> initialized to mission 1.
    /// </remarks>
    public static GameConfig CreateDefault()
    {
        GameConfig config = new() { ControlsVersion = CurrentControlsVersion };
        config.EnsureProfile();
        return config;
    }

    /// <summary>Gives a configuration with no profiles the original's default one, and makes it the active one.</summary>
    /// <returns><see langword="true"/> when one was added.</returns>
    /// <remarks>
    /// A player is never left as nobody. An I.G.I. 2 <c>config.qvm</c> holds no profiles the first game's reader knows
    /// (the GOG release's has none at all), and the shell then named the player "No profile" until they made one.
    /// </remarks>
    public bool EnsureProfile()
    {
        if (_profiles.Count > 0)
        {
            return false;
        }

        PlayerProfile profile = PlayerProfile.CreateDefault();
        profile.Name = DefaultProfileName;
        profile.Difficulty = 1;
        Add(profile);
        _activeIndex = 0;
        return true;
    }

    /// <summary>Truncates a name to the original's buffer.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, at most <see cref="PlayerProfile.NameCapacity"/> minus one characters.</returns>
    public static string Truncate(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Length < PlayerProfile.NameCapacity ? name : name[..(PlayerProfile.NameCapacity - 1)];
    }
}
