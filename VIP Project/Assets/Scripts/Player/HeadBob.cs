using UnityEngine;

namespace VIPProject.Player
{
    /// <summary>
    /// Walking head bob on the Camera's local position. Phase advances with distance
    /// walked (so steps match speed); amplitude eases in/out with speed so there is
    /// never a sudden camera pop. Also adds a small dip on landing.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class HeadBob : MonoBehaviour
    {
        private Vector3 _restLocalPosition;
        private float _phase;
        private float _amplitude;       // smoothed, 1 = walking
        private float _sprintBlend;     // 0 = walk, 1 = sprint (smoothed)
        private float _sprintBlendVelocity;
        private float _landOffset;      // current landing dip (negative = down)
        private float _landVelocity;
        private float _landTarget;
        private Vector3 _bumpOffset;    // current bump kick in local space
        private Vector3 _bumpVelocity;

        [SerializeField] private PlayerMovement movement;

        [Header("Live sliders (tweak in Play mode)")]
        [Range(0f, 2f)]
        [Tooltip("Master strength of the bob. 0 = off, 1 = default, 2 = double.")]
        [SerializeField] private float bobIntensity = 1f;
        [Range(0.25f, 3f)]
        [Tooltip("How fast the bob cycles for a given walking speed. 1 = default.")]
        [SerializeField] private float bobSpeed = 1f;

        [Header("Bob")]
        [Tooltip("Vertical amplitude in metres at walk speed.")]
        [SerializeField] private float verticalAmount = 0.026f;
        [Tooltip("Sideways sway in metres at walk speed.")]
        [SerializeField] private float horizontalAmount = 0.014f;
        [Tooltip("Steps per metre walked. 1.0 = ~1.5 steps/s at walkSpeed; a relaxed human pace.")]
        [SerializeField] private float stepsPerMetre = 1.0f;
        [Tooltip("How quickly the bob fades in and out.")]
        [SerializeField] private float blendSpeed = 5f;
        [Tooltip("Bob strength at full sprint relative to walking. Above 1 = heavier steps while running.")]
        [Range(0f, 1.5f)]
        [SerializeField] private float sprintAmplitudeMultiplier = 1.25f;
        [Tooltip("Steps per metre at full sprint. Lower than walking = longer running stride.")]
        [SerializeField] private float sprintStepsPerMetre = 0.9f;
        [Tooltip("Seconds to ease between the walking and sprinting bob.")]
        [SerializeField] private float sprintBlendTime = 0.25f;

        [Header("Landing")]
        [SerializeField] private float landDipPerMetreSecond = 0.012f;
        [SerializeField] private float maxLandDip = 0.12f;
        [SerializeField] private float landRecoverTime = 0.12f;

        [Header("Bump (walking into walls)")]
        [SerializeField] private float bumpKickPerMetreSecond = 0.02f;
        [Tooltip("Largest camera kick in metres, however hard the hit.")]
        [SerializeField] private float maxBumpKick = 0.08f;
        [SerializeField] private float bumpRecoverTime = 0.15f;

        private void Awake()
        {
            _restLocalPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            if (movement == null) { enabled = false; return; }
            movement.Landed += OnLanded;
            movement.Bumped += OnBumped;
        }

        private void OnDisable()
        {
            if (movement != null)
            {
                movement.Landed -= OnLanded;
                movement.Bumped -= OnBumped;
            }
            _bumpOffset = Vector3.zero;
            _bumpVelocity = Vector3.zero;
            _sprintBlend = 0f;
            _sprintBlendVelocity = 0f;
            transform.localPosition = _restLocalPosition;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float speed = movement.IsGrounded ? movement.HorizontalSpeed : 0f;

            // Read speed even in the air, so a sprint-jump does not fall back to the walking bob.
            float sprintTarget = Mathf.InverseLerp(movement.WalkSpeed, movement.SprintSpeed, movement.HorizontalSpeed);
            _sprintBlend = Mathf.SmoothDamp(_sprintBlend, sprintTarget, ref _sprintBlendVelocity, sprintBlendTime);

            float targetAmp = Mathf.Clamp01(speed / movement.WalkSpeed)
                * Mathf.Lerp(1f, sprintAmplitudeMultiplier, _sprintBlend);
            _amplitude = Mathf.MoveTowards(_amplitude, targetAmp, blendSpeed * dt);

            // Phase follows distance so footsteps stay in sync with speed.
            // One full cycle (2π) = two steps (left + right).
            float cadence = Mathf.Lerp(stepsPerMetre, sprintStepsPerMetre, _sprintBlend);
            _phase += speed * cadence * bobSpeed * Mathf.PI * dt;
            if (_phase > Mathf.PI * 2f * 1000f) _phase -= Mathf.PI * 2f * 1000f;

            // Pure sine curves: no sharp "bounce" cusps, so it reads as a body rolling over
            // each foot. Vertical = one dip per step; sway = one swing per two steps.
            // The sway is delayed a quarter step so the head drifts toward the planted foot.
            float y = Mathf.Cos(_phase * 2f);
            float x = Mathf.Sin(_phase - 0.4f);

            // Landing dip: spring down fast, recover smoothly.
            _landOffset = Mathf.SmoothDamp(_landOffset, _landTarget, ref _landVelocity, landRecoverTime);
            _landTarget = Mathf.MoveTowards(_landTarget, 0f, dt / landRecoverTime * maxLandDip);

            _bumpOffset = Vector3.SmoothDamp(_bumpOffset, Vector3.zero, ref _bumpVelocity, bumpRecoverTime);

            transform.localPosition = _restLocalPosition + _bumpOffset + new Vector3(
                x * horizontalAmount * _amplitude * bobIntensity,
                y * verticalAmount * _amplitude * bobIntensity + _landOffset,
                0f);
        }

        private void OnBumped(float impactSpeed, Vector3 normal, Collider other)
        {
            float magnitude = Mathf.Min(maxBumpKick, impactSpeed * bumpKickPerMetreSecond);

            // The normal points away from the wall, so kicking along it pushes the camera back off
            // the surface; a slight dip sells the jolt. Convert to the pivot's local space so the
            // kick stays correct whatever the player's yaw and pitch.
            Transform parent = transform.parent;
            Vector3 local = parent != null ? parent.InverseTransformDirection(normal) : normal;
            Vector3 kick = local * magnitude + Vector3.down * (magnitude * 0.5f);

            _bumpOffset = Vector3.ClampMagnitude(_bumpOffset + kick, maxBumpKick);
            _bumpVelocity = Vector3.zero;
        }

        private void OnLanded(float impactSpeed)
        {
            _landTarget = -Mathf.Min(maxLandDip, impactSpeed * landDipPerMetreSecond);
        }
    }
}
