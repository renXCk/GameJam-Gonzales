using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RudolphGame
{
    /// <summary>
    /// Free 3D third-person movement for Rudolph built on a CharacterController:
    /// camera-relative running, sprint with stamina (and exhaustion), buffered / coyote-time jumps
    /// with variable height, slide (low collider), automatic ledge mantle, gravity, ice traction,
    /// conveyor belts, knockback and slow-down effects (deep snow, stumbles).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class RudolphController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ThirdPersonCamera cameraRig;
        [SerializeField] private RudolphVisuals visuals;

        [Header("Ground Movement")]
        [SerializeField] private float runSpeed = 7.5f;
        [SerializeField] private float sprintSpeed = 12.5f;
        [SerializeField] private float groundAcceleration = 45f;
        [SerializeField] private float groundDeceleration = 55f;
        [SerializeField] private float turnSpeed = 900f;

        [Header("Air Control")]
        [SerializeField] private float airAcceleration = 20f;
        [SerializeField] private float airDeceleration = 4f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 1.8f;
        [SerializeField] private float gravity = 28f;
        [SerializeField] private float fallGravityMultiplier = 1.35f;
        [Tooltip("Extra gravity while rising with the jump key released (short hops).")]
        [SerializeField] private float jumpCutGravityMultiplier = 2.2f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.14f;
        [SerializeField] private float maxFallSpeed = 35f;
        [SerializeField] private float groundStickVelocity = 3f;

        [Header("Sprint Stamina")]
        [SerializeField] private float maxStamina = 4f;
        [SerializeField] private float staminaRegenPerSecond = 1.1f;
        [SerializeField] private float staminaRegenDelay = 0.6f;
        [Tooltip("After running out of stamina, sprint unlocks again at this fraction.")]
        [SerializeField] private float exhaustionRecovery01 = 0.4f;

        [Header("Slide")]
        [SerializeField] private float slideDuration = 0.8f;
        [SerializeField] private float slideMinEntrySpeed = 5f;
        [SerializeField] private float slideBoost = 1f;
        [SerializeField] private float slideDeceleration = 4f;
        [SerializeField] private float crawlSpeed = 3f;
        [SerializeField] private float slideHeight = 0.7f;

        [Header("Ledge Mantle")]
        [SerializeField] private float mantleMinHeight = 0.5f;
        [SerializeField] private float mantleMaxHeight = 2.4f;
        [SerializeField] private float mantleDuration = 0.3f;
        [SerializeField] private float mantleExitSpeedFactor = 0.7f;

        [Header("Ice")]
        [SerializeField] private float iceAcceleration = 7f;
        [SerializeField] private float iceDeceleration = 1.5f;

        [Header("Stumble")]
        [SerializeField] private float stumbleSpeedMultiplier = 0.3f;

        [Header("Safety")]
        [Tooltip("Below this height Rudolph is considered lost (fallback in case a kill zone is missed).")]
        [SerializeField] private float fallKillHeight = -40f;

        public event Action Jumped;
        public event Action<float> Landed;

        public float RunSpeed => runSpeed;
        public float SprintSpeed => sprintSpeed;
        public float HorizontalSpeed { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsExhausted { get; private set; }
        public bool IsSliding { get; private set; }
        public bool IsMantling { get; private set; }
        public bool IsOnIce { get; private set; }
        public bool IsStumbling => stumbleTimer > 0f;
        /// <summary>Current horizontal velocity (used by Santa to lead his present throws).</summary>
        public Vector3 PlanarVelocity => planarVelocity;
        public bool InDeepSnow => slowZones.Count > 0;
        public float Stamina01 => maxStamina > 0f ? stamina / maxStamina : 0f;
        public float ColliderHeight => characterController != null ? characterController.height : 0f;
        public Vector3 Velocity => planarVelocity + Vector3.up * verticalVelocity;

        private CharacterController characterController;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private float lastGroundedTime = -10f;
        private float lastJumpPressedTime = -10f;
        private bool jumpConsumed;
        private bool jumpHeld;
        private float stamina;
        private float staminaRegenBlockedUntil;
        private float stumbleTimer;
        private float knockbackTimer;
        private int groundMask;
        private Collider cachedGroundCollider;
        private ParkourObstacle cachedGroundObstacle;
        private ParkourObstacle currentConveyor;
        private readonly List<ParkourObstacle> slowZones = new List<ParkourObstacle>(4);

        private float standHeight;
        private Vector3 standCenter;
        private float standRadius;
        private float slideTimer;
        private float slideSpeed;
        private Vector3 slideDirection;

        private Vector3 mantleStart;
        private Vector3 mantleEnd;
        private Vector3 mantleExitVelocity;
        private float mantleT;

        // --- Automated-test input override (see SetTestInput).
        private bool testInputActive;
        private Vector3 testMove;
        private bool testJump, testJumpPrev, testSprint, testSlide, testSlidePrev;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (visuals == null) visuals = GetComponentInChildren<RudolphVisuals>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<ThirdPersonCamera>();
            groundMask = Physics.DefaultRaycastLayers;
            if (gameObject.layer != 0) groundMask &= ~(1 << gameObject.layer);
            else Debug.LogWarning("Rudolph is on the Default layer; assign the 'Player' layer so probes ignore him.", this);
            stamina = maxStamina;
            standHeight = characterController.height;
            standCenter = characterController.center;
            standRadius = characterController.radius;
        }

        private void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.StateChanged += HandleGameStateChanged;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.StateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (visuals == null) return;
            visuals.SetCelebrating(state == GameState.Won);
            visuals.SetCaught(state == GameState.GameOver && GameManager.Instance.LastGameOverReason == GameOverReason.Caught);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;
            if (state == GameState.GameOver)
            {
                HorizontalSpeed = 0f;
                if (visuals != null) visuals.Animate(0f, runSpeed, true, 0f, dt);
                return;
            }

            if (IsMantling)
            {
                UpdateMantle(dt);
                if (visuals != null) visuals.Animate(HorizontalSpeed, runSpeed, false, 2f, dt);
                return;
            }

            bool hasControl = state == GameState.Playing;
            ReadInput(hasControl, out Vector3 moveDirection, out bool jumpPressed, out bool sprintHeld, out bool slidePressed);
            if (jumpPressed) lastJumpPressedTime = Time.time;

            if (stumbleTimer > 0f) stumbleTimer -= dt;
            if (knockbackTimer > 0f)
            {
                knockbackTimer -= dt;
                moveDirection = Vector3.zero;
            }
            bool hasMoveInput = moveDirection.sqrMagnitude > 0.0001f;

            // --- Slide start / update
            if (!IsSliding && slidePressed && IsGrounded && HorizontalSpeed >= slideMinEntrySpeed && !IsStumbling)
                StartSlide(moveDirection);

            Vector3 desiredVelocity;
            float acceleration;
            if (IsSliding)
            {
                UpdateStamina(false, dt);
                desiredVelocity = UpdateSlide(moveDirection, hasMoveInput, dt);
                acceleration = IsGrounded ? 60f : airAcceleration;
            }
            else
            {
                UpdateStamina(sprintHeld && hasMoveInput && !InDeepSnow && !IsStumbling, dt);
                float targetSpeed = (IsSprinting ? sprintSpeed : runSpeed) * CurrentSpeedMultiplier();
                desiredVelocity = moveDirection * targetSpeed;
                if (IsGrounded)
                {
                    if (IsOnIce) acceleration = hasMoveInput ? iceAcceleration : iceDeceleration;
                    else acceleration = hasMoveInput ? groundAcceleration : groundDeceleration;
                }
                else
                {
                    acceleration = hasMoveInput ? airAcceleration : airDeceleration;
                }
            }
            if (knockbackTimer > 0f) acceleration = airDeceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, acceleration * dt);

            // --- Facing
            Vector3 faceDirection = IsSliding ? slideDirection : (hasMoveInput ? moveDirection : planarVelocity);
            faceDirection.y = 0f;
            if (faceDirection.sqrMagnitude > 0.04f && knockbackTimer <= 0f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(faceDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * dt);
            }

            // --- Jump (buffered input + coyote time); a slide jump only works where Rudolph can stand up
            bool jumpBuffered = Time.time - lastJumpPressedTime <= jumpBufferTime;
            bool withinCoyote = Time.time - lastGroundedTime <= coyoteTime;
            if (jumpBuffered && withinCoyote && !jumpConsumed && (!IsSliding || CanStandUp()))
            {
                if (IsSliding) EndSlide();
                verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
                jumpConsumed = true;
                lastJumpPressedTime = -10f;
                IsGrounded = false;
                AudioManager.Play(SfxId.Jump, 0.6f, UnityEngine.Random.Range(0.95f, 1.08f));
                if (visuals != null) visuals.OnJump();
                Jumped?.Invoke();
            }

            // --- Gravity
            if (IsGrounded && verticalVelocity <= 0f)
            {
                verticalVelocity = -groundStickVelocity;
            }
            else
            {
                float g = gravity;
                if (verticalVelocity < 0f) g *= fallGravityMultiplier;
                else if (!jumpHeld) g *= jumpCutGravityMultiplier;
                verticalVelocity = Mathf.Max(verticalVelocity - g * dt, -maxFallSpeed);
            }

            // --- Conveyor belts push Rudolph while he stands on them
            Vector3 push = IsGrounded && currentConveyor != null ? currentConveyor.PushVelocity : Vector3.zero;

            float verticalBeforeMove = verticalVelocity;
            CollisionFlags flags = characterController.Move((planarVelocity + push + Vector3.up * verticalVelocity) * dt);

            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            if ((flags & CollisionFlags.Sides) != 0)
            {
                // Do not keep building speed while pushing into a wall.
                Vector3 actual = characterController.velocity - push;
                actual.y = 0f;
                if (actual.sqrMagnitude < planarVelocity.sqrMagnitude) planarVelocity = actual;
            }

            bool wasGrounded = IsGrounded;
            IsGrounded = characterController.isGrounded;
            if (IsGrounded)
            {
                lastGroundedTime = Time.time;
                if (verticalVelocity <= 0f) jumpConsumed = false;
                if (!wasGrounded) HandleLanding(-verticalBeforeMove);
            }
            ProbeGroundSurface();

            Vector3 horizontal = characterController.velocity;
            horizontal.y = 0f;
            HorizontalSpeed = horizontal.magnitude;

            // --- Ledge mantle: airborne, pushing forward into a wall whose top is within reach
            if (!IsGrounded && !IsSliding && hasMoveInput && knockbackTimer <= 0f && verticalVelocity < 7f)
                TryStartMantle(moveDirection);

            if (visuals != null) visuals.Animate(HorizontalSpeed, runSpeed, IsGrounded, verticalVelocity, dt);

            if (transform.position.y < fallKillHeight && GameManager.Instance != null)
                GameManager.Instance.TriggerGameOver(GameOverReason.Fell);
        }

        // ------------------------------------------------------------------ input

        private void ReadInput(bool hasControl, out Vector3 moveDirection, out bool jumpPressed, out bool sprintHeld, out bool slidePressed)
        {
            moveDirection = Vector3.zero;
            jumpPressed = sprintHeld = slidePressed = false;
            jumpHeld = false;
            if (!hasControl) return;

            if (testInputActive)
            {
                moveDirection = Vector3.ClampMagnitude(new Vector3(testMove.x, 0f, testMove.z), 1f);
                jumpHeld = testJump;
                jumpPressed = testJump && !testJumpPrev;
                sprintHeld = testSprint;
                slidePressed = testSlide && !testSlidePrev;
                testJumpPrev = testJump;
                testSlidePrev = testSlide;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            Vector2 input = ReadMoveInput(keyboard);
            GetMoveBasis(out Vector3 forward, out Vector3 right);
            moveDirection = forward * input.y + right * input.x;
            if (moveDirection.sqrMagnitude > 1f) moveDirection.Normalize();
            jumpHeld = keyboard.spaceKey.isPressed;
            jumpPressed = keyboard.spaceKey.wasPressedThisFrame;
            sprintHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            slidePressed = keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame;
        }

        private static Vector2 ReadMoveInput(Keyboard keyboard)
        {
            float x = 0f, y = 0f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        private void GetMoveBasis(out Vector3 forward, out Vector3 right)
        {
            if (cameraRig != null)
            {
                forward = cameraRig.PlanarForward;
                right = cameraRig.PlanarRight;
                return;
            }
            Transform cam = Camera.main != null ? Camera.main.transform : transform;
            forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            right = Vector3.Cross(Vector3.up, forward);
        }

        // ------------------------------------------------------------------ sprint

        private void UpdateStamina(bool wantsSprint, float dt)
        {
            bool wasSprinting = IsSprinting;
            if (wantsSprint && !IsExhausted && stamina > 0f)
            {
                IsSprinting = true;
                stamina = Mathf.Max(0f, stamina - dt);
                staminaRegenBlockedUntil = Time.time + staminaRegenDelay;
                if (stamina <= 0f) IsExhausted = true;
            }
            else
            {
                IsSprinting = false;
                if (Time.time >= staminaRegenBlockedUntil)
                    stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSecond * dt);
                if (IsExhausted && stamina >= maxStamina * exhaustionRecovery01) IsExhausted = false;
            }
            if (IsSprinting && !wasSprinting && cameraRig != null) cameraRig.AddShake(0.06f);
        }

        private float CurrentSpeedMultiplier()
        {
            float multiplier = 1f;
            for (int i = slowZones.Count - 1; i >= 0; i--)
            {
                if (slowZones[i] == null) { slowZones.RemoveAt(i); continue; }
                multiplier = Mathf.Min(multiplier, slowZones[i].SpeedMultiplier);
            }
            if (stumbleTimer > 0f) multiplier *= stumbleSpeedMultiplier;
            return multiplier;
        }

        // ------------------------------------------------------------------ slide

        private void StartSlide(Vector3 moveDirection)
        {
            Vector3 direction = planarVelocity.sqrMagnitude > 0.1f ? planarVelocity : moveDirection;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) direction = transform.forward;
            slideDirection = direction.normalized;
            slideSpeed = Mathf.Max(HorizontalSpeed, runSpeed) + slideBoost;
            slideTimer = slideDuration;
            IsSliding = true;
            IsSprinting = false;
            SetCrouched(true);
            AudioManager.Play(SfxId.Slide, 0.7f, UnityEngine.Random.Range(0.95f, 1.05f));
            if (visuals != null) visuals.SetSliding(true);
            if (cameraRig != null) cameraRig.AddShake(0.05f);
        }

        private Vector3 UpdateSlide(Vector3 moveDirection, bool hasMoveInput, float dt)
        {
            slideTimer -= dt;
            if (hasMoveInput)
                slideDirection = Vector3.RotateTowards(slideDirection, moveDirection.normalized, Mathf.Deg2Rad * 90f * dt, 0f);

            bool timeUp = slideTimer <= 0f;
            if (timeUp && CanStandUp())
            {
                EndSlide();
                return planarVelocity;
            }
            if (timeUp)
            {
                // Something is overhead: keep crawling (steerable) until Rudolph can stand.
                if (hasMoveInput) slideDirection = moveDirection.normalized;
                slideSpeed = hasMoveInput ? crawlSpeed : 0f;
            }
            else
            {
                slideSpeed = Mathf.Max(crawlSpeed, slideSpeed - slideDeceleration * dt);
            }
            return slideDirection * slideSpeed * (IsStumbling ? stumbleSpeedMultiplier : 1f);
        }

        private void EndSlide()
        {
            IsSliding = false;
            SetCrouched(false);
            if (visuals != null) visuals.SetSliding(false);
        }

        private void SetCrouched(bool crouched)
        {
            if (crouched)
            {
                // A capsule can't be shorter than its diameter (Unity would silently keep it taller),
                // so the radius shrinks with the height while sliding.
                float bottom = standCenter.y - standHeight * 0.5f;
                characterController.radius = Mathf.Min(standRadius, slideHeight * 0.5f);
                characterController.height = slideHeight;
                characterController.center = new Vector3(standCenter.x, bottom + slideHeight * 0.5f, standCenter.z);
            }
            else
            {
                characterController.radius = standRadius;
                characterController.height = standHeight;
                characterController.center = standCenter;
            }
        }

        /// <summary>True when there is room above Rudolph for the full standing collider.</summary>
        private bool CanStandUp()
        {
            float radius = standRadius * 0.9f;
            float bottom = standCenter.y - standHeight * 0.5f;
            Vector3 basePos = transform.position;
            Vector3 p1 = basePos + Vector3.up * (bottom + radius + 0.12f);
            Vector3 p2 = basePos + Vector3.up * (bottom + standHeight - radius);
            return !Physics.CheckCapsule(p1, p2, radius, groundMask, QueryTriggerInteraction.Ignore);
        }

        // ------------------------------------------------------------------ mantle

        private void TryStartMantle(Vector3 moveDirection)
        {
            Vector3 facing = moveDirection;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.01f) return;
            facing.Normalize();

            float radius = characterController.radius;
            Vector3 feet = transform.position + Vector3.up * (characterController.center.y - characterController.height * 0.5f);

            // 1) A wall right in front of the chest.
            Vector3 chest = feet + Vector3.up * 0.9f;
            if (!Physics.Raycast(chest, facing, out RaycastHit wallHit, radius + 0.5f, groundMask, QueryTriggerInteraction.Ignore)) return;
            if (Mathf.Abs(wallHit.normal.y) > 0.3f) return;
            if (wallHit.collider.GetComponentInParent<NoMantle>() != null) return;

            // 2) A flat top within reach, a little way past the wall face.
            Vector3 into = -new Vector3(wallHit.normal.x, 0f, wallHit.normal.z).normalized;
            Vector3 probe = wallHit.point + into * 0.45f;
            probe.y = feet.y + mantleMaxHeight + 0.5f;
            if (!Physics.SphereCast(probe, 0.2f, Vector3.down, out RaycastHit topHit, mantleMaxHeight + 0.5f, groundMask, QueryTriggerInteraction.Ignore)) return;
            if (topHit.normal.y < 0.7f) return;
            if (topHit.collider.GetComponentInParent<NoMantle>() != null) return;
            float rise = topHit.point.y - feet.y;
            if (rise < mantleMinHeight || rise > mantleMaxHeight) return;

            // The ledge must be deep enough to stand on (not a fence rail or a thin post).
            Vector3 deepProbe = wallHit.point + into * 0.9f;
            deepProbe.y = probe.y;
            if (!Physics.SphereCast(deepProbe, 0.2f, Vector3.down, out RaycastHit deepHit, mantleMaxHeight + 0.5f, groundMask, QueryTriggerInteraction.Ignore)) return;
            if (Mathf.Abs(deepHit.point.y - topHit.point.y) > 0.25f) return;

            // 3) Room to stand on top.
            Vector3 target = new Vector3(topHit.point.x, topHit.point.y, topHit.point.z) + into * 0.25f;
            float r = radius * 0.9f;
            Vector3 p1 = target + Vector3.up * (r + 0.08f);
            Vector3 p2 = target + Vector3.up * (standHeight - r);
            if (Physics.CheckCapsule(p1, p2, r, groundMask, QueryTriggerInteraction.Ignore)) return;

            float bottomOffset = standCenter.y - standHeight * 0.5f;
            IsMantling = true;
            mantleT = 0f;
            mantleStart = transform.position;
            mantleEnd = target - Vector3.up * bottomOffset + Vector3.up * 0.02f;
            float exitSpeed = Mathf.Max(new Vector2(planarVelocity.x, planarVelocity.z).magnitude, runSpeed) * mantleExitSpeedFactor;
            mantleExitVelocity = into * exitSpeed;
            verticalVelocity = 0f;
            characterController.enabled = false;
            transform.rotation = Quaternion.LookRotation(into, Vector3.up);
            AudioManager.Play(SfxId.Jump, 0.45f, 0.8f);
            if (visuals != null) visuals.PlayMantle(mantleDuration);
        }

        private void UpdateMantle(float dt)
        {
            mantleT = Mathf.Min(1f, mantleT + dt / mantleDuration);
            // Rise first, then move over the edge.
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(mantleT / 0.6f));
            float over = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((mantleT - 0.3f) / 0.7f));
            Vector3 position = new Vector3(
                Mathf.Lerp(mantleStart.x, mantleEnd.x, over),
                Mathf.Lerp(mantleStart.y, mantleEnd.y + 0.08f, up),
                Mathf.Lerp(mantleStart.z, mantleEnd.z, over));
            transform.position = position;
            HorizontalSpeed = mantleExitVelocity.magnitude;
            if (mantleT < 1f) return;

            IsMantling = false;
            transform.position = mantleEnd;
            characterController.enabled = true;
            planarVelocity = mantleExitVelocity;
            verticalVelocity = -groundStickVelocity;
            IsGrounded = true;
            lastGroundedTime = Time.time;
            jumpConsumed = false;
        }

        // ------------------------------------------------------------------ ground

        private void ProbeGroundSurface()
        {
            IsOnIce = false;
            currentConveyor = null;
            if (!IsGrounded) return;
            float radius = characterController.radius * 0.8f;
            Vector3 origin = transform.position + characterController.center - Vector3.up * (characterController.height * 0.5f - characterController.radius);
            if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, 0.5f, groundMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != cachedGroundCollider)
                {
                    cachedGroundCollider = hit.collider;
                    hit.collider.TryGetComponent(out cachedGroundObstacle);
                }
                if (cachedGroundObstacle != null)
                {
                    IsOnIce = cachedGroundObstacle.Type == ObstacleType.Ice;
                    if (cachedGroundObstacle.Type == ObstacleType.Conveyor) currentConveyor = cachedGroundObstacle;
                }
            }
        }

        private void HandleLanding(float impactSpeed)
        {
            if (impactSpeed > 4f)
                AudioManager.Play(SfxId.Land, Mathf.InverseLerp(4f, 20f, impactSpeed) * 0.7f + 0.2f);
            if (visuals != null) visuals.OnLand(impactSpeed);
            if (cameraRig != null && impactSpeed > 13f) cameraRig.AddShake(Mathf.InverseLerp(13f, 30f, impactSpeed) * 0.35f);
            Landed?.Invoke(impactSpeed);
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Instantly moves Rudolph (used for spawning and checkpoint respawn) and clears motion state.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (IsSliding) EndSlide();
            IsMantling = false;
            characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            characterController.enabled = true;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            stumbleTimer = 0f;
            knockbackTimer = 0f;
            stamina = maxStamina;
            IsExhausted = false;
            slowZones.Clear();
            IsGrounded = false;
            jumpConsumed = false;
            lastJumpPressedTime = -10f;
            if (visuals != null) visuals.ResetPose();
            if (cameraRig != null) cameraRig.SnapBehindTarget();
        }

        /// <summary>Briefly slows Rudolph down (e.g. hit by falling snow or a thrown present).</summary>
        public void Stumble(float duration)
        {
            stumbleTimer = Mathf.Max(stumbleTimer, duration);
            planarVelocity *= 0.4f;
            AudioManager.Play(SfxId.Stumble, 0.9f);
            if (visuals != null) visuals.PlayStumble(duration);
            if (cameraRig != null) cameraRig.AddShake(0.35f);
        }

        /// <summary>Throws Rudolph in a direction (e.g. hit by a swinging hammer). Input is ignored briefly.</summary>
        public void Knockback(Vector3 horizontalVelocity, float upwardVelocity, float stumbleDuration = 0.6f)
        {
            if (IsMantling) return;
            if (IsSliding && CanStandUp()) EndSlide();
            horizontalVelocity.y = 0f;
            planarVelocity = horizontalVelocity;
            verticalVelocity = Mathf.Max(verticalVelocity, upwardVelocity);
            IsGrounded = false;
            jumpConsumed = true;
            knockbackTimer = 0.4f;
            Stumble(stumbleDuration);
            planarVelocity = horizontalVelocity; // Stumble damps velocity; keep the full knock.
        }

        public void EnterSlowZone(ParkourObstacle zone)
        {
            if (zone != null && !slowZones.Contains(zone)) slowZones.Add(zone);
        }

        public void ExitSlowZone(ParkourObstacle zone)
        {
            slowZones.Remove(zone);
        }

        /// <summary>
        /// For automated tests only: replaces keyboard input with a world-space move direction and
        /// held buttons (jump / slide presses are detected on the false → true edge).
        /// </summary>
        public void SetTestInput(Vector3 worldMove, bool jump, bool sprint, bool slide)
        {
            testInputActive = true;
            testMove = worldMove;
            testJump = jump;
            testSprint = sprint;
            testSlide = slide;
        }

        public void ClearTestInput()
        {
            testInputActive = false;
            testMove = Vector3.zero;
            testJump = testJumpPrev = testSprint = testSlide = testSlidePrev = false;
        }
    }
}
