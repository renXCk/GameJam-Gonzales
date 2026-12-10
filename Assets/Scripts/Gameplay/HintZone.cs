using UnityEngine;

namespace RudolphGame
{
    /// <summary>Shows a one-time tutorial / flavour hint when Rudolph enters the zone.</summary>
    [RequireComponent(typeof(Collider))]
    public class HintZone : MonoBehaviour
    {
        [TextArea]
        [SerializeField] private string message = "";
        [SerializeField] private float duration = 3.5f;

        private bool shown;

        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (shown || string.IsNullOrEmpty(message)) return;
            if (!other.TryGetComponent(out RudolphController _)) return;
            shown = true;
            if (UIManager.Instance != null) UIManager.Instance.ShowMessage(message, duration);
        }
    }
}
