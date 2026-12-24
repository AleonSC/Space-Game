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
        [Tooltip("Opens up around something that can be used.")]
        public Image reticle;
        public KeyText prompt;

        [Header("At the helm")]
        public GameObject flightPanel;
        public Text speed;
        public KeyText speedNote;
        public Gauge throttle, hullGauge;
        public RectTransform stickArea;
        public RectTransform stickDot;
        [Tooltip("From the middle to the dot.")]
        public RectTransform stickLine;

        [Header("Outside")]
        public GameObject suitPanel;
        public Gauge oxygen, fuel;
        public KeyText tetherLabel;
        public Image blackout;

        [Header("Drone")]
        public GameObject dronePanel;
        public Text droneSpeed;
        public KeyText droneNote;
        public Gauge battery, signal;
        [Tooltip("Blinks while there is a picture.")]
        public Image recording;
        [Tooltip("Noise, twice the size of the screen.")]
        public Image interference;

        [Header("Building")]
        public GameObject buildPanel;
        public Catalogue catalogue;

        [Header("In a derelict station")]
        public GameObject logPanel;
        public Text logTitle, logText;

        [Header("General")]
        [Tooltip("What is in the middle at the bottom of the screen.")]
        public RectTransform[] cards;
        [Tooltip("Everything, except for what covers the whole screen.")]
        public CanvasGroup everything;
        public HudMarker marker;
        [Tooltip("Where the ship is, while flying the drone.")]
        public HudMarker homeMarker;
        public KeyText message;
        public CanvasGroup messageGroup;
        public KeyText status;
        public KeyText help;

        public static readonly Color Normal = new Color(0.45f, 0.85f, 1f), Bright = new Color(0.88f, 0.96f, 1f);
        public static readonly Color Accent = new Color(1f, 0.69f, 0.25f), Danger = new Color(1f, 0.35f, 0.25f);

        enum Place { Foot, Ground, Helm, Suit, Station, Drone, Build, BuildOutside }

        const float ShowAltitude = 60000f; // metres
        const float DroneAltitude = 3000f, FindsBeacons = 5000f;
        const float VeryFar = 100000f;
        const float ReadingDistance = 3.5f;
        const float PromptBelowCrosshair = -64f, PromptBelowDial = -150f;
        const float HelpEdge = 36f, HelpAbovePanels = 190f; // from the edges of the screen
        const float LongestMessage = 1000f;

        float messageTime;
        float oxygenBefore, fuelBefore;
        bool showHelp = true;
        bool explainedWarp, atLimit;
        Place helpFor;
        int helpVersion = -1;
        float messageShown;

        public bool ShowingMessage => messageTime > 0f;
        /// <summary>What the player is reading, or null.</summary>
        public DataLog OpenLog { get; private set; }

        /// <param name="text">Can have keys in it, like "Press [F]".</param>
        public void ShowMessage(string text, float seconds)
        {
            if (messageTime <= 0f || message.text != text) messageShown = 0f;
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
            everything.alpha = Mathf.MoveTowards(everything.alpha, GameSession.Paused ? 0f : 1f, Time.unscaledDeltaTime * 6f);
            crosshair.SetActive(!flying && !drone.InUse);
            dronePanel.SetActive(drone.Controlled);
            ShowInterference();
            buildPanel.SetActive(decorating);
            if (decorating) catalogue.Show(building.Tools, building.Chosen, building.InHand);
            flightPanel.SetActive(flying);
            suitPanel.SetActive(outside || spacewalk.NoAir);
            blackout.color = tesseract.Whiteout > 0f
                ? new Color(1f, 0.97f, 0.91f, Mathf.SmoothStep(0f, 1f, tesseract.Whiteout))
                : new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, spacewalk.Blackout));

            // On a narrow screen, lines are broken instead of running into the panels at the sides
            float width = ((RectTransform)transform).rect.width;
            message.Fit(Mathf.Min(LongestMessage, width - 2f * (HelpEdge + ((RectTransform)status.transform).rect.width)));
            prompt.Fit(decorating && help.text != "" ? width - 2f * (HelpEdge + ((RectTransform)help.transform).rect.width + prompt.padding.x) : 0f);

            Interactable usable = interactor.Current;
            prompt.text = decorating ? building.Prompt : usable != null ? $"{Control.Use.Key()} {usable.Prompt}" : flying ? FlightPrompt() : "";
            status.text = decorating ? building.Status : ship.docking.Open ? $"#{ship.docking.Station.label.ToUpper()}\n{ship.docking.Station.Goal}" :
                $"BEACONS\t{Count(mission.Recovered, mission.Total)}\nDERELICTS\t{Count(Derelict.CountSalvaged(), Derelict.All.Count)}";
            ((RectTransform)prompt.transform).anchoredPosition = new Vector2(0f, flying ? PromptBelowDial : PromptBelowCrosshair);
            ShowReticle(usable != null);
            ShowHelp(drone.Controlled ? Place.Drone : flying ? Place.Helm : outside ? spacewalk.Tethered ? Place.Suit : Place.Station :
                decorating ? building.outside.Active ? Place.BuildOutside : Place.Build : player.Outside || ship.docking.Aboard ? Place.Ground : Place.Foot);

            messageTime -= Time.deltaTime;
            messageShown += Time.deltaTime;
            float hidden = Mathf.Pow(1f - Mathf.Clamp01(messageShown / 0.25f), 2f);
            messageGroup.alpha = everything.alpha * Mathf.Clamp01(messageTime * 2f) * (1f - hidden);
            message.transform.localScale = new Vector3(1f + hidden * 0.08f, 1f - hidden * 0.4f, 1f);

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
                marker.Show(view, target.transform.position, target.label, target.Distance);
            else if (beacon != null)
                marker.Show(view, beacon.transform.position, beacon.Label, (beacon.transform.position - eye).magnitude);
            else if (outside && !airlock.PlayerInChamber)
                marker.Show(view, hatch, "Airlock");
            else if ((player.Outside || ship.docking.Open) && !airlock.PlayerInChamber)
                marker.Show(view, hatch, "Ship", (hatch - eye).magnitude);
            else
                marker.Hide();

            if (drone.Controlled && drone.Distance > 15f) homeMarker.Show(view, drone.Station.Hatch, "Ship", drone.Distance);
            else homeMarker.Hide();
        }

        // ---------------------------------------------------------------- Keys

        void ShowHelp(Place place)
        {
            if (GameInput.HelpPressed && !GameSession.Paused) showHelp = !showHelp;
            if (!showHelp || OpenLog != null || drone.InUse && !drone.Controlled)
            {
                help.text = "";
                return;
            }
            if (help.text == "" || helpFor != place || helpVersion != Controls.Version)
            {
                helpFor = place;
                helpVersion = Controls.Version;
                help.text = Help(place) + Line("hide this", Control.Help) + "[Esc]\tmenu, change the keys";
            }

            // Above the card in the middle if there is no room next to it
            float card = 0f;
            foreach (RectTransform rect in cards)
                if (rect.gameObject.activeInHierarchy) card = Mathf.Max(card, rect.rect.width);
            var panel = (RectTransform)help.transform;
            float free = (((RectTransform)transform).rect.width - card) * 0.5f - HelpEdge - 10f;
            panel.anchoredPosition = new Vector2(HelpEdge, panel.rect.width > free ? HelpAbovePanels : HelpEdge);
        }

        static string Line(string text, params Control[] controls) => $"{Controls.Keys(controls)}\t{text}\n";

        static string Walk(string text) => Line(text, Control.WalkForward, Control.WalkLeft, Control.WalkBack, Control.WalkRight);

        static string Help(Place place)
        {
            const string look = "[Mouse]\tlook\n";
            string upDown = Line("up, down", Control.Up, Control.Down), roll = Line("roll", Control.RollLeft, Control.RollRight);
            switch (place)
            {
                case Place.Foot:
                case Place.Ground:
                    return "#ON FOOT\n" + Walk("walk") + Line("sprint", Control.Sprint) + Line("jump", Control.Jump) + Line("use", Control.Use) +
                           (place == Place.Foot ? Line("build the ship", Control.Build) : "");
                case Place.Helm:
                    return "#AT THE HELM\n[Mouse]\tsteer\n" + Line("throttle", Control.ThrottleUp, Control.ThrottleDown) + Line("strafe", Control.StrafeLeft, Control.StrafeRight) +
                           upDown + roll + Line("boost", Control.Boost) + Line("warp drive", Control.Warp) + Line("dock, land, take off", Control.Land) + Line("stop", Control.Stop) +
                           Line("look around", Control.LookAround) + Line("outside view", Control.View) + Line("next target", Control.NextTarget) + Line("leave the seat", Control.Use);
                case Place.Suit:
                    return "#SPACEWALK\n" + Walk("thrust") + upDown + look + roll + Line("brake", Control.Stop) + Line("reel in, no fuel", Control.Reel) + Line("clip on, use", Control.Use);
                case Place.Station:
                    return "#WEIGHTLESS\n" + Walk("float") + upDown + look + roll + Line("stop", Control.Stop) + Line("use", Control.Use);
                case Place.Drone:
                    return "#DRONE\n" + Walk("fly") + upDown + look + Line("faster", Control.Boost) + Line("outside view", Control.View) + Line("send it back", Control.Use);
                default:
                    bool outside = place == Place.BuildOutside;
                    return "#BUILDING\n" + (outside ? Walk("fly") + upDown + Line("faster", Control.Sprint) : "") +
                           "[Wheel]\tchoose\n" + Line("category", Control.PreviousGroup, Control.NextGroup) + Line("build, hold for an area", Control.Place) +
                           Line("remove, hold for an area", Control.Remove) + Line("turn", Control.Turn) + Line("colour", Control.Colour) + Line("clipping", Control.Clip) + Line("undo", Control.Undo) +
                           Line(outside ? "back on foot" : "fly around the ship", Control.BuildView) + Line("new ship", Control.NewShip) + Line("done", Control.Build);
            }
        }

        // ---------------------------------------------------------------- Parts of the screen

        /// <summary>A dot for each, bright for the ones that are done.</summary>
        static string Count(int done, int total) =>
            $"{done}/{total}  <color=#ffb040>{new string('\u2022', done)}</color><color=#48606e>{new string('\u2022', total - done)}</color>";

        void ShowReticle(bool usable)
        {
            float speed = 1f - Mathf.Exp(-16f * Time.deltaTime);
            reticle.color = Color.Lerp(reticle.color, usable ? Accent : new Color(Normal.r, Normal.g, Normal.b, 0f), speed);
            reticle.rectTransform.localScale = Vector3.Lerp(reticle.rectTransform.localScale, Vector3.one * (usable ? 1f : 0.4f), speed);
        }

        void UpdateDrone()
        {
            float altitude = drone.Altitude;
            droneSpeed.text = BigSpeed(drone.Speed);
            droneNote.text = altitude < DroneAltitude ? $"{FormatDistance(altitude)} above {space.Nearest.Label}" : "";
            battery.Show(drone.Battery, $"{drone.Battery * 100f:0}%", drone.Battery <= 0.2f);
            signal.Show(drone.Signal, $"{drone.Signal * 100f:0}%", drone.Signal <= 0.2f);
            recording.color = new Color(Danger.r, Danger.g, Danger.b, Mathf.Repeat(Time.time, 1.2f) < 0.7f ? 1f : 0.15f);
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
            float oxygenLeft = spacewalk.Oxygen, fuelLeft = spacewalk.Fuel;
            int seconds = Mathf.CeilToInt(oxygenLeft);
            oxygen.Show(oxygenLeft / spacewalk.oxygenSeconds, $"{seconds / 60}:{seconds % 60:00}", oxygenLeft <= 60f);
            fuel.Show(fuelLeft, $"{fuelLeft * 100f:0}%", fuelLeft <= 0.25f);

            Tether tether = spacewalk.tether;
            bool taut = tether.PaidOut >= tether.length - 0.5f;
            tetherLabel.text = spacewalk.NoAir ? "<color=#ff5940>NO AIR HERE</color>" : spacewalk.Tethered
                ? $"TETHER    {tether.Spot.label}    <color={(taut ? "#ff5940" : "#73d9ff")}>{Mathf.Min(tether.PaidOut, tether.length):0.0} / {tether.length:0} m</color>" : "";

            if (oxygenBefore > 60f && oxygenLeft <= 60f) ShowMessage($"One minute of oxygen left. Head back to the {(spacewalk.NoAir ? "cockpit" : "airlock")}.", 5f);
            else if (oxygenBefore > 20f && oxygenLeft <= 20f) ShowMessage(spacewalk.NoAir ? "Oxygen critical. Get to the cockpit now." : "Oxygen critical. Get inside now.", 5f);
            else if (fuelBefore > 0f && fuelLeft <= 0f) ShowMessage(spacewalk.Tethered ? $"RCS fuel empty. Hold {Control.Reel.Key()} and the ship will reel you in." : $"RCS fuel empty. Hold {Control.Reel.Key()} to get back to the ship.", 5f);
            oxygenBefore = oxygenLeft;
            fuelBefore = fuelLeft;
        }

        /// <summary>What the pilot can do right now, apart from steering.</summary>
        string FlightPrompt()
        {
            if (tesseract.Inside || ship.Caught || !ship.EnginesOnline) return "";
            if (ship.gear.Landed) return $"{Control.Land.Key()} Take off";
            if (ship.docking.Docked) return $"{Control.Land.Key()} Undock";
            if (ship.OnAutopilot) return "";
            if (ship.docking.Possible) return $"{Control.Land.Key()} Dock at {ship.docking.InReach.label}";
            if (ship.gear.Installed && !ship.warp.Fast && space.Altitude(ship.Position) < ship.gear.highest) return $"{Control.Land.Key()} Land";
            if (ship.warp.Engaged) explainedWarp = true;
            bool far = mission.Target != null && mission.Target.Distance > VeryFar;
            return far && !explainedWarp ? $"{Control.Warp.Key()} Warp drive" : "";
        }

        /// <summary>The line under the speed.</summary>
        string SpeedNote()
        {
            if (ship.Caught) return tesseract.Arriving > 0f ? "" : blackHole.Gas > 0.35f ? "inside the disc" : blackHole.Opening > 0.6f ? "caught in orbit" : "falling in";
            if (ship.Engines == 0) return $"{Control.Use.Key()} then {Control.Build.Key()} to build one";
            if (!ship.EnginesOnline) return "repair them at a repair console";
            if (ship.Pull >= 1f) return $"black hole pulls at {FormatSpeed(ship.Pull)}";
            if (tesseract.Inside) return "";
            if (ship.gear.Landed) return $"landed on {ship.gear.Planet.Label}";
            if (ship.docking.Docked) return $"docked at {ship.docking.Station.label}";
            float altitude = space.Altitude(ship.Position);
            return altitude < ShowAltitude ? $"{FormatDistance(altitude)} above {space.Nearest.Label}" : ship.warp.Engaged ? "warp" : "";
        }

        void UpdateFlight()
        {
            bool offline = !ship.EnginesOnline && !ship.Caught;
            speed.text = ship.Caught && tesseract.Arriving > 0f ? "<size=34>FALLING IN</size>" :
                offline ? $"<size=34>{(ship.Engines == 0 ? "NO ENGINE" : "ENGINES OFFLINE")}</size>" : BigSpeed(ship.Speed);
            speed.color = ship.EnginesOnline && ship.Pull < blackHole.pullSpeed * 0.3f ? Bright : Danger;
            speedNote.text = SpeedNote();

            bool warping = ship.warp.Fast;
            throttle.Show(warping ? ship.warp.Strength : Mathf.Abs(ship.Throttle), warping ? "WARP" : $"{ship.Throttle * 100f:0}%", false, warping || ship.Boosting || ship.Throttle < 0f);
            hullGauge.Show(hull.Integrity / 100f, $"{hull.Integrity:0}%", hull.Integrity <= 35f);

            Vector2 stick = seat.Stick * (stickArea.rect.width * 0.5f);
            stickDot.anchoredPosition = stick;
            stickLine.sizeDelta = new Vector2(stick.magnitude, stickLine.sizeDelta.y);
            stickLine.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(stick.y, stick.x) * Mathf.Rad2Deg);
        }

        static string BigSpeed(float speed)
        {
            FormatSpeed(speed, out string number, out string unit);
            return $"{number} <size=24>{unit}</size>";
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
