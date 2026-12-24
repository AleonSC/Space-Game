using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>Live readouts on the dashboard screens.</summary>
    public class CockpitDisplay : MonoBehaviour
    {
        public ShipFlight ship;
        public ShipHull hull;
        public Mission mission;
        public Text flight, navigation, systems;
        public Gauge throttle, integrity;
        public float refreshRate = 10f;

        float nextRefresh;

        void Update()
        {
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 1f / refreshRate;

            Hud.FormatSpeed(ship.Speed, out string number, out string unit);
            string state = ship.gear.Landed ? "LANDED" : ship.docking.Docked ? "DOCKED" : ship.OnAutopilot ? "AUTOPILOT" : ship.warp.Engaged ? "WARP DRIVE" : "MANUAL";
            flight.text = $"{Title("SPEED")}\n<color=#e0f5ff><size=78>{number}</size></color> {unit}\n<size=26>{state}</size>";
            float power = ship.warp.Fast ? ship.warp.Strength : Mathf.Abs(ship.Throttle);
            throttle.Show(power, $"{ship.Throttle * 100f:0}%", false, ship.warp.Fast || ship.Boosting || ship.Throttle < 0f);

            NavPoint target = mission.Target;
            navigation.text = target != null
                ? $"{Title("NAVIGATION")}\n<color=#ffb040><size=44>{target.label}</size></color>\n<color=#e0f5ff><size=52>{Hud.FormatDistance(target.Distance)}</size></color>"
                : $"{Title("NAVIGATION")}\nno target";

            systems.text = $"{Title("SYSTEMS")}\n<size=30>" +
                $"ENGINES  {(ship.Engines == 0 ? "<color=#ff5940>NONE</color>" : ship.EnginesOnline ? "<color=#e0f5ff>ONLINE</color>" : "<color=#ff5940>OFFLINE</color>")}\n" +
                $"BEACONS  <color=#e0f5ff>{mission.Recovered}/{mission.Total}</color>\n" +
                $"DERELICTS  <color=#e0f5ff>{Derelict.CountSalvaged()}/{Derelict.All.Count}</color></size>";
            integrity.Show(hull.Integrity / 100f, $"{hull.Integrity:0}%", hull.Integrity <= 35f);
        }

        static string Title(string text) => $"<size=24><color=#8cbdd9>{text}</color></size>";
    }
}
