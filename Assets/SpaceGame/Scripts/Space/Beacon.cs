using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A survey beacon. Fly close to recover it, or walk up to it.</summary>
    [RequireComponent(typeof(NavPoint))]
    public class Beacon : MonoBehaviour
    {
        public float recoverDistance = 45f;
        public float reachOnFoot = 4f;
        public Transform player;

        public event Action<Beacon> Recovered;
        public string Label => nav.label;

        NavPoint nav;

        void Awake() => nav = GetComponent<NavPoint>();

        void Update()
        {
            if (nav.Distance > recoverDistance && (transform.position - player.position).magnitude > reachOnFoot) return;
            gameObject.SetActive(false);
            Recovered?.Invoke(this);
        }
    }
}
