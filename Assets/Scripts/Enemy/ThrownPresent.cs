using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// A wrapped present lobbed by Santa when he falls far behind. The root object sits at the landing spot
    /// (with a pulsing warning ring) while the <see cref="projectile"/> child flies there along a parabola.
    /// Rudolph inside the impact radius when it lands stumbles, which lets Santa close the gap.
    /// Pooled: <see cref="SantaChaser"/> owns a few inactive instances and calls <see cref="Launch"/>.
    /// </summary>
    public class ThrownPresent : MonoBehaviour
    {
        [SerializeField] private Transform projectile;
        [SerializeField] private Transform warningRing;
        [SerializeField] private ParticleSystem impactEffect;
        [SerializeField] private float impactRadius = 1.6f;
        [SerializeField] private float stumbleDuration = 0.9f;
        [SerializeField] private float arcHeight = 5f;

        public bool InFlight { get; private set; }
        public float ImpactRadius => impactRadius;

        private Vector3 startPosition;
        private float flightTime;
        private float timer;
        private Vector3 ringFullScale = Vector3.one;
        private bool defaultsCaptured;
        private float defaultRadius;
        private float defaultStumble;
        private float ringRadiusScale = 1f;
        private Vector3 spinAxis = Vector3.right;
        private RudolphController player;
        private bool ringScaleCaptured;

        private void Awake()
        {
            CaptureRingScale();
            if (!InFlight) SetVisible(false);
        }

        private void CaptureRingScale()
        {
            if (ringScaleCaptured || warningRing == null) return;
            ringScaleCaptured = true;
            ringFullScale = warningRing.localScale;
        }

        /// <summary>
        /// Throws the present from <paramref name="from"/> so it lands at <paramref name="landing"/> after <paramref name="duration"/> seconds.
        /// <paramref name="stumble"/> and <paramref name="radius"/> override the prefab's stumble time and impact radius when positive.
        /// </summary>
        public void Launch(Vector3 from, Vector3 landing, float duration, float stumble = -1f, float radius = -1f)
        {
            CaptureRingScale();
            if (!defaultsCaptured)
            {
                defaultsCaptured = true;
                defaultRadius = impactRadius;
                defaultStumble = stumbleDuration;
            }
            impactRadius = radius > 0f ? radius : defaultRadius;
            stumbleDuration = stumble > 0f ? stumble : defaultStumble;
            ringRadiusScale = defaultRadius > 0f ? impactRadius / defaultRadius : 1f;
            if (player == null) player = FindAnyObjectByType<RudolphController>();
            transform.SetParent(null, true);
            transform.position = landing;
            transform.rotation = Quaternion.identity;
            startPosition = from;
            flightTime = Mathf.Max(0.2f, duration);
            timer = 0f;
            InFlight = true;
            spinAxis = Random.onUnitSphere;
            if (projectile != null)
            {
                projectile.gameObject.SetActive(true);
                projectile.position = from;
            }
            if (warningRing != null)
            {
                warningRing.gameObject.SetActive(true);
                warningRing.localScale = new Vector3(ringFullScale.x * 0.3f * ringRadiusScale, ringFullScale.y,
                    ringFullScale.z * 0.3f * ringRadiusScale);
            }
            gameObject.SetActive(true);
        }

        /// <summary>Removes the present without an impact (used when the chase resets).</summary>
        public void Cancel()
        {
            InFlight = false;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (projectile != null) projectile.gameObject.SetActive(visible);
            if (warningRing != null) warningRing.gameObject.SetActive(visible);
        }

        private void Update()
        {
            if (!InFlight) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            timer += dt;
            float t = Mathf.Clamp01(timer / flightTime);

            if (projectile != null)
            {
                Vector3 position = Vector3.Lerp(startPosition, transform.position + Vector3.up * 0.35f, t);
                position.y += arcHeight * 4f * t * (1f - t);
                projectile.position = position;
                projectile.Rotate(spinAxis, 540f * dt, Space.World);
            }
            if (warningRing != null)
            {
                float pulse = 1f + Mathf.Sin(timer * 22f) * 0.05f;
                float grow = Mathf.Lerp(0.3f, 1f, t) * pulse * ringRadiusScale;
                warningRing.localScale = new Vector3(ringFullScale.x * grow, ringFullScale.y, ringFullScale.z * grow);
            }

            if (t >= 1f) Impact();
        }

        private void Impact()
        {
            InFlight = false;
            SetVisible(false);
            if (impactEffect != null) impactEffect.Play();

            bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
            if (player != null && playing)
            {
                Vector3 offset = player.transform.position - transform.position;
                float vertical = offset.y;
                offset.y = 0f;
                if (offset.magnitude < 15f) AudioManager.Play(SfxId.Thud, 0.55f);
                if (offset.magnitude <= impactRadius && vertical > -1.2f && vertical < 2.5f)
                    player.Stumble(stumbleDuration);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, impactRadius);
        }
    }
}
