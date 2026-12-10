using System;
using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Santa's candy-cane hook (mid-range attack). Driven by <see cref="SantaChaser"/>:
    /// Aiming  - a red warning strip on the ground runs from Santa toward Rudolph and follows him.
    /// Flying  - the aim locks; the hook flies along the line about 1 m above Rudolph's feet, with a rope back to Santa's hand.
    /// Reeling - after a hit, a wall or its maximum range, the hook is pulled back and hidden.
    /// A hit yanks Rudolph back toward Santa. Because the hook flies 1 m up, a jump clears it and a slide ducks under it;
    /// stepping off the locked line avoids it too.
    /// </summary>
    public class CandyCaneHook : MonoBehaviour
    {
        public enum Phase { Idle, Aiming, Flying, Reeling }

        [SerializeField] private Transform head;
        [SerializeField] private Transform rope;
        [SerializeField] private Transform warningLine;
        [SerializeField] private float speed = 28f;
        [Tooltip("How far past the locked aim point the hook keeps flying.")]
        [SerializeField] private float extraRange = 4f;
        [Tooltip("Height above Rudolph's feet the hook flies at.")]
        [SerializeField] private float aimHeight = 1f;
        [Tooltip("Horizontal distance from Rudolph's centre that counts as a hit.")]
        [SerializeField] private float hitRadius = 0.75f;
        [SerializeField] private float pullSpeed = 8f;
        [SerializeField] private float pullUp = 3f;
        [SerializeField] private float stumbleDuration = 0.6f;
        [SerializeField] private float reelDuration = 0.3f;

        /// <summary>Raised when the hook catches Rudolph.</summary>
        public event Action Hooked;

        public Phase State { get; private set; } = Phase.Idle;
        public bool IsBusy => State != Phase.Idle;
        /// <summary>World position of the hook's tip while it is out.</summary>
        public Vector3 TipPosition => tip;

        private const int EnvironmentMask = ~((1 << 8) | (1 << 9) | (1 << 2)); // not Player, Decor or Ignore Raycast

        private Transform hand;
        private Transform santa;
        private RudolphController target;
        private Vector3 aimPoint;
        private Vector3 direction;
        private Vector3 tip;
        private Vector3 reelFrom;
        private float distanceToAim;
        private float travelled;
        private float maxRange;
        private float reelTimer;
        private float aimTimer;
        private Vector3 lineScale = Vector3.one;
        private bool initialized;

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (warningLine != null) lineScale = warningLine.localScale;
            SetVisible(false, false);
        }

        /// <summary>Starts the telegraph: the warning strip tracks Rudolph until <see cref="Throw"/>.</summary>
        public void BeginAim(Transform santaRoot, Transform throwHand, RudolphController rudolph)
        {
            Initialize();
            santa = santaRoot;
            hand = throwHand != null ? throwHand : santaRoot;
            target = rudolph;
            State = Phase.Aiming;
            aimTimer = 0f;
            UpdateAimPoint();
            SetVisible(false, true);
            DrawWarningLine(aimPoint + direction * extraRange);
        }

        /// <summary>Locks the aim and launches the hook along the warning line.</summary>
        public void Throw()
        {
            if (State != Phase.Aiming) return;
            UpdateAimPoint();
            tip = hand.position;
            Vector3 toAim = aimPoint - tip;
            distanceToAim = toAim.magnitude;
            direction = distanceToAim > 0.01f ? toAim / distanceToAim : santa.forward;
            maxRange = distanceToAim + extraRange;
            travelled = 0f;
            State = Phase.Flying;
            SetVisible(true, true);
            DrawWarningLine(tip + direction * maxRange);
        }

        /// <summary>Hides the hook immediately (chase reset, game over).</summary>
        public void Cancel()
        {
            Initialize();
            State = Phase.Idle;
            SetVisible(false, false);
        }

        /// <summary>
        /// Aims where Rudolph will be when the hook arrives (his current planar velocity, up to 1 s ahead),
        /// so running straight away doesn't escape it: he has to jump, slide or change direction.
        /// </summary>
        private void UpdateAimPoint()
        {
            Vector3 from = hand != null ? hand.position : santa.position;
            Vector3 feet = target.transform.position;
            Vector3 velocity = target.PlanarVelocity;
            float leadTime = 0f;
            for (int i = 0; i < 3; i++)
                leadTime = Mathf.Min(1f, Vector3.Distance(from, feet + velocity * leadTime) / speed);
            aimPoint = feet + velocity * leadTime + Vector3.up * aimHeight;
            Vector3 d = aimPoint - from;
            direction = d.sqrMagnitude > 0.0001f ? d.normalized : santa.forward;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || State == Phase.Idle) return;
            if (target == null || santa == null) { Cancel(); return; }

            switch (State)
            {
                case Phase.Aiming:
                    aimTimer += dt;
                    UpdateAimPoint();
                    DrawWarningLine(aimPoint + direction * extraRange);
                    if (warningLine != null)
                    {
                        float pulse = 0.75f + 0.25f * Mathf.Sin(aimTimer * 30f);
                        warningLine.localScale = new Vector3(lineScale.x * pulse, warningLine.localScale.y, warningLine.localScale.z);
                    }
                    break;

                case Phase.Flying:
                    float step = speed * dt;
                    // Past the aim point the hook flies level, so it stays at the height Rudolph has to clear.
                    if (travelled >= distanceToAim && Mathf.Abs(direction.y) > 0.001f)
                    {
                        direction.y = 0f;
                        direction.Normalize();
                    }
                    if (Physics.Raycast(tip, direction, out RaycastHit wall, step, EnvironmentMask, QueryTriggerInteraction.Ignore))
                    {
                        tip = wall.point;
                        StartReel();
                        break;
                    }
                    tip += direction * step;
                    travelled += step;
                    if (CheckHit()) break;
                    if (travelled >= maxRange) StartReel();
                    break;

                case Phase.Reeling:
                    reelTimer += dt;
                    tip = Vector3.Lerp(reelFrom, hand.position, Mathf.Clamp01(reelTimer / reelDuration));
                    if (reelTimer >= reelDuration) Cancel();
                    break;
            }
        }

        private bool CheckHit()
        {
            Vector3 feet = target.transform.position;
            Vector2 offset = new Vector2(tip.x - feet.x, tip.z - feet.z);
            if (offset.magnitude > hitRadius) return false;
            float relative = tip.y - feet.y;
            if (relative < 0.15f || relative > target.ColliderHeight + 0.05f) return false; // jumped over or slid under

            Vector3 pull = santa.position - feet;
            pull.y = 0f;
            pull = pull.sqrMagnitude > 0.01f ? pull.normalized : -direction;
            target.Knockback(pull * pullSpeed, pullUp, stumbleDuration);
            AudioManager.Play(SfxId.Whip, 1f, 0.8f);
            Hooked?.Invoke();
            StartReel();
            return true;
        }

        private void StartReel()
        {
            State = Phase.Reeling;
            reelTimer = 0f;
            reelFrom = tip;
            if (warningLine != null) warningLine.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (State != Phase.Flying && State != Phase.Reeling) return;
            Vector3 from = hand.position;
            if (head != null)
            {
                head.position = tip;
                Vector3 flat = direction;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            }
            if (rope != null)
            {
                Vector3 span = tip - from;
                float length = span.magnitude;
                rope.position = from + span * 0.5f;
                if (length > 0.001f) rope.rotation = Quaternion.LookRotation(span / length, Vector3.up);
                rope.localScale = new Vector3(rope.localScale.x, rope.localScale.y, Mathf.Max(0.01f, length));
            }
        }

        private void DrawWarningLine(Vector3 end)
        {
            if (warningLine == null) return;
            Vector3 start = santa.position + Vector3.up * 0.06f;
            float groundY = target.transform.position.y + 0.06f;
            end.y = groundY;
            Vector3 span = end - start;
            float length = span.magnitude;
            if (length < 0.01f) return;
            warningLine.position = start + span * 0.5f;
            warningLine.rotation = Quaternion.LookRotation(span / length, Vector3.up);
            warningLine.localScale = new Vector3(warningLine.localScale.x, lineScale.y, length);
        }

        private void SetVisible(bool hookVisible, bool lineVisible)
        {
            if (head != null) head.gameObject.SetActive(hookVisible);
            if (rope != null) rope.gameObject.SetActive(hookVisible);
            if (warningLine != null)
            {
                warningLine.gameObject.SetActive(lineVisible);
                if (lineVisible) warningLine.localScale = new Vector3(lineScale.x, lineScale.y, warningLine.localScale.z);
            }
        }
    }
}
