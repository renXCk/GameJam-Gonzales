using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Santa, the visible physical pursuer. He runs along the breadcrumb trail of Rudolph's actual path,
    /// so he jumps the same gaps and climbs the same ledges.
    /// - His base speed rises at every checkpoint and, from the middle of the level, beats Rudolph's plain run:
    ///   the player has to sprint, slide and take clean lines to stay ahead.
    /// - Rubber band: beyond the leash distance he speeds up to stay in the chase.
    /// - Lunge: when very close he winds up ("HO HO!", arms raised) and then dives forward in a short burst.
    /// - Candy-cane hook: at mid range (6-12 m) he telegraphs a red line, then throws a hook that yanks Rudolph back.
    ///   Jumping, sliding or stepping off the line dodges it.
    /// - Present throw: when far behind he lobs a present at where Rudolph is heading; a hit makes Rudolph stumble.
    /// - Difficulty (Settings) picks a <see cref="SantaTuning"/>: speed, leash, lunge, throw rate and the hook.
    /// Reaching the catch distance ends the run.
    /// </summary>
    public class SantaChaser : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RudolphController target;
        [SerializeField] private SantaVisuals visuals;
        [SerializeField] private ThirdPersonCamera cameraRig;
        [SerializeField] private Transform throwHand;
        [SerializeField] private ThrownPresent[] presentPool = new ThrownPresent[0];
        [SerializeField] private CandyCaneHook hook;

        [Header("Speed")]
        // Catch-up speed, leash, grace and lunge/hook numbers come from SantaTuning (per difficulty).
        [Tooltip("Chase speed (Normal difficulty) while within the leash. Overridden per section by checkpoints.")]
        [SerializeField] private float baseSpeed = 7.2f;
        [SerializeField] private float speedChangeRate = 8f;

        [Header("Distances")]
        [SerializeField] private float catchDistance = 1.4f;
        [Tooltip("Path distance at which danger feedback (HUD, heartbeat, camera) begins.")]
        [SerializeField] private float dangerDistance = 20f;
        [SerializeField] private float trailRecordSpacing = 0.3f;

        [Header("Lunge")]
        [SerializeField] private float lungeWindup = 0.45f;
        [SerializeField] private float lungeDuration = 0.8f;

        [Header("Present Throw")]
        [SerializeField] private float throwMinGap = 14f;
        [SerializeField] private float throwIntervalMin = 5f;
        [SerializeField] private float throwIntervalMax = 7f;
        [SerializeField] private float throwFlightTime = 1.1f;
        [Tooltip("How far ahead (seconds of Rudolph's velocity) Santa aims.")]
        [SerializeField] private float throwLeadTime = 1.1f;

        [Header("Candy-Cane Hook")]
        [SerializeField] private float hookMinGap = 6f;
        [SerializeField] private float hookMaxGap = 12f;
        [SerializeField] private float hookMaxHeightDifference = 2.5f;

        [Header("Feedback")]
        [SerializeField] private float laughDangerThreshold = 0.65f;
        [SerializeField] private float laughCooldown = 8f;

        private enum LungeState { None, Windup, Lunging }

        private const int SightMask = ~((1 << 8) | (1 << 9) | (1 << 2)); // not Player, Decor or Ignore Raycast

        /// <summary>Normal-difficulty base speed; the effective speed is multiplied by the difficulty.</summary>
        public float BaseSpeed
        {
            get => baseSpeed;
            set => baseSpeed = Mathf.Max(0f, value);
        }

        /// <summary>Base speed after the difficulty multiplier.</summary>
        public float EffectiveBaseSpeed => baseSpeed * SpeedMultiplier;
        /// <summary>Difficulty for this run (0 Easy, 1 Normal, 2 Hard), read from Settings when the level loads.</summary>
        public int Difficulty { get; set; } = 1;
        /// <summary>Per-difficulty numbers for the current <see cref="Difficulty"/>.</summary>
        public SantaTuning Tuning => SantaTuning.For(Difficulty);
        public float SpeedMultiplier => Tuning.SpeedMultiplier;
        /// <summary>Distance along Rudolph's path between Santa and Rudolph (metres).</summary>
        public float Gap { get; private set; }
        /// <summary>0 = safe, 1 = about to be caught.</summary>
        public float Danger01 { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float DangerDistance => dangerDistance;
        public bool IsLungeWindup => lunge == LungeState.Windup;
        public bool IsLunging => lunge == LungeState.Lunging;
        public int PresentsThrown { get; private set; }
        public int LungesStarted { get; private set; }
        public bool IsHookWindup => hookWindupTimer > 0f;
        public bool IsHookFlying => hook != null && hook.State == CandyCaneHook.Phase.Flying;
        public bool IsHookBusy => HookBusy;
        /// <summary>Where the hook's tip is (only meaningful while <see cref="IsHookFlying"/>).</summary>
        public Vector3 HookTip => hook != null ? hook.TipPosition : transform.position;
        public int HooksThrown { get; private set; }
        public int HookHits { get; private set; }

        private readonly PursuitTrail trail = new PursuitTrail();
        private float distanceAlong;
        private float lastHeight;
        private float laughTimer;
        private bool initialized;
        private float graceTimer;
        private LungeState lunge;
        private float lungeTimer;
        private float lungeCooldownTimer;
        private float throwTimer;
        private float hookCooldownTimer;
        private float hookWindupTimer;

        private void Awake()
        {
            SettingsManager.EnsureLoaded();
            Difficulty = SettingsManager.Difficulty;
            if (visuals == null) visuals = GetComponentInChildren<SantaVisuals>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<ThirdPersonCamera>();
            if (target == null) target = FindAnyObjectByType<RudolphController>();
            if (hook != null) hook.Hooked += HandleHooked;
            if (target == null)
            {
                Debug.LogError("SantaChaser has no RudolphController target.", this);
                enabled = false;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.StateChanged += HandleGameStateChanged;
            if (!initialized && target != null) ResetChase(transform.position);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.StateChanged -= HandleGameStateChanged;
            if (hook != null) hook.Hooked -= HandleHooked;
        }

        /// <summary>Places Santa at <paramref name="santaPosition"/> and seeds a straight trail to Rudolph.</summary>
        public void ResetChase(Vector3 santaPosition)
        {
            if (target == null) return;
            initialized = true;
            trail.Clear();
            Vector3 targetPosition = target.transform.position;
            float straight = Vector3.Distance(santaPosition, targetPosition);
            int steps = Mathf.Max(1, Mathf.CeilToInt(straight / 1.5f));
            for (int i = 0; i <= steps; i++) trail.Add(Vector3.Lerp(santaPosition, targetPosition, (float)i / steps));

            distanceAlong = 0f;
            CurrentSpeed = 0f;
            laughTimer = laughCooldown * 0.5f;
            SantaTuning tuning = Tuning;
            graceTimer = tuning.GraceDuration;
            lunge = LungeState.None;
            lungeCooldownTimer = 0f;
            throwTimer = NextThrowInterval() * 0.5f;
            hookCooldownTimer = tuning.HookCooldown * 0.5f;
            hookWindupTimer = 0f;
            foreach (ThrownPresent present in presentPool)
                if (present != null) present.Cancel();
            if (hook != null) hook.Cancel();

            transform.position = santaPosition;
            lastHeight = santaPosition.y;
            Vector3 look = targetPosition - santaPosition;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            UpdateGap();
            Danger01 = 0f;
            if (visuals != null) visuals.ResetPose();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || target == null) return;

            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;
            if (state != GameState.GameOver) RecordTrail();

            bool chasing = state == GameState.Playing;
            if (chasing)
            {
                UpdateGap();
                graceTimer -= dt;
                SantaTuning tuning = Tuning;
                UpdateLunge(dt, tuning);
                UpdateHook(dt, tuning);
                UpdateThrow(dt);

                float effectiveBase = EffectiveBaseSpeed;
                float desiredSpeed = effectiveBase;
                if (Gap > tuning.LeashDistance)
                    desiredSpeed = Mathf.Lerp(effectiveBase, Mathf.Max(effectiveBase, tuning.CatchUpSpeed),
                        Mathf.Clamp01((Gap - tuning.LeashDistance) / 6f));
                float changeRate = speedChangeRate;
                if (lunge == LungeState.Lunging)
                {
                    desiredSpeed = effectiveBase + tuning.LungeSpeedBonus;
                    changeRate = 40f;
                }
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, desiredSpeed, changeRate * dt);
                distanceAlong += CurrentSpeed * dt;
            }
            else
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, 20f * dt);
            }

            Vector3 position = SamplePath(distanceAlong, out Vector3 tangent);
            transform.position = position;
            tangent.y = 0f;
            if (tangent.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-10f * dt));
            }
            float verticalVelocity = (position.y - lastHeight) / dt;
            lastHeight = position.y;

            UpdateGap();
            Danger01 = chasing ? 1f - Mathf.InverseLerp(catchDistance, dangerDistance, Gap) : 0f;

            if (chasing)
            {
                Vector3 toTarget = target.transform.position - position;
                float horizontal = new Vector2(toTarget.x, toTarget.z).magnitude;
                if ((horizontal <= catchDistance && Mathf.Abs(toTarget.y) < 1.8f) || Gap <= catchDistance)
                {
                    Catch();
                }
                else
                {
                    laughTimer -= dt;
                    if (Danger01 >= laughDangerThreshold && laughTimer <= 0f && lunge == LungeState.None && !IsHookWindup)
                    {
                        AudioManager.Play(SfxId.SantaLaugh, 0.8f);
                        laughTimer = laughCooldown;
                    }
                }
                AudioManager.Instance.SetDanger(Danger01);
                if (cameraRig != null) cameraRig.Danger = Danger01;
            }

            if (visuals != null)
            {
                visuals.SetHookPhase(IsHookWindup ? 1 : hook != null && hook.IsBusy ? 2 : 0);
                visuals.Animate(CurrentSpeed, verticalVelocity, Mathf.InverseLerp(0.55f, 0.9f, Danger01), dt);
            }

            float removed = trail.TrimBefore(distanceAlong);
            distanceAlong -= removed;
        }

        private bool HookBusy => hookWindupTimer > 0f || (hook != null && hook.IsBusy);

        private void UpdateLunge(float dt, SantaTuning tuning)
        {
            switch (lunge)
            {
                case LungeState.None:
                    lungeCooldownTimer -= dt;
                    if (tuning.LungeEnabled && graceTimer <= 0f && lungeCooldownTimer <= 0f && !HookBusy &&
                        Gap < tuning.LungeTriggerGap)
                    {
                        lunge = LungeState.Windup;
                        lungeTimer = lungeWindup;
                        LungesStarted++;
                        AudioManager.Play(SfxId.SantaLaugh, 1f, 1.15f);
                        if (visuals != null) visuals.SetLungePhase(1);
                    }
                    break;
                case LungeState.Windup:
                    lungeTimer -= dt;
                    if (lungeTimer <= 0f)
                    {
                        lunge = LungeState.Lunging;
                        lungeTimer = lungeDuration;
                        if (visuals != null) visuals.SetLungePhase(2);
                        if (cameraRig != null) cameraRig.AddShake(0.25f);
                    }
                    break;
                case LungeState.Lunging:
                    lungeTimer -= dt;
                    if (lungeTimer <= 0f) EndLunge();
                    break;
            }
        }

        private void EndLunge()
        {
            lunge = LungeState.None;
            lungeCooldownTimer = Tuning.LungeCooldown;
            if (visuals != null) visuals.SetLungePhase(0);
        }

        private float NextThrowInterval()
        {
            return Random.Range(throwIntervalMin, throwIntervalMax) * Tuning.ThrowIntervalScale;
        }

        private void UpdateHook(float dt, SantaTuning tuning)
        {
            if (hook == null) return;
            if (hookWindupTimer > 0f)
            {
                hookWindupTimer -= dt;
                if (hookWindupTimer <= 0f)
                {
                    hookWindupTimer = 0f;
                    hook.Throw();
                    AudioManager.Play(SfxId.Whip, 0.9f, 1.2f);
                    HooksThrown++;
                }
                return;
            }
            if (hook.IsBusy) return;
            hookCooldownTimer -= dt;
            if (!tuning.HookEnabled || graceTimer > 0f || hookCooldownTimer > 0f || lunge != LungeState.None) return;
            if (Gap < hookMinGap || Gap > hookMaxGap) return;
            TryHook();
        }

        /// <summary>
        /// Starts the hook wind-up if Rudolph is in range and in sight. Ignores the gap window and cooldown
        /// (used directly by tests). Returns false on Easy, when busy, or when there is no clear line.
        /// </summary>
        public bool TryHook()
        {
            SantaTuning tuning = Tuning;
            if (hook == null || !tuning.HookEnabled || HookBusy || lunge != LungeState.None || target == null) return false;

            Vector3 santaPos = transform.position;
            Vector3 rudolphPos = target.transform.position;
            if (Mathf.Abs(rudolphPos.y - santaPos.y) > hookMaxHeightDifference) return false;
            if (Vector3.Distance(santaPos, rudolphPos) > tuning.HookRange) return false;

            Vector3 eye = santaPos + Vector3.up * 1.5f;
            Vector3 chest = rudolphPos + Vector3.up * 0.8f;
            if (Physics.Linecast(eye, chest, SightMask, QueryTriggerInteraction.Ignore)) return false;

            hookWindupTimer = tuning.HookWindup;
            hookCooldownTimer = tuning.HookCooldown;
            hook.BeginAim(transform, throwHand, target);
            AudioManager.Play(SfxId.SantaLaugh, 0.9f, 0.85f);
            return true;
        }

        private void HandleHooked()
        {
            HookHits++;
            // A yank pulls Rudolph into lunge range: give him a moment to recover first.
            lungeCooldownTimer = Mathf.Max(lungeCooldownTimer, 1.5f);
            if (cameraRig != null) cameraRig.AddShake(0.3f);
        }

        private void CancelHook()
        {
            hookWindupTimer = 0f;
            if (hook != null) hook.Cancel();
        }

        private void UpdateThrow(float dt)
        {
            if (presentPool == null || presentPool.Length == 0 || graceTimer > 0f) return;
            if (Gap < throwMinGap)
            {
                // Only counts down while Santa is actually far behind.
                throwTimer = Mathf.Max(throwTimer, 1.5f);
                return;
            }
            throwTimer -= dt;
            if (throwTimer > 0f) return;
            throwTimer = TryThrow() ? NextThrowInterval() : 1f;
        }

        /// <summary>Lobs a present at Rudolph's predicted position. Returns false if no free present or no safe landing spot.</summary>
        public bool TryThrow()
        {
            ThrownPresent present = null;
            foreach (ThrownPresent candidate in presentPool)
            {
                if (candidate != null && !candidate.InFlight)
                {
                    present = candidate;
                    break;
                }
            }
            if (present == null) return false;

            Vector3 rudolph = target.transform.position;
            Vector3 lead = target.PlanarVelocity * throwLeadTime;
            if (!FindLanding(rudolph + lead, rudolph.y, out Vector3 landing) &&
                !FindLanding(rudolph + lead * 0.5f, rudolph.y, out landing) &&
                !FindLanding(rudolph, rudolph.y, out landing))
                return false;

            Vector3 from = throwHand != null ? throwHand.position : transform.position + Vector3.up * 2.2f;
            SantaTuning tuning = Tuning;
            present.Launch(from, landing, throwFlightTime, tuning.PresentStumble, tuning.PresentRadius);
            PresentsThrown++;
            if (visuals != null) visuals.PlayThrow();
            AudioManager.Play(SfxId.Throw, 0.8f);
            return true;
        }

        private static bool FindLanding(Vector3 point, float referenceHeight, out Vector3 landing)
        {
            const int mask = ~((1 << 8) | (1 << 2)); // ignore the Player and Ignore Raycast layers
            Vector3 origin = new Vector3(point.x, referenceHeight + 4f, point.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 9f, mask, QueryTriggerInteraction.Ignore) &&
                hit.normal.y > 0.7f)
            {
                landing = hit.point + Vector3.up * 0.03f;
                return true;
            }
            landing = point;
            return false;
        }

        private void RecordTrail()
        {
            Vector3 point = target.transform.position;
            if ((point - trail.LastPoint).sqrMagnitude >= trailRecordSpacing * trailRecordSpacing)
                trail.Add(point);
        }

        private Vector3 SamplePath(float distance, out Vector3 tangent)
        {
            if (distance <= trail.Length) return trail.Sample(distance, out tangent);

            // Past the last breadcrumb: head straight for Rudolph's current position.
            Vector3 last = trail.LastPoint;
            Vector3 toTarget = target.transform.position - last;
            float length = toTarget.magnitude;
            if (length < 0.001f)
            {
                tangent = transform.forward;
                return last;
            }
            tangent = toTarget / length;
            return last + tangent * Mathf.Min(distance - trail.Length, length);
        }

        private void UpdateGap()
        {
            float pathToRudolph = trail.Length + Vector3.Distance(trail.LastPoint, target.transform.position);
            Gap = Mathf.Max(0f, pathToRudolph - distanceAlong);
        }

        private void Catch()
        {
            Danger01 = 1f;
            if (lunge != LungeState.None) EndLunge();
            CancelHook();
            if (visuals != null) visuals.PlayCatch();
            if (GameManager.Instance != null) GameManager.Instance.TriggerGameOver(GameOverReason.Caught);
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.Playing)
            {
                AudioManager.Instance.SetDanger(0f);
                if (cameraRig != null) cameraRig.Danger = 0f;
                if (state != GameState.Paused)
                {
                    if (lunge != LungeState.None) EndLunge();
                    CancelHook();
                }
            }
            if (visuals != null) visuals.SetDefeated(state == GameState.Won);
        }

        /// <summary>Test hook: lets automated tests skip the post-countdown grace period.</summary>
        public void SkipGraceForTests() => graceTimer = 0f;
    }
}
