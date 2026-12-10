using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Procedural run cycle for the primitive-built Santa: swinging legs and arms, belly bob, hat wobble,
    /// arms reaching forward when he is close, arms raised when he catches Rudolph, slumped when Rudolph escapes.
    /// </summary>
    public class SantaVisuals : MonoBehaviour
    {
        [Header("Rig")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Transform body;
        [SerializeField] private Transform legLeft;
        [SerializeField] private Transform legRight;
        [SerializeField] private Transform armLeft;
        [SerializeField] private Transform armRight;
        [SerializeField] private Transform hat;

        [Header("Motion")]
        [SerializeField] private float strideRadiansPerMeter = 1.9f;
        [SerializeField] private float legSwingDegrees = 42f;
        [SerializeField] private float armSwingDegrees = 38f;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float referenceSpeed = 7f;

        private Vector3 modelBasePosition;
        private Quaternion bodyBaseRotation;
        private float phase;
        private bool catching;
        private bool defeated;
        private bool initialized;
        private int lungePhase; // 0 none, 1 wind-up, 2 lunging
        private float throwTimer;
        private int hookPhase; // 0 none, 1 wind-up, 2 thrown
        private const float ThrowDuration = 0.5f;

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (modelRoot == null) modelRoot = transform;
            modelBasePosition = modelRoot.localPosition;
            bodyBaseRotation = body != null ? body.localRotation : Quaternion.identity;
        }

        public void Animate(float speed, float verticalVelocity, float reach01, float dt)
        {
            Initialize();
            bool airborne = Mathf.Abs(verticalVelocity) > 2.5f;
            float speed01 = Mathf.Clamp01(speed / referenceSpeed);
            phase += speed * strideRadiansPerMeter * dt;

            float swing = Mathf.Sin(phase) * legSwingDegrees * speed01;
            float legL = airborne ? -35f : swing;
            float legR = airborne ? 25f : -swing;

            float armSwing = Mathf.Sin(phase) * armSwingDegrees * speed01;
            float armL = -armSwing;
            float armR = armSwing;

            // Reaching for Rudolph when close: both arms forward with a grabby wiggle.
            float reachAngle = -85f + Mathf.Sin(Time.time * 14f) * 8f;
            armL = Mathf.Lerp(armL, reachAngle, reach01);
            armR = Mathf.Lerp(armR, -85f - Mathf.Sin(Time.time * 14f) * 8f, reach01);

            float lean = 8f * speed01 + reach01 * 6f;

            // Lunge: wind-up raises both arms high and leans back, the lunge itself dives forward arms-out.
            if (lungePhase == 1)
            {
                armL = armR = -150f + Mathf.Sin(Time.time * 30f) * 6f;
                lean = -12f;
            }
            else if (lungePhase == 2)
            {
                armL = armR = -95f;
                lean = 32f;
            }

            // Candy-cane hook: right arm cocked high and twirling during the wind-up, then pointed at Rudolph.
            if (hookPhase == 1)
            {
                armR = -165f + Mathf.Sin(Time.time * 26f) * 10f;
                lean = -8f;
            }
            else if (hookPhase == 2)
            {
                armR = -95f;
            }

            // Present throw: right arm winds back overhead, then whips forward.
            if (throwTimer > 0f)
            {
                throwTimer -= dt;
                float t = 1f - throwTimer / ThrowDuration;
                armR = t < 0.45f ? Mathf.Lerp(armR, -170f, t / 0.45f) : Mathf.Lerp(-170f, -40f, (t - 0.45f) / 0.55f);
            }

            if (catching)
            {
                armL = armR = -160f;
                lean = -5f;
            }
            if (defeated)
            {
                armL = armR = 8f;
                lean = 25f;
            }

            Rotate(legLeft, legL, dt);
            Rotate(legRight, legR, dt);
            Rotate(armLeft, armL, dt, -12f);
            Rotate(armRight, armR, dt, 12f);

            float bob = Mathf.Abs(Mathf.Sin(phase)) * bobHeight * speed01;
            modelRoot.localPosition = modelBasePosition + Vector3.up * bob;
            if (body != null)
            {
                Quaternion target = bodyBaseRotation * Quaternion.Euler(lean, 0f, Mathf.Sin(phase) * 4f * speed01);
                body.localRotation = Quaternion.Slerp(body.localRotation, target, 1f - Mathf.Exp(-10f * dt));
            }
            if (hat != null)
                hat.localRotation = Quaternion.Euler(-10f * speed01, 0f, Mathf.Sin(phase * 0.5f) * 10f * speed01 + 12f);
        }

        private static void Rotate(Transform limb, float pitch, float dt, float roll = 0f)
        {
            if (limb == null) return;
            Quaternion target = Quaternion.Euler(pitch, 0f, roll);
            limb.localRotation = Quaternion.Slerp(limb.localRotation, target, 1f - Mathf.Exp(-16f * dt));
        }

        public void PlayCatch() => catching = true;

        /// <summary>0 = no lunge, 1 = wind-up (telegraph), 2 = lunging forward.</summary>
        public void SetLungePhase(int phase) => lungePhase = phase;

        public void PlayThrow() => throwTimer = ThrowDuration;

        /// <summary>0 = no hook, 1 = wind-up (telegraph), 2 = hook out.</summary>
        public void SetHookPhase(int phase) => hookPhase = phase;

        public void SetDefeated(bool value) => defeated = value;

        public void ResetPose()
        {
            Initialize();
            catching = false;
            defeated = false;
            lungePhase = 0;
            hookPhase = 0;
            throwTimer = 0f;
            modelRoot.localPosition = modelBasePosition;
            if (body != null) body.localRotation = bodyBaseRotation;
        }
    }
}
