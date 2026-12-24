using UnityEngine;

namespace SpaceGame
{
    /// <summary>Flies around the ship and through its walls while building. The player waits where they are.</summary>
    public class BuildCamera : MonoBehaviour
    {
        public ShipFlight ship;
        public CameraRig cameraRig;
        [Tooltip("The player's eyes.")]
        public Transform head;
        [Tooltip("To see something on the dark side of the ship.")]
        public Light lamp;
        public float speed = 7f;
        public float fastSpeed = 18f;
        [Tooltip("How far it can get from the ship (m).")]
        public float farthest = 22f;

        Vector3 velocity;
        float yaw, pitch;

        public bool Active { get; private set; }

        void Awake() => lamp.enabled = false;

        public void Open()
        {
            Active = true;
            // Above the ship, a little back, looking down at the player
            Bounds whole = ship.Shape.whole;
            Vector3 middle = new Vector3(whole.center.x, 1f, Mathf.Min(head.position.z, 1f));
            transform.position = new Vector3(middle.x + whole.extents.x + 5f, whole.max.y + 4f, middle.z - 5f);
            Quaternion look = Quaternion.LookRotation(middle - transform.position);
            yaw = look.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0f, look.eulerAngles.x);
            transform.rotation = look;
            velocity = Vector3.zero;
            lamp.enabled = true;
            cameraRig.Follow(transform, 0.6f);
        }

        public void Close()
        {
            if (!Active) return;
            Active = false;
            lamp.enabled = false;
            cameraRig.Follow(head, 0.4f);
        }

        /// <summary>Moves with the player's controls.</summary>
        public void Tick()
        {
            float dt = Time.deltaTime;
            Vector2 look = GameInput.Look;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -88f, 88f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            Vector3 move = Vector3.ClampMagnitude(new Vector3(GameInput.Move.x, 0f, GameInput.Move.y), 1f);
            Vector3 wanted = (transform.rotation * move + Vector3.up * GameInput.Strafe.y) * (GameInput.Sprint ? fastSpeed : speed);
            velocity = Vector3.Lerp(velocity, wanted, 1f - Mathf.Exp(-10f * dt));

            Bounds whole = ship.Shape.whole;
            Vector3 reach = whole.extents + Vector3.one * farthest;
            transform.position = Vector3.Max(whole.center - reach, Vector3.Min(whole.center + reach, transform.position + velocity * dt));
            ship.KeepAboveGround(transform, 0.5f);
        }
    }
}
