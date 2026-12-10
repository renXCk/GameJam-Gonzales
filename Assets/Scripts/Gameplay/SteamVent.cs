using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// A rooftop steam vent on a readable timer: idle -> warning (grate glows and puffs) -> blast (steam column).
    /// Rudolph standing over the vent during the blast is knocked up and stumbles, which lets Santa catch up.
    /// </summary>
    public class SteamVent : MonoBehaviour
    {
        [SerializeField] private Transform steamColumn;
        [SerializeField] private Renderer warningGlow;
        [SerializeField] private ParticleSystem steamEffect;
        [SerializeField] private float radius = 1.3f;
        [SerializeField] private float columnHeight = 4f;
        [SerializeField] private float idleDuration = 2.2f;
        [SerializeField] private float warningDuration = 0.9f;
        [SerializeField] private float blastDuration = 1f;
        [SerializeField] private float timeOffset;
        [SerializeField] private float upwardKick = 6f;
        [SerializeField] private float stumbleDuration = 0.7f;

        private enum Phase { Idle, Warning, Blast }

        public bool IsBlasting => phase == Phase.Blast;

        private Phase phase = Phase.Idle;
        private float timer;
        private bool hitThisBlast;
        private Vector3 columnScale = Vector3.one;
        private RudolphController player;
        private MaterialPropertyBlock block;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            if (steamColumn != null)
            {
                columnScale = steamColumn.localScale;
                steamColumn.gameObject.SetActive(false);
            }
            timer = -timeOffset;
            block = new MaterialPropertyBlock();
            SetGlow(0f);
        }

        private void Start() => player = FindAnyObjectByType<RudolphController>();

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
                    }
                    break;

                case Phase.Warning:
                    SetGlow(0.5f + 0.5f * Mathf.Sin(timer * 25f));
                    if (timer >= warningDuration)
                    {
                        phase = Phase.Blast;
                        timer = 0f;
                        hitThisBlast = false;
                        if (steamColumn != null) steamColumn.gameObject.SetActive(true);
                        if (steamEffect != null) steamEffect.Play();
                        if (player != null && (player.transform.position - transform.position).sqrMagnitude < 30f * 30f)
                            AudioManager.Play(SfxId.Steam, 0.55f, Random.Range(0.9f, 1.1f));
                    }
                    break;

                case Phase.Blast:
                    SetGlow(1f);
                    float grow = Mathf.Clamp01(timer / 0.15f) * Mathf.Clamp01((blastDuration - timer) / 0.25f);
                    if (steamColumn != null)
                        steamColumn.localScale = new Vector3(columnScale.x * (0.8f + 0.2f * Mathf.Sin(timer * 30f)), columnScale.y * Mathf.Max(0.05f, grow), columnScale.z * (0.8f + 0.2f * Mathf.Cos(timer * 27f)));
                    CheckHit();
                    if (timer >= blastDuration)
                    {
                        phase = Phase.Idle;
                        timer = 0f;
                        SetGlow(0f);
                        if (steamColumn != null) steamColumn.gameObject.SetActive(false);
                        if (steamEffect != null) steamEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                    break;
            }
        }

        private void CheckHit()
        {
            if (hitThisBlast || player == null) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            Vector3 offset = player.transform.position - transform.position;
            float vertical = offset.y;
            offset.y = 0f;
            if (offset.magnitude > radius || vertical < -0.5f || vertical > columnHeight) return;
            hitThisBlast = true;
            Vector3 push = player.PlanarVelocity * 0.3f;
            player.Knockback(push, upwardKick, stumbleDuration);
        }

        private void SetGlow(float amount)
        {
            if (warningGlow == null) return;
            warningGlow.GetPropertyBlock(block);
            Color hot = new Color(1f, 0.45f, 0.1f);
            block.SetColor(BaseColorId, Color.Lerp(new Color(0.25f, 0.25f, 0.27f), hot, amount));
            block.SetColor(EmissionId, hot * (amount * 2.5f));
            warningGlow.SetPropertyBlock(block);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
