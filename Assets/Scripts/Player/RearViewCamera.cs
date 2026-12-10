using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RudolphGame
{
    /// <summary>
    /// "Santa Cam": a low-resolution secondary camera that looks back from Rudolph toward Santa and renders
    /// into a RenderTexture shown in the HUD, so the pursuer stays visible while the main camera faces forward.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class RearViewCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Transform santa;
        [SerializeField] private RawImage display;
        [SerializeField] private Vector2Int resolution = new Vector2Int(512, 288);
        [SerializeField] private float height = 2.2f;
        [SerializeField] private float forwardOffset = 0.6f;
        [SerializeField] private float followSharpness = 10f;

        private Camera cameraComponent;
        private RenderTexture renderTexture;

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
            renderTexture = new RenderTexture(resolution.x, resolution.y, 24) { name = "SantaCamRT" };
            renderTexture.Create();
            cameraComponent.targetTexture = renderTexture;
            if (display != null) display.texture = renderTexture;
            else Debug.LogWarning("RearViewCamera has no RawImage to display on.", this);

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) cameraComponent.cullingMask &= ~(1 << playerLayer);

            var data = cameraComponent.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderShadows = false;
                data.renderPostProcessing = false;
            }
        }

        private void OnDestroy()
        {
            if (cameraComponent != null) cameraComponent.targetTexture = null;
            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
            }
        }

        private void LateUpdate()
        {
            if (player == null || santa == null) return;
            Vector3 away = player.position - santa.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = player.forward;
            away.Normalize();

            Vector3 desiredPosition = player.position + Vector3.up * height + away * forwardOffset;
            Vector3 lookTarget = santa.position + Vector3.up * 1.3f;
            float k = Time.deltaTime > 0f ? 1f - Mathf.Exp(-followSharpness * Time.deltaTime) : 0f;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, k);
            Vector3 lookDirection = lookTarget - transform.position;
            if (lookDirection.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), k);
        }
    }
}
