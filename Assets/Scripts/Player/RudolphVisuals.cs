using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Procedural animation for the primitive-built Rudolph model: trotting legs, body bob,
    /// jump / fall poses, landing squash, stumble wobble, tail wag and the pulsing red nose.
    /// Used both by the playable character and by the main-menu display model.
    /// </summary>
    public class RudolphVisuals : MonoBehaviour
    {
        [Header("Rig")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [SerializeField] private Transform legFrontLeft;
        [SerializeField] private Transform legFrontRight;
        [SerializeField] private Transform legBackLeft;
        [SerializeField] private Transform legBackRight;
        [SerializeField] private Transform tail;
        [SerializeField] private Light noseLight;

        [Header("Motion")]
        [SerializeField] private float strideRadiansPerMeter = 2.4f;
        [SerializeField] private float legSwingDegrees = 40f;
        [SerializeField] private float runBobHeight = 0.08f;
        [SerializeField] private float noseBaseIntensity = 2.5f;

        private Vector3 modelBasePosition;
        private Quaternion bodyBaseRotation;
        private Quaternion headBaseRotation;
        private float stridePhase;
        private float squash;
        private float stumbleTimer;
        private float stumbleDuration;
        private float idleTime;
        private bool celebrating;
        private bool caught;
        private bool sliding;
        private float slideBlend;
        private float mantleTimer;
        private float mantleDuration;
        private bool initialized;

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (modelRoot == null) modelRoot = transform;
            modelBasePosition = modelRoot.localPosition;
            bodyBaseRotation = body != null ? body.localRotation : Quaternion.identity;
            headBaseRotation = head != null ? head.localRotation : Quaternion.identity;
            // Use the intensity authored on the light itself as the pulse base.
            if (noseLight != null && noseLight.intensity > 0f) noseBaseIntensity = noseLight.intensity;
        }

        /// <summary>Call once per frame with the character's current motion.</summary>
        public void Animate(float horizontalSpeed, float runSpeed, bool grounded, float verticalVelocity, float dt)
        {
            Initialize();
            idleTime += dt;
            float speed01 = runSpeed > 0f ? Mathf.Clamp01(horizontalSpeed / runSpeed) : 0f;
            float time = Time.time;

            float frontLeft, frontRight, backLeft, backRight;
            float bob = 0f;
            float bodyPitch = 0f;

            if (grounded)
            {
                stridePhase += horizontalSpeed * strideRadiansPerMeter * dt;
                float swing = Mathf.Sin(stridePhase) * legSwingDegrees * Mathf.Clamp01(speed01 * 1.5f);
                // Trot gait: diagonal pairs move together.
                frontLeft = swing;
                backRight = swing;
                frontRight = -swing;
                backLeft = -swing;
                bob = Mathf.Abs(Mathf.Sin(stridePhase)) * runBobHeight * speed01;
                bodyPitch = Mathf.Sin(stridePhase * 2f) * 3f * speed01;
            }
            else
            {
                // Rising: legs tucked, nose up. Falling: legs reach down for the landing.
                float rising = Mathf.Clamp01(verticalVelocity / 8f);
                float tuck = Mathf.Lerp(20f, 50f, rising);
                frontLeft = frontRight = -tuck;
                backLeft = backRight = tuck;
                bodyPitch = Mathf.Clamp(-verticalVelocity * 1.8f, -18f, 18f);
            }

            // Slide: tucked low, front legs stretched forward, back legs trailing.
            slideBlend = Mathf.MoveTowards(slideBlend, sliding ? 1f : 0f, dt * 8f);
            if (slideBlend > 0f)
            {
                frontLeft = Mathf.Lerp(frontLeft, -75f, slideBlend);
                frontRight = Mathf.Lerp(frontRight, -70f, slideBlend);
                backLeft = Mathf.Lerp(backLeft, 70f, slideBlend);
                backRight = Mathf.Lerp(backRight, 75f, slideBlend);
                bodyPitch = Mathf.Lerp(bodyPitch, 6f, slideBlend);
                bob = Mathf.Lerp(bob, -0.38f, slideBlend);
            }

            // Mantle: front legs reach up and over the ledge, body pitched up.
            if (mantleTimer > 0f)
            {
                mantleTimer -= dt;
                float k = Mathf.Sin(Mathf.Clamp01(1f - mantleTimer / mantleDuration) * Mathf.PI);
                frontLeft = frontRight = Mathf.Lerp(frontLeft, -85f, k);
                backLeft = backRight = Mathf.Lerp(backLeft, 35f, k);
                bodyPitch = Mathf.Lerp(bodyPitch, -30f, k);
            }

            SetLeg(legFrontLeft, frontLeft, dt);
            SetLeg(legFrontRight, frontRight, dt);
            SetLeg(legBackLeft, backLeft, dt);
            SetLeg(legBackRight, backRight, dt);

            // Celebration hop
            if (celebrating) bob += Mathf.Abs(Mathf.Sin(time * 7f)) * 0.35f;

            // Landing squash
            squash = Mathf.MoveTowards(squash, 0f, dt * 2.5f);
            float stretch = squash * 0.5f;
            float slideSquash = slideBlend * 0.22f;
            modelRoot.localScale = new Vector3(1f + stretch, 1f - squash - slideSquash, 1f + stretch + slideSquash * 0.5f);
            modelRoot.localPosition = modelBasePosition + Vector3.up * bob;

            // Body: pitch with motion, wobble when stumbling, roll over when caught
            float roll = 0f;
            if (stumbleTimer > 0f)
            {
                stumbleTimer -= dt;
                float k = stumbleDuration > 0f ? stumbleTimer / stumbleDuration : 0f;
                roll = Mathf.Sin(time * 28f) * 16f * k;
            }
            if (caught) roll = 75f;
            if (body != null)
            {
                Quaternion target = bodyBaseRotation * Quaternion.Euler(bodyPitch, 0f, roll);
                body.localRotation = Quaternion.Slerp(body.localRotation, target, 1f - Mathf.Exp(-14f * dt));
            }

            // Head: gentle idle nod, looks up a little when moving fast
            if (head != null)
            {
                float idleNod = (1f - speed01) * Mathf.Sin(idleTime * 2.1f) * 4f;
                float lookUp = -speed01 * 6f;
                head.localRotation = headBaseRotation * Quaternion.Euler(idleNod + lookUp, Mathf.Sin(idleTime * 0.7f) * 6f * (1f - speed01), 0f);
            }

            if (tail != null)
                tail.localRotation = Quaternion.Euler(-30f, Mathf.Sin(time * (6f + speed01 * 8f)) * 25f, 0f);

            if (noseLight != null)
                noseLight.intensity = noseBaseIntensity * (0.75f + 0.25f * Mathf.Sin(time * 4f));
        }

        private static void SetLeg(Transform leg, float angle, float dt)
        {
            if (leg == null) return;
            Quaternion target = Quaternion.Euler(angle, 0f, 0f);
            leg.localRotation = Quaternion.Slerp(leg.localRotation, target, 1f - Mathf.Exp(-20f * dt));
        }

        public void OnJump()
        {
            squash = -0.15f; // stretch upward
        }

        public void OnLand(float impactSpeed)
        {
            squash = Mathf.Clamp(impactSpeed / 40f, 0.05f, 0.28f);
        }

        public void PlayStumble(float duration)
        {
            stumbleDuration = Mathf.Max(0.01f, duration);
            stumbleTimer = stumbleDuration;
        }

        public void SetCelebrating(bool value) => celebrating = value;

        public void SetCaught(bool value) => caught = value;

        public void SetSliding(bool value) => sliding = value;

        public void PlayMantle(float duration)
        {
            mantleDuration = Mathf.Max(0.05f, duration);
            mantleTimer = mantleDuration;
        }

        public void ResetPose()
        {
            Initialize();
            squash = 0f;
            stumbleTimer = 0f;
            celebrating = false;
            caught = false;
            sliding = false;
            slideBlend = 0f;
            mantleTimer = 0f;
            modelRoot.localScale = Vector3.one;
            modelRoot.localPosition = modelBasePosition;
            if (body != null) body.localRotation = bodyBaseRotation;
        }
    }
}
