using UnityEngine;

namespace RudolphGame
{
    /// <summary>Keeps an object (e.g. the snowfall emitter) above a target, ignoring the target's rotation.</summary>
    public class FollowTargetXZ : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 14f, 6f);

        private void LateUpdate()
        {
            if (target == null)
            {
                if (Camera.main == null) return;
                target = Camera.main.transform;
            }
            Vector3 flatForward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
            transform.position = target.position + Vector3.up * offset.y + flatForward * offset.z;
        }
    }
}
