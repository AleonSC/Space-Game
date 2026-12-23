using UnityEngine;

namespace SpaceGame
{
    /// <summary>Two leaves that slide apart when the player is near.</summary>
    public class SlidingDoor : MonoBehaviour
    {
        public Transform player;
        public Transform leftLeaf, rightLeaf;
        public AudioSource sound;
        public float openDistance = 1.7f;
        public float travel = 0.56f;
        public float speed = 3.5f;

        Vector3 leftClosed, rightClosed;
        float open;
        bool wasNear;

        void Awake()
        {
            leftClosed = leftLeaf.localPosition;
            rightClosed = rightLeaf.localPosition;
        }

        void Update()
        {
            Vector3 offset = player.position - transform.position;
            offset.y = 0f;
            // The extra distance when open stops the door chattering at the threshold.
            bool near = offset.magnitude < openDistance + (wasNear ? 0.3f : 0f);
            if (near != wasNear && sound != null) sound.Play();
            wasNear = near;

            open = Mathf.MoveTowards(open, near ? 1f : 0f, speed * Time.deltaTime);
            float slide = Mathf.SmoothStep(0f, travel, open);
            leftLeaf.localPosition = leftClosed + Vector3.left * slide;
            rightLeaf.localPosition = rightClosed + Vector3.right * slide;
        }
    }
}
