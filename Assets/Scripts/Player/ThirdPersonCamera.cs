using UnityEngine;
using UnityEngine.InputSystem;

namespace RudolphGame
{
    /// <summary>
    /// Smooth third-person orbit camera that sits behind and slightly above Rudolph.
    /// Mouse orbits the view; when the mouse is idle and Rudolph runs, the camera eases back behind him.
    /// Sphere-cast collision keeps walls from blocking the view. Hold Q / right mouse to look back at Santa.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private RudolphController player;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.5f, 0f);

        [Header("Orbit")]
        [SerializeField] private float distance = 6.5f;
        [SerializeField] private float defaultPitch = 14f;
        [SerializeField] private float minPitch = -20f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float mouseDegreesPerPixel = 0.12f;

        [Header("Auto Follow")]
        [SerializeField] private float autoAlignDelay = 0.9f;
        [SerializeField] private float autoAlignSpeed = 120f;
        [SerializeField] private float pitchReturnSpeed = 25f;

        [Header("Smoothing")]
        [SerializeField] private float horizontalFollowTime = 0.03f;
        [SerializeField] private float verticalFollowTime = 0.12f;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask;
        [SerializeField] private float collisionRadius = 0.3f;
        [SerializeField] private float minDistance = 1.2f;
        [SerializeField] private float distanceRecoverSpeed = 6f;

        [Header("Look Back")]
        [SerializeField] private float lookBackBlendSpeed = 5f;

        [Header("Field of View")]
        [SerializeField] private float baseFieldOfView = 62f;
        [SerializeField] private float sprintFieldOfViewBoost = 9f;
        [SerializeField] private float dangerFieldOfViewBoost = 4f;

        [Header("Danger Shake")]
        [SerializeField] private float dangerShakeThreshold = 0.75f;
        [SerializeField] private float dangerShakeAmount = 0.07f;

        /// <summary>Movement reference: camera yaw ignoring look-back.</summary>
        public Vector3 PlanarForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        public Vector3 PlanarRight => Quaternion.Euler(0f, yaw, 0f) * Vector3.right;

        /// <summary>0..1, set by the Santa chaser to drive FOV and shake.</summary>
        public float Danger { get; set; }

        private Camera cameraComponent;
        private Transform target;
        private float yaw;
        private float pitch;
        private float lookBack;
        private Vector3 smoothedPivot;
        private float pivotVelocityX, pivotVelocityY, pivotVelocityZ;
        private float currentDistance;
        private float lastManualLookTime = -10f;
        private float shake;

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
            if (player == null) player = FindAnyObjectByType<RudolphController>();
            if (player == null)
            {
                Debug.LogError("ThirdPersonCamera has no RudolphController to follow.", this);
                enabled = false;
                return;
            }
            target = player.transform;
            if (collisionMask.value == 0)
            {
                int mask = Physics.DefaultRaycastLayers;
                int playerLayer = LayerMask.NameToLayer("Player");
                int decorLayer = LayerMask.NameToLayer("Decor");
                if (playerLayer >= 0) mask &= ~(1 << playerLayer);
                if (decorLayer >= 0) mask &= ~(1 << decorLayer);
                collisionMask = mask;
            }
        }

        private void Start()
        {
            SnapBehindTarget();
            // Start looking back so the intro shows Santa bursting out of the workshop.
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Intro) lookBack = 1f;
        }

        /// <summary>Immediately places the camera behind the target (spawn / respawn).</summary>
        public void SnapBehindTarget()
        {
            if (target == null) return;
            yaw = target.eulerAngles.y;
            pitch = defaultPitch;
            smoothedPivot = target.position + pivotOffset;
            pivotVelocityX = pivotVelocityY = pivotVelocityZ = 0f;
            currentDistance = distance;
            ApplyTransform(0f);
        }

        public void AddShake(float amount)
        {
            shake = Mathf.Min(0.6f, shake + amount);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;
            bool playing = state == GameState.Playing;

            if (playing && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue() * (mouseDegreesPerPixel * SettingsManager.MouseSensitivity);
                if (delta.sqrMagnitude > 0.0001f)
                {
                    yaw += delta.x;
                    pitch -= delta.y;
                    lastManualLookTime = Time.unscaledTime;
                }
            }

            if (playing && Time.unscaledTime - lastManualLookTime > autoAlignDelay && player.HorizontalSpeed > 1.5f)
            {
                float speedFactor = Mathf.Clamp01(player.HorizontalSpeed / Mathf.Max(0.1f, player.RunSpeed));
                yaw = Mathf.MoveTowardsAngle(yaw, target.eulerAngles.y, autoAlignSpeed * speedFactor * dt);
                pitch = Mathf.MoveTowards(pitch, defaultPitch, pitchReturnSpeed * dt);
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            bool wantsLookBack = state == GameState.Intro;
            if (playing)
            {
                bool key = Keyboard.current != null && Keyboard.current.qKey.isPressed;
                bool mouse = Mouse.current != null && Mouse.current.rightButton.isPressed;
                wantsLookBack = key || mouse;
            }
            // Swing out quickly, swing back a little slower so the transition reads clearly.
            float lookBackSpeed = wantsLookBack ? lookBackBlendSpeed : lookBackBlendSpeed * 0.6f;
            lookBack = Mathf.MoveTowards(lookBack, wantsLookBack ? 1f : 0f, lookBackSpeed * dt);

            ApplyTransform(dt);
        }

        private void ApplyTransform(float dt)
        {
            Vector3 desiredPivot = target.position + pivotOffset;
            if (dt > 0f)
            {
                smoothedPivot.x = Mathf.SmoothDamp(smoothedPivot.x, desiredPivot.x, ref pivotVelocityX, horizontalFollowTime, Mathf.Infinity, dt);
                smoothedPivot.z = Mathf.SmoothDamp(smoothedPivot.z, desiredPivot.z, ref pivotVelocityZ, horizontalFollowTime, Mathf.Infinity, dt);
                smoothedPivot.y = Mathf.SmoothDamp(smoothedPivot.y, desiredPivot.y, ref pivotVelocityY, verticalFollowTime, Mathf.Infinity, dt);
            }
            else if (Time.timeScale > 0f)
            {
                smoothedPivot = desiredPivot;
            }

            float blend = Mathf.SmoothStep(0f, 1f, lookBack);
            float viewYaw = yaw + 180f * blend;
            float viewPitch = Mathf.Lerp(pitch, 10f, blend);
            Quaternion rotation = Quaternion.Euler(viewPitch, viewYaw, 0f);
            Vector3 direction = rotation * Vector3.back;
            float wantedDistance = distance * Mathf.Lerp(1f, 1.3f, blend);

            float allowed = wantedDistance;
            if (Physics.SphereCast(smoothedPivot, collisionRadius, direction, out RaycastHit hit, wantedDistance, collisionMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(minDistance, hit.distance - 0.05f);
            if (allowed < currentDistance || dt <= 0f) currentDistance = allowed;
            else currentDistance = Mathf.MoveTowards(currentDistance, allowed, distanceRecoverSpeed * dt);

            Vector3 position = smoothedPivot + direction * currentDistance;

            // Camera shake (impacts + Santa very close)
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
            float dangerShake = Danger > dangerShakeThreshold
                ? (Danger - dangerShakeThreshold) / (1f - dangerShakeThreshold) * dangerShakeAmount
                : 0f;
            float totalShake = shake + dangerShake;
            if (totalShake > 0.0001f && dt > 0f)
            {
                float t = Time.time * 25f;
                Vector3 offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * totalShake);
                position += rotation * offset;
            }

            transform.SetPositionAndRotation(position, rotation);

            if (cameraComponent != null && dt > 0f)
            {
                float sprintFactor = player.IsSprinting ? 1f : 0f;
                float targetFov = baseFieldOfView + sprintFactor * sprintFieldOfViewBoost + Danger * dangerFieldOfViewBoost;
                cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, targetFov, 1f - Mathf.Exp(-4f * dt));
            }
        }
    }
}
