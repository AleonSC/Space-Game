using UnityEngine;

namespace SpaceGame
{
    /// <summary>Third-person anchor behind the ship. Swings with turns so the ship visibly banks.</summary>
    public class ChaseView : MonoBehaviour
    {
        public ShipFlight ship;
        public Transform viewPoint;
        public float distance = 19f;
        public float boostPullback = 5f;
        public float swing = 0.22f;
        [Tooltip("Stays this far above the ground of a planet (m).")]
        public float aboveGround = 1.5f;

        [System.NonSerialized] public Vector2 lookAngles;

        Vector3 lag;
        float pullback, extraDistance;

        /// <summary>Moves back to keep a bigger ship in view, and turns around its middle.</summary>
        public void Fit(float addedWidth, float addedLength)
        {
            transform.localPosition = new Vector3(0f, 1.2f, -1.5f - addedLength * 0.5f);
            extraDistance = addedLength * 0.7f + addedWidth * 0.9f;
        }

        void LateUpdate()
        {
            float smoothing = 1f - Mathf.Exp(-4f * Time.deltaTime);
            lag = Vector3.Lerp(lag, -ship.AngularVelocity * swing, smoothing);
            pullback = Mathf.Lerp(pullback, ship.Boosting || ship.warp.Engaged ? boostPullback : 0f, smoothing);

            transform.localRotation =
                Quaternion.Euler(lag) * Quaternion.Euler(lookAngles.y, lookAngles.x, 0f);
            viewPoint.localPosition = new Vector3(0f, 3.2f + extraDistance * 0.2f, -(distance + extraDistance + pullback));
            if (ship.tesseract.Inside) return;
            Vector3 place = ship.space.ToUniverse(viewPoint.position);
            float room = ship.space.Altitude(place) - aboveGround;
            if (room < 0f) viewPoint.position += Quaternion.Inverse(ship.Rotation) * ship.space.Up(place) * -room;
        }
    }
}
