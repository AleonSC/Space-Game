using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// The way down from the airlock when the ship has landed. Its sections slide out one after the other
    /// until they reach the ground.
    /// </summary>
    public class Ramp : MonoBehaviour
    {
        [Tooltip("Each 1 m long, from its own origin along Z.")]
        public Transform[] sections;
        public BoxCollider walkway;
        public SolarSystem space;
        public AudioSource servo;
        public float speed = 5f;

        float length, wanted;

        public bool IsOut => wanted > 0f && length >= wanted;

        void Awake() => Show();

        public void Extend()
        {
            // Further than it needs to go, so that the end is in the ground
            wanted = sections.Length;
            for (float along = 0.5f; along < sections.Length; along += 0.25f)
            {
                if (space.Altitude(space.ToUniverse(transform.TransformPoint(Vector3.forward * along))) > 0f) continue;
                wanted = Mathf.Min(along + 0.75f, sections.Length);
                break;
            }
            servo.Play();
        }

        public void Retract()
        {
            if (wanted > 0f) servo.Play();
            wanted = 0f;
        }

        void Update()
        {
            if (length == wanted) return;
            length = Mathf.MoveTowards(length, wanted, speed * Time.deltaTime);
            Show();
        }

        void Show()
        {
            for (int i = 0; i < sections.Length; i++)
            {
                sections[i].gameObject.SetActive(length > i);
                sections[i].localPosition = Vector3.forward * Mathf.Min(i, Mathf.Max(0f, length - 1f));
            }
            walkway.enabled = length > 0f;
            walkway.center = new Vector3(0f, walkway.center.y, length * 0.5f);
            walkway.size = new Vector3(walkway.size.x, walkway.size.y, length);
        }
    }
}
