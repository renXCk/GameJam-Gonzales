using UnityEngine;

namespace RudolphGame
{
    /// <summary>Clearly marked fatal area (freezing river, bottomless chasm). Entering it ends the run.</summary>
    [RequireComponent(typeof(Collider))]
    public class KillZone : MonoBehaviour
    {
        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out RudolphController _)) return;
            if (GameManager.Instance != null) GameManager.Instance.TriggerGameOver(GameOverReason.Fell);
        }
    }
}
