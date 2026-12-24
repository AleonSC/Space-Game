using UnityEngine;

namespace SpaceGame
{
    public enum DoorMode { Automatic, Open, Closed }

    /// <summary>Two leaves that slide apart: when somebody is near, or as the airlock says.</summary>
    public class SlidingDoor : MonoBehaviour
    {
        public DoorMode mode = DoorMode.Automatic;
        public Transform player;
        [Tooltip("Somebody else it opens for. Can be empty.")]
        public Transform crew;
        public Transform leftLeaf, rightLeaf;
        public AudioSource sound;
        public float openDistance = 1.7f;
        public float travel = 0.56f;
        public float speed = 3.5f;

        Vector3 leftClosed, rightClosed;
        float open;
        bool opening;

        public bool IsClosed => open <= 0f;

        void Awake()
        {
            leftClosed = leftLeaf.localPosition;
            rightClosed = rightLeaf.localPosition;
        }

        void Update()
        {
            bool wanted = mode == DoorMode.Automatic ? IsNear(player) || crew != null && IsNear(crew) : mode == DoorMode.Open;
            if (wanted != opening && sound != null) sound.Play();
            opening = wanted;

            open = Mathf.MoveTowards(open, opening ? 1f : 0f, speed * Time.deltaTime);
            float slide = Mathf.SmoothStep(0f, travel, open);
            leftLeaf.localPosition = leftClosed + Vector3.left * slide;
            rightLeaf.localPosition = rightClosed + Vector3.right * slide;
        }

        bool IsNear(Transform person)
        {
            Vector3 offset = person.position - transform.position;
            if (offset.y < -0.5f || offset.y > 1f) return false; // outside, above or below the ship
            offset.y = 0f;
            // The extra distance when open stops the door chattering at the threshold.
            return offset.magnitude < openDistance + (opening ? 0.3f : 0f);
        }
    }
}
