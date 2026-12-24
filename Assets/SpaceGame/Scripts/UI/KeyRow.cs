using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>One line on the page with the keys: what it does and which key it has.</summary>
    public class KeyRow : MonoBehaviour
    {
        public Control control;
        public MenuButton button;
        public Text title;
        public Image key;
        public Text label;

        static readonly Color Plain = new Color(0.78f, 0.93f, 1f);

        public void Show()
        {
            Controls.Entry entry = Controls.Get(control);
            Color color = entry.Path == "" ? Hud.Danger : entry.Changed ? Hud.Accent : Plain;
            title.text = entry.name;
            label.text = Controls.Label(control);
            label.color = key.color = color;
        }
    }
}
