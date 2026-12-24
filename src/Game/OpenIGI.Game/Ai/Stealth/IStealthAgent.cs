using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// One guard as the modern mind drives him: what it reads of him and what it may have him do. A title implements it over its
/// own soldier, so the mind (<see cref="GuardMind"/>) is the same in every game. <b>Not retail.</b>
/// </summary>
/// <remarks>Every order is one the game's own guard can already be given -- a walk to a place, a look, a fight -- so his body, his
/// animations and his gun go on as the game runs them.</remarks>
public interface IStealthAgent
{
    /// <summary>Gets his runtime id.</summary>
    int Id { get; }

    /// <summary>Gets where his feet are, in world units.</summary>
    Vector3d Feet { get; }

    /// <summary>Gets which way his eyes look, level: a unit vector in world space.</summary>
    Vector3d Forward { get; }

    /// <summary>
    /// Gets which way he faces before his head is turned from it (<see cref="GuardMind.HeadTurn"/>), level: a unit vector in world
    /// space. <see cref="Forward"/> for a guard whose eyes are never turned apart from him.
    /// </summary>
    Vector3d Facing => Forward;

    /// <summary>Gets whether he is alive: neither dead nor out cold.</summary>
    bool Alive { get; }

    /// <summary>Gets the graph he walks, as a search runs over it; <see langword="null"/> for a guard without one.</summary>
    SearchGraph? SearchGraph { get; }

    /// <summary>Gets whether a line between two points is clear of the level, for him to see along.</summary>
    /// <param name="eye">One end, in world units.</param>
    /// <param name="target">The other.</param>
    /// <returns>Whether it is clear.</returns>
    bool CanSee(Vector3d eye, Vector3d target);

    /// <summary>Gets a value indicating whether the mind may take him from his script for something short of a fight: false while he
    /// plays a part of the level's own -- an animation, a switch to press -- or mans a gun.</summary>
    bool CanBeTakenOver { get; }

    /// <summary>Gets a value indicating whether his fight is installed and running.</summary>
    bool Fighting { get; }

    /// <summary>Gets a value indicating whether he has reached the place <see cref="MoveTo"/> last sent him to.</summary>
    bool Arrived { get; }

    /// <summary>Ends whatever his script had him doing, for the mind to give him its own orders.</summary>
    void TakeOver();

    /// <summary>Ends whatever the mind had him doing and gives him back to his script, which takes up his patrol where he left it.</summary>
    void HandBack();

    /// <summary>Sends him walking, or running, to a place.</summary>
    /// <param name="point">The place, in world units.</param>
    /// <param name="run">Whether he runs.</param>
    void MoveTo(Vector3d point, bool run);

    /// <summary>Stops him where he is, short of wherever he was sent.</summary>
    void Halt()
    {
    }

    /// <summary>Has him down on one knee this tick: asked every tick, he stays down, and gets up once he is asked no more.</summary>
    void Kneel()
    {
    }

    /// <summary>Gets a value indicating whether he is down on a knee he was asked onto (<see cref="Kneel"/>), or on his way down or up.</summary>
    bool Kneeling => false;

    /// <summary>
    /// Gets whether he stands at ease: on his feet where he is, his body in its plain stance, playing nothing his level or his
    /// fight asked of it. Only then does a quiet post have him fidget.
    /// </summary>
    bool StandsAtEase => false;

    /// <summary>Has him turn to a point and look at it.</summary>
    /// <param name="point">The point, in world units.</param>
    /// <param name="seconds">How long he keeps looking once he faces it.</param>
    void LookAt(Vector3d point, float seconds);

    /// <summary>Has him fight a human.</summary>
    /// <param name="humanId">The human: a runtime id, or the player's.</param>
    void Engage(int humanId);

    /// <summary>Gets the base he belongs to: the guards who share an alarm and check in with each other. Every guard's is nought without one.</summary>
    int Base => 0;

    /// <summary>
    /// Gets how light it is where he stands at this hour, as <see cref="TargetVisibility"/> measures it: by day never less than
    /// full light, by night the dark or what a lamp makes of it. Neutral where nothing says.
    /// </summary>
    float LightHere => TargetVisibility.NeutralLight;

    /// <summary>Gets a value indicating whether he is out cold rather than dead, while not <see cref="Alive"/>.</summary>
    bool Unconscious => false;

    /// <summary>Gets a value indicating whether he has an alarm of his own to set off.</summary>
    bool CanRaiseAlarm => false;

    /// <summary>Gets a value indicating whether his base's alarm is sounding.</summary>
    bool AlarmSounding => false;

    /// <summary>Gets how far he is from the alarm he would set off, in world units; <see cref="double.MaxValue"/> without one.</summary>
    double AlarmDistance => double.MaxValue;

    /// <summary>Gets a value indicating whether he is still on his way to set the alarm off.</summary>
    bool RaisingAlarm => false;

    /// <summary>Sends him to set his alarm off.</summary>
    /// <param name="run">Whether he runs.</param>
    /// <returns>Whether he is on his way.</returns>
    bool RaiseAlarm(bool run) => false;

    /// <summary>Gets how much of his health is left, nought to one.</summary>
    float Health => 1f;

    /// <summary>Gets a value indicating whether he is walking a way <see cref="FollowPath"/> gave him, not yet at its end.</summary>
    bool Moving => false;

    /// <summary>Sends him along a chain of linked nodes of his graph, in a fight: the way the squad chose, not the shortest.</summary>
    /// <param name="nodeIds">The nodes' ids, each linked to the next.</param>
    /// <returns>Whether he is on his way.</returns>
    bool FollowPath(ReadOnlySpan<int> nodeIds) => false;

    /// <summary>Stops a squad route while keeping the current combat action and aim.</summary>
    void StopPath()
    {
    }

    /// <summary>Gets whether the weapon allows a voluntary move, after the opening burst and between subsequent bursts.</summary>
    bool BetweenBursts => true;

    /// <summary>Gets whether a friendly in the line of fire is holding up the shot.</summary>
    bool FireBlocked => false;

    /// <summary>Gets a value indicating whether he has a grenade to throw.</summary>
    bool CanThrowGrenade => false;

    /// <summary>Has him throw a grenade at the enemy he fights.</summary>
    /// <returns>Whether he throws.</returns>
    bool ThrowGrenade() => false;

    /// <summary>Draws from his own stream of chance, which replays as the game's does.</summary>
    /// <param name="bound">One past the largest value wanted.</param>
    /// <returns>A value from nought to one less than <paramref name="bound"/>.</returns>
    int NextRandom(int bound);

    /// <summary>Gets how many bursts running he has fired at his enemy with every chance to hit, and hit nothing.</summary>
    int CleanMisses => 0;

    /// <summary>Forgets those bursts: he has done something about them.</summary>
    void ForgetMisses()
    {
    }

    /// <summary>Has him fire wild for a while at whom he fights: at once, his rounds going wide.</summary>
    /// <param name="ticks">How long, in ticks.</param>
    void Spray(int ticks)
    {
    }

    /// <summary>Gets a value indicating whether he is letting fly so (<see cref="Spray"/>), or about to.</summary>
    bool Spraying => false;

    /// <summary>
    /// Gets where a human is, in world units, seen or not; <see langword="null"/> where that cannot be told. No guard is ever
    /// sent there by it: it keeps a search after a fight from standing a searcher right on top of whom he hunts.
    /// </summary>
    /// <param name="humanId">The human.</param>
    /// <returns>Where he is.</returns>
    Vector3d? WhereIs(int humanId) => null;

    /// <summary>Has him call something out, in whatever voice the game gives him for it: none, and he says nothing.</summary>
    /// <param name="bark">The call.</param>
    void Say(Bark bark)
    {
    }
}
