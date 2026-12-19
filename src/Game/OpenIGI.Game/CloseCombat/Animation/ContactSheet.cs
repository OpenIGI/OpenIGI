using System.Text.Json;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat.Animation;

/// <summary>Which body of a move a contact pose is for.</summary>
public enum ContactActor
{
    /// <summary>The one making the move.</summary>
    Attacker,

    /// <summary>The one it is made on.</summary>
    Victim,
}

/// <summary>A move's landmarks at a few moments, the poses in between blended: what both bodies' poses are solved against.</summary>
/// <remarks>
/// The keys are sparse, a handful a phase, each the two bodies' landmarks in the attacker's frame, in metres, for a body whose
/// hips stand <see cref="StandingPelvisMetres"/> up. Everything between keys is blended here and solved for each skeleton by
/// <see cref="ContactPoseSolver"/>.
/// </remarks>
public sealed class ContactSheet
{
    /// <summary>How high the hips of the body the keys were measured on stand, in metres.</summary>
    public const float StandingPelvisMetres = 0.963f;

    private const string ResourceName = "OpenIGI.Game.CloseCombat.contacts.json";

    private static readonly Lazy<Dictionary<string, ContactSheet>> Library = new(Load);

    private readonly (float Time, ContactPose Attacker, ContactPose? Victim)[] _keys;

    private ContactSheet(string name, (float, ContactPose, ContactPose?)[] keys)
    {
        Name = name;
        _keys = keys;
    }

    /// <summary>Gets the sheet's name.</summary>
    public string Name { get; }

    /// <summary>Gets whether the sheet has the victim's landmarks as well as the attacker's.</summary>
    public bool HasVictim => _keys.Length > 0 && _keys[0].Victim is not null;

    /// <summary>Gets a sheet by name.</summary>
    /// <param name="name">The name, such as <c>choke_loop</c>.</param>
    /// <returns>The sheet.</returns>
    /// <exception cref="KeyNotFoundException">No sheet has that name.</exception>
    public static ContactSheet Named(string name) => Library.Value[name];

    /// <summary>Gets whether a sheet of a name exists.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Whether it does.</returns>
    public static bool Has(string name) => Library.Value.ContainsKey(name);

    /// <summary>Gets a body's landmarks at a moment, blended between the keys either side of it.</summary>
    /// <param name="actor">Which body.</param>
    /// <param name="time">How far through the sheet, 0 to 1.</param>
    /// <returns>The landmarks; the attacker's where the sheet has no victim.</returns>
    public ContactPose Pose(ContactActor actor, float time)
    {
        float t = Math.Clamp(time, 0f, 1f);
        int next = 1;
        while (next < _keys.Length - 1 && _keys[next].Time < t)
        {
            next++;
        }

        var (fromTime, fromAttacker, fromVictim) = _keys[next - 1];
        var (toTime, toAttacker, toVictim) = _keys[Math.Min(next, _keys.Length - 1)];
        float span = toTime - fromTime;
        float amount = span > 0f ? Math.Clamp((t - fromTime) / span, 0f, 1f) : 0f;
        amount = amount * amount * (3f - (2f * amount));
        return actor == ContactActor.Victim && fromVictim is { } a && toVictim is { } b
            ? ContactPose.Lerp(a, b, amount)
            : ContactPose.Lerp(fromAttacker, toAttacker, amount);
    }

    private static Dictionary<string, ContactSheet> Load()
    {
        using Stream stream = typeof(ContactSheet).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        using JsonDocument document = JsonDocument.Parse(stream);
        Dictionary<string, ContactSheet> sheets = [];
        foreach (JsonProperty sheet in document.RootElement.EnumerateObject())
        {
            List<(float, ContactPose, ContactPose?)> keys = [];
            foreach (JsonElement key in sheet.Value.GetProperty("keys").EnumerateArray())
            {
                ContactPose? victim = key.TryGetProperty("victim", out JsonElement v) ? Read(v) : null;
                keys.Add((key.GetProperty("t").GetSingle(), Read(key.GetProperty("attacker")), victim));
            }

            sheets[sheet.Name] = new ContactSheet(sheet.Name, [.. keys]);
        }

        return sheets;
    }

    private static ContactPose Read(JsonElement body) => new(
        Point(body, "pelvis"), Point(body, "chest"), Point(body, "neck"), Point(body, "head"),
        Point(body, "leftShoulder"), Point(body, "rightShoulder"),
        Point(body, "leftHand"), Point(body, "rightHand"),
        Point(body, "leftHip"), Point(body, "rightHip"),
        Point(body, "leftFoot"), Point(body, "rightFoot"));

    private static Vector3f Point(JsonElement body, string name)
    {
        JsonElement p = body.GetProperty(name);
        return new Vector3f(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle());
    }
}
