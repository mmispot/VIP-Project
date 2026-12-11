using UnityEngine;
using UnityEngine.UI;
using VIPProject.Player;

namespace VIPProject.UI
{
    /// <summary>
    /// Blockout placeholder for the inspect hint ("Turn the item to find the code" / "Press E to put it away").
    /// Builds its own small canvas, so it needs no scene setup. The real HUD can replace it by listening to
    /// ItemInspector.HintChanged (null = hide).
    /// </summary>
    public class InspectHintText : MonoBehaviour
    {
        private Text _label;

        [SerializeField] private ItemInspector inspector;

        private void Awake()
        {
            if (inspector == null)
            {
                Debug.LogError("InspectHintText: inspector must be assigned.", this);
                enabled = false;
                return;
            }
            BuildCanvas();
        }

        private void OnEnable()
        {
            if (inspector != null) inspector.HintChanged += OnHint;
        }

        private void OnDisable()
        {
            if (inspector != null) inspector.HintChanged -= OnHint;
            if (_label != null) _label.gameObject.SetActive(false);
        }

        private void OnHint(string hint)
        {
            _label.gameObject.SetActive(!string.IsNullOrEmpty(hint));
            _label.text = hint ?? string.Empty;
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("InspectHint", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)labelGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f); // bottom centre
            rect.anchoredPosition = new Vector2(0f, 80f);
            rect.sizeDelta = new Vector2(1000f, 80f);

            _label = labelGo.GetComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 36;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = Color.white;
            _label.raycastTarget = false;
            labelGo.AddComponent<Shadow>();
            labelGo.SetActive(false);
        }
    }
}
