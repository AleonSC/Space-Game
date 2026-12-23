using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Carries the camera. It follows one anchor at a time (player's head, pilot's head, chase view)
    /// and glides between them when the anchor changes.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraRig : MonoBehaviour
    {
        public Transform anchor;
        public Transform cameraTransform;

        Vector3 fromPosition;
        Quaternion fromRotation;
        float blend = 1f, blendTime = 1f;
        float shake;

        void Awake()
        {
            fromPosition = anchor.position;
            fromRotation = anchor.rotation;
        }

        public void Follow(Transform newAnchor, float seconds)
        {
            fromPosition = transform.position;
            fromRotation = transform.rotation;
            anchor = newAnchor;
            blendTime = Mathf.Max(seconds, 0.001f);
            blend = 0f;
        }

        /// <summary>Adds camera shake. 1 is a heavy hit.</summary>
        public void Shake(float amount) => shake = Mathf.Clamp(shake + amount, 0f, 1.5f);

        /// <summary>Keeps the camera shaking at least this much. Call it every frame.</summary>
        public void Tremble(float amount) => shake = Mathf.Max(shake, amount);

        void LateUpdate()
        {
            blend = Mathf.Min(1f, blend + Time.deltaTime / blendTime);
            float t = Mathf.SmoothStep(0f, 1f, blend);
            transform.SetPositionAndRotation(
                Vector3.Lerp(fromPosition, anchor.position, t),
                Quaternion.Slerp(fromRotation, anchor.rotation, t));

            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.6f);
            float strength = shake * shake;
            float time = Time.time * 28f;
            cameraTransform.localPosition = new Vector3(Wobble(time, 1f), Wobble(time, 2f), 0f) * (0.06f * strength);
            cameraTransform.localRotation = Quaternion.Euler(new Vector3(Wobble(time, 3f), Wobble(time, 4f), Wobble(time, 5f)) * (2.5f * strength));
        }

        static float Wobble(float time, float seed) => Mathf.PerlinNoise(time, seed * 17.3f) * 2f - 1f;
    }
}
