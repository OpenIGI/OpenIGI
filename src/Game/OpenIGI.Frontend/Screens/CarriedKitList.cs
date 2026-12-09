using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Hardcore;
using OpenIGI.Game.Weapons;
using OpenIGI.UI;
using OpenIGI.UI.Kit.Widgets;
using OpenIGI.UI.Layout;
using OpenIGI.UI.Widgets;

namespace OpenIGI.Frontend.Screens;

/// <summary>
/// What a hardcore run carries into its next mission: the health left as a bar; each gun as the kill feed draws it, with the
/// rounds in its clip and the spare rounds it fires; the gear -- grenades, mines and medipacks counted, the knife and the
/// binoculars -- as a strip of pictures; and any rounds no gun carried fires. The run's briefing shows it before a mission,
/// and its page between missions after one.
/// </summary>
internal static class CarriedKitList
{
    /// <summary>Builds the panel.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="heading">What the panel says the kit is, as <c>Carrying in</c>.</param>
    /// <param name="kit">The kit; <see langword="null"/> for a run's first mission, which starts on the level's own.</param>
    /// <param name="catalogue">The running game's weapons and ammunition; null where none are loaded.</param>
    /// <returns>The panel.</returns>
    public static GlassPanel Build(UiTheme theme, string heading, CarriedKit? kit, IKitCatalogue? catalogue)
    {
        ArgumentNullException.ThrowIfNull(theme);
        bool compact = ShellSizes.IsCompact(theme);
        var rows = new StackPanel { Orientation = Orientation.Vertical, Spacing = compact ? 10f : 12f, Margin = new Thickness(compact ? 14f : 24f) };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10f };
        head.AddChild(new KitGlyph(theme, "mod-loadout", compact ? 18f : 20f) { IsLit = static () => true, VerticalAlignment = VerticalAlignment.Center });
        head.AddChild(new Eyebrow(theme, heading) { TextSize = 12f, VerticalAlignment = VerticalAlignment.Center });
        rows.AddChild(head);

        if (kit is null)
        {
            rows.AddChild(new Label(theme.Body, "The first mission's own kit, at full health. From then on, what you finish a mission with is all you start the next one with.", compact ? 13f : 15f, theme.TextSecondary) { Wrap = true });
        }
        else
        {
            rows.AddChild(Health(theme, kit.HealthFraction, compact));
            Sorted sorted = Sort(kit, catalogue);
            AddGuns(rows, theme, sorted.Guns, compact);
            AddGear(rows, theme, sorted.Gear, compact);
            AddLeftover(rows, theme, sorted.Leftover, compact);
        }

        var panel = new GlassPanel(theme) { Tint = Bgra32.FromRgba(12, 14, 15, 225), Border = UiPalette.White(0.12f) };
        panel.AddChild(rows);
        return panel;
    }

    // A gun carried: what it is, the rounds in its clip, the spare rounds of its calibre, and whether it is in hand.
    private sealed record Gun(KitWeapon Weapon, int Clip, int Spare, bool InHand);

    // A piece of gear carried: what it is, and how many where it is counted (0 for a tool).
    private sealed record Gear(KitWeapon Weapon, int Count, bool InHand);

    // The kit sorted into the panel's parts.
    private sealed record Sorted(IReadOnlyList<Gun> Guns, IReadOnlyList<Gear> Gear, IReadOnlyList<(string Name, int Count)> Leftover);

    // The kit sorted: guns with the spare rounds they fire, gear counted with its own rounds, and the rounds left over.
    private static Sorted Sort(CarriedKit kit, IKitCatalogue? catalogue)
    {
        List<(CarriedAmmo Ammo, KitAmmo Kind)> pool = [.. kit.Ammunition.Select(a => (a, catalogue?.Ammo(a.Ammo) ?? new KitAmmo(string.Create(CultureInfo.InvariantCulture, $"Ammunition {a.Ammo}"), 0)))];
        var used = new HashSet<int>();
        int SpareOf(int calibre)
        {
            int spare = 0;
            foreach ((CarriedAmmo ammo, KitAmmo kind) in pool)
            {
                if (calibre > 0 && kind.Calibre == calibre)
                {
                    spare += ammo.Count;
                    used.Add(ammo.Ammo);
                }
            }

            return spare;
        }

        List<Gun> guns = [];
        List<Gear> gear = [];
        foreach (CarriedGun carried in kit.Guns)
        {
            KitWeapon weapon = catalogue?.Weapon(carried.Weapon)
                ?? new KitWeapon(string.Create(CultureInfo.InvariantCulture, $"Weapon {carried.Weapon}"), WeaponCategory.Gun, 0, null);
            bool inHand = carried.Weapon == kit.InHand;
            switch (weapon.Category)
            {
                case WeaponCategory.Gun or WeaponCategory.Pistol or WeaponCategory.Shotgun:
                    guns.Add(new Gun(weapon, carried.Rounds, SpareOf(weapon.Calibre), inHand));
                    break;
                case WeaponCategory.Grenade or WeaponCategory.Medipack or WeaponCategory.ProximityMine:
                    gear.Add(new Gear(weapon, carried.Rounds + SpareOf(weapon.Calibre), inHand));
                    break;
                default:
                    gear.Add(new Gear(weapon, 0, inHand));
                    break;
            }
        }

        // Rounds of one calibre may lie in more than one ammunition; they are one line.
        List<(string Name, int Count)> leftover = [.. pool
            .Where(p => !used.Contains(p.Ammo.Ammo) && p.Ammo.Count > 0)
            .GroupBy(static p => p.Kind.Name, StringComparer.Ordinal)
            .Select(static g => (g.Key, g.Sum(static p => p.Ammo.Count)))];
        return new Sorted(guns, gear, leftover);
    }

    // The guns: a heading over the clip and spare column, then a line each.
    private static void AddGuns(StackPanel rows, UiTheme theme, IReadOnlyList<Gun> guns, bool compact)
    {
        var heading = new Grid { Margin = new Thickness(0f, compact ? 4f : 8f, 0f, 0f) };
        heading.RowDefinitions.Add(GridLength.Auto);
        heading.ColumnDefinitions.Add(GridLength.Star);
        heading.ColumnDefinitions.Add(GridLength.Auto);
        heading.Add(new Eyebrow(theme, string.Create(CultureInfo.InvariantCulture, $"Weapons · {guns.Count}")) { TextSize = 11f }, 0, 0);
        if (guns.Count > 0)
        {
            heading.Add(new Eyebrow(theme, "Clip / spare") { TextSize = 11f }, 0, 1);
        }

        rows.AddChild(heading);
        if (guns.Count == 0)
        {
            rows.AddChild(new Label(theme.Body, "No gun: what the mission's guards carry is all there is.", compact ? 13f : 15f, theme.Danger) { Wrap = true });
        }

        foreach (Gun gun in guns)
        {
            rows.AddChild(GunLine(theme, gun, compact));
        }
    }

    // One gun: its silhouette, its name (in hand marked), and the rounds in its clip over the spare ones.
    private static Grid GunLine(UiTheme theme, Gun gun, bool compact)
    {
        var row = new Grid { ColumnSpacing = compact ? 12f : 18f };
        row.RowDefinitions.Add(GridLength.Auto);
        row.ColumnDefinitions.Add(GridLength.Auto);
        row.ColumnDefinitions.Add(GridLength.Star);
        row.ColumnDefinitions.Add(GridLength.Auto);
        row.Add(new PictureGlyph(theme, gun.Weapon.Picture, "mod-guard-weapons", compact ? 84f : 112f, compact ? 26f : 32f)
        {
            Ink = gun.InHand ? theme.Accent : theme.TextSecondary,
            AlignX = 0f,
            VerticalAlignment = VerticalAlignment.Center,
        }, 0, 0);

        var name = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2f, VerticalAlignment = VerticalAlignment.Center };
        name.AddChild(new Label(gun.InHand ? theme.BodyStrong : theme.Body, gun.Weapon.Name, compact ? 14f : 16f, gun.InHand ? theme.TextBright : theme.TextSecondary));
        if (gun.InHand)
        {
            name.AddChild(new Eyebrow(theme, "In hand") { TextSize = 10f, Color = theme.Accent });
        }

        row.Add(name, 0, 1);

        var rounds = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4f, VerticalAlignment = VerticalAlignment.Center };
        rounds.AddChild(new Label(theme.MonoFigures, gun.Clip.ToString(CultureInfo.InvariantCulture), compact ? 16f : 20f, gun.InHand ? theme.TextBright : theme.TextSecondary) { VerticalAlignment = VerticalAlignment.Bottom });
        rounds.AddChild(new Label(theme.MonoFigures, "/ " + gun.Spare.ToString("N0", CultureInfo.InvariantCulture), compact ? 12f : 14f, gun.Spare > 0 ? theme.TextMuted : theme.Danger)
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0f, 0f, 0f, 2f),
        });
        row.Add(rounds, 0, 2);
        return row;
    }

    // The gear: a strip of pictures, each named under it, the counted ones with how many.
    private static void AddGear(StackPanel rows, UiTheme theme, IReadOnlyList<Gear> gear, bool compact)
    {
        if (gear.Count == 0)
        {
            return;
        }

        rows.AddChild(new Eyebrow(theme, "Gear") { TextSize = 11f, Margin = new Thickness(0f, compact ? 4f : 8f, 0f, 0f) });
        int columns = compact ? 3 : 4;
        var strip = new Grid { ColumnSpacing = compact ? 8f : 10f, RowSpacing = compact ? 8f : 10f };
        for (int c = 0; c < columns; c++)
        {
            strip.ColumnDefinitions.Add(GridLength.Star);
        }

        for (int r = 0; r < (gear.Count + columns - 1) / columns; r++)
        {
            strip.RowDefinitions.Add(GridLength.Auto);
        }

        for (int i = 0; i < gear.Count; i++)
        {
            strip.Add(GearTile(theme, gear[i], compact), i / columns, i % columns);
        }

        rows.AddChild(strip);
    }

    // One piece of gear: its silhouette over its name, and how many where it is counted.
    private static Panel GearTile(UiTheme theme, Gear gear, bool compact)
    {
        var tile = new StackPanel { Orientation = Orientation.Vertical, Spacing = 6f, Margin = new Thickness(compact ? 8f : 10f) };
        tile.AddChild(new PictureGlyph(theme, gear.Weapon.Picture, "mod-loadout", compact ? 60f : 76f, compact ? 22f : 26f)
        {
            Ink = gear.InHand ? theme.Accent : theme.TextSecondary,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        string caption = gear.Count > 0 ? string.Create(CultureInfo.InvariantCulture, $"{gear.Weapon.Name} ×{gear.Count}") : gear.Weapon.Name;
        tile.AddChild(new Label(theme.Body, caption, compact ? 11f : 12f, gear.InHand ? theme.TextBright : theme.TextMuted) { HorizontalAlignment = HorizontalAlignment.Center });
        // A plain fill, not glass: a glass panel blurs what lies behind it, and inside the kit's own glass that reads as fog.
        var panel = new Panel { Background = gear.InHand ? UiPalette.Fade(theme.Accent, 0.14f) : UiPalette.White(0.04f) };
        panel.AddChild(tile);
        return panel;
    }

    // The rounds no gun carried fires: picked up for a gun not yet found, or left by one dropped.
    private static void AddLeftover(StackPanel rows, UiTheme theme, IReadOnlyList<(string Name, int Count)> leftover, bool compact)
    {
        if (leftover.Count == 0)
        {
            return;
        }

        rows.AddChild(new Eyebrow(theme, "Rounds for no gun you carry") { TextSize = 11f, Margin = new Thickness(0f, compact ? 4f : 8f, 0f, 0f) });
        foreach ((string name, int count) in leftover)
        {
            var row = new Grid { ColumnSpacing = 14f };
            row.RowDefinitions.Add(GridLength.Auto);
            row.ColumnDefinitions.Add(GridLength.Star);
            row.ColumnDefinitions.Add(GridLength.Auto);
            row.Add(new Label(theme.Body, name, compact ? 13f : 14f, theme.TextMuted), 0, 0);
            row.Add(new Label(theme.MonoFigures, count.ToString("N0", CultureInfo.InvariantCulture), compact ? 12f : 13f, theme.TextMuted), 0, 1);
            rows.AddChild(row);
        }
    }

    // The health left: a bar in the danger's red once it runs low, and the share as a number beside it.
    private static Grid Health(UiTheme theme, float fraction, bool compact)
    {
        Bgra32 ink = fraction <= 0.33f ? theme.Danger : fraction <= 0.66f ? theme.Accent : theme.Success;
        var line = new Grid { ColumnSpacing = 14f };
        line.RowDefinitions.Add(GridLength.Auto);
        line.RowDefinitions.Add(GridLength.Auto);
        line.ColumnDefinitions.Add(GridLength.Star);
        line.ColumnDefinitions.Add(GridLength.Auto);
        line.Add(new Eyebrow(theme, "Health") { TextSize = 11f }, 0, 0);
        line.Add(new ProgressBar(theme) { Value = fraction, Thickness = 6f, Fill = ink, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0f, 6f, 0f, 0f) }, 1, 0);
        line.Add(new Label(theme.MonoFigures, string.Create(CultureInfo.InvariantCulture, $"{fraction * 100f:0}%"), compact ? 20f : 24f, ink) { VerticalAlignment = VerticalAlignment.Center }, 1, 1);
        return line;
    }
}
