using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>Marks a place in the world, or points to it from the edge of the screen.</summary>
    public class HudMarker : MonoBehaviour
    {
        public RectTransform arrow;
        public Text label;

        public void Hide() => gameObject.SetActive(false);

        public void Show(Camera view, Vector3 place, string text)
        {
            gameObject.SetActive(true);
            label.text = text;

            var marker = (RectTransform)transform;
            var canvas = (RectTransform)marker.parent;
            Vector2 half = canvas.rect.size * 0.5f;
            Vector3 viewport = view.WorldToViewportPoint(place);
            var position = new Vector2((viewport.x - 0.5f) * canvas.rect.width, (viewport.y - 0.5f) * canvas.rect.height);
            if (viewport.z < 0f) position = -position; // behind the camera the projection is mirrored

            Vector2 limit = half - new Vector2(90f, 230f); // clear of the gauges
            bool onScreen = viewport.z > 0f && Mathf.Abs(position.x) < limit.x && Mathf.Abs(position.y) < limit.y;
            if (!onScreen)
            {
                // Slide out along the direction to the target until it reaches the edge.
                if (position.sqrMagnitude < 1f) position = Vector2.down;
                position *= Mathf.Min(limit.x / Mathf.Max(Mathf.Abs(position.x), 0.001f),
                                      limit.y / Mathf.Max(Mathf.Abs(position.y), 0.001f));
                arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(position.y, position.x) * Mathf.Rad2Deg - 90f);
            }

            arrow.gameObject.SetActive(!onScreen);
            marker.anchoredPosition = position;
        }
    }
}
