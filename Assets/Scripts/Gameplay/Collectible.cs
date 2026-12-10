using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Golden bell pickup. Spins and bobs; collected with a trigger collider when Rudolph touches it.
    /// Bells collected after the last checkpoint are restored if the player continues from that checkpoint.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Collectible : MonoBehaviour
    {
        [SerializeField] private int scoreValue = 100;
        [SerializeField] private Transform visual;
        [SerializeField] private float spinSpeed = 120f;
        [SerializeField] private float bobHeight = 0.18f;
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private GameObject collectEffectPrefab;

        public int ScoreValue => scoreValue;
        public bool IsCollected { get; private set; }

        private Vector3 visualBasePosition;
        private float bobOffset;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (visual != null) visualBasePosition = visual.localPosition;
            bobOffset = (transform.position.x + transform.position.z) * 0.37f;
        }

        private void Update()
        {
            if (visual == null) return;
            float t = Time.time;
            visual.localRotation = Quaternion.Euler(0f, t * spinSpeed + bobOffset * 50f, 0f);
            visual.localPosition = visualBasePosition + Vector3.up * (Mathf.Sin(t * bobSpeed + bobOffset) * bobHeight);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsCollected) return;
            if (!other.TryGetComponent(out RudolphController _)) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            Collect();
        }

        private void Collect()
        {
            IsCollected = true;
            if (ScoreManager.Instance != null) ScoreManager.Instance.AddBell(this);
            AudioManager.Play(SfxId.Bell, 0.8f, Random.Range(0.97f, 1.05f));
            if (collectEffectPrefab != null)
            {
                GameObject effect = Instantiate(collectEffectPrefab, transform.position + Vector3.up * 0.6f, Quaternion.identity);
                Destroy(effect, 2f);
            }
            gameObject.SetActive(false);
        }

        /// <summary>Makes the bell collectable again (checkpoint continue).</summary>
        public void ResetCollectible()
        {
            IsCollected = false;
            gameObject.SetActive(true);
        }
    }
}
