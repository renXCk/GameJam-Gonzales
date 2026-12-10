using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// A heavy clump of snow that periodically drops from an overhanging branch.
    /// Readable cycle: idle -> warning (glowing orange ring grows on the ground, clump shakes) -> fall -> impact.
    /// Rudolph inside the ring at impact stumbles (slowed briefly), which lets Santa gain ground.
    /// </summary>
    public class FallingSnowHazard : MonoBehaviour
    {
        [SerializeField] private Transform snowClump;
        [SerializeField] private Transform warningRing;
        [SerializeField] private ParticleSystem impactEffect;
        [SerializeField] private float dropHeight = 7f;
        [SerializeField] private float impactRadius = 1.7f;
        [SerializeField] private float idleDuration = 2.2f;
        [SerializeField] private float warningDuration = 1.1f;
        [SerializeField] private float fallDuration = 0.35f;
        [SerializeField] private float stumbleDuration = 1.1f;
        [Tooltip("Offsets the cycle so neighbouring hazards do not drop in sync.")]
        [SerializeField] private float timeOffset;

        private enum Phase { Idle, Warning, Falling }

        private Phase phase = Phase.Idle;
        private float timer;
        private Vector3 clumpRestPosition;
        private Vector3 ringFullScale;
        private RudolphController player;

        private void Awake()
        {
            if (snowClump != null) clumpRestPosition = new Vector3(0f, dropHeight, 0f);
            if (warningRing != null)
            {
                ringFullScale = warningRing.localScale;
                warningRing.gameObject.SetActive(false);
            }
            timer = -timeOffset;
            ResetClump();
        }

        private void Start()
        {
            player = FindAnyObjectByType<RudolphController>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            timer += dt;

            switch (phase)
            {
                case Phase.Idle:
                    if (timer >= idleDuration)
                    {
                        phase = Phase.Warning;
                        timer = 0f;
                        if (warningRing != null) warningRing.gameObject.SetActive(true);
                    }
                    break;

                case Phase.Warning:
                    float w = Mathf.Clamp01(timer / warningDuration);
                    if (warningRing != null)
                    {
                        float pulse = 1f + Mathf.Sin(timer * 20f) * 0.04f;
                        warningRing.localScale = new Vector3(ringFullScale.x * Mathf.Lerp(0.3f, 1f, w) * pulse, ringFullScale.y, ringFullScale.z * Mathf.Lerp(0.3f, 1f, w) * pulse);
                    }
                    if (snowClump != null)
                        snowClump.localPosition = clumpRestPosition + new Vector3(Mathf.Sin(timer * 40f) * 0.06f * w, 0f, 0f);
                    if (timer >= warningDuration)
                    {
                        phase = Phase.Falling;
                        timer = 0f;
                    }
                    break;

                case Phase.Falling:
                    float f = Mathf.Clamp01(timer / fallDuration);
                    if (snowClump != null) snowClump.localPosition = Vector3.Lerp(clumpRestPosition, Vector3.up * 0.4f, f * f);
                    if (timer >= fallDuration) Impact();
                    break;
            }
        }

        private void Impact()
        {
            if (impactEffect != null) impactEffect.Play();
            if (warningRing != null) warningRing.gameObject.SetActive(false);

            if (player != null && GameManager.Instance != null && GameManager.Instance.IsPlaying)
            {
                Vector3 offset = player.transform.position - transform.position;
                float vertical = offset.y;
                offset.y = 0f;
                if (offset.magnitude <= impactRadius && vertical > -1f && vertical < 2.5f)
                    player.Stumble(stumbleDuration);
                else if (offset.magnitude < 12f)
                    AudioManager.Play(SfxId.SnowFall, 0.35f);
            }

            phase = Phase.Idle;
            timer = 0f;
            ResetClump();
        }

        private void ResetClump()
        {
            if (snowClump != null) snowClump.localPosition = clumpRestPosition;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, impactRadius);
        }
    }
}
