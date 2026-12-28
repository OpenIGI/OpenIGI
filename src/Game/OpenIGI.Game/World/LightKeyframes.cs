using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.World;

/// <summary>Opening light records shared by the world, terrain and view readers.</summary>
public static class LightKeyframes
{
    /// <summary>The authored global light record.</summary>
    public const string Global = "GlobalLightKeyframe";

    /// <summary>Finds the earliest key within the day directly under one light.</summary>
    /// <param name="light">The parent light.</param>
    /// <param name="type">Its keyframe type in the level schema.</param>
    /// <returns>The first key at the earliest valid time, or null if the light has no such key.</returns>
    public static GameTask? FirstInDay(GameTask light, string type)
    {
        ArgumentNullException.ThrowIfNull(light);
        return Earliest(light.ChildrenOfType(type), withinDay: true).Key;
    }

    /// <summary>Reads the opening global key used by the static terrain and fog, including negative time offsets.</summary>
    /// <param name="root">The subtree containing the records.</param>
    /// <param name="includeSelf">Whether the root can itself be the key.</param>
    /// <returns>The first record with the lowest time and its time, or a null key if none has a time.</returns>
    public static (GameTask? Key, float Time) OpeningGlobal(GameTask root, bool includeSelf)
    {
        ArgumentNullException.ThrowIfNull(root);
        return Earliest(root.DescendantsOfType(Global, includeSelf), withinDay: false);
    }

    private static (GameTask? Key, float Time) Earliest(IEnumerable<GameTask> keys, bool withinDay)
    {
        GameTask? first = null;
        float earliest = float.MaxValue;
        foreach (GameTask key in keys)
        {
            if (key.TryGetScriptValue("Time", out float time)
                && time < earliest
                && (!withinDay || time is >= 0f and <= DirectionalLightSettings.LatestHour))
            {
                first = key;
                earliest = time;
            }
        }

        return (first, earliest);
    }
}
