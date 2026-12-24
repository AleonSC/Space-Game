using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A survey beacon. Fly close to recover it, or walk up to it, or send the drone.</summary>
    [RequireComponent(typeof(NavPoint))]
    public class Beacon : MonoBehaviour
    {
        public float recoverDistance = 45f;
        public float reachOnFoot = 4f;
        public float reachOfDrone = 10f;
        public Transform player;
        public Drone drone;

        public event Action<Beacon> Recovered;
        public string Label => Nav.label;

        public bool Found
        {
            get => !gameObject.activeSelf;
            set => gameObject.SetActive(!value);
        }

        NavPoint nav;

        NavPoint Nav => nav != null ? nav : nav = GetComponent<NavPoint>();

        void Update()
        {
            bool reached = Nav.Distance <= recoverDistance || IsNear(player, reachOnFoot) || drone.Out && IsNear(drone.transform, reachOfDrone);
            if (!reached) return;
            Found = true;
            Recovered?.Invoke(this);
        }

        bool IsNear(Transform other, float reach) => (transform.position - other.position).magnitude <= reach;
    }
}
