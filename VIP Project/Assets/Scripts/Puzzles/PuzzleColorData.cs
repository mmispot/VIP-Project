using UnityEngine;

namespace VIPProject.Puzzles
{
    /// <summary>A color the puzzle can ask for, e.g. "Red".</summary>
    [CreateAssetMenu(menuName = "VIP/Puzzle Color", fileName = "PuzzleColor")]
    public class PuzzleColorData : ScriptableObject
    {
        [SerializeField] private string displayName = "Color";
        [SerializeField] private Color color = Color.white;

        public string DisplayName => displayName;
        public Color Color => color;
    }
}
