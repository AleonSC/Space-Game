using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Builds the ship from its plan, saves it, and keeps everything that depends on its shape up to date.
    /// The cockpit is always there. The blocks are made here, parts and furniture are copied from the kit, and the
    /// airlock is moved to its place.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ShipStructure : MonoBehaviour
    {
        const int UndoSteps = 50;
        static readonly Vector3 CockpitSpot = new Vector3(0f, 0.05f, 2.75f);

        /// <summary>What it takes to go back to how it was.</summary>
        struct Step
        {
            /// <summary>Null if it was a whole other ship.</summary>
            public List<(Vector3Int cell, Block before)> blocks;
            public ShipPlan plan;
            /// <summary>The parts, the furniture and the neon.</summary>
            public string lists;
        }

        public ShipKit kit;
        public BlockView blocks;
        public NeonView neon;
        [Tooltip("The parts, the lamps and the furniture.")]
        public Transform parts, lamps, furniture;
        [Tooltip("At the back of the cockpit. Stays closed if there is no floor behind it.")]
        public SlidingDoor cockpitDoor;
        [Tooltip("The lights of the cockpit.")]
        public Light[] cockpitLights;
        public Renderer[] cockpitStrips;
        [Tooltip("The whole module. Its door is at the origin and its hatch on the left.")]
        public Transform airlock;

        [Header("Adapts to the shape of the ship")]
        public PlayerController player;
        public ShipFlight flight;
        public ShipEffects effects;
        public ChaseView chaseView;
        public Ufo ufo;
        public ReflectionProbe reflections;
        [Tooltip("The windows of the cockpit, in ship space.")]
        public Vector3[] windows;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        readonly Dictionary<FittingData, Fitting> fittings = new Dictionary<FittingData, Fitting>();
        readonly List<Step> history = new List<Step>();
        ShipPlan plan;
        float[] fullIntensity;
        Color[] fullGlow;

        public ShipPlan Plan => plan;
        public ShipSpace Space { get; private set; }
        public StripSpace Strips { get; private set; }
        public ShipAir Air { get; private set; }
        /// <summary>Goes up with every change.</summary>
        public int Changes { get; private set; }
        /// <summary>The saved ship was from before they were built of blocks. It is kept under another name.</summary>
        public bool Outdated { get; private set; }
        /// <summary>0 to 1, from the light switch.</summary>
        public float LightLevel { get; private set; } = 1f;
        public static string SavePath => Path.Combine(Application.persistentDataPath, "ship.json");

        void Awake()
        {
            // What was shown in the editor
            Clear(lamps);
            Clear(furniture);
            Use(Load() ?? ShipPlan.Standard());
            ShowAll();
        }

        void Start() => reflections.RenderProbe();

        /// <summary>Shows a new ship while editing the scene.</summary>
        public void Preview()
        {
            Use(ShipPlan.Standard());
            ShowAll();
        }

        void Use(ShipPlan plan)
        {
            this.plan = plan;
            Space = new ShipSpace(plan, kit);
            Strips = new StripSpace(plan);
            Tidy(false); // furniture may have changed size since it was saved
        }

        /// <summary>Removes what has no hold any more. Returns the names.</summary>
        List<string> Tidy(bool clipping)
        {
            var removed = new List<string>();
            plan.Tidy(removed);
            Space.Tidy(clipping, removed);
            Strips.Tidy(clipping, removed);
            return removed;
        }

        // ---------------------------------------------------------------- Changing

        /// <summary>Changes blocks, parts, furniture or neon. Can be undone. Returns what the player should know, or null.</summary>
        /// <param name="clipping">Furniture and neon that don't fit any more stay, as long as they touch something.</param>
        public string Change(Action<ShipPlan> change, bool clipping = false)
        {
            if (flight.docking.Active) return "The ship is docked. Leave the station to change it.";
            string lists = plan.ListsToJson();
            plan.grid.Record();
            change(plan);
            List<string> removed = Tidy(clipping);
            var step = new Step { blocks = plan.grid.StopRecording(), lists = lists };
            if (step.blocks.Count == 0 && plan.ListsToJson() == lists) return null;

            string problem = LandedProblem;
            if (problem != null)
            {
                plan.grid.Revert(step.blocks);
                plan.ListsFromJson(lists);
                Show(step.blocks, true); // the lists are new, although nothing has changed
                return problem;
            }
            Remember(step);
            Show(step.blocks, plan.ListsToJson() != lists);
            Save();
            return removed.Count > 0 ? $"Removed with it: {string.Join(", ", removed).ToLower()}. Undo with {Control.Undo.Key()}." : null;
        }

        /// <summary>Starts over with another ship. This can be undone too.</summary>
        public string Replace(ShipPlan other)
        {
            if (flight.docking.Active) return "The ship is docked. Leave the station to change it.";
            ShipPlan before = plan;
            Use(other);
            string problem = LandedProblem;
            if (problem != null)
            {
                Use(before);
                return problem;
            }
            Remember(new Step { plan = before });
            ShowAll();
            KeepPlayerInShip();
            Save();
            return null;
        }

        /// <summary>Why the ship could not stay on the ground like this.</summary>
        string LandedProblem => flight.gear.Landed && plan.LandingProblem is string problem ? $"{problem}. Take off first to change this." : null;

        public string Undo()
        {
            if (history.Count == 0) return "Nothing to undo";
            if (flight.docking.Active) return "The ship is docked. Leave the station to change it.";
            if (flight.gear.Landed && history[history.Count - 1].plan != null) return "Take off first to go back to the other ship.";
            Step step = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            if (step.plan != null)
            {
                Use(step.plan);
                ShowAll();
                KeepPlayerInShip();
            }
            else
            {
                plan.grid.Revert(step.blocks);
                plan.ListsFromJson(step.lists);
                Show(step.blocks, true);
            }
            Save();
            return null;
        }

        void Remember(Step step)
        {
            history.Add(step);
            if (history.Count > UndoSteps) history.RemoveAt(0);
        }

        public void SetLightLevel(float level)
        {
            LightLevel = level;
            blocks.SetLevel(level);
            if (fullIntensity == null)
            {
                fullIntensity = Array.ConvertAll(cockpitLights, light => light.intensity);
                fullGlow = Array.ConvertAll(cockpitStrips, strip => strip.sharedMaterial.GetColor(EmissionColor));
            }
            for (int i = 0; i < cockpitLights.Length; i++) cockpitLights[i].intensity = fullIntensity[i] * level;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < cockpitStrips.Length; i++)
            {
                block.SetColor(EmissionColor, fullGlow[i] * level);
                cockpitStrips[i].SetPropertyBlock(block);
            }
        }

        /// <summary>The visible copy of a piece of furniture.</summary>
        public Fitting Find(FittingData data) => fittings.TryGetValue(data, out Fitting found) ? found : null;

        // ---------------------------------------------------------------- Building

        void ShowAll()
        {
            blocks.Show(plan);
            Adapt(true);
        }

        void Show(List<(Vector3Int cell, Block before)> changed, bool lists)
        {
            blocks.Refresh(changed.ConvertAll(change => change.cell));
            Adapt(lists);
        }

        /// <summary>Brings everything else in line with the blocks.</summary>
        void Adapt(bool lists)
        {
            Changes++;
            Air = new ShipAir(plan);
            blocks.PlaceLamps(Air, lamps);
            neon.Show(plan);
            cockpitDoor.mode = plan.CockpitDoor ? DoorMode.Automatic : DoorMode.Closed;
            if (lists)
            {
                ShowParts();
                ShowFurniture();
            }
            FitShip();
            Physics.SyncTransforms();
            MakeRoomForPlayer();
        }

        void ShowParts()
        {
            Clear(parts);
            var engines = new List<ShipEngine>();
            var legs = new List<LandingLeg>();
            airlock.gameObject.SetActive(plan.Airlock != null);
            foreach (PartData data in plan.parts)
            {
                ShipPart type = data.Type;
                type.Place(data, out Vector3 position, out Quaternion rotation);
                if (type == ShipPart.Airlock)
                {
                    airlock.localPosition = position;
                    airlock.localRotation = rotation;
                    continue;
                }
                GameObject part = Copy(kit.parts[Array.IndexOf(ShipPart.All, type)], position, rotation);
                if (part.TryGetComponent(out ShipEngine engine)) engines.Add(engine);
                if (part.TryGetComponent(out TetherSpot spot)) spot.label = Describe(position);
            }
            foreach (Vector3 hip in plan.Hips())
            {
                if (hip == ShipPlan.NoseHip) Copy(kit.noseHousing, hip, Quaternion.identity);
                legs.Add(Copy(kit.leg.gameObject, hip, Quaternion.identity).GetComponent<LandingLeg>());
            }
            effects.engines = engines.ToArray();
            flight.gear.legs = legs.ToArray();
        }

        /// <summary>Where on the ship a tether spot is, so that the player can tell them apart.</summary>
        static string Describe(Vector3 place)
        {
            string lengthwise = place.z > 0f ? "Front" : place.z > -4f ? "Middle" : "Rear";
            string across = place.x > 2f ? "right" : place.x < -2f ? "left" : place.y > 1f ? "top" : "bottom";
            return $"{lengthwise}, {across}";
        }

        GameObject Copy(GameObject original, Vector3 position, Quaternion rotation)
        {
            GameObject copy = Instantiate(original, parts);
            copy.SetActive(true);
            copy.transform.localPosition = position;
            copy.transform.localRotation = rotation;
            return copy;
        }

        void ShowFurniture()
        {
            var gone = new List<FittingData>();
            foreach (FittingData data in fittings.Keys)
                if (!plan.fittings.Contains(data)) gone.Add(data);
            foreach (FittingData data in gone)
            {
                Discard(fittings[data].gameObject);
                fittings.Remove(data);
            }
            foreach (FittingData data in plan.fittings)
            {
                // The colour can only be changed on a fresh copy.
                if (fittings.TryGetValue(data, out Fitting fitting) && fitting.Color != data.color)
                {
                    Discard(fitting.gameObject);
                    fitting = null;
                }
                if (fitting == null) fittings[data] = fitting = Instantiate(kit.Find(data.item), furniture);
                fitting.Show(data, kit);
            }
        }

        static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--) Discard(parent.GetChild(i).gameObject);
        }

        static void Discard(GameObject thing)
        {
            thing.transform.SetParent(null); // Destroy only happens at the end of the frame
            thing.SetActive(false);
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }

        /// <summary>The player stays in the same place if there is still space.</summary>
        void MakeRoomForPlayer()
        {
            if (Application.isPlaying && player.ControlEnabled && !flight.docking.Active && !Space.CanStand(PlayerFeet)) BringPlayerBack();
        }

        /// <summary>There may be nothing left of the place where they were.</summary>
        void KeepPlayerInShip()
        {
            if (!player.ControlEnabled) return;
            Vector3Int cell = BlockGrid.CellAt(PlayerFeet + Vector3.up * 0.1f);
            for (int down = 0; down <= ShipPlan.DeckHeight; down++)
                if (plan.IsSolid(cell + Vector3Int.down * down)) return;
            BringPlayerBack();
        }

        public Vector3 PlayerFeet => transform.InverseTransformPoint(player.transform.position);

        /// <summary>Puts the player in the cockpit, where there is always air and a floor.</summary>
        public void BringPlayerBack() => player.Teleport(transform.TransformPoint(CockpitSpot));

        /// <param name="feet">In ship space.</param>
        public bool OnLadder(Vector3 feet)
        {
            for (float height = -0.25f; height <= 1.25f; height += 0.25f)
                if (plan.grid[BlockGrid.CellAt(feet + Vector3.up * height)].kind == BlockKind.Ladder) return true;
            return false;
        }

        // ---------------------------------------------------------------- What depends on the shape

        void FitShip()
        {
            var shape = new HullShape(plan);
            Bounds whole = shape.whole;
            int engines = plan.parts.FindAll(part => part.Type.thrust > 0f).Count;
            flight.Fit(shape, engines, plan.Power);
            flight.gear.Fit(whole, airlock.gameObject.activeSelf ? airlock : null, plan.LandingProblem);
            chaseView.Fit(whole);
            ufo.windows = FindWindows();
            foreach (DroneStation station in furniture.GetComponentsInChildren<DroneStation>()) station.roof = TopAbove(station.transform.localPosition);

            reflections.center = whole.center - reflections.transform.localPosition;
            reflections.size = whole.size;
        }

        /// <summary>The height of the highest block over a place.</summary>
        float TopAbove(Vector3 place)
        {
            float top = place.y + 3f;
            CellBox around = CellBox.Between(BlockGrid.CellAt(place - new Vector3(0.7f, 0f, 0.7f)), BlockGrid.CellAt(new Vector3(place.x + 0.7f, BlockGrid.Limits.Max.y * BlockGrid.Cell, place.z + 0.7f)));
            foreach (Vector3Int cell in around.Cells)
                if (plan.IsSolid(cell)) top = Mathf.Max(top, (cell.y + 1) * BlockGrid.Cell);
            return top + 0.4f;
        }

        /// <summary>Some of the windows on all sides with a clear view, for things that want to be seen.</summary>
        ShipWindow[] FindWindows()
        {
            var found = new List<ShipWindow>();
            foreach (Vector3 window in windows)
                found.Add(new ShipWindow { place = window, outward = Mathf.Abs(window.x) > 0.1f ? Vector3.right * Mathf.Sign(window.x) : Vector3.forward });
            foreach (var (cell, block) in plan.grid.All)
            {
                if (block.kind != BlockKind.Glass || found.Count >= 40) continue;
                foreach (int side in new[] { Side.Right, Side.Left, Side.Front, Side.Back })
                {
                    Vector3Int outward = Side.Out[side];
                    if (Air.IsOpen(cell - outward) || !IsClear(cell, outward)) continue;
                    Vector3 place = BlockGrid.Middle(cell) + (Vector3)outward * 0.15f;
                    if (!found.Exists(other => (other.place - place).sqrMagnitude < 1f)) found.Add(new ShipWindow { place = place, outward = outward });
                }
            }
            return found.ToArray();
        }

        bool IsClear(Vector3Int cell, Vector3Int direction)
        {
            for (cell += direction; BlockGrid.Limits.Contains(cell); cell += direction)
                if (plan.IsSolid(cell)) return false;
            return true;
        }

        /// <summary>Call it when the player is done building.</summary>
        public void RenderReflections() => reflections.RenderProbe();

        // ---------------------------------------------------------------- Saving

        ShipPlan Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                ShipPlan saved = ShipPlan.FromJson(File.ReadAllText(SavePath), kit, out bool old);
                if (saved != null) return saved;
                Outdated = old;
                string kept = Path.ChangeExtension(SavePath, old ? ".rooms.json" : ".damaged.json");
                File.Copy(SavePath, kept, true);
                File.Delete(SavePath);
                if (!old) Debug.LogWarning($"{SavePath} is damaged, so the ship starts as new. The file is kept as {Path.GetFileName(kept)}.");
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The saved ship could not be read: {error.Message}");
            }
            return null;
        }

        void Save() => SaveFile.Write(SavePath, plan.ToJson(), "ship");
    }
}
