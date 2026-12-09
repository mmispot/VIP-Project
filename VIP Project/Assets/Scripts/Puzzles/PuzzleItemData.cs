using UnityEngine;

namespace VIPProject.Puzzles
{
    /// <summary>
    /// One kind of searchable object. Uses the prefab when assigned, otherwise a Unity primitive,
    /// so the puzzle works with placeholder art.
    /// </summary>
    [CreateAssetMenu(menuName = "VIP/Puzzle Item", fileName = "PuzzleItem")]
    public class PuzzleItemData : ScriptableObject
    {
        [SerializeField] private string displayName = "Item";
        [Tooltip("Optional. When empty a primitive of the shape below is spawned.")]
        [SerializeField] private GameObject prefab;
        [SerializeField] private PrimitiveType placeholderShape = PrimitiveType.Cube;

        public string DisplayName => displayName;
        public GameObject Prefab => prefab;
        public PrimitiveType PlaceholderShape => placeholderShape;
    }
}
