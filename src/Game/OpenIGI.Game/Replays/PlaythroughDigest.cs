using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Scripting.Runtime;

namespace OpenIGI.Game.Replays;

/// <summary>Hashes a completed tick in the file format's fixed order, including all exported script values.</summary>
public static class PlaythroughDigest
{
    /// <summary>Calculates a checkpoint shared by the client, the server and the replay verifier.</summary>
    public static ulong Of(int tick, ScriptVarRegistry variables, IHostedMission gameplay, ITitlePlayer? player)
    {
        ArgumentNullException.ThrowIfNull(variables);
        SimulationHash hash = default;
        hash.Add(tick);
        FoldScriptVariables(variables, ref hash);
        if (gameplay is ISimulationDigest mission)
        {
            mission.Fold(ref hash);
        }
        if (player is ISimulationDigest actor && !ReferenceEquals(player, gameplay))
        {
            actor.Fold(ref hash);
        }
        return hash.Value;
    }

    private static void FoldScriptVariables(ScriptVarRegistry variables, ref SimulationHash hash)
    {
        ReadOnlySpan<string> names = variables.OrderedBoundNames;
        hash.Add(names.Length);
        foreach (string name in names)
        {
            if (!variables.TryRead(name, out QvmValue value))
            {
                hash.Add(-1);
                continue;
            }

            hash.Add((int)value.Kind);
            switch (value.Kind)
            {
                case QvmValueKind.Float:
                    hash.Add(value.Number);
                    break;
                case QvmValueKind.String:
                    hash.Add(value.Text);
                    break;
                default:
                    hash.Add(value.Integer);
                    break;
            }
        }
    }
}
