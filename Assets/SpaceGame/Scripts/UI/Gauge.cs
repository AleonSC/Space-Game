using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>A bar that shows how much there is of something. It flashes when that is too little, and shows what was just lost.</summary>
    public class Gauge : MonoBehaviour
    {
        public Image fill;
        [Tooltip("Behind the fill. Follows it slowly.")]
        public Image trail;
        public Text value;

        float amount, trailing;
        bool danger, started;
        Color color;

        /// <param name="hot">In another colour, but nothing is wrong.</param>
        public void Show(float amount, string text, bool danger, bool hot = false)
        {
            this.amount = Mathf.Clamp01(amount);
            this.danger = danger;
            color = danger ? Hud.Danger : hot ? Hud.Accent : Hud.Normal;
            if (value.text != text) value.text = text;
            value.color = danger ? Hud.Danger : Hud.Bright;
            if (started) return;
            started = true;
            fill.fillAmount = trailing = this.amount;
        }

        void OnEnable() => started = false;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            fill.fillAmount = Mathf.Lerp(fill.fillAmount, amount, 1f - Mathf.Exp(-18f * dt));
            trailing = Mathf.Max(fill.fillAmount, Mathf.MoveTowards(trailing, amount, 0.35f * dt));
            trail.fillAmount = trailing;
            color.a = danger ? 0.65f + 0.35f * Mathf.Cos(Time.time * 7f) : 1f;
            fill.color = color;
        }
    }
}
