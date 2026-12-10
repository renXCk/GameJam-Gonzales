using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Main-menu diorama: Santa chases Rudolph in circles around the village Christmas tree,
    /// reusing the same procedural animation components as the gameplay characters.
    /// </summary>
    public class MenuChaseLoop : MonoBehaviour
    {
        [SerializeField] private Transform rudolph;
        [SerializeField] private RudolphVisuals rudolphVisuals;
        [SerializeField] private Transform santa;
        [SerializeField] private SantaVisuals santaVisuals;
        [SerializeField] private float radius = 7f;
        [SerializeField] private float speed = 6f;
        [SerializeField] private float santaLagDegrees = 55f;
        [SerializeField] private float hopInterval = 2.6f;

        private float angle;
        private float hopTimer;
        private float rudolphHeight;
        private float rudolphVerticalVelocity;

        private void Update()
        {
            float dt = Time.deltaTime;
            angle += speed / radius * Mathf.Rad2Deg * dt;

            // Rudolph does a little hop now and then to show off.
            hopTimer += dt;
            if (hopTimer >= hopInterval && rudolphHeight <= 0f)
            {
                hopTimer = 0f;
                rudolphVerticalVelocity = 7f;
            }
            rudolphVerticalVelocity -= 25f * dt;
            rudolphHeight = Mathf.Max(0f, rudolphHeight + rudolphVerticalVelocity * dt);
            bool grounded = rudolphHeight <= 0f;
            if (grounded) rudolphVerticalVelocity = Mathf.Max(0f, rudolphVerticalVelocity);

            Place(rudolph, angle, rudolphHeight);
            Place(santa, angle - santaLagDegrees, 0f);
            if (rudolphVisuals != null) rudolphVisuals.Animate(speed, 8f, grounded, rudolphVerticalVelocity, dt);
            if (santaVisuals != null) santaVisuals.Animate(speed, 0f, 0.6f, dt);
        }

        private void Place(Transform character, float degrees, float height)
        {
            if (character == null) return;
            float rad = degrees * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * radius;
            character.position = transform.position + offset + Vector3.up * height;
            Vector3 tangent = new Vector3(-Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            character.rotation = Quaternion.LookRotation(tangent, Vector3.up);
        }
    }
}
