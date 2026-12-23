using UnityEngine;

namespace SpaceGame
{
    /// <summary>First-person movement. The ship never moves in world space, so "down" is always -Y.</summary>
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

        [Header("Feel")]
        public float bobHeight = 0.025f;
        public float strideLength = 1.5f;

        CharacterController body;
        Vector3 planarVelocity;
        float verticalVelocity;
        float yaw, pitch;
        float stride;
        float headHeight;

        /// <summary>Off while the player is in the pilot's seat or on a spacewalk.</summary>
        public bool ControlEnabled { get; private set; } = true;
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

            if (body.isGrounded)
            {
                verticalVelocity = -2f; // keeps the controller pressed to the floor
                if (GameInput.JumpPressed && !Busy) verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
            }
            else
            {
                verticalVelocity -= gravity * dt;
            }

            CollisionFlags hits = body.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);
            if ((hits & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;

            UpdateStride(dt);
        }

        void UpdateStride(float dt)
        {
            Vector3 actual = body.velocity;
            actual.y = 0f;
            float distance = body.isGrounded ? actual.magnitude * dt : 0f;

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
