using OpenIGI.Game.Saves;

namespace OpenIGI.Game.Igi1.World;

public sealed partial class Igi1LampDamage
{
    internal ISaveSection SaveSection => new SavedGlass(this);

    // Keep an untouched v1 save byte-identical. A missing section also means a load over an already
    // played level must restore every frame and the original durability seed.
    private sealed class SavedGlass(Igi1LampDamage owner) : ISaveSection
    {
        private bool _restored;

        public string CallName => "Igi1LampGlass";

        public string Write()
        {
            if (owner.Conditions.Count == 0)
            {
                return string.Empty;
            }

            StateWriter writer = new();
            (uint a, uint b, uint c) = owner._random.State;
            writer.Int(unchecked((int)a));
            writer.Int(unchecked((int)b));
            writer.Int(unchecked((int)c));
            foreach (var lamp in owner.Conditions)
            {
                // A fixture file may have been edited since the save. Resolve by the model's authored
                // placement so a reordered list cannot remove a neighbouring lamp instead.
                writer.Text(owner._fixtures[lamp.Index].SourceKey!);
                writer.Int(owner._remaining[lamp.Index]);
            }

            return $"{CallName}({writer.Arguments[2..]});\r\n";
        }

        public void Read(ISaveArguments arguments)
        {
            if (arguments.Count < 3 || ((arguments.Count - 3) & 1) != 0)
            {
                return;
            }

            StateReader reader = new(arguments, 0);
            var random = (unchecked((uint)reader.Int()), unchecked((uint)reader.Int()), unchecked((uint)reader.Int()));
            List<(int Index, int Remaining)> changes = [];
            while (!reader.IsAtEnd)
            {
                int index = owner._index.Find(reader.Text());
                int remaining = reader.Int();
                if (index >= 0 && remaining is Shattered or >= 1 and <= 3)
                {
                    changes.Add((index, remaining));
                }
            }

            owner.Restore(random, changes);
            _restored = true;
        }

        public void LoadDone()
        {
            if (!_restored)
            {
                owner.ResetToLevelStart(null);
            }

            _restored = false;
        }
    }
}
