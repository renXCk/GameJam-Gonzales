using UnityEngine;

namespace RudolphGame
{
    /// <summary>The escape point. Entering it wins the game.</summary>
    [RequireComponent(typeof(Collider))]
    public class FinishZone : MonoBehaviour
    {
        [SerializeField] private ParticleSystem[] celebrationEffects;

        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out RudolphController _)) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            if (celebrationEffects != null)
                foreach (ParticleSystem effect in celebrationEffects)
                    if (effect != null) effect.Play();
            if (LevelManager.Instance != null) LevelManager.Instance.ReachFinish();
            else GameManager.Instance.TriggerWin();
        }
    }
}
