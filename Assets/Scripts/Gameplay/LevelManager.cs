using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Level flow: spawns Rudolph and Santa, tracks the active checkpoint (and per-section Santa speed),
    /// respawns at the checkpoint on "Continue", and reports reaching the finish.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [SerializeField] private RudolphController player;
        [SerializeField] private SantaChaser santa;
        [SerializeField] private Transform playerStart;
        [SerializeField] private Transform santaStart;
        [Tooltip("Santa's chase speed in the opening village section.")]
        [SerializeField] private float startSantaSpeed = 6.6f;

        public Checkpoint CurrentCheckpoint { get; private set; }
        public bool HasCheckpoint => CurrentCheckpoint != null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (player == null) Debug.LogError("LevelManager: player reference is missing.", this);
            if (santa == null) Debug.LogError("LevelManager: santa reference is missing.", this);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (player != null && playerStart != null) player.Teleport(playerStart.position, playerStart.rotation);
            if (santa != null)
            {
                santa.ResetChase(santaStart != null ? santaStart.position : santa.transform.position);
                santa.BaseSpeed = startSantaSpeed;
            }
            if (ScoreManager.Instance != null) ScoreManager.Instance.TakeSnapshot();
        }

        public void ActivateCheckpoint(Checkpoint checkpoint)
        {
            if (checkpoint == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (CurrentCheckpoint != null && checkpoint.Order <= CurrentCheckpoint.Order) return;

            CurrentCheckpoint = checkpoint;
            checkpoint.SetActivated();
            if (ScoreManager.Instance != null) ScoreManager.Instance.TakeSnapshot();
            if (santa != null) santa.BaseSpeed = checkpoint.SantaSpeed;
            AudioManager.Play(SfxId.Checkpoint, 0.8f);
            if (UIManager.Instance != null) UIManager.Instance.ShowMessage("Checkpoint: " + checkpoint.DisplayName, 2.5f);
        }

        public void RespawnAtCheckpoint()
        {
            Checkpoint checkpoint = CurrentCheckpoint;
            if (checkpoint == null) return;
            Transform spawn = checkpoint.SpawnPoint != null ? checkpoint.SpawnPoint : checkpoint.transform;
            player.Teleport(spawn.position, spawn.rotation);
            Vector3 santaPosition = checkpoint.SantaSpawn != null
                ? checkpoint.SantaSpawn.position
                : spawn.position - spawn.forward * 15f;
            santa.ResetChase(santaPosition);
            santa.BaseSpeed = checkpoint.SantaSpeed;
            if (ScoreManager.Instance != null) ScoreManager.Instance.RestoreSnapshot();
        }

        public void ReachFinish()
        {
            if (GameManager.Instance != null) GameManager.Instance.TriggerWin();
        }
    }
}
