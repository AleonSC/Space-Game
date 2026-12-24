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
        public float refreshRate = 10f;

        float nextRefresh;

        void Update()
        {
            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + 1f / refreshRate;

            Hud.FormatSpeed(ship.Speed, out string number, out string unit);
            string state = ship.gear.Landed ? "LANDED" : ship.docking.Docked ? "DOCKED" : ship.OnAutopilot ? "AUTOPILOT" : ship.warp.Engaged ? "WARP DRIVE" : $"THROTTLE {ship.Throttle * 100f:0}%";
            flight.text = $"SPEED\n<size=64>{number}</size> {unit}\n{state}";

            NavPoint target = mission.Target;
            navigation.text = target != null
                ? $"NAV\n{target.label}\n{Hud.FormatDistance(target.Distance)}"
                : "NAV\nno target";

            systems.text =
                $"HULL {hull.Integrity:0}%\n" +
                $"ENGINES {(ship.Engines == 0 ? "NONE" : ship.EnginesOnline ? "ONLINE" : "OFFLINE")}\n" +
                $"BEACONS {mission.Recovered}/{mission.Total}\n" +
                $"DERELICTS {Derelict.CountSalvaged()}/{Derelict.All.Count}";
        }
    }
}
