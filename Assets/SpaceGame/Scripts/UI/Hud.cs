using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>Screen overlay: crosshair and prompts on foot, flight instruments at the helm, suit gauges outside, and the picture from the drone.</summary>
    [DefaultExecutionOrder(200)] // after the camera has moved
    public class Hud : MonoBehaviour
    {
        public ShipFlight ship;
        public ShipHull hull;
        public PilotSeat seat;
        public Interactor interactor;
        public Spacewalk spacewalk;
        public Airlock airlock;
        public Drone drone;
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

        [Header("Outside")]
        public GameObject suitPanel;
        public Image oxygenFill;
        public Text oxygenLabel;
        public Image fuelFill;
        public Text fuelLabel;
        public Text tetherLabel;
        public Image blackout;

        [Header("Drone")]
        public GameObject dronePanel;
        public Text droneSpeed;
        public Image batteryFill;
        public Text batteryLabel;
        public Image signalFill;
        [Tooltip("Noise, twice the size of the screen.")]
        public Image interference;

        [Header("Building")]
        public GameObject buildPanel;
        public Text catalogue;

        [Header("In a derelict station")]
        public GameObject logPanel;
        public Text logTitle, logText;

        [Header("General")]
        public HudMarker marker;
        [Tooltip("Where the ship is, while flying the drone.")]
        public HudMarker homeMarker;
        public Text message;
        public Text beaconCount;
        public Text help;
        public GameObject pausePanel;

        static readonly Color Normal = new Color(0.45f, 0.85f, 1f);
        static readonly Color Danger = new Color(1f, 0.35f, 0.25f);

        const string FootHelp =
            "WASD  walk\nShift  sprint\nSpace  jump\nF  use\nB  build the ship\nH  hide help";
        const string FlightHelp =
            "Mouse  steer\nW / S  throttle\nA / D  strafe\nSpace / Ctrl  up, down\nQ / E  roll\nShift  boost\nR  warp drive\nG  dock, land, take off\nX  all stop\n" +
            "Right mouse  look around\nV  outside view\nT  next target\nF  leave seat\nH  hide help";

        const string GroundHelp =
            "WASD  walk\nShift  sprint\nSpace  jump\nF  use\nH  hide help";

        const string BuildHelp =
            "BUILDING\nMouse wheel  choose\nQ / E  category\nClick  build, move\nHold click  build an area\nX  remove, hold for an area\nR  turn\nC  colour\nZ  undo\n" +
            "Tab  fly around the ship\nN  new ship\nB  done\nH  hide help";
        const string BuildOutsideHelp =
            "BUILDING\nWASD  fly\nSpace / Ctrl  up, down\nShift  faster\nMouse wheel  choose\nQ / E  category\nClick  build, move\nHold click  build an area\n" +
            "X  remove, hold for an area\nR  turn\nC  colour\nZ  undo\nTab  back on foot\nN  new ship\nB  done\nH  hide help";

        const string SuitHelp =
            "WASD  thrust\nSpace / Ctrl  up, down\nMouse  look\nQ / E  roll\nX  brake\nR  reel in, no fuel\nF  clip on, use\nH  hide help";

        const string StationHelp =
            "WASD  float\nSpace / Ctrl  up, down\nMouse  look\nQ / E  roll\nX  stop\nF  use\nH  hide help";

        const string DroneHelp =
            "WASD  fly\nSpace / Ctrl  up, down\nMouse  look\nShift  faster\nV  outside view\nF  send it back\nH  hide help";

        const float ShowAltitude = 60000f; // metres
        const float DroneAltitude = 3000f, FindsBeacons = 5000f;
        const float VeryFar = 100000f;
        const float ReadingDistance = 3.5f;

        float messageTime;
        float oxygenBefore, fuelBefore;
        bool showHelp = true;
        bool explainedWarp, atLimit;

        public bool ShowingMessage => messageTime > 0f;
        /// <summary>What the player is reading, or null.</summary>
        public DataLog OpenLog { get; private set; }

        public void ShowMessage(string text, float seconds)
        {
            message.text = text;
            messageTime = seconds;
        }

        public void ShowLog(DataLog log)
        {
            OpenLog = log;
            logPanel.SetActive(log != null);
            if (log == null) return;
            logTitle.text = log.title;
            logText.text = log.text;
        }

        void LateUpdate()
        {
            if (OpenLog != null && (OpenLog.transform.position - view.transform.position).magnitude > ReadingDistance) ShowLog(null);
            bool flying = seat.Occupied;
            bool outside = spacewalk.Active;
            bool decorating = building.Active;
            pausePanel.SetActive(GameSession.Paused);
            crosshair.SetActive(!flying && !drone.InUse);
            dronePanel.SetActive(drone.Controlled);
            ShowInterference();
            buildPanel.SetActive(decorating);
            catalogue.text = building.Catalogue;
            flightPanel.SetActive(flying);
            suitPanel.SetActive(outside || spacewalk.NoAir);
            blackout.color = tesseract.Whiteout > 0f
                ? new Color(1f, 0.97f, 0.91f, Mathf.SmoothStep(0f, 1f, tesseract.Whiteout))
                : new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, spacewalk.Blackout));

            if (GameInput.HelpPressed) showHelp = !showHelp;
            help.text = !showHelp || drone.InUse && !drone.Controlled ? "" : drone.Controlled ? DroneHelp : flying ? FlightHelp : outside ? spacewalk.Tethered ? SuitHelp : StationHelp : decorating ? building.outside.Active ? BuildOutsideHelp : BuildHelp : player.Outside || ship.docking.Aboard ? GroundHelp : FootHelp;

            Interactable usable = interactor.Current;
            prompt.text = decorating ? building.Prompt : usable != null ? $"[F]  {usable.Prompt}" : flying ? FlightPrompt() : "";
            beaconCount.text = decorating ? building.Status : ship.docking.Open ? $"{ship.docking.Station.label.ToUpper()}\n{ship.docking.Station.Goal}" :
                $"BEACONS  {mission.Recovered}/{mission.Total}\nDERELICTS  {Derelict.CountSalvaged()}/{Derelict.All.Count}";

            messageTime -= Time.deltaTime;
            message.canvasRenderer.SetAlpha(Mathf.Clamp01(messageTime));

            if (flying) UpdateFlight();
            if (outside || spacewalk.NoAir) UpdateSuit();
            if (drone.Controlled) UpdateDrone();
            if (player.AtLimit && !atLimit) ShowMessage("This is as far as you can go on foot.", 4f);
            atLimit = player.AtLimit;

            NavPoint target = mission.Target;
            Vector3 eye = view.transform.position, hatch = airlock.outerDoor.transform.position + Vector3.up;
            Beacon beacon = drone.Controlled ? mission.FindBeacon(eye, FindsBeacons) : null;
            if (building.Leak is Vector3 leak)
                marker.Show(view, building.structure.transform.TransformPoint(leak), "Air gets out here");
            else if (flying && target != null)
                marker.Show(view, target.transform.position, $"{target.label}\n{FormatDistance(target.Distance)}");
            else if (beacon != null)
                marker.Show(view, beacon.transform.position, $"{beacon.Label}\n{FormatDistance((beacon.transform.position - eye).magnitude)}");
            else if (outside && !airlock.PlayerInChamber)
                marker.Show(view, hatch, "Airlock");
            else if ((player.Outside || ship.docking.Open) && !airlock.PlayerInChamber)
                marker.Show(view, hatch, $"Ship\n{FormatDistance((hatch - eye).magnitude)}");
            else
                marker.Hide();

            if (drone.Controlled && drone.Distance > 15f) homeMarker.Show(view, drone.Station.Hatch, $"Ship\n{FormatDistance(drone.Distance)}");
            else homeMarker.Hide();
        }

        void UpdateDrone()
        {
            float altitude = drone.Altitude, battery = drone.Battery;
            droneSpeed.text = FormatSpeed(drone.Speed) + (altitude < DroneAltitude ? $"\n{FormatDistance(altitude)} above {space.Nearest.Label}" : "");
            batteryFill.fillAmount = battery;
            batteryFill.color = battery > 0.2f ? Normal : Danger;
            batteryLabel.text = $"BATTERY  {battery * 100f:0}%";
            signalFill.fillAmount = drone.Signal;
            signalFill.color = drone.Signal > 0.2f ? Normal : Danger;
        }

        /// <summary>Jumps around, so that it looks like a bad picture.</summary>
        void ShowInterference()
        {
            float strength = drone.Interference;
            if (interference.gameObject.activeSelf != strength > 0.01f) interference.gameObject.SetActive(strength > 0.01f);
            if (strength <= 0.01f || GameSession.Paused) return;
            interference.color = new Color(1f, 1f, 1f, strength);
            interference.rectTransform.anchoredPosition = new Vector2(Random.Range(-500f, 500f), Random.Range(-600f, 600f));
            interference.rectTransform.localScale = new Vector3(Random.value < 0.5f ? 1f : -1f, Random.value < 0.5f ? 1f : -1f, 1f);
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
            tetherLabel.text = spacewalk.NoAir ? "NO AIR HERE" : spacewalk.Tethered ? $"TETHER  {tether.Spot.label}  {Mathf.Min(tether.PaidOut, tether.length):0.0} / {tether.length:0} m" : "";
            tetherLabel.color = !spacewalk.NoAir && tether.PaidOut < tether.length - 0.5f ? Normal : Danger;

            if (oxygenBefore > 60f && oxygen <= 60f) ShowMessage($"One minute of oxygen left. Head back to the {(spacewalk.NoAir ? "cockpit" : "airlock")}.", 5f);
            else if (oxygenBefore > 20f && oxygen <= 20f) ShowMessage(spacewalk.NoAir ? "Oxygen critical. Get to the cockpit now." : "Oxygen critical. Get inside now.", 5f);
            else if (fuelBefore > 0f && fuel <= 0f) ShowMessage(spacewalk.Tethered ? "RCS fuel empty. Hold R and the ship will reel you in." : "RCS fuel empty. Hold R to get back to the ship.", 5f);
            oxygenBefore = oxygen;
            fuelBefore = fuel;
        }

        /// <summary>What the pilot can do right now, apart from steering.</summary>
        string FlightPrompt()
        {
            if (tesseract.Inside || ship.Caught || !ship.EnginesOnline) return "";
            if (ship.gear.Landed) return "[G]  Take off";
            if (ship.docking.Docked) return "[G]  Undock";
            if (ship.OnAutopilot) return "";
            if (ship.docking.Possible) return $"[G]  Dock at {ship.docking.InReach.label}";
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
            if (ship.docking.Docked) return $"\ndocked at {ship.docking.Station.label}";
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
