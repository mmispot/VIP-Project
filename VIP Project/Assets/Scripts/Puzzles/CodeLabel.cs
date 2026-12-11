using UnityEngine;
using UnityEngine.UI;

namespace VIPProject.Puzzles
{
    /// <summary>
    /// The code character printed on one face of a puzzle item (blockout: a world-space UI Text on the item's -Z face).
    /// Hidden in the world, shown only while the item is being inspected, so the player has to pick the item up
    /// and turn it to read it. Seen becomes true once the face has pointed at the viewer.
    /// Replace the look with real art later; only Attach / SetVisible / UpdateSeen / Seen are used by the rest of the code.
    /// </summary>
    public class CodeLabel : MonoBehaviour
    {
        // The label sits just outside the unit primitives (half-size 0.5) so it does not z-fight with the surface.
        private const float SurfaceOffset = 0.505f;
        private const float CanvasPixels = 100f;
        private const float WorldWidth = 0.6f; // in the item's local units

        public bool Seen { get; private set; }

        /// <summary>Outward direction of the printed face, in world space.</summary>
        public Vector3 Normal => -transform.forward;

        /// <summary>Adds a hidden label showing <paramref name="character"/> to the item's -Z face.</summary>
        public static CodeLabel Attach(GameObject item, char character)
        {
            var go = new GameObject("CodeLabel", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(item.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -SurfaceOffset);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * (WorldWidth / CanvasPixels);
            ((RectTransform)go.transform).sizeDelta = new Vector2(CanvasPixels, CanvasPixels);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            var textGo = new GameObject("Character", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var text = textGo.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 90;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = character.ToString();
            var outline = textGo.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(4f, -4f);

            var label = go.AddComponent<CodeLabel>();
            go.SetActive(false);
            return label;
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        /// <summary>Marks the character as seen when the face points at the viewer. Returns Seen.</summary>
        public bool UpdateSeen(Vector3 viewerPosition, float minDot)
        {
            if (Seen) return true;

            Vector3 normal = Normal;
            Vector3 toViewer = viewerPosition - transform.position;
            Seen = InspectMath.IsFacing(normal.x, normal.y, normal.z, toViewer.x, toViewer.y, toViewer.z, minDot);
            return Seen;
        }
    }
}
