using System;
using System.Collections.Generic;

namespace VIPProject.Puzzles
{
    /// <summary>One (item, color) combination, by index into the puzzle's item and color lists.</summary>
    public readonly struct PuzzlePick : IEquatable<PuzzlePick>
    {
        public readonly int Item;
        public readonly int Color;

        public PuzzlePick(int item, int color)
        {
            Item = item;
            Color = color;
        }

        public bool Equals(PuzzlePick other) => Item == other.Item && Color == other.Color;
        public override bool Equals(object obj) => obj is PuzzlePick other && Equals(other);
        public override int GetHashCode() => Item * 397 ^ Color;
        public override string ToString() => $"{Item}/{Color}";
    }

    /// <summary>The ordered targets the player must find, plus the decoys that make it hard.</summary>
    public sealed class PuzzleLayout
    {
        public PuzzleLayout(IReadOnlyList<PuzzlePick> targets, IReadOnlyList<PuzzlePick> decoys)
        {
            Targets = targets;
            Decoys = decoys;
        }

        public IReadOnlyList<PuzzlePick> Targets { get; }
        public IReadOnlyList<PuzzlePick> Decoys { get; }
    }

    /// <summary>
    /// Pure logic (no Unity types) so it can be unit tested. Targets are distinct (item, color) pairs, so a hint
    /// like "Red Crate" is never ambiguous. While there are enough items and colors every target uses a different
    /// item and color; beyond that they are reused in shuffled rotation. Decoys are near misses:
    /// they share the item or the color of a target but are never an actual target.
    /// </summary>
    public static class PuzzleSequenceGenerator
    {
        public static PuzzleLayout Generate(int itemCount, int colorCount, int targetCount, int decoyCount, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (targetCount < 1) throw new ArgumentException("Need at least one target.", nameof(targetCount));
            if (itemCount < 1 || colorCount < 1) throw new ArgumentException("Need at least one item and one color.");

            List<int> itemOrder = Shuffled(itemCount, rng);
            List<int> colorOrder = Shuffled(colorCount, rng);

            var targets = new List<PuzzlePick>(targetCount);
            var targetItems = new HashSet<int>();
            var targetColors = new HashSet<int>();
            for (int i = 0; i < targetCount; i++)
            {
                var pick = new PuzzlePick(itemOrder[i % itemCount], colorOrder[i % colorCount]);
                if (targets.Contains(pick))
                    throw new ArgumentException("Not enough distinct item/color combinations for this many targets.");
                targets.Add(pick);
                targetItems.Add(pick.Item);
                targetColors.Add(pick.Color);
            }

            var candidates = new List<PuzzlePick>();
            for (int item = 0; item < itemCount; item++)
            {
                for (int color = 0; color < colorCount; color++)
                {
                    var pick = new PuzzlePick(item, color);
                    if (targets.Contains(pick)) continue;
                    if (targetItems.Contains(item) || targetColors.Contains(color))
                        candidates.Add(pick);
                }
            }
            Shuffle(candidates, rng);

            int decoys = Math.Max(0, Math.Min(decoyCount, candidates.Count));
            return new PuzzleLayout(targets, candidates.GetRange(0, decoys));
        }

        /// <summary>Random code from characters that are hard to mix up (no 0/O, 1/I/L).</summary>
        public static string GenerateCode(int length, Random rng)
        {
            const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
            var chars = new char[length];
            for (int i = 0; i < length; i++) chars[i] = Alphabet[rng.Next(Alphabet.Length)];
            return new string(chars);
        }

        public static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static List<int> Shuffled(int count, Random rng)
        {
            var list = new List<int>(count);
            for (int i = 0; i < count; i++) list.Add(i);
            Shuffle(list, rng);
            return list;
        }
    }
}
