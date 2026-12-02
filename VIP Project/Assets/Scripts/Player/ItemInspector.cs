using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using VIPProject.Puzzles;

namespace VIPProject.Player
{
    /// <summary>
    /// Resident Evil style item inspection. Inspect() locks the player, floats the item in front of the camera,
    /// lets the mouse turn it and fades in a blur Volume (HDRP Depth of Field) behind it. The item starts with its
    /// code label facing away, so the player has to turn it. Once the label has been seen, Interact or Cancel
    /// puts the item away. The player is unlocked BEFORE the callback runs, so a cutscene started by the callback
    /// can take over the lock cleanly.
    /// </summary>
    [DefaultExecutionOrder(10)] // after PlayerInteractor, so the Interact press that opened the view is already consumed
    public class ItemInspector : MonoBehaviour
    {
        private const string HintTurn = "Turn the item to find the code";
        private const string HintClose = "Press E to put it away";

        private InputAction _look;
        private InputAction _interact;
        private InputAction _cancel;
        private Transform _item;
        private CodeLabel _label;
        private Action _onClosed;
        private int _beginFrame;
        private bool _inspecting;
        private float _blurWeight;

        [Header("Input (assign InputSystem_Actions)")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerLook playerLook;
        [SerializeField] private PlayerInteractor playerInteractor;
        [Tooltip("Global Volume with a Depth of Field override. Its weight is faded 0 -> 1 while inspecting. Optional.")]
        [SerializeField] private Volume blurVolume;

        [Header("Feel")]
        [Tooltip("Distance in front of the camera pivot where the item is held (meters). " +
                 "The blur volume must start behind this: Tools > VIP > Setup Item Inspection sets it to 1.5 m.")]
        [SerializeField] private float holdDistance = 1f;
        [Tooltip("Degrees of item rotation per mouse unit.")]
        [SerializeField] private float rotateSensitivity = 0.3f;
        [Tooltip("Higher = the item reaches the hold point faster.")]
        [SerializeField] private float moveSharpness = 12f;
        [SerializeField] private float blurFadeSeconds = 0.25f;
        [Tooltip("How directly the label must face the camera to count as seen (dot product, 0.8 is about 37 degrees).")]
        [SerializeField, Range(0.5f, 0.99f)] private float seenDot = 0.8f;

        public bool IsInspecting => _inspecting;

        /// <summary>Hint text for the HUD. Null means hide it.</summary>
        public event Action<string> HintChanged;

        private void Awake()
        {
            if (inputActions == null || cameraPivot == null)
            {
                Debug.LogError("ItemInspector: inputActions and cameraPivot must be assigned.", this);
                enabled = false;
                return;
            }
            _look = inputActions.FindAction("Player/Look", true);
            _interact = inputActions.FindAction("Player/Interact", true);
            _cancel = inputActions.FindAction("UI/Cancel", true);
            if (blurVolume != null) blurVolume.weight = 0f;
        }

        private void OnEnable()
        {
            // Shared actions: enabling twice is harmless, and we never disable them (PlayerLook / PlayerInteractor own that).
            _look?.Enable();
            _interact?.Enable();
            _cancel?.Enable();
        }

        private void OnDisable()
        {
            if (_inspecting) End();
            if (blurVolume != null) blurVolume.weight = 0f;
            _blurWeight = 0f;
        }

        private void Update()
        {
            UpdateBlur();
            if (!_inspecting) return;

            // The puzzle can destroy the item mid-inspection (restart). Close cleanly.
            if (_item == null)
            {
                End();
                return;
            }

            Vector2 delta = _look.ReadValue<Vector2>() * rotateSensitivity;
            if (delta != Vector2.zero)
            {
                // Mouse right turns the front face right, mouse up tips it up (axes of the camera, not the item).
                _item.rotation = Quaternion.AngleAxis(-delta.x, cameraPivot.up)
                                 * Quaternion.AngleAxis(delta.y, cameraPivot.right)
                                 * _item.rotation;
            }

            Vector3 target = cameraPivot.position + cameraPivot.forward * holdDistance;
            float t = 1f - Mathf.Exp(-moveSharpness * Time.unscaledDeltaTime);
            _item.position = Vector3.Lerp(_item.position, target, t);

            if (!_label.Seen && _label.UpdateSeen(cameraPivot.position, seenDot))
                HintChanged?.Invoke(HintClose);

            bool closePressed = _interact.WasPressedThisFrame() || _cancel.WasPressedThisFrame();
            // Not on the frame it opened: that frame's Interact press is the one that picked the item up.
            if (_label.Seen && closePressed && Time.frameCount > _beginFrame)
                End();
        }

        /// <summary>
        /// Starts inspecting <paramref name="item"/>. <paramref name="label"/> is the code face on it.
        /// <paramref name="onClosed"/> runs once, after the player has been unlocked again.
        /// </summary>
        public void Inspect(Transform item, CodeLabel label, Action onClosed)
        {
            if (_inspecting || item == null || label == null)
            {
                onClosed?.Invoke();
                return;
            }

            _item = item;
            _label = label;
            _onClosed = onClosed;
            _beginFrame = Time.frameCount;
            _inspecting = true;

            SetPlayerLocked(true);
            foreach (Collider col in item.GetComponentsInChildren<Collider>())
                col.enabled = false;

            // Label points away from the player, so the code is not visible until the item is turned.
            item.rotation = Quaternion.LookRotation(-cameraPivot.forward, Vector3.up);
            label.SetVisible(true);
            HintChanged?.Invoke(HintTurn);
        }

        private void End()
        {
            _inspecting = false;
            if (_label != null) _label.SetVisible(false);
            Action callback = _onClosed;
            _item = null;
            _label = null;
            _onClosed = null;

            SetPlayerLocked(false);
            HintChanged?.Invoke(null);
            callback?.Invoke();
        }

        private void UpdateBlur()
        {
            if (blurVolume == null) return;
            float target = _inspecting ? 1f : 0f;
            if (Mathf.Approximately(_blurWeight, target)) return;

            float step = blurFadeSeconds > 0f ? Time.unscaledDeltaTime / blurFadeSeconds : 1f;
            _blurWeight = Mathf.MoveTowards(_blurWeight, target, step);
            blurVolume.weight = _blurWeight;
        }

        private void SetPlayerLocked(bool locked)
        {
            if (playerMovement != null) playerMovement.SetLocked(locked);
            if (playerLook != null) playerLook.SetLocked(locked);
            if (playerInteractor != null) playerInteractor.SetLocked(locked);
        }
    }
}
