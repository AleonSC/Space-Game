using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// The suit's safety line. Runs from a tether spot to the player and bends round the edges of the hull on the way,
    /// so going round the ship uses up line.
    /// </summary>
    public class Tether : MonoBehaviour
    {
        /// <summary>Unity's built-in "Ignore Raycast" layer. The player and the tether spots are on it, so they never block the line.</summary>
        public const int IgnoredLayer = 2;

        const int CurvePoints = 14;
        const int MaxCorners = 16;
        const float CornerGap = 0.12f; // holds the line just off the hull where it bends

        public LineRenderer line;
        public float length = 7f;
        [Tooltip("Where the line is attached to the suit, relative to the player's eyes.")]
        public Vector3 beltOffset = new Vector3(0.24f, -0.4f, 0.02f);

        // The clip, then each corner the line bends round.
        readonly List<Vector3> path = new List<Vector3>();
        readonly Vector3[] curve = new Vector3[CurvePoints];
        Vector3 end;

        public TetherSpot Spot { get; private set; }
        /// <summary>Metres of line between the clip and the player.</summary>
        public float PaidOut { get; private set; }
        /// <summary>The point the line runs to from the player.</summary>
        public Vector3 LastCorner => path[path.Count - 1];
        public IReadOnlyList<Vector3> Path => path;

        void Awake() => line.enabled = false;

        public void ClipTo(TetherSpot spot, Vector3 player)
        {
            if (Spot != null) Spot.ShowInUse(false);
            Spot = spot;
            Spot.ShowInUse(true);
            path.Clear();
            path.Add(spot.clip.position);
            end = player;
            Follow(player);
            line.enabled = true;
        }

        public void Release()
        {
            if (Spot != null) Spot.ShowInUse(false);
            Spot = null;
            path.Clear();
            PaidOut = 0f;
            line.enabled = false;
        }

        /// <summary>Re-routes the line for the player's new position and measures it.</summary>
        public void Follow(Vector3 player)
        {
            // Straighten corners the player has come back round.
            while (path.Count > 1 && !Blocked(path[path.Count - 2], player)) path.RemoveAt(path.Count - 1);

            for (int i = 0; i < 3 && path.Count < MaxCorners && Blocked(LastCorner, player); i++)
                path.Add(FindCorner(LastCorner, end, player));

            end = player;
            PaidOut = Vector3.Distance(LastCorner, player);
            for (int i = 1; i < path.Count; i++) PaidOut += Vector3.Distance(path[i - 1], path[i]);
        }

        /// <summary>The hull edge that got between <paramref name="from"/> and the player as they moved.</summary>
        static Vector3 FindCorner(Vector3 from, Vector3 clear, Vector3 blocked)
        {
            // Close in on the moment the view was lost. There the line only just clips the edge.
            for (int i = 0; i < 8; i++)
            {
                Vector3 middle = (clear + blocked) * 0.5f;
                if (Blocked(from, middle)) blocked = middle;
                else clear = middle;
            }

            Hit(blocked, from, out RaycastHit near);
            Vector3 point = near.point, outward = near.normal;
            if (Hit(from, blocked, out RaycastHit far))
            {
                point = (near.point + far.point) * 0.5f;
                outward += far.normal;
            }
            return point + outward.normalized * CornerGap;
        }

        static bool Blocked(Vector3 from, Vector3 player) => Hit(player, from, out _);

        static bool Hit(Vector3 from, Vector3 to, out RaycastHit hit) =>
            Physics.Linecast(from, to, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        void LateUpdate()
        {
            if (Spot == null) return;
            Vector3 start = LastCorner, belt = transform.TransformPoint(beltOffset);
            Vector3 along = belt - start;

            // Slack line floats in a loose curve; a taut one is straight.
            float slack = Mathf.Clamp01((length - PaidOut) / length);
            Vector3 side = Vector3.Cross(along, Mathf.Abs(along.normalized.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 lift = Vector3.Cross(side, along).normalized;
            float bow = Mathf.Min(along.magnitude * 0.18f, 0.5f) * slack;
            Vector3 middle = (start + belt) * 0.5f +
                             (side * Mathf.Sin(Time.time * 0.7f) * 0.5f + lift) * (bow * 2f);
            for (int i = 0; i < CurvePoints; i++)
            {
                float t = i / (CurvePoints - 1f);
                curve[i] = Vector3.Lerp(Vector3.Lerp(start, middle, t), Vector3.Lerp(middle, belt, t), t);
            }

            line.positionCount = path.Count - 1 + CurvePoints;
            for (int i = 0; i < path.Count - 1; i++) line.SetPosition(i, path[i]);
            for (int i = 0; i < CurvePoints; i++) line.SetPosition(path.Count - 1 + i, curve[i]);
        }
    }
}
