using OpenIGI.Game.Player;
using OpenIGI.Game.Modifiers;

namespace OpenIGI.Game.Igi1.World;

/// <content>The mission modifiers' rules read each tick: zero tolerance's failures. <b>Not retail.</b></content>
public sealed partial class Igi1MissionTick
{
    /// <summary>What the failed page says when an alarm failed the mission under zero tolerance.</summary>
    public const string AlarmFailure = "An alarm was raised.";

    /// <summary>What the failed page says when being seen failed the mission under zero tolerance.</summary>
    public const string SpottedFailure = "You were spotted.";

    /// <summary>What the failed page says when the clock failed the mission.</summary>
    public const string TimeFailure = "You ran out of time.";

    // Second wind: how long the player must go unhurt before healing, and how often a share comes back after that.
    private const int RegenerationQuietTicks = 150;
    private const int RegenerationPeriodTicks = 60;

    // Second wind's count of ticks unhurt, and the damage it last saw, to tell a fresh hit from healing.
    private int _unhurtTicks;
    private float _lastDamage;

    // At the tick's end, once the soldiers have looked and the alarms have rung: what the run's rules fail the mission on, and
    // what they give back. A co-op client's verdicts are its server's, which latches them there and sends them on.
    private void ApplyModifierRules()
    {
        MissionModifiers rules = MissionModifiers.Current;
        Regenerate(rules);
        if (mission.Objectives is not { Mirrored: false, IsFailed: false, IsComplete: false } objectives)
        {
            return;
        }

        if (rules.FailOn != FailRule.Off)
        {
            if (mission.Soldiers?.AnyAlarmOn == true)
            {
                objectives.FailByModifier(AlarmFailure);
                return;
            }

            if (rules.FailOn == FailRule.Spotted && (mission.PlayerTask?.TimesSpotted ?? 0) > 0)
            {
                objectives.FailByModifier(SpottedFailure);
                return;
            }
        }

        if (mission.TimeLimitTicks is int limit && (mission.Soldiers?.TicksRun ?? 0) > limit)
        {
            objectives.FailByModifier(TimeFailure);
        }
    }

    // Second wind: once the player has gone five seconds without a fresh hit, a share of the maximum comes back every two.
    private void Regenerate(MissionModifiers rules)
    {
        if (rules.RegenerationShare <= 0f || mission.PlayerLife is not { IsDead: false } life)
        {
            return;
        }

        HumanHealth health = life.Health;
        if (health.Damage > _lastDamage)
        {
            _unhurtTicks = 0;
        }
        else
        {
            _unhurtTicks++;
        }

        if (_unhurtTicks >= RegenerationQuietTicks && (_unhurtTicks - RegenerationQuietTicks) % RegenerationPeriodTicks == 0 && !health.IsDead)
        {
            health.HealFraction(rules.RegenerationShare);
        }

        _lastDamage = health.Damage;
    }
}
