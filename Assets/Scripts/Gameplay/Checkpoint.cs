using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Trigger that saves progress. Holds the respawn point, the point Santa restarts from
    /// (a straight, obstacle-free run-up behind the checkpoint) and Santa's speed for the next section.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private int order;
        [SerializeField] private string displayName = "Checkpoint";
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform santaSpawn;
        [SerializeField] private float santaSpeed = 7f;

        [Header("Feedback")]
        [SerializeField] private Renderer[] flagRenderers;
        [SerializeField] private Material activeMaterial;
        [SerializeField] private Light beaconLight;
        [SerializeField] private Color activeLightColor = new Color(0.3f, 1f, 0.45f);
        [SerializeField] private ParticleSystem activateEffect;

        public int Order => order;
        public string DisplayName => displayName;
        public Transform SpawnPoint => spawnPoint;
        public Transform SantaSpawn => santaSpawn;
        public float SantaSpeed => santaSpeed;
        public bool IsActivated { get; private set; }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsActivated) return;
            if (!other.TryGetComponent(out RudolphController _)) return;
            if (LevelManager.Instance != null) LevelManager.Instance.ActivateCheckpoint(this);
        }

        public void SetActivated()
        {
            IsActivated = true;
            if (activeMaterial != null && flagRenderers != null)
                foreach (Renderer r in flagRenderers)
                    if (r != null) r.sharedMaterial = activeMaterial;
            if (beaconLight != null) beaconLight.color = activeLightColor;
            if (activateEffect != null) activateEffect.Play();
        }
    }
}
