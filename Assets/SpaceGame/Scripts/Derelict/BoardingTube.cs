using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// The way from the ship's hatch to the docking port of a station. Its sections slide out one after the other.
    /// Sits on the floor in the hatch, with Z pointing away from the ship.
    /// </summary>
    public class BoardingTube : MonoBehaviour
    {
        [Tooltip("Each 1 m long, from its own origin along Z.")]
        public Transform[] sections;
        [Tooltip("Floor, ceiling and sides. They grow with the tube.")]
        public BoxCollider[] walls;
        public Light lamp;
        public AudioSource servo;
        public float speed = 4f;

        float length, wanted;

        public float Longest => sections.Length;
        public bool IsOut => wanted > 0f && length >= wanted;
        public bool IsIn => length <= 0f;

        void Awake() => Show();

        public void Extend(float metres)
        {
            wanted = metres;
            servo.Play();
        }

        /// <summary>It is out already.</summary>
        public void Restore(float metres)
        {
            length = wanted = metres;
            Show();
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
            foreach (BoxCollider wall in walls)
            {
                wall.enabled = length > 0f;
                wall.center = new Vector3(wall.center.x, wall.center.y, length * 0.5f);
                wall.size = new Vector3(wall.size.x, wall.size.y, length);
            }
            lamp.enabled = length > 1f;
            lamp.transform.localPosition = new Vector3(0f, 1.9f, length * 0.5f);
        }
    }
}
