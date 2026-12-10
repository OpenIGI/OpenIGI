using System.Globalization;
using OpenIGI.Core.Graphics;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Presentation.Hud.Remastered;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi1.Hud;

/// <summary>
/// Project I.G.I.'s look for the remastered display: the phosphor green of its status screen on dark green glass, corners cut
/// square at forty-five degrees, hard brackets, amber only for what is passing, and a heavier CRT visor. Every part where the
/// original put it: the health at the lower left, the weapon at the lower right.
/// </summary>
public static class Igi1HudTheme
{
    private static readonly Bgra32 Phosphor = Bgra32.FromRgba(78, 255, 120, 255);

    /// <summary>How far over a soldier's feet his eye is marked, in world units: 2.15 m, a hand over a standing head.</summary>
    public const double OverHead = 8806.4;

    /// <summary>Gets the theme.</summary>
    public static HudTheme Theme { get; } = new(
        "Project I.G.I.",
        UiScale.AuthoredWidth,
        UiScale.AuthoredHeight,
        new HudPalette(
            Primary: Phosphor,
            Dim: Bgra32.FromRgba(26, 120, 52, 210),
            Highlight: Bgra32.FromRgba(205, 255, 214, 255),
            Accent: Bgra32.FromRgba(255, 182, 64, 255),
            Danger: Bgra32.FromRgba(255, 62, 48, 255),
            Glass: Bgra32.FromRgba(4, 30, 12, 70),
            Health: Health,
            Visibility: static _ => Phosphor,

            // The original had no other players to show. Its status screen's own: the pale phosphor for what anyone says, the
            // phosphor for this player's side, the alarm red for the other's.
            Plain: Bgra32.FromRgba(205, 255, 214, 255),
            Ally: Phosphor,
            Enemy: Bgra32.FromRgba(255, 62, 48, 255)),
        new HudMotifs(HudCorner.Cut, CornerSize: 8f, Hairline: 1f, BracketLength: 8f, Shimmer: false, DoubleRules: false),
        new HudFxSettings
        {
            Intensity = 1f,
            Curvature = 0.01f,
            FringePixels = 1.2f,
            ScanlineDensity = 480f,
            ScanlineStrength = 0.22f,
            Glow = 0.85f,
            DamageColour = (1f, 0.1f, 0.05f),
        },
        new Dictionary<HudElement, HudAnchor>
        {
            // StatusScreenLayout: the health bar about the lower left, the weapon readout right-aligned on the same baseline,
            // the action badge low in the middle.
            [HudElement.Vitals] = new(HudEdgeX.Left, 10f, HudEdgeY.Bottom, 10f),
            [HudElement.Weapon] = new(HudEdgeX.Right, 10f, HudEdgeY.Bottom, 10f),
            [HudElement.Actions] = new(HudEdgeX.Centre, 0f, HudEdgeY.Bottom, 72f),
            [HudElement.Progress] = new(HudEdgeX.Centre, 0f, HudEdgeY.Bottom, 92f),

            // A timed mission's clock at the top, and the status messages centred under it, as I.G.I. 2's are.
            [HudElement.Timer] = new(HudEdgeX.Centre, 0f, HudEdgeY.Top, 14f),
            [HudElement.Messages] = new(HudEdgeX.Centre, 0f, HudEdgeY.Top, 36f),
        });

    /// <summary>The health gauge's colour: phosphor green when whole, through amber, to red when spent.</summary>
    /// <param name="health">The health, nought to one.</param>
    /// <returns>The colour.</returns>
    public static Bgra32 Health(float health)
    {
        float h = Math.Clamp(health, 0f, 1f);
        return h > 0.5f ? Phosphor
            : h > 0.25f ? Bgra32.FromRgba(255, 182, 64, 255)
            : Bgra32.FromRgba(255, 62, 48, 255);
    }

    /// <summary>Reads Project I.G.I.'s player into the shared model.</summary>
    /// <param name="mission">The mission.</param>
    /// <param name="worldPrompt">Whether the world-anchored prompt shows what may be done, so the row does not.</param>
    /// <param name="iconFor">The status screen's picture for a weapon.</param>
    /// <param name="model">The model, refilled.</param>
    /// <param name="messages">Whether the mission's status messages are among what the display shows.</param>
    public static void Build(MissionWorld mission, bool worldPrompt, Func<WeaponType, string> iconFor, HudModel model, bool messages = false)
    {
        ArgumentNullException.ThrowIfNull(mission);
        Build(
            mission.Player,
            mission.PlayerLife.Health.RemainingFraction,
            mission.Soldiers,
            messages ? mission.Objectives?.DisplayedMessages : null,
            mission.Objectives?.Objectives,
            worldPrompt,
            iconFor,
            model);

        // The mission's clock, its own or against the clock's, at the top as the original's stands.
        if (mission.Player is not null && mission.HudTimerRemainingTicks is int remaining)
        {
            model.Show |= HudParts.Timer;
            model.TimerSeconds = (remaining + 29) / 30;
        }
    }

    /// <summary>Reads Project I.G.I.'s player into the shared model, wherever it stands.</summary>
    /// <param name="player">The player, or <see langword="null"/> while none stands.</param>
    /// <param name="health">Its health, nought to one.</param>
    /// <param name="soldiers">The game's soldiers about it, who see it and are seen; <see langword="null"/> for none.</param>
    /// <param name="messages">The mission's status messages the display shows, or <see langword="null"/> for none.</param>
    /// <param name="objectives">The mission's objectives, each not yet done shown where it lies; <see langword="null"/> for none.</param>
    /// <param name="worldPrompt">Whether the world-anchored prompt shows what may be done, so the row does not.</param>
    /// <param name="iconFor">The status screen's picture for a weapon.</param>
    /// <param name="model">The model, refilled.</param>
    public static void Build(
        OpenIGI.Game.Igi1.Player.PlayerCamera? player,
        float health,
        OpenIGI.Game.Igi1.Ai.SoldierSimulation? soldiers,
        IEnumerable<OpenIGI.Game.World.StatusMessageDisplay>? messages,
        IReadOnlyList<OpenIGI.Game.World.MissionObjective>? objectives,
        bool worldPrompt,
        Func<WeaponType, string> iconFor,
        HudModel model)
    {
        ArgumentNullException.ThrowIfNull(iconFor);
        ArgumentNullException.ThrowIfNull(model);
        model.Reset();
        HudParts said = messages is not null && model.AddMissionMessages(messages) ? HudParts.Messages : HudParts.None;
        if (player is null)
        {
            return;
        }

        model.Show = HudParts.Status | HudParts.Weapon | HudParts.Actions | HudParts.Progress | HudParts.Crosshair | said;
        model.Health = health;
        model.HeadingRadians = player.Yaw;
        model.PitchRadians = player.Pitch;

        // Who has the player in sight, by their bearing from where the camera faces -- forward is (sin yaw, cos yaw) -- and the
        // point over their heads the eye is drawn at.
        if (soldiers is not null)
        {
            float forwardX = MathF.Sin(player.Yaw), forwardY = MathF.Cos(player.Yaw);
            model.AlertStatus = soldiers.AlertStatus();
            foreach ((OpenIGI.Core.Numerics.Vector3d scope, float strength) in soldiers.ScopeGlints())
            {
                model.AddGlint(scope, strength);
            }

            foreach ((OpenIGI.Core.Numerics.Vector3d at, float awareness, OpenIGI.Game.Ai.PlayerAlertStatus tier) in soldiers.Threats())
            {
                double dx = at.X - player.Body.Position.X, dy = at.Y - player.Body.Position.Y;
                float ahead = (float)((dx * forwardX) + (dy * forwardY));
                float across = (float)((dx * forwardY) - (dy * forwardX));
                model.AddThreat(new HudThreat(MathF.Atan2(across, ahead), awareness, at + new OpenIGI.Core.Numerics.Vector3d(0.0, 0.0, OverHead), tier));
            }

            // Under the modern mind: how easily the guards make the player out where it stands, and where they last knew it.
            if (soldiers.PlayerVisibility is { } visibility)
            {
                model.Visibility = visibility.Of(player.Body.Position, player.IsCrouched, soldiers.TickCount);
            }

            if (soldiers.TryLastKnown(out OpenIGI.Core.Numerics.Vector3d known, out float seconds))
            {
                model.LastKnown = known;
                model.LastKnownSeconds = seconds;
            }
        }

        // What the crosshair shows: the weapon's own, its spread, an enemy under it, the rounds' hits and kills.
        model.Aim = OpenIGI.Game.Igi1.Player.Igi1Crosshair.Feedback(player, soldiers);

        if (player.Weapons is { InHand: { } held } carried)
        {
            WeaponType weapon = held.Weapon;
            bool counted = weapon.AmmoDisplay != AmmoDisplayType.None || weapon.Category == WeaponCategory.Medipack;
            bool loads = counted && weapon.Category != WeaponCategory.Medipack && held.Gun.RoundsInClip != GunTiming.UnloadedClipSentinel;
            HudWeaponState state = carried.State switch
            {
                HumanWeaponState.Reloading => HudWeaponState.Reloading,
                HumanWeaponState.ChangingWeapon => HudWeaponState.Switching,
                _ => loads && held.Gun.RoundsInClip == 0 ? HudWeaponState.Empty : HudWeaponState.Ready,
            };
            model.Weapon = new HudWeaponView(
                weapon.ScriptId,
                weapon.DisplayName,
                string.Empty,
                new HudIcon(iconFor(weapon)),
                loads ? held.Gun.RoundsInClip : null,
                loads ? weapon.RoundsPerClip : 0,
                counted ? held.Gun.Reserve(carried.Ammunition) : null,
                null,
                loads ? HudGauge.Clip : HudGauge.None,
                state);
        }

        BuildWheel(player, iconFor, model);

        if (!worldPrompt)
        {
            if (player.ActionSprite is { Length: > 0 } action)
            {
                model.AddAction(new HudActionView(new HudIcon(action), HudIcon.None, HudIcon.None, action));
            }

            model.Progress = player.InteractionProgress;
        }

        if (player.IsSniperScoped)
        {
            model.Show &= ~HudParts.Crosshair;
        }

        // Every objective not yet done, at each place it is still to be done.
        if (objectives is not null)
        {
            foreach (OpenIGI.Game.World.MissionObjective objective in objectives)
            {
                model.AddObjective(objective, player.Body.Position);
            }
        }
    }

    // The weapon wheel while it is open: each weapon it offers with its picture, its name and its rounds, loaded over carried.
    private static void BuildWheel(OpenIGI.Game.Igi1.Player.PlayerCamera player, Func<WeaponType, string> iconFor, HudModel model)
    {
        if (player.Wheel is not { Openness: > 0f } wheel || player.Weapons is not { } carried)
        {
            return;
        }

        model.Wheel.From(wheel);
        (IReadOnlyList<string> choices, _) = player.WheelChoices();
        foreach (string choice in choices)
        {
            CarriedWeapon? found = null;
            foreach (CarriedWeapon weapon in carried.Carried)
            {
                if (string.Equals(weapon.Weapon.WeaponId.ToString(CultureInfo.InvariantCulture), choice, StringComparison.Ordinal))
                {
                    found = weapon;
                    break;
                }
            }

            if (found is not { } one)
            {
                model.Wheel.Add(new HudWheelEntry(HudIcon.None, string.Empty, string.Empty));
                continue;
            }

            WeaponType type = one.Weapon;
            bool counted = type.AmmoDisplay != AmmoDisplayType.None || type.Category == WeaponCategory.Medipack;
            bool loads = counted && type.Category != WeaponCategory.Medipack && one.Gun.RoundsInClip != GunTiming.UnloadedClipSentinel;
            int reserve = one.Gun.Reserve(carried.Ammunition);
            string count = !counted ? string.Empty
                : loads ? string.Create(CultureInfo.InvariantCulture, $"{one.Gun.RoundsInClip}/{reserve}")
                : reserve.ToString(CultureInfo.InvariantCulture);
            model.Wheel.Add(new HudWheelEntry(new HudIcon(iconFor(type)), type.DisplayName, count));
        }
    }
}
