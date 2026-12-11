using System.Collections.Generic;
using UnityEngine;

namespace VIPProject.Puzzles
{
    /// <summary>
    /// Everything an item search puzzle can ask for: the items and the colors.
    /// Swap sets to reuse the puzzle with different content (e.g. per room).
    /// </summary>
    [CreateAssetMenu(menuName = "VIP/Puzzle Set", fileName = "PuzzleSet")]
    public class PuzzleSet : ScriptableObject
    {
        [SerializeField] private PuzzleItemData[] items;
        [SerializeField] private PuzzleColorData[] colors;

        public IReadOnlyList<PuzzleItemData> Items => items;
        public IReadOnlyList<PuzzleColorData> Colors => colors;

        /// <summary>Needs at least minCount of each; the generator reuses them if there are fewer than the targets.</summary>
        public bool IsValid(int minCount, out string problem)
        {
            problem = null;
            if (items == null || items.Length < minCount || System.Array.Exists(items, i => i == null))
                problem = $"set '{name}' needs at least {minCount} items (no empty slots).";
            else if (colors == null || colors.Length < minCount || System.Array.Exists(colors, c => c == null))
                problem = $"set '{name}' needs at least {minCount} colors (no empty slots).";
            return problem == null;
        }
    }
}
