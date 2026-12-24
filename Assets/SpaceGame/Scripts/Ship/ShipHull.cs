using UnityEngine;

namespace SpaceGame
{
    /// <summary>Hull integrity. At zero the engines cut out until repairs are made at a repair console.</summary>
    public class ShipHull : MonoBehaviour
    {
        public float damagePerSpeed = 0.35f;

        /// <summary>0 to 100.</summary>
        public float Integrity { get; private set; } = 100f;
        public bool Disabled { get; private set; }

        /// <param name="speed">Impact speed in m/s.</param>
        public void TakeImpact(float speed)
        {
            Integrity = Mathf.Max(0f, Integrity - Mathf.Clamp(speed * damagePerSpeed, 2f, 60f));
            if (Integrity <= 0f) Disabled = true;
        }

        public void Repair(float amount)
        {
            Integrity = Mathf.Min(100f, Integrity + amount);
            if (Integrity >= 25f) Disabled = false;
        }

        /// <summary>As it was in an earlier session.</summary>
        public void Restore(float integrity, bool disabled)
        {
            Integrity = Mathf.Clamp(integrity, 0f, 100f);
            Disabled = disabled || Integrity <= 0f;
        }
    }
}
