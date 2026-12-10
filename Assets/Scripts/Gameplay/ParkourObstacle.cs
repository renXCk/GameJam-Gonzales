using UnityEngine;

namespace RudolphGame
{
    public enum ObstacleType
    {
        /// <summary>Solid slippery surface: low traction, Rudolph keeps sliding (detected by the ground probe).</summary>
        Ice,
        /// <summary>Trigger volume that slows Rudolph and disables sprinting while inside.</summary>
        DeepSnow,
        /// <summary>Solid moving surface (factory conveyor belt): pushes Rudolph while he stands on it.</summary>
        Conveyor
    }

    /// <summary>
    /// Environmental parkour obstacle that changes how Rudolph moves.
    /// Ice and Conveyor: put on a solid collider. DeepSnow: put on a trigger collider.
    /// </summary>
    public class ParkourObstacle : MonoBehaviour
    {
        [SerializeField] private ObstacleType type = ObstacleType.DeepSnow;
        [Range(0.1f, 1f)]
        [SerializeField] private float speedMultiplier = 0.6f;
        [SerializeField] private string hintMessage = "";
        [Tooltip("Conveyor only: world-space velocity added to Rudolph while he stands on it.")]
        [SerializeField] private Vector3 pushVelocity;

        public ObstacleType Type => type;
        public float SpeedMultiplier => speedMultiplier;
        public Vector3 PushVelocity => pushVelocity;

        private bool hintShown;

        private void OnTriggerEnter(Collider other)
        {
            if (type != ObstacleType.DeepSnow) return;
            if (!other.TryGetComponent(out RudolphController player)) return;
            player.EnterSlowZone(this);
            if (!hintShown && !string.IsNullOrEmpty(hintMessage) && UIManager.Instance != null)
            {
                hintShown = true;
                UIManager.Instance.ShowMessage(hintMessage, 2.5f);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (type != ObstacleType.DeepSnow) return;
            if (other.TryGetComponent(out RudolphController player)) player.ExitSlowZone(this);
        }
    }
}
