using UnityEngine;

namespace SpaceGame
{
    /// <summary>One leg of the ship. Slides out of the hull, straight down.</summary>
    public class LandingLeg : MonoBehaviour
    {
        [Tooltip("1 m long, stretched to the length of the leg.")]
        public Transform sleeve, strut;
        public Transform foot;
        public float longest = 8f;

        /// <param name="extended">0 is hidden in the hull, 1 is all the way down.</param>
        /// <param name="length">From the hull to the ground (m).</param>
        public void Show(float extended, float length)
        {
            float shown = Mathf.Clamp(length, 0.2f, longest) * extended;
            bool visible = extended > 0.001f;
            if (strut.gameObject.activeSelf != visible)
            {
                strut.gameObject.SetActive(visible);
                sleeve.gameObject.SetActive(visible);
            }
            strut.localScale = new Vector3(1f, shown, 1f);
            sleeve.localScale = new Vector3(1f, shown * 0.55f, 1f);
            foot.localPosition = Vector3.down * shown;
        }
    }
}
