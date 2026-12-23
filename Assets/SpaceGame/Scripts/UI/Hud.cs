using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>Screen overlay: crosshair and prompts on foot, flight instruments at the helm.</summary>
    [DefaultExecutionOrder(200)] // after the camera has moved
    public class Hud : MonoBehaviour
    {
        public ShipFlight ship;
        public ShipHull hull;
        public PilotSeat seat;
        public Interactor interactor;
        public Mission mission;
        public Camera view;

        [Header("On foot")]
        public GameObject crosshair;
        public Text prompt;

        [Header("At the helm")]
        public GameObject flightPanel;
        public Text speed;
        public Image throttleFill;
        public Image hullFill;
        public RectTransform stickArea;
        public RectTransform stickDot;
        public RectTransform targetMarker;
        public RectTransform targetArrow;
        public Text targetLabel;

        [Header("General")]
        public Text message;
        public Text beaconCount;
        public Text help;
        public GameObject pausePanel;

        static readonly Color Normal = new Color(0.45f, 0.85f, 1f);
        static readonly Color Danger = new Color(1f, 0.35f, 0.25f);

        const string FootHelp =
            "WASD  walk\nShift  sprint\nSpace  jump\nF  use\nH  hide help";
        const string FlightHelp =
            "Mouse  steer\nW / S  throttle\nA / D  strafe\nSpace / Ctrl  up, down\nQ / E  roll\nShift  boost\nX  all stop\n" +
            "Right mouse  look around\nV  outside view\nT  next target\nF  leave seat\nH  hide help";

        float messageTime;
        bool showHelp = true;

        public void ShowMessage(string text, float seconds)
        {
            message.text = text;
            messageTime = seconds;
        }

        void LateUpdate()
        {
            bool flying = seat.Occupied;
            pausePanel.SetActive(GameSession.Paused);
            crosshair.SetActive(!flying);
            flightPanel.SetActive(flying);

            if (GameInput.HelpPressed) showHelp = !showHelp;
            help.text = !showHelp ? "" : flying ? FlightHelp : FootHelp;

            Interactable usable = interactor.Current;
            prompt.text = usable != null ? $"[F]  {usable.Prompt}" : "";
            beaconCount.text = $"BEACONS  {mission.Recovered}/{mission.Total}";

            messageTime -= Time.deltaTime;
            message.canvasRenderer.SetAlpha(Mathf.Clamp01(messageTime));

            if (flying) UpdateFlight();
            UpdateTarget(flying);
        }

        void UpdateFlight()
        {
            speed.text = ship.EnginesOnline
                ? $"{ship.Speed:0} m/s"
                : "ENGINES OFFLINE\nrepair in the engine room";
            speed.color = ship.EnginesOnline ? Normal : Danger;

            throttleFill.fillAmount = Mathf.Abs(ship.Throttle);
            throttleFill.color = ship.Boosting || ship.Throttle < 0f ? Danger : Normal;
            hullFill.fillAmount = hull.Integrity / 100f;
            hullFill.color = hull.Integrity > 35f ? Normal : Danger;

            stickDot.anchoredPosition = seat.Stick * (stickArea.rect.width * 0.5f);
        }

        void UpdateTarget(bool flying)
        {
            NavPoint target = mission.Target;
            bool show = flying && target != null;
            targetMarker.gameObject.SetActive(show);
            if (!show) return;

            targetLabel.text = $"{target.label}\n{FormatDistance(target.Distance)}";

            var canvas = (RectTransform)targetMarker.parent;
            Vector2 half = canvas.rect.size * 0.5f;
            Vector3 viewport = view.WorldToViewportPoint(target.transform.position);
            var position = new Vector2((viewport.x - 0.5f) * canvas.rect.width, (viewport.y - 0.5f) * canvas.rect.height);
            if (viewport.z < 0f) position = -position; // behind the camera the projection is mirrored

            Vector2 limit = half - new Vector2(90f, 90f);
            bool onScreen = viewport.z > 0f && Mathf.Abs(position.x) < limit.x && Mathf.Abs(position.y) < limit.y;
            if (!onScreen)
            {
                // Slide out along the direction to the target until it reaches the edge.
                if (position.sqrMagnitude < 1f) position = Vector2.down;
                position *= Mathf.Min(limit.x / Mathf.Max(Mathf.Abs(position.x), 0.001f),
                                      limit.y / Mathf.Max(Mathf.Abs(position.y), 0.001f));
                targetArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(position.y, position.x) * Mathf.Rad2Deg - 90f);
            }

            targetArrow.gameObject.SetActive(!onScreen);
            targetMarker.anchoredPosition = position;
        }

        public static string FormatDistance(float metres) =>
            metres >= 1000f ? $"{metres / 1000f:0.0} km" : $"{metres:0} m";
    }
}
