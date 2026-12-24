using UnityEngine;

namespace SpaceGame
{
    /// <summary>Third-person anchor behind the ship. Swings with turns so the ship visibly banks.</summary>
    public class ChaseView : MonoBehaviour
    {
        public ShipFlight ship;
        public Transform viewPoint;
        [Tooltip("Behind the smallest ship (m).")]
        public float distance = 8f;
        public float boostPullback = 5f;
        public float swing = 0.22f;
        [Tooltip("Stays this far above the ground of a planet (m).")]
        public float aboveGround = 1.5f;

        [System.NonSerialized] public Vector2 lookAngles;

        Vector3 lag;
        float pullback, size;

        /// <summary>Moves back to keep a bigger ship in view, and turns around its middle.</summary>
        public void Fit(Bounds whole)
        {
            transform.localPosition = whole.center;
            size = whole.size.z * 0.6f + whole.size.x * 0.4f + whole.size.y * 0.3f - 6f;
        }

        void LateUpdate()
        {
            float smoothing = 1f - Mathf.Exp(-4f * Time.deltaTime);
            lag = Vector3.Lerp(lag, -ship.AngularVelocity * swing, smoothing);
            pullback = Mathf.Lerp(pullback, ship.Boosting || ship.warp.Engaged ? boostPullback : 0f, smoothing);

            transform.localRotation =
                Quaternion.Euler(lag) * Quaternion.Euler(lookAngles.y, lookAngles.x, 0f);
            viewPoint.localPosition = new Vector3(0f, 1.8f + size * 0.13f, -(distance + size + pullback));
            ship.KeepAboveGround(viewPoint, aboveGround);
        }
    }
}
