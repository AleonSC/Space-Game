using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// First-person movement, in the ship and on the ground around it. The ship never moves in world space, and lands
    /// upright, so "down" is always -Y.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform head;
        public AudioSource footsteps;

        [Header("Movement")]
        public float walkSpeed = 2.6f;
        public float sprintSpeed = 4.4f;
        public float acceleration = 24f;
        public float jumpHeight = 0.35f;
        public float gravity = 9.81f;

        [Header("In the ship")]
        public ShipStructure structure;
        public float climbSpeed = 2.2f;

        [Header("On a planet")]
        public SolarSystem space;
        public ShipFlight ship;
        [Tooltip("Steeper ground than this can't be climbed (degrees).")]
        public float steepest = 48f;
        [Tooltip("Metres")]
        public float deepestWater = 0.7f;
        [Tooltip("How far the player can get from the ship (m).")]
        public float farthest = 2500f;

        [Header("Feel")]
        public float bobHeight = 0.025f;
        public float strideLength = 1.5f;

        CharacterController body;
        Vector3 planarVelocity;
        float verticalVelocity;
        float yaw, pitch;
        float stride;
        float headHeight;
        bool onGround; // on the ground of a planet

        /// <summary>Off while the player is in the pilot's seat or on a spacewalk.</summary>
        public bool ControlEnabled { get; private set; } = true;
        /// <summary>Out of the airlock, on the ground of a planet.</summary>
        public bool Outside { get; private set; }
        /// <summary>As far from the ship as possible.</summary>
        public bool AtLimit { get; private set; }
        /// <summary>Stands still while something else uses the controls.</summary>
        public bool Busy { get; set; }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            headHeight = head.localPosition.y;
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            // Time.deltaTime is still 0 on the frame that ends a pause.
            if (!ControlEnabled || GameSession.Paused || Time.deltaTime <= 0f) return;
            if (!Busy) Look();
            Move(Time.deltaTime);
        }

        public void ReleaseControl()
        {
            ControlEnabled = false;
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

        public void TakeControl(Transform standPoint) => TakeControl(standPoint.position, standPoint.eulerAngles.y);

        public void TakeControl(Vector3 feet, float facing)
        {
            // A CharacterController overrides direct transform changes while it is enabled.
            body.enabled = false;
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, facing, 0f));
            body.enabled = true;

            yaw = facing;
            pitch = 0f;
            head.localPosition = new Vector3(0f, headHeight, 0f);
            head.localRotation = Quaternion.identity;
            ControlEnabled = true;
        }

        /// <summary>Moves the player without changing where they look.</summary>
        public void Teleport(Vector3 feet)
        {
            var controller = GetComponent<CharacterController>(); // also works before Awake
            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.position = feet;
            controller.enabled = wasEnabled;
        }

        /// <summary>The hatch is open and the planet takes over from the ship's own gravity, or the other way round.</summary>
        public void SetOutside(bool outside)
        {
            Outside = outside;
            onGround = AtLimit = false;
        }

        void Look()
        {
            Vector2 look = GameInput.Look;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move(float dt)
        {
            Vector2 input = Busy ? Vector2.zero : Vector2.ClampMagnitude(GameInput.Move, 1f);
            float speed = GameInput.Sprint ? sprintSpeed : walkSpeed;
            Vector3 wanted = transform.rotation * new Vector3(input.x, 0f, input.y) * speed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, wanted, acceleration * dt);

            float weight = Outside ? space.Nearest.gravity : gravity;
            if (!Outside && !ship.docking.Aboard && structure.OnLadder(transform.position))
            {
                // Forward goes up, or down when looking down
                verticalVelocity = input.y * climbSpeed * (pitch > 35f ? -1f : 1f);
                planarVelocity = Vector3.ClampMagnitude(planarVelocity, walkSpeed * 0.6f);
            }
            else if (body.isGrounded || onGround)
            {
                // Keeps the controller pressed to the floor, also down the ramp or slopes in the ship
                verticalVelocity = Mathf.Min(-2f, -planarVelocity.magnitude * (Outside ? 0.7f : 1.1f));
                if (GameInput.JumpPressed && !Busy) verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
            }
            else
            {
                verticalVelocity -= weight * dt;
            }

            Vector3 before = transform.position;
            CollisionFlags hits = body.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);
            if ((hits & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            if (Outside) StandOnGround(before, (hits & CollisionFlags.Below) != 0);

            UpdateStride(dt);
        }

        /// <summary>The ground has no collider. The planet says how high it is.</summary>
        /// <param name="onRamp">There is something else under the player's feet.</param>
        void StandOnGround(Vector3 before, bool onRamp)
        {
            Vector3 after = transform.position;
            float above = AboveGround(after, out float height), aboveBefore = AboveGround(before, out float heightBefore);
            float walked = new Vector2(after.x - before.x, after.z - before.z).magnitude;
            float climbed = after.y - above - (before.y - aboveBefore);

            AtLimit = Far(after) > farthest;
            bool blocked = above < 0.3f && climbed > walked * Mathf.Tan(steepest * Mathf.Deg2Rad) + 0.001f ||
                           space.Nearest.Shape.HasSea && height < -deepestWater && height < heightBefore ||
                           AtLimit && Far(after) > Far(before);
            if (blocked)
            {
                body.Move(new Vector3(before.x - after.x, 0f, before.z - after.z));
                planarVelocity = Vector3.zero;
                above = AboveGround(transform.position, out _);
            }

            // Down small bumps without taking off
            bool wasOnGround = onGround;
            onGround = above <= 0.01f || wasOnGround && !onRamp && above < 0.35f && verticalVelocity <= 0f;
            if (onGround && verticalVelocity <= 0f) body.Move(Vector3.down * above);
            else if (above < 0f) body.Move(Vector3.up * -above);
        }

        static float Far(Vector3 position) => new Vector2(position.x, position.z).magnitude;

        /// <param name="height">Of the ground, above the sea.</param>
        float AboveGround(Vector3 feet, out float height)
        {
            Vector3d place = space.FromPlanet(space.ToUniverse(feet));
            double distance = place.magnitude, surface = space.Nearest.Surface(place / distance, out height);
            float depth = space.Nearest.Shape.HasSea ? Mathf.Min(0f, height) : 0f;
            return (float)(distance - surface) - depth;
        }

        void UpdateStride(float dt)
        {
            Vector3 actual = body.velocity;
            actual.y = 0f;
            float distance = body.isGrounded || onGround ? actual.magnitude * dt : 0f;

            float before = stride;
            stride += distance / strideLength;
            if (Mathf.Floor(before) != Mathf.Floor(stride) && footsteps != null)
            {
                footsteps.pitch = Random.Range(0.92f, 1.08f);
                footsteps.Play();
            }

            float moving = Mathf.Clamp01(actual.magnitude / walkSpeed);
            float bob = Mathf.Abs(Mathf.Sin(stride * Mathf.PI)) * bobHeight * moving;
            head.localPosition = new Vector3(0f, headHeight - bob, 0f);
        }
    }
}
