using UnityEngine;

namespace RudolphGame
{
    /// <summary>Simple decorative spin and vertical bob.</summary>
    public class SpinBob : MonoBehaviour
    {
        [SerializeField] private Vector3 spinDegreesPerSecond = new Vector3(0f, 45f, 0f);
        [SerializeField] private float bobHeight = 0.2f;
        [SerializeField] private float bobSpeed = 1.5f;

        private Vector3 basePosition;

        private void Awake() => basePosition = transform.localPosition;

        private void Update()
        {
            transform.Rotate(spinDegreesPerSecond * Time.deltaTime, Space.Self);
            if (bobHeight > 0f)
                transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }
    }
}
