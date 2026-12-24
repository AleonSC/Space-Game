using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>Screen overlay: crosshair and prompts on foot, flight instruments at the helm, suit gauges outside.</summary>
    [DefaultExecutionOrder(200)] // after the camera has moved
    public class Hud : MonoBehaviour
    {
        public ShipFlight ship;
        public ShipHull hull;
        public PilotSeat seat;
        public Interactor interactor;
        public Spacewalk spacewalk;
        public Airlock airlock;
        public Mission mission;
        public BuildMode building;
        public BlackHole blackHole;
        public SolarSystem space;
        public PlayerController player;
        public Tesseract tesseract;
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

        [Header("Outside")]
        public GameObject suitPanel;
        public Image oxygenFill;
        public Text oxygenLabel;
        public Image fuelFill;
        public Text fuelLabel;
        public Text tetherLabel;
        public Image blackout;

        [Header("Building")]
        public GameObject buildPanel;
        public Text catalogue;

        [Header("General")]
        public Text message;
        public Text beaconCount;
        public Text help;
        public GameObject pausePanel;

        static readonly Color Normal = new Color(0.45f, 0.85f, 1f);
        static readonly Color Danger = new Color(1f, 0.35f, 0.25f);

        const string FootHelp =
            "WASD  walk\nShift  sprint\nSpace  jump\nF  use\nB  build the ship\nH  hide help";
        const string FlightHelp =
            "Mouse  steer\nW / S  throttle\nA / D  strafe\nSpace / Ctrl  up, down\nQ / E  roll\nShift  boost\nR  warp drive\nG  land, take off\nX  all stop\n" +
            "Right mouse  look around\nV  outside view\nT  next target\nF  leave seat\nH  hide help";

        const string GroundHelp =
            "WASD  walk\nShift  sprint\nSpace  jump\nF  use\nH  hide help";

        const string BuildHelp =
            "BUILDING\nMouse wheel  furniture\nQ / E  category\nClick  place, move\nR  turn\nC  colour, paint\nX  remove\nZ  undo\n" +
            "Tab  deck plan, build the ship\nB  done\nH  hide help";
        const string PlanHelp =
            "Mouse wheel  choose a part\nMouse / WASD  choose a place\nClick  build\nX  remove\nZ  undo\nQ / E  turn the ship\nN  new ship\nTab  inside, to furnish\nB  done";

        const string SuitHelp =
            "WASD  thrust\nSpace / Ctrl  up, down\nMouse  look\nQ / E  roll\nX  brake\nR  reel in, no fuel\nF  clip on, use\nH  hide help";

        const float ShowAltitude = 60000f; // metres
        const float VeryFar = 100000f;

        float messageTime;
        float oxygenBefore, fuelBefore;
        bool showHelp = true;
        bool explainedWarp, atLimit;

        public bool ShowingMessage => messageTime > 0f;

        public void ShowMessage(string text, float seconds)
        {
            message.text = text;
            messageTime = seconds;
        }

        void LateUpdate()
        {
            bool flying = seat.Occupied;
            bool outside = spacewalk.Active;
            bool planning = building.deckPlan.IsOpen, decorating = building.Active && !planning;
            pausePanel.SetActive(GameSession.Paused);
            crosshair.SetActive(!flying && !planning);
            buildPanel.SetActive(decorating);
            catalogue.text = building.Catalogue;
            flightPanel.SetActive(flying);
            suitPanel.SetActive(outside);
            blackout.color = tesseract.Whiteout > 0f
                ? new Color(1f, 0.97f, 0.91f, Mathf.SmoothStep(0f, 1f, tesseract.Whiteout))
                : new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, spacewalk.Blackout));

            if (GameInput.HelpPressed) showHelp = !showHelp;
            help.text = !showHelp ? "" : flying ? FlightHelp : outside ? SuitHelp : planning ? PlanHelp : decorating ? BuildHelp : player.Outside ? GroundHelp : FootHelp;

            Interactable usable = interactor.Current;
            prompt.text = decorating ? building.Prompt : usable != null ? $"[F]  {usable.Prompt}" : flying ? FlightPrompt() : "";
            beaconCount.text = planning ? "" : $"BEACONS  {mission.Recovered}/{mission.Total}";

            messageTime -= Time.deltaTime;
            message.canvasRenderer.SetAlpha(Mathf.Clamp01(messageTime));

            if (flying) UpdateFlight();
            if (outside) UpdateSuit();
            if (player.AtLimit && !atLimit) ShowMessage("This is as far as you can go on foot.", 4f);
            atLimit = player.AtLimit;

            NavPoint target = mission.Target;
            if (flying && target != null)
                ShowMarker(target.transform.position, $"{target.label}\n{FormatDistance(target.Distance)}");
            else if (outside && !airlock.PlayerInChamber)
                ShowMarker(airlock.outerDoor.transform.position + Vector3.up, "Airlock");
            else if (player.Outside && !airlock.PlayerInChamber)
                ShowMarker(airlock.outerDoor.transform.position + Vector3.up, $"Ship\n{FormatDistance((airlock.outerDoor.transform.position - view.transform.position).magnitude)}");
            else
                targetMarker.gameObject.SetActive(false);
        }

        void UpdateSuit()
        {
            float oxygen = spacewalk.Oxygen, fuel = spacewalk.Fuel;
            oxygenFill.fillAmount = oxygen / spacewalk.oxygenSeconds;
            oxygenFill.color = oxygen > 60f ? Normal : Danger;
            int seconds = Mathf.CeilToInt(oxygen);
            oxygenLabel.text = $"OXYGEN  {seconds / 60}:{seconds % 60:00}";
            fuelFill.fillAmount = fuel;
            fuelFill.color = fuel > 0.25f ? Normal : Danger;
            fuelLabel.text = $"RCS FUEL  {fuel * 100f:0}%";

            Tether tether = spacewalk.tether;
            tetherLabel.text = $"TETHER  {tether.Spot.label}  {Mathf.Min(tether.PaidOut, tether.length):0.0} / {tether.length:0} m";
            tetherLabel.color = tether.PaidOut < tether.length - 0.5f ? Normal : Danger;

            if (oxygenBefore > 60f && oxygen <= 60f) ShowMessage("One minute of oxygen left. Head back to the airlock.", 5f);
            else if (oxygenBefore > 20f && oxygen <= 20f) ShowMessage("Oxygen critical. Get inside now.", 5f);
            else if (fuelBefore > 0f && fuel <= 0f) ShowMessage("RCS fuel empty. Hold R and the ship will reel you in.", 5f);
            oxygenBefore = oxygen;
            fuelBefore = fuel;
        }

        /// <summary>What the pilot can do right now, apart from steering.</summary>
        string FlightPrompt()
        {
            if (tesseract.Inside || ship.Caught || !ship.EnginesOnline) return "";
            if (ship.gear.Landed) return "[G]  Take off";
            if (ship.gear.Active) return "";
            if (ship.gear.Installed && !ship.warp.Fast && space.Altitude(ship.Position) < ship.gear.highest) return "[G]  Land";
            if (ship.warp.Engaged) explainedWarp = true;
            bool far = mission.Target != null && mission.Target.Distance > VeryFar;
            return far && !explainedWarp ? "[R]  Warp drive" : "";
        }

        /// <summary>The second line under the speed.</summary>
        string Place()
        {
            if (tesseract.Inside) return "";
            if (ship.gear.Landed) return $"\nlanded on {ship.gear.Planet.Label}";
            float altitude = space.Altitude(ship.Position);
            return ship.warp.Engaged && altitude > ShowAltitude ? "\nwarp" : altitude < ShowAltitude ? $"\n{FormatDistance(altitude)} above {space.Nearest.Label}" : "";
        }

        void UpdateFlight()
        {
            speed.text =
                ship.Caught && tesseract.Arriving > 0f ? "falling in" :
                ship.Caught ? $"{FormatSpeed(ship.Speed)}\n{(blackHole.Gas > 0.35f ? "inside the disc" : blackHole.Opening > 0.6f ? "caught in orbit" : "falling in")}" :
                ship.Engines == 0 ? "NO ENGINE\npress F, then B to build one" :
                !ship.EnginesOnline ? "ENGINES OFFLINE\nrepair them at a repair console" :
                ship.Pull >= 1f ? $"{FormatSpeed(ship.Speed)}\nblack hole pulls at {FormatSpeed(ship.Pull)}" : FormatSpeed(ship.Speed) + Place();
            speed.color = ship.EnginesOnline && ship.Pull < blackHole.pullSpeed * 0.3f ? Normal : Danger;

            throttleFill.fillAmount = ship.warp.Fast ? ship.warp.Strength : Mathf.Abs(ship.Throttle);
            throttleFill.color = ship.warp.Fast || ship.Boosting || ship.Throttle < 0f ? Danger : Normal;
            hullFill.fillAmount = hull.Integrity / 100f;
            hullFill.color = hull.Integrity > 35f ? Normal : Danger;

            stickDot.anchoredPosition = seat.Stick * (stickArea.rect.width * 0.5f);
        }

        /// <summary>Marks a place in the world, or points to it from the edge of the screen.</summary>
        void ShowMarker(Vector3 place, string label)
        {
            targetMarker.gameObject.SetActive(true);
            targetLabel.text = label;

            var canvas = (RectTransform)targetMarker.parent;
            Vector2 half = canvas.rect.size * 0.5f;
            Vector3 viewport = view.WorldToViewportPoint(place);
            var position = new Vector2((viewport.x - 0.5f) * canvas.rect.width, (viewport.y - 0.5f) * canvas.rect.height);
            if (viewport.z < 0f) position = -position; // behind the camera the projection is mirrored

            Vector2 limit = half - new Vector2(90f, 190f); // clear of the gauges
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
            metres >= 1e5f ? $"{(metres / 1000f).ToString("#,0", CultureInfo.InvariantCulture)} km" :
            metres >= 1000f ? $"{metres / 1000f:0.0} km" : $"{Mathf.Max(0f, metres):0} m";

        public static string FormatSpeed(float speed)
        {
            FormatSpeed(speed, out string number, out string unit);
            return $"{number} {unit}";
        }

        public static void FormatSpeed(float speed, out string number, out string unit)
        {
            unit = speed >= 10000f ? "km/s" : "m/s";
            number = speed < 10000f ? $"{speed:0}" : speed < 1e5f ? $"{speed / 1000f:0.0}" : (speed / 1000f).ToString("#,0", CultureInfo.InvariantCulture);
        }
    }
}
