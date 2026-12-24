using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Keeps where the ship is, how damaged it is and which beacons were found between sessions, in flight.json.
    /// The player always wakes up on board, and the ship stands still.
    /// </summary>
    public static class FlightSave
    {
        const string What = "flight";

        [Serializable]
        class Record
        {
            /// <summary>Of the <see cref="SolarSystem"/>. The planets move on from where they were.</summary>
            public double time;
            /// <summary>What the ship is close to, and where it is from there. Turns along with it.</summary>
            public string body = "";
            public Vector3d place;
            public Quaternion rotation = Quaternion.identity;
            public bool landed;
            /// <summary>The station the ship is docked to.</summary>
            public string station = "";
            public float hull = 100f;
            public bool disabled;
            public List<string> beacons = new List<string>();
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, "flight.json");

        public static void Write(ShipFlight ship)
        {
            SolarSystem space = ship.space;
            var record = new Record
            {
                time = space.Time,
                hull = ship.hull.Integrity,
                disabled = ship.hull.Disabled,
                beacons = ship.gear.mission.FoundBeacons()
            };
            if (!ship.tesseract.Inside) // which leads back to the start
            {
                record.place = space.Locate(ship.Position, out CelestialBody body);
                if (ship.gear.OnGround) record.place = ship.gear.Stand(out body);
                record.body = body.name;
                record.rotation = Quaternion.Inverse(body.Attitude) * ship.Rotation;
                record.landed = ship.gear.OnGround;
                if (ship.docking.OnRails) record.station = ship.docking.Station.label;
            }
            SaveFile.Write(SavePath, JsonUtility.ToJson(record, true), What);
        }

        /// <summary>Call it before anything has moved.</summary>
        public static void Restore(ShipFlight ship)
        {
            var record = SaveFile.Read<Record>(SavePath, What);
            if (record == null) return;

            SolarSystem space = ship.space;
            ship.hull.Restore(record.hull, record.disabled);
            ship.gear.mission.Restore(record.beacons ?? new List<string>());

            CelestialBody body = Array.Find(space.bodies, other => other.name == record.body);
            if (body == null) space.Restore(record.time, space.home, space.start);
            else space.Restore(record.time, body, record.place);
            ship.Restart(Vector3.zero, body == null ? Quaternion.identity : (body.Attitude * record.rotation).normalized, Vector3.zero);
            if (body == null) return;
            if (record.landed) ship.gear.Restore(body, record.place, record.rotation.normalized);
            if (!string.IsNullOrEmpty(record.station)) ship.docking.Restore(record.station);
        }
    }
}
