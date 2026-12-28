using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi1.Multiplayer;
using OpenIGI.Game.Igi1.Weapons;
using OpenIGI.Game.Level;
using OpenIGI.Game.Modifiers;
using OpenIGI.Game.Physics;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.World;

/// <summary>Finds and resolves the original game's automatic world weapon pickups.</summary>
/// <remarks>
/// <para><c>GunPickup</c>'s proximity handler at <c>0x46D230</c> tests the Human's origin (<c>+32</c>, sent every
/// tick by <c>0x410F70</c>), not its feet, against the pickup: planar distance must be less than 2867.2 units
/// (0.7 m) -- or the model's bounding radius, when that is larger -- and vertical distance less than 4096
/// units (1 m). It does not require aiming or the activate key. On success it sends the human the
/// weapon id plus one full magazine, marks itself for deletion and publishes <c>PICKEDUPWEAPON…</c>.</para>
/// <para>Presentation owns the sound and notification; this registry owns only the level data, range
/// test and task lifetime.</para>
/// </remarks>
public sealed class GunPickupRegistry : ILevelReset
{
    private readonly List<GunPickup> _items = [];

    // How many pickups were made while the level runs, and how far this tick's run has come through the list.
    private long _made;
    private int _ran;

    /// <summary>Gets how many pickups have been made while the level runs.</summary>
    public long MadeCount => _made;
    private readonly List<GunPickupImpact> _impacts = [];
    private readonly AmmoTypeRegistry _ammunition;
    private readonly Dictionary<string, DroppedGunCollider?> _colliders = new(StringComparer.OrdinalIgnoreCase);
    private ModelResolver? _models;
    private MagicObjectRegistry? _magic;
    private ScriptVarRegistry? _variables;
    private bool _inWalk;

    /// <summary>
    /// Gets or sets a value indicating whether a taken pickup keeps its task: for a level a match's rounds put back
    /// (<see cref="ILevelReset"/>), where the task has to be there to come back. The pickup is out of play by being taken either
    /// way; only the original's deletion of its task, which nothing reads in such a level, is not done.
    /// </summary>
    public bool KeepsTakenTasks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a taken pickup is withdrawn rather than deleted: for a level whose save games
    /// may put it back. See <see cref="TakenPickupTask"/>.
    /// </summary>
    public bool WithdrawsTakenTasks { get; set; }

    private GunPickupRegistry(AmmoTypeRegistry ammunition) => _ammunition = ammunition;

    /// <summary>
    /// A registry with no pickup of a level's own: another game's level, whose guns lie where it lays them (<see cref="Lay"/>) and
    /// fall where its humans drop them (<see cref="Spawn"/>).
    /// </summary>
    /// <param name="ammunition">The ammunition table, which names what each weapon is loaded with.</param>
    /// <returns>The registry.</returns>
    public static GunPickupRegistry Empty(AmmoTypeRegistry ammunition)
    {
        ArgumentNullException.ThrowIfNull(ammunition);
        return new GunPickupRegistry(ammunition);
    }

    /// <summary>Gets every resolved pickup, including consumed ones for diagnostics.</summary>
    public IReadOnlyList<GunPickup> Items => _items;

    /// <summary>Uses the level's weapon models for future throws and realistic drops.</summary>
    /// <param name="models">Resolves each part in the level's model packs.</param>
    /// <param name="magic">The attachment table, or <see langword="null"/> for root models alone.</param>
    public void UseWeaponModels(ModelResolver models, MagicObjectRegistry? magic)
    {
        ArgumentNullException.ThrowIfNull(models);
        _models = models;
        _magic = magic ?? new MagicObjectRegistry();
        _colliders.Clear();
    }

    /// <summary>Builds the pickup list from a loaded level tree, and exports each authored pickup's <c>isPickedUp</c>.</summary>
    /// <param name="root">The level's task tree.</param>
    /// <param name="weapons">The weapon table, which names what each pickup is.</param>
    /// <param name="ammunition">The ammunition table, which names what each weapon is loaded with.</param>
    /// <param name="variables">Where the pickups' variables are exported, or <see langword="null"/> for none.</param>
    /// <remarks>
    /// GunPickup exports <c>%s.isPickedUp</c> on its byte <c>+297</c> (<c>0x46D170</c>), as GenericPickup and AmmoPickup
    /// do theirs. Mission 11 counts GunPickup_202's into EditVariable_101.
    /// </remarks>
    public static GunPickupRegistry Build(
        GameTask root,
        WeaponTypeRegistry weapons,
        AmmoTypeRegistry ammunition,
        ScriptVarRegistry? variables = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(weapons);
        ArgumentNullException.ThrowIfNull(ammunition);

        GunPickupRegistry registry = new(ammunition) { _variables = variables };
        Collect(root, registry, weapons, ammunition);
        OpenIGI.Game.Igi1.Modifiers.Igi1LevelModifiers.Withhold(registry._items, MissionModifiers.Current);
        if (variables is not null)
        {
            foreach (GunPickup pickup in registry._items)
            {
                if (pickup.Task is { } task)
                {
                    Export(variables, pickup, task);
                }
            }
        }

        return registry;
    }

    private static void Export(ScriptVarRegistry variables, GunPickup pickup, GameTask task) =>
        TakenPickupTask.Export(variables, task, () => pickup.IsCollected, value => pickup.IsCollected = value);

    /// <summary>
    /// Gets or sets whether the pickups are a co-op client's, taken when the server says who took them rather than by whoever
    /// walks over them here.
    /// </summary>
    public bool Mirrored { get; set; }

    /// <summary>Consumes every pickup within the retail reach of the Human's origin this tick.</summary>
    /// <param name="position">The Human's origin (<c>+32</c>) in engine units, not its feet.</param>
    /// <param name="inventory">The player's weapon inventory.</param>
    /// <returns>The pickups collected in level-tree order.</returns>
    public IReadOnlyList<GunPickup> CollectAt(Vector3d position, PlayerWeapons inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        if (Mirrored)
        {
            return [];
        }

        List<GunPickup>? collected = null;
        foreach (GunPickup pickup in _items)
        {
            bool reached = PickupReach.IsWithinRange(position, pickup.Position);
            if (ReferenceEquals(pickup.HeldOffFrom, inventory))
            {
                pickup.HeldOffFrom = reached ? inventory : null;
                continue;
            }

            if (!pickup.IsCollected && pickup.WalkOverTakes && reached && CollectInto(pickup, inventory))
            {
                (collected ??= []).Add(pickup);
            }
        }

        return collected ?? [];
    }

    /// <summary>Puts a pickup in a player's hands and takes it out of the level, as walking over it does.</summary>
    /// <param name="pickup">The pickup.</param>
    /// <param name="inventory">The player's weapons.</param>
    /// <returns><see langword="false"/> when it was already taken.</returns>
    public bool CollectInto(GunPickup pickup, PlayerWeapons inventory)
    {
        ArgumentNullException.ThrowIfNull(pickup);
        ArgumentNullException.ThrowIfNull(inventory);
        if (pickup.IsCollected || !_items.Contains(pickup) || (inventory.LimitsCarry && !CarrySlots.Admits(inventory, pickup.Weapon, pickup.Ammo)))
        {
            return false;
        }

        // GunPickup::Update forwards its configured clip size. The human handler deliberately
        // leaves an existing weapon in place and turns the same payload into loose reserve ammo.
        inventory.PickUp(pickup.Weapon, pickup.Ammo, pickup.Rounds ?? pickup.Weapon.RoundsPerClip);
        Take(pickup);
        return true;
    }

    /// <summary>
    /// Takes a pickup out of the level as collecting it does, into no one's hands: another game's pickup lies in its place, for
    /// that game's player to take.
    /// </summary>
    /// <param name="pickup">The pickup.</param>
    public void Withdraw(GunPickup pickup)
    {
        ArgumentNullException.ThrowIfNull(pickup);
        if (pickup.IsCollected || !_items.Contains(pickup))
        {
            return;
        }

        Take(pickup);
    }

    /// <summary>Puts each authored pickup's update into the level's walk, where its task deletes itself once taken.</summary>
    /// <param name="walker">The level walk.</param>
    /// <remarks>See <see cref="TakenPickupTask"/>.</remarks>
    public void AttachTo(LevelRun walker)
    {
        ArgumentNullException.ThrowIfNull(walker);
        _inWalk = true;
        foreach (GunPickup pickup in _items)
        {
            if (pickup.Task is { } task)
            {
                TakenPickupTask.BindUpdate(
                    walker,
                    task,
                    () => pickup.IsCollected && !KeepsTakenTasks,
                    () => WithdrawsTakenTasks && !Saves.SaveGameLock.IsHeld,
                    _variables,
                    _variables is { } variables ? () => Export(variables, pickup, task) : null);
            }
        }
    }

    // Takes the pickup out of the level. In a level walk, its task stays until its own update deletes it. Without
    // a walk, nothing would run that update, so the task goes now.
    private void Take(GunPickup pickup)
    {
        pickup.IsCollected = true;
        if (!_inWalk && !KeepsTakenTasks && !(WithdrawsTakenTasks && !Saves.SaveGameLock.IsHeld) && pickup.Task is { } task)
        {
            TakenPickupTask.Delete(task, _variables);
        }
    }

    /// <summary>Creates a runtime pickup when a human drops their gun.</summary>
    /// <remarks>
    /// Gun's drop handler calls <c>GunPickup_Create</c> at <c>0x46C980</c>, passing the gun's weapon id
    /// and world transform. Runtime drops deliberately use the same type and range test as authored
    /// <c>GunPickup</c> tasks; only their task owner is absent.</remarks>
    /// <param name="position">The hand position, in world units.</param>
    /// <param name="orientation">The hand orientation.</param>
    /// <param name="weapon">The weapon.</param>
    /// <param name="velocity">What the gun leaves the hand with, units per tick.</param>
    /// <param name="rounds">The rounds left in its magazine, or <see langword="null"/> for a full one.</param>
    /// <param name="droppedBy">The inventory of the player who dropped it, which cannot take it back until it steps out of reach.</param>
    /// <returns>The pickup.</returns>
    public GunPickup Spawn(
        Vector3d position, Matrix3f orientation, WeaponType weapon, Vector3d velocity = default, int? rounds = null, PlayerWeapons? droppedBy = null) =>
        Drop(position, orientation, weapon, velocity, rounds, droppedBy, thrown: false);

    /// <summary>Throws a gun a player lets go of, as I.G.I. 2's player throws its own: always flown as a body, whatever
    /// <see cref="Igi1GameplayCVars.RealisticDrops"/> says of the guns the dead let fall, so the throw's speed carries it.</summary>
    /// <param name="position">Where it leaves the hand, in world units.</param>
    /// <param name="orientation">How it is turned.</param>
    /// <param name="weapon">The weapon.</param>
    /// <param name="velocity">Its speed, units a tick.</param>
    /// <param name="rounds">The rounds left in its magazine, or <see langword="null"/> for a full one.</param>
    /// <param name="droppedBy">The thrower's inventory, which cannot take it back until it steps out of reach; none on a
    /// machine flying another's throw.</param>
    /// <returns>The pickup.</returns>
    public GunPickup Throw(Vector3d position, Matrix3f orientation, WeaponType weapon, Vector3d velocity, int? rounds, PlayerWeapons? droppedBy = null) =>
        Drop(position, orientation, weapon, velocity, rounds, droppedBy, thrown: true);

    private GunPickup Drop(
        Vector3d position, Matrix3f orientation, WeaponType weapon, Vector3d velocity, int? rounds, PlayerWeapons? droppedBy, bool thrown)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        bool hasAmmo = _ammunition.TryGetByCalibre(weapon.CalibreId, out AmmoType ammo);
        GunPickup pickup = new(null, position, orientation, weapon, hasAmmo ? ammo : null)
        {
            Rounds = rounds,
            HeldOffFrom = droppedBy,
            Launch = thrown ? (position, orientation, velocity) : null,
        };
        bool realistic = thrown || Igi1GameplayCVars.RealisticDrops.Value;
        pickup.StartFalling(realistic, velocity);
        if (realistic && ColliderFor(weapon) is { } collider)
        {
            pickup.UseCollider(collider);
        }

        pickup.Made = ++_made;
        _items.Add(pickup);
        Spawned?.Invoke(pickup);
        return pickup;
    }

    // Bodies are per drop. The immutable shape can be shared by every gun of the same model in this level.
    private DroppedGunCollider? ColliderFor(WeaponType weapon)
    {
        if (weapon.WeaponId == Igi1BombWeapon.Id)
        {
            return Igi1BombWeapon.Collider;
        }

        if (_models is null || _magic is null || string.IsNullOrWhiteSpace(weapon.GunModel))
        {
            return null;
        }

        if (!_colliders.TryGetValue(weapon.GunModel, out DroppedGunCollider? collider))
        {
            collider = Igi1GunModel.CreateCollider(_models, _magic, weapon.GunModel);
            _colliders.Add(weapon.GunModel, collider);
        }

        return collider;
    }

    /// <summary>Lays a dropped gun where another machine's lies, at rest: a co-op server's drop, as a client shows it.</summary>
    /// <param name="position">Where it lies.</param>
    /// <param name="orientation">How it lies.</param>
    /// <param name="weapon">The weapon.</param>
    /// <param name="rounds">The rounds left in its magazine, or <see langword="null"/> for a full one.</param>
    /// <returns>The pickup.</returns>
    public GunPickup SpawnResting(Vector3d position, Matrix3f orientation, WeaponType weapon, int? rounds = null)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        bool hasAmmo = _ammunition.TryGetByCalibre(weapon.CalibreId, out AmmoType ammo);
        GunPickup pickup = new(null, position, orientation, weapon, hasAmmo ? ammo : null) { Rounds = rounds };
        pickup.Made = ++_made;
        _items.Add(pickup);
        Spawned?.Invoke(pickup);
        return pickup;
    }

    /// <summary>
    /// What a save keeps of the guns lying in the level: each the level placed, in the order it placed them -- taken or not, and
    /// where it lies -- then each dropped since and not taken, by its weapon. Not retail: Project I.G.I. kept no save games.
    /// </summary>
    /// <param name="weaponAt">The weapon type at a place in the title's table, or <see langword="null"/> for none there.</param>
    /// <returns>The section.</returns>
    /// <remarks>
    /// A taken gun's task is deleted, so a placed gun is kept by its place among the placed rather than against its task. One
    /// still falling is read back lying where it had got to.
    /// </remarks>
    public Saves.ISaveSection SaveSection(Func<int, WeaponType?> weaponAt)
    {
        ArgumentNullException.ThrowIfNull(weaponAt);
        return new Saves.ExchangedSection("Igi1GunPickups", exchange =>
        {
            GunPickup[] placed = [.. _items.Where(static p => p.Task is not null)];
            int count = exchange.Int(placed.Length);
            for (int i = 0; i < count; i++)
            {
                GunPickup? pickup = i < placed.Length ? placed[i] : null;
                bool taken = exchange.Bool(pickup?.IsCollected ?? true);
                Vector3d position = exchange.Position(pickup?.Position ?? default);
                Matrix3f orientation = exchange.Frame(pickup?.Orientation ?? default);
                int? rounds = exchange.Int(pickup?.Rounds);
                if (exchange.IsReading && pickup is not null)
                {
                    pickup.Rest(position, orientation);
                    pickup.Rounds = rounds;
                    if (taken && !pickup.IsCollected)
                    {
                        Take(pickup);
                    }
                    else if (!taken)
                    {
                        // Taken since the save was made: it lies there again.
                        pickup.IsCollected = false;
                    }
                }
            }

            // The guns dropped since the level came up go before the save's own are made again, as I.G.I. 2's load deletes
            // every dropped gun first.
            if (exchange.IsReading)
            {
                for (int i = _items.Count - 1; i >= 0; i--)
                {
                    if (_items[i] is { Task: null } loose)
                    {
                        _items.RemoveAt(i);
                        Removed?.Invoke(loose);
                    }
                }
            }

            GunPickup[] dropped = [.. _items.Where(static p => p.Task is null && !p.IsCollected)];
            int drops = exchange.Int(dropped.Length);
            for (int i = 0; i < drops; i++)
            {
                GunPickup? pickup = i < dropped.Length ? dropped[i] : null;
                int weapon = exchange.Int(pickup?.Weapon.Index ?? -1);
                Vector3d position = exchange.Position(pickup?.Position ?? default);
                Matrix3f orientation = exchange.Frame(pickup?.Orientation ?? default);
                int? rounds = exchange.Int(pickup?.Rounds);
                if (exchange.IsReading && weaponAt(weapon) is { } type)
                {
                    SpawnResting(position, orientation, type, rounds);
                }
            }
        });
    }

    /// <summary>Lays a gun where another game's level laid one of its own: lying still, as a level's authored pickup lies.</summary>
    /// <param name="position">Where it lies, in world units.</param>
    /// <param name="orientation">How it lies.</param>
    /// <param name="weapon">The weapon.</param>
    /// <returns>The pickup.</returns>
    public GunPickup Lay(Vector3d position, Matrix3f orientation, WeaponType weapon)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        bool hasAmmo = _ammunition.TryGetByCalibre(weapon.CalibreId, out AmmoType ammo);
        GunPickup pickup = new(null, position, orientation, weapon, hasAmmo ? ammo : null);
        pickup.Made = ++_made;
        _items.Add(pickup);
        return pickup;
    }

    /// <summary>Raised as a human drops a gun (<see cref="Spawn"/>), once the pickup lies in the list.</summary>
    public event Action<GunPickup>? Spawned;

    /// <summary>Raised as a dropped gun leaves the level for good: a round, or a save game read, put the level back without it.</summary>
    public event Action<GunPickup>? Removed;

    // The guns there were as the match began; every other was dropped since.
    private readonly HashSet<GunPickup> _atStart = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<GunPickup> _authored = new(ReferenceEqualityComparer.Instance);
    private bool _levelCleared;

    /// <summary>
    /// Gets or sets a value indicating whether the guns the level itself lays about are all gone, for good: a versus match,
    /// where a gun is bought or taken off a player who dropped it. Guns dropped later still lie where they fall; every round
    /// put back keeps the level's own gone.
    /// </summary>
    public bool LevelCleared
    {
        get => _levelCleared;
        set
        {
            // Only as it first goes: what lies about by then is the level's own; a gun dropped after is a player's.
            bool clearing = value && !_levelCleared;
            _levelCleared = value;
            if (clearing)
            {
                foreach (GunPickup pickup in _items)
                {
                    _authored.Add(pickup);
                    pickup.IsCollected = true;
                }
            }
        }
    }

    /// <inheritdoc/>
    public void MarkLevelStart()
    {
        _atStart.Clear();
        foreach (GunPickup pickup in _items)
        {
            pickup.MarkLevelStart();
            _atStart.Add(pickup);
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The guns there were as the match began lie where they lay then, taken or not as they were; every gun dropped since is
    /// gone.
    /// </remarks>
    public void ResetToLevelStart(ObjectCollisionIndex? solids)
    {
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            GunPickup pickup = _items[i];
            if (!_atStart.Contains(pickup))
            {
                _items.RemoveAt(i);
                Removed?.Invoke(pickup);
            }
            else
            {
                pickup.ResetToLevelStart();
                if (_levelCleared && _authored.Contains(pickup))
                {
                    pickup.IsCollected = true;
                }
            }
        }

        _impacts.Clear();
    }

    /// <summary>Advances runtime gun drops; authored level pickups remain fixed in place.</summary>
    public void Tick(RagdollWorld world)
    {
        BeginRun();
        RunMadeBefore(world, long.MaxValue);
    }

    /// <summary>Opens a tick's run of the pickups: none has run, none has landed.</summary>
    public void BeginRun()
    {
        _impacts.Clear();
        _ran = 0;
    }

    /// <summary>
    /// Runs the pickups not yet run this tick that were made before a given one: a <c>GunPickup</c>'s own run
    /// (<c>0x46CEA0</c>), in the order the level's <c>Dynamic</c> task holds them.
    /// </summary>
    /// <param name="world">What a falling gun is stopped by.</param>
    /// <param name="made">The place (<see cref="MadeCount"/> plus one, as it stood) of the task these run ahead of.</param>
    public void RunMadeBefore(RagdollWorld world, long made)
    {
        ArgumentNullException.ThrowIfNull(world);
        while (_ran < _items.Count && _items[_ran].Made < made)
        {
            GunPickup pickup = _items[_ran++];
            if (pickup.IsCollected)
            {
                continue;
            }

            pickup.Tick(world);
            if (pickup.TryTakeImpact(out Vector3d at, out double speed))
            {
                GunPickupImpact impact = new(pickup, at, speed);
                _impacts.Add(impact);
                Landed?.Invoke(impact);
            }
        }
    }

    /// <summary>
    /// Gets or sets what is told of each landing as the gun makes it: <c>0x46CEA0</c> draws its clatter in the
    /// pickup's own tick, so whoever plays it draws there too.
    /// </summary>
    public Action<GunPickupImpact>? Landed { get; set; }

    /// <summary>Gets the landings dropped guns made on the last tick, for their sound.</summary>
    public IReadOnlyList<GunPickupImpact> Impacts => _impacts;

    private static void Collect(
        GameTask task,
        GunPickupRegistry registry,
        WeaponTypeRegistry weapons,
        AmmoTypeRegistry ammunition)
    {
        if (task is DeclaredTask declared
            && PlacementTaskTypes.KindOf(declared) == PlacementKind.GunPickup
            && declared.TryGet("Position", out Vector3d position)
            && declared.TryGetValue("ID", out object? raw)
            && raw is string id
            && weapons.TryGetByScriptId(id, out WeaponType weapon))
        {
            bool hasAmmo = ammunition.TryGetByCalibre(weapon.CalibreId, out AmmoType ammo);
            registry._items.Add(new GunPickup(
                declared,
                position,
                OrientationOf(declared),
                weapon,
                hasAmmo ? ammo : null));
        }

        foreach (GameTask child in task.Children)
        {
            Collect(child, registry, weapons, ammunition);
        }
    }

    private static Matrix3f OrientationOf(DeclaredTask task) =>
        task.TryGetValue("Orientation", out object? raw) && raw is Vector3f angles
            ? Matrix3f.FromEngineEulerAngles(angles.X, angles.Y, angles.Z)
            : Matrix3f.Identity;
}
