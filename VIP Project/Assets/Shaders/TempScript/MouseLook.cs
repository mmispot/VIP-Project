using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace VIPProject.TempScript
{
    // Put this on the Camera. Mouse look + WASD/QE free-fly (debug cam).
    public class MouseLook : MonoBehaviour
    {
        [SerializeField] float sensitivity = 0.1f;   // degrees per mouse unit
        [SerializeField] float minPitch = -89f;
        [SerializeField] float maxPitch = 89f;

        [Header("Movement")]
        [SerializeField] float moveSpeed = 5f;       // units per second
        [SerializeField] float fastMultiplier = 4f;  // while holding Left Shift
        [SerializeField] float slowMultiplier = 0.2f; // while holding Left Ctrl

        float yaw;
        float pitch;

        void Start()
        {
            Vector3 e = transform.eulerAngles;
            yaw = e.y;
            pitch = e.x > 180f ? e.x - 360f : e.x;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            // Esc frees the cursor, click locks it again.
            if (EscapePressed()) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (ClickPressed()) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                return;
            }

            Vector2 delta = ReadMouseDelta();
            yaw += delta.x * sensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            Move();
        }

        void Move()
        {
            // x = strafe (A/D), y = vertical (Q/E), z = forward (W/S)
            Vector3 input = ReadMoveInput();
            if (input == Vector3.zero) return;

            float speed = moveSpeed;
            if (FastHeld()) speed *= fastMultiplier;
            if (SlowHeld()) speed *= slowMultiplier;

            // Forward/strafe follow where the camera looks; Q/E move along world up/down.
            Vector3 dir = transform.right * input.x + Vector3.up * input.y + transform.forward * input.z;
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            // unscaledDeltaTime so it still works if Time.timeScale = 0 (paused debugging).
            transform.position += dir * (speed * Time.unscaledDeltaTime);
        }

        Vector3 ReadMoveInput()
        {
            Vector3 v = Vector3.zero;
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k == null) return v;
            if (k.wKey.isPressed) v.z += 1f;
            if (k.sKey.isPressed) v.z -= 1f;
            if (k.dKey.isPressed) v.x += 1f;
            if (k.aKey.isPressed) v.x -= 1f;
            if (k.eKey.isPressed) v.y += 1f;
            if (k.qKey.isPressed) v.y -= 1f;
#else
        if (Input.GetKey(KeyCode.W)) v.z += 1f;
        if (Input.GetKey(KeyCode.S)) v.z -= 1f;
        if (Input.GetKey(KeyCode.D)) v.x += 1f;
        if (Input.GetKey(KeyCode.A)) v.x -= 1f;
        if (Input.GetKey(KeyCode.E)) v.y += 1f;
        if (Input.GetKey(KeyCode.Q)) v.y -= 1f;
#endif
            return v;
        }

        bool FastHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
        }

        bool SlowHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftControl);
#endif
        }

        bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        bool ClickPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
        }

        Vector2 ReadMouseDelta()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#endif
        }
    }
}