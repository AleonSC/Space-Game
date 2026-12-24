using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// An abandoned space station. Without power it is dark, there is no air and everything floats.
    /// Restarting the generator brings back light, air and gravity, and opens the sealed doors.
    /// It must not move within its <see cref="CelestialBody"/>. The ship docks with <see cref="Docking"/>.
    /// Everything the player does here is saved right away, by <see cref="StationSave"/>.
    /// </summary>
    public class Derelict : MonoBehaviour
    {
        const float Solid = 3500f; // metres from the ship. The drone gets this far.
        const float LightUpSeconds = 8f;

        static readonly List<Derelict> all = new List<Derelict>();
        public static IReadOnlyList<Derelict> All => all;

        public string label = "Derelict";
        [Tooltip("In the middle of the docking port, on the floor. Z points into the station.")]
        public Transform port;
        [Tooltip("The ship's autopilot flies around a sphere of this size.")]
        public Transform middle;
        public float size = 40f;
        [Tooltip("Collision, furniture and things to find. Only there while the ship stands still close by.")]
        public GameObject inside;
        public ReflectionProbe reflections;

        [Header("Power")]
        public Generator generator;
        public int cellsNeeded = 1;
        public StationLight[] lights;
        [Tooltip("Stand open or stay shut without power. After that they work again.")]
        public SlidingDoor[] doors = new SlidingDoor[0];
        [Tooltip("Shut as soon as there is power, because there is a hole in the wall behind them.")]
        public SlidingDoor[] bulkheads = new SlidingDoor[0];
        public GameObject emergency;
        public AudioSource hum, groan;

        [Header("Docking")]
        public SlidingDoor portDoor;
        public ShipFlight ship;

        /// <summary>Power cells the player has found here.</summary>
        public int Cells { get; private set; }
        public bool Powered { get; private set; }
        /// <summary>The player has taken what is worth taking.</summary>
        public bool Salvaged { get; private set; }
        /// <summary>It does not move, as seen from the ship.</summary>
        public bool Still => ship.AtRest;

        /// <summary>What to do here next.</summary>
        public string Goal =>
            Salvaged ? "NOTHING LEFT TO TAKE" :
            Powered ? "A SEALED ROOM IS OPEN NOW" :
            Cells < cellsNeeded ? $"FIND POWER CELLS  {Cells}/{cellsNeeded}" : "RESTART THE GENERATOR";

        public static int CountSalvaged()
        {
            int count = 0;
            foreach (Derelict station in all)
                if (station.Salvaged) count++;
            return count;
        }

        CelestialBody body;
        PowerCell[] powerCells;
        OxygenBottle bottle;
        Salvage salvage;
        Vector3 portOffset, middleOffset;
        Quaternion portRotation;
        float sincePower;
        float nextGroan = 6f;
        bool boarded;

        /// <summary>In universe space, like everything the ship flies by.</summary>
        public Vector3 PortPosition => (Vector3)(body.Center + portOffset);
        public Quaternion PortRotation => portRotation;
        public Vector3 Middle => (Vector3)(body.Center + middleOffset);

        void Awake()
        {
            body = GetComponentInParent<CelestialBody>();
            portOffset = body.OffsetOf(port);
            middleOffset = body.OffsetOf(middle);
            portRotation = Quaternion.identity;
            for (Transform t = port; t != body.transform; t = t.parent) portRotation = t.localRotation * portRotation;
            foreach (StationLight lamp in lights) lamp.Show(0f);
            powerCells = inside.GetComponentsInChildren<PowerCell>(true);
            bottle = inside.GetComponentInChildren<OxygenBottle>(true);
            salvage = inside.GetComponentInChildren<Salvage>(true);
            Restore(StationSave.Read(label));
            inside.SetActive(false);
        }

        // ---------------------------------------------------------------- Saving

        public StationRecord Record()
        {
            var record = new StationRecord { label = label, powered = Powered, salvaged = Salvaged, refilled = bottle.Empty };
            for (int i = 0; i < powerCells.Length; i++)
                if (powerCells[i].Taken) record.cells.Add(i);
            return record;
        }

        void Save() => StationSave.Write(all);

        /// <param name="record">From an earlier session. Can be null.</param>
        void Restore(StationRecord record)
        {
            if (record == null) return;
            for (int i = 0; i < powerCells.Length; i++)
            {
                if (!record.cells.Contains(i)) continue;
                powerCells[i].Taken = true;
                Cells++;
            }
            bottle.Empty = record.refilled;
            if (record.powered)
            {
                SwitchOn();
                sincePower = LightUpSeconds + 1f; // it was long ago
                foreach (StationLight lamp in lights) lamp.Show(sincePower);
            }
            if (!record.salvaged) return;
            Salvaged = true;
            salvage.Restore();
        }

        // ---------------------------------------------------------------- Playing

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            bool docking = ship.docking.Station == this;
            bool there = docking || ship.AtRest && body.FromShip.magnitude < Solid;
            if (inside.activeSelf != there) inside.SetActive(there);
            portDoor.mode = docking && ship.docking.Ready ? DoorMode.Open : DoorMode.Closed;

            boarded = docking && ship.docking.Open;
            hum.volume = Mathf.MoveTowards(hum.volume, boarded ? Powered ? 0.35f : 0.22f : 0f, Time.deltaTime * 0.3f);
            hum.pitch = Mathf.MoveTowards(hum.pitch, Powered ? 1.5f : 0.8f, Time.deltaTime * 0.4f);
            if (hum.volume > 0f != hum.isPlaying)
            {
                if (hum.isPlaying) hum.Stop();
                else hum.Play();
            }
            if (Powered) LightUp();
            else if (boarded) Groan();
        }

        /// <summary>The first time the player comes aboard is different from the next ones.</summary>
        public void Board(Hud hud)
        {
            reflections.RenderProbe();
            if (!Powered) hud.ShowMessage($"{label}. No power, no air, no gravity. Find the generator.", 7f);
        }

        public void TakeCell(PowerCell cell)
        {
            cell.Taken = true;
            Cells++;
            Save();
        }

        public void TakeSalvage()
        {
            Salvaged = true;
            Save();
        }

        public void EmptyBottle()
        {
            bottle.Empty = true;
            Save();
        }

        public void PowerUp()
        {
            SwitchOn();
            Save();
        }

        void SwitchOn()
        {
            Powered = true;
            foreach (SlidingDoor door in doors) door.mode = DoorMode.Automatic;
            foreach (SlidingDoor door in bulkheads) door.mode = DoorMode.Closed;
            emergency.SetActive(false);
        }

        /// <summary>One lamp after the other, starting at the generator.</summary>
        void LightUp()
        {
            const float metresPerSecond = 7f;
            if (sincePower > LightUpSeconds) return;
            sincePower += Time.deltaTime;
            foreach (StationLight lamp in lights)
                lamp.Show(sincePower - 1.2f - (lamp.transform.position - generator.transform.position).magnitude / metresPerSecond);
            if (sincePower > LightUpSeconds) reflections.RenderProbe();
        }

        void Groan()
        {
            nextGroan -= Time.deltaTime;
            if (nextGroan > 0f) return;
            nextGroan = Random.Range(9f, 24f);
            groan.pitch = Random.Range(0.7f, 1.1f);
            groan.panStereo = Random.Range(-0.7f, 0.7f);
            groan.PlayOneShot(groan.clip, Random.Range(0.35f, 0.8f));
        }
    }
}
