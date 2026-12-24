using UnityEngine;

namespace SpaceGame
{
    /// <summary>Looks at the whole ship from outside while the deck plan is open.</summary>
    public class ShipyardView : MonoBehaviour
    {
        const float TurnStep = 45f, Brightness = 0.7f;

        public ShipFlight ship;
        public Transform viewPoint;
        [Tooltip("So that the dark side of the ship can be seen too.")]
        public Light lamp;
        [Tooltip("Degrees down.")]
        public float pitch = 32f;
        [Tooltip("How far to the left of the middle of the screen the ship is, as a part of the distance. The deck plan is on the right.")]
        public float aside = 0.22f;

        float yaw = 40f, wantedYaw = 40f;
        float distance, wantedDistance;
        Vector3 middle;

        public void Fit(Rect outline)
        {
            middle = new Vector3(outline.center.x, 1f, outline.center.y);
            wantedDistance = 7f + outline.size.magnitude * 0.95f;
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            transform.localPosition = middle;
            distance = wantedDistance;
            if (on) Place();
        }

        /// <summary>One step to the left or the right.</summary>
        public void Turn(int step) => wantedYaw += step * TurnStep;

        void LateUpdate()
        {
            float smoothing = 1f - Mathf.Exp(-5f * Time.deltaTime);
            transform.localPosition = Vector3.Lerp(transform.localPosition, middle, smoothing);
            distance = Mathf.Lerp(distance, wantedDistance, smoothing);
            yaw = Mathf.Lerp(yaw, wantedYaw, smoothing);
            Place();
        }

        void Place()
        {
            transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            viewPoint.localPosition = new Vector3(distance * aside, 0f, -distance);
            ship.KeepAboveGround(viewPoint, 1.5f);
            lamp.range = distance * 4f;
            lamp.intensity = Brightness * distance * distance; // light gets weaker with the square of the distance
        }
    }
}
