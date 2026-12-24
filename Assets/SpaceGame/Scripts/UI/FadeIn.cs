using UnityEngine;

namespace SpaceGame
{
    /// <summary>Fades in and slides into its place each time it is shown. Also while the game is paused.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FadeIn : MonoBehaviour
    {
        [Tooltip("Where it comes from, seen from its place.")]
        public Vector2 from = new Vector2(0f, -16f);
        public float seconds = 0.22f;

        CanvasGroup group;
        Vector2 place;
        float shown = 1f;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            place = ((RectTransform)transform).anchoredPosition;
        }

        void OnEnable()
        {
            shown = 0f;
            Show();
        }

        void Update()
        {
            if (shown >= 1f) return;
            shown = Mathf.Min(shown + Time.unscaledDeltaTime / seconds, 1f);
            Show();
        }

        void Show()
        {
            float left = (1f - shown) * (1f - shown);
            group.alpha = 1f - left;
            ((RectTransform)transform).anchoredPosition = place + from * left;
        }
    }
}
