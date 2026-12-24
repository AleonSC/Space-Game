using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Tracks beacon recovery and which nav point is targeted.</summary>
    public class Mission : MonoBehaviour
    {
        public PilotSeat seat;
        public Hud hud;
        public Beacon[] beacons;
        public AudioSource recoverSound;

        int targetIndex;
        bool briefed;

        public int Recovered { get; private set; }
        public int Total => beacons.Length;
        public NavPoint Target { get; set; }

        void OnEnable()
        {
            foreach (Beacon beacon in beacons) beacon.Recovered += OnRecovered;
        }

        void OnDisable()
        {
            foreach (Beacon beacon in beacons) beacon.Recovered -= OnRecovered;
        }

        void Start()
        {
            SelectNearestBeacon();
            hud.ShowMessage("Take the helm in the cockpit", 6f);
        }

        void Update()
        {
            if (!briefed && seat.Occupied)
            {
                briefed = true;
                if (Recovered < Total) hud.ShowMessage("Recover the survey beacons. Follow the orange marker.", 7f);
            }

            if (seat.Occupied && !GameSession.Paused && GameInput.NextTargetPressed && NavPoint.All.Count > 0)
            {
                targetIndex = (targetIndex + 1) % NavPoint.All.Count;
                Target = NavPoint.All[targetIndex];
            }
        }

        void OnRecovered(Beacon beacon)
        {
            Recovered++;
            recoverSound.Play();
            hud.ShowMessage(Recovered == Total
                ? "All beacons recovered. The system is yours to explore."
                : $"{beacon.Label} recovered ({Recovered}/{Total})", 5f);
            if (Target == null || !Target.isActiveAndEnabled) SelectNearestBeacon();
            FlightSave.Write(seat.ship);
        }

        /// <summary>Their labels.</summary>
        public List<string> FoundBeacons()
        {
            var found = new List<string>();
            foreach (Beacon beacon in beacons)
                if (beacon.Found) found.Add(beacon.Label);
            return found;
        }

        /// <param name="found">The labels of what was found in earlier sessions.</param>
        public void Restore(List<string> found)
        {
            foreach (Beacon beacon in beacons)
            {
                if (beacon.Found || !found.Contains(beacon.Label)) continue;
                beacon.Found = true;
                Recovered++;
            }
        }

        /// <summary>The closest beacon that still has to be recovered, or null.</summary>
        public Beacon FindBeacon(Vector3 place, float within)
        {
            Beacon found = null;
            foreach (Beacon beacon in beacons)
            {
                float distance = (beacon.transform.position - place).magnitude;
                if (!beacon.isActiveAndEnabled || distance > within) continue;
                within = distance;
                found = beacon;
            }
            return found;
        }

        void SelectNearestBeacon()
        {
            Target = null;
            float best = float.MaxValue;
            foreach (Beacon beacon in beacons)
            {
                if (!beacon.isActiveAndEnabled) continue;
                var nav = beacon.GetComponent<NavPoint>();
                if (nav.Distance >= best) continue;
                best = nav.Distance;
                Target = nav;
            }

            for (int i = 0; i < NavPoint.All.Count; i++)
                if (NavPoint.All[i] == Target) targetIndex = i;
        }
    }
}
