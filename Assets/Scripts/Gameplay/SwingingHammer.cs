using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// A giant candy-cane toy hammer swinging across a factory catwalk like a pendulum.
    /// The head has no collider (so Rudolph never gets wedged); instead its position is tested against
    /// Rudolph each frame. A hit knocks Rudolph sideways in the swing direction, often off the catwalk.
    /// </summary>
    public class SwingingHammer : MonoBehaviour
    {
        [Tooltip("Rotates around its local Z axis.")]
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform head;
        [SerializeField] private float amplitude = 65f;
        [SerializeField] private float period = 2.4f;
        [Range(0f, 1f)]
        [SerializeField] private float phaseOffset;
        [SerializeField] private float hitRadius = 1.1f;
        [SerializeField] private float knockbackSpeed = 7f;
        [SerializeField] private float knockbackUp = 5f;
        [SerializeField] private float hitCooldown = 1f;

        private RudolphController player;
        private float cooldown;
        private float angle;
        private float angularVelocity;

        public Transform Head => head;

        private void Start()
        {
            player = FindAnyObjectByType<RudolphController>();
            Swing(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Swing(dt);

            cooldown -= dt;
            if (cooldown > 0f || player == null || head == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            // Distance from the head centre to Rudolph's body (a short vertical segment).
            Vector3 p = player.transform.position;
            Vector3 h = head.position;
            float y = Mathf.Clamp(h.y, p.y + 0.3f, p.y + 1.1f);
            Vector3 closest = new Vector3(p.x, y, p.z);
            if ((h - closest).sqrMagnitude > (hitRadius + 0.45f) * (hitRadius + 0.45f)) return;

            cooldown = hitCooldown;
            Vector3 side = pivot != null ? pivot.right : transform.right;
            side.y = 0f;
            side.Normalize();
            // A head hanging below the pivot moves toward +right (local X) when the angle about +Z grows.
            float direction = Mathf.Sign(angularVelocity);
            if (Mathf.Abs(angularVelocity) < 1f) direction = Mathf.Sign(Vector3.Dot(p - h, side));
            player.Knockback(side * direction * knockbackSpeed, knockbackUp, 0.6f);
            AudioManager.Play(SfxId.Thud, 1f, 0.8f);
        }

        private void Swing(float dt)
        {
            float t = Time.time / Mathf.Max(0.1f, period) + phaseOffset;
            float newAngle = amplitude * Mathf.Sin(t * Mathf.PI * 2f);
            if (dt > 0f) angularVelocity = (newAngle - angle) / dt;
            angle = newAngle;
            if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
