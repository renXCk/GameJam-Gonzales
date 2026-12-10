using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Visual for a factory conveyor belt: slides the stripe blocks along the belt in the direction of the
    /// <see cref="ParkourObstacle"/> push (Conveyor type) and wraps them around, so the movement is readable.
    /// The actual push on Rudolph is applied by <see cref="RudolphController"/>'s ground probe.
    /// </summary>
    public class ConveyorBelt : MonoBehaviour
    {
        [SerializeField] private ParkourObstacle surface;
        [SerializeField] private Transform[] stripes = new Transform[0];
        [Tooltip("Belt length along the push direction (metres), centred on this transform.")]
        [SerializeField] private float length = 30f;

        private Vector3 direction;
        private float speed;
        private float[] offsets;
        private Vector3[] basePositions;

        private void Awake()
        {
            if (surface == null) surface = GetComponent<ParkourObstacle>();
            Vector3 push = surface != null ? surface.PushVelocity : Vector3.zero;
            speed = push.magnitude;
            direction = speed > 0.001f ? push / speed : Vector3.forward;

            offsets = new float[stripes.Length];
            basePositions = new Vector3[stripes.Length];
            for (int i = 0; i < stripes.Length; i++)
            {
                if (stripes[i] == null) continue;
                Vector3 local = stripes[i].position - transform.position;
                offsets[i] = Vector3.Dot(local, direction);
                basePositions[i] = stripes[i].position - direction * offsets[i];
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || speed <= 0f) return;
            float half = length * 0.5f;
            for (int i = 0; i < stripes.Length; i++)
            {
                if (stripes[i] == null) continue;
                offsets[i] += speed * dt;
                if (offsets[i] > half) offsets[i] -= length;
                stripes[i].position = basePositions[i] + direction * offsets[i];
            }
        }
    }
}
