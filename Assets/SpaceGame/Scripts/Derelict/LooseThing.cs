using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Something small that floats around in a room of a <see cref="Derelict"/>, and falls down when gravity is back.
    /// The player can push it aside.
    /// </summary>
    public class LooseThing : MonoBehaviour
    {
        const float Reach = 0.55f; // of the player's body
        const float Fastest = 1.2f;

        public Derelict station;
        public Transform player;
        [Tooltip("Where it floats, relative to the station.")]
        public Bounds room;
        public float radius = 0.1f;
        [Tooltip("How high its middle is when it lies on the floor (m).")]
        public float lying = 0.03f;
        public Vector3 velocity;
        [Tooltip("Degrees per second.")]
        public Vector3 spin;
        [Tooltip("Something this big can be bumped into when it has come to rest. Can be empty.")]
        public Collider solid;

        Vector3 playerBefore;
        float ground;
        bool falling;

        void OnEnable() => playerBefore = player.position;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (station.Powered) Fall(dt);
            else Drift(dt);
        }

        void Drift(float dt)
        {
            Push(dt);
            Vector3 place = transform.localPosition + velocity * dt;
            Vector3 min = room.min + Vector3.one * radius, max = room.max - Vector3.one * radius;
            for (int i = 0; i < 3; i++)
            {
                if (place[i] < min[i] && velocity[i] < 0f || place[i] > max[i] && velocity[i] > 0f) velocity[i] *= -0.7f;
                place[i] = Mathf.Clamp(place[i], min[i], max[i]);
            }
            transform.localPosition = place;
            transform.Rotate(spin * dt, Space.Self);
        }

        void Push(float dt)
        {
            Vector3 moved = player.position - playerBefore, away = transform.position - player.position;
            playerBefore = player.position;
            if (away.sqrMagnitude > (Reach + radius) * (Reach + radius)) return;
            float speed = Mathf.Min(moved.magnitude / dt, Fastest);
            Vector3 pushed = away.normalized * Mathf.Max(speed, 0.2f);
            velocity = Vector3.ClampMagnitude(Vector3.Lerp(velocity, transform.parent.InverseTransformDirection(pushed), 0.5f), Fastest);
        }

        void Fall(float dt)
        {
            if (!falling)
            {
                if (!station.Still) return; // the floor can't be found while everything moves
                falling = true;
                velocity = Vector3.zero;
                Vector3 from = transform.position;
                ground = Physics.Raycast(new Ray(from, -station.transform.up), out RaycastHit floor, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    ? transform.localPosition.y - floor.distance : 0f;
            }
            velocity.y -= 9.81f * dt;
            Vector3 place = transform.localPosition + velocity * dt;
            bool down = place.y <= ground + lying;
            if (down)
            {
                place.y = ground + lying;
                velocity.y = velocity.y < -1.5f ? velocity.y * -0.25f : 0f;
            }
            transform.localPosition = place;

            // Comes to rest on its flat side
            Vector3 up = transform.localRotation * Vector3.up;
            Quaternion flat = Quaternion.FromToRotation(up, up.y >= 0f ? Vector3.up : Vector3.down) * transform.localRotation;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, flat, 1f - Mathf.Exp(-(down ? 14f : 3f) * dt));
            if (down && velocity.y == 0f && Quaternion.Angle(transform.localRotation, flat) < 0.5f) Rest();
        }

        void Rest()
        {
            if (solid != null) solid.enabled = true;
            enabled = false;
        }
    }
}
