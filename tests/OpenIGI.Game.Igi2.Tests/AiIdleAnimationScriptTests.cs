using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Ai.Runtime;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Runs the same animation calls through both script hosts and compares their random streams.</summary>
public sealed class AiIdleAnimationScriptTests
{
    [Fact]
    public void Empty_tables_answer_minus_one_without_a_draw() => AssertChoices(123, [], -1, -1);

    [Fact]
    public void Tiny_weights_take_the_whole_draw_modulo_the_table_size() =>
        AssertChoices(65537, [0.002f, 0.002f, 0.002f], 12, 12);

    [Fact]
    public void Weighted_picks_use_only_the_low_word_and_stop_at_exact_zero() =>
        AssertChoices(65536 + 16384, [1f, 3f], 10, 10);

    [Fact]
    public void A_zero_draw_can_take_an_entry_even_when_its_weight_is_zero() =>
        AssertChoices(65536, [0f, 1f], 10, 10);

    [Fact]
    public void Both_scripts_stop_adding_entries_at_five() =>
        AssertChoices(65535, [1f, 1f, 1f, 1f, 1f, 1000f], 14, 14);

    [Fact]
    public void The_sequel_rounds_the_sum_before_the_weighted_pick()
    {
        // The extra bit survives in a double. At single precision the sum rounds down to exactly two.
        AssertChoices(32768, [1f, MathF.BitIncrement(1f)], 11, 10);
    }

    private static void AssertChoices(uint draw, float[] weights, int first, int second)
    {
        List<QvmExpression> statements = [];
        for (int i = 0; i < weights.Length; i++)
        {
            statements.Add(QvmExpression.Call("AIFunction_AddAnimationEntry", QvmExpression.Int(10 + i), QvmExpression.Real(weights[i])));
        }

        statements.Add(QvmExpression.Call("RecordChoice", QvmExpression.Call("AIFunction_GetAnimationToPlay")));
        QvmProgram script = QvmProgram.Read(QvmExpression.BuildProgram(statements));
        IgiRandom expected = new(0, draw, 0);
        if (weights.Length > 0)
        {
            Assert.Equal(draw, expected.NextRaw());
        }

        List<int> chosen = [];
        NativeRegistry firstNatives = new();
        firstNatives.RegisterFunction("RecordChoice", Record);
        IgiRandom firstRandom = new(0, draw, 0);
        Igi1HumanAi guard = new(null, default, 0f, phase: 0, seed: 1, random: firstRandom);
        new AiScriptHost(firstNatives, random: firstRandom).Run(script, guard, AiEvent.Create, slot: 0);
        Assert.Equal(first, Assert.Single(chosen));
        Assert.Equal(expected.State, firstRandom.State);

        chosen.Clear();
        NativeRegistry secondNatives = new();
        secondNatives.RegisterFunction("RecordChoice", Record);
        Igi2AiWorld world = new() { Random = new IgiRandom(0, draw, 0) };
        var (_, animation, surroundings) = Igi2PlayerFakes.OnFloor();
        Igi2HumanSoldier soldier = new(new Igi2NoWeaponControl(), animation, surroundings);
        Igi2HumanAi mind = new(world, new Igi2HumanAiTask(), soldier);
        mind.UpdateInternalData();
        new Igi2HumanAiNatives(world).Register(secondNatives);
        Assert.Equal(QvmError.None, new QvmInterpreter(script, secondNatives).Run());
        Assert.Equal(second, Assert.Single(chosen));
        Assert.Equal(expected.State, world.Random.State);

        QvmValue Record(QvmCallContext call)
        {
            chosen.Add(call.GetInt32(0));
            return QvmValue.Zero;
        }
    }
}
