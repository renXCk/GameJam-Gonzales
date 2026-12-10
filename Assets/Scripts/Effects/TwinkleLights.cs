using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Makes festive bulbs twinkle by modulating their emission with a MaterialPropertyBlock
    /// (no material instances are created). Updates at a low fixed rate to stay cheap.
    /// </summary>
    public class TwinkleLights : MonoBehaviour
    {
        [SerializeField] private float updateInterval = 0.08f;
        [SerializeField] private float speed = 3f;
        [SerializeField] private float minBrightness = 0.35f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private Renderer[] bulbs;
        private Color[] baseEmission;
        private MaterialPropertyBlock block;
        private float timer;

        private void Awake()
        {
            bulbs = GetComponentsInChildren<Renderer>();
            baseEmission = new Color[bulbs.Length];
            for (int i = 0; i < bulbs.Length; i++)
            {
                Material material = bulbs[i].sharedMaterial;
                baseEmission[i] = material != null && material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.white;
            }
            block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = updateInterval;
            float t = Time.time * speed;
            for (int i = 0; i < bulbs.Length; i++)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(t + i * 1.7f);
                float brightness = Mathf.Lerp(minBrightness, 1f, wave);
                bulbs[i].GetPropertyBlock(block);
                block.SetColor(EmissionColorId, baseEmission[i] * brightness);
                bulbs[i].SetPropertyBlock(block);
            }
        }
    }
}
