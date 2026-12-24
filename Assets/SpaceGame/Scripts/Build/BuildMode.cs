using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Lets the player change the ship around them, or from outside with the <see cref="BuildCamera"/>. This part is
    /// about choosing something and looking around. Blocks, parts and furniture have their own files.
    /// </summary>
    [DefaultExecutionOrder(10)] // after the player has moved
    public partial class BuildMode : MonoBehaviour
    {
        const float InsideReach = 9f, OutsideReach = 45f;

        public PlayerController player;
        public ShipStructure structure;
        public BuildCamera outside;
        public Airlock airlock;
        public Hud hud;
        public AudioSource sound;

        /// <summary>Things can be placed through each other, and where nothing holds them.</summary>
        public bool Clipping { get; private set; }

        /// <summary>What the player is looking at, in ship space.</summary>
        struct Target
        {
            public Vector3 eye, direction;
            /// <summary>A block, a part or the cockpit. Only valid if there is one.</summary>
            public ShipSpace.Hit hit;
            public bool any;
            /// <summary>Furniture in front of it, or null.</summary>
            public FittingData item;
            public Vector3 itemPoint; // at the height of the item's top
            public bool onItem;       // that is where the player looks
            /// <summary>A neon strip in front of all that, or null.</summary>
            public StripData strip;
        }

        List<BuildTool> tools;
        int chosen;
        /// <summary>In hand, or null.</summary>
        BuildTool held;
        BuildPreview preview;
        int knownChanges = -1;
        Vector3Int leakFrom;

        public bool Active { get; private set; }
        /// <summary>What can be done with what the player looks at.</summary>
        public string Prompt { get; private set; } = "";
        /// <summary>What there is to choose from.</summary>
        public IReadOnlyList<BuildTool> Tools => tools;
        public BuildTool Chosen => tools[chosen];
        public bool InHand => held != null;
        /// <summary>What the ship can and can't do.</summary>
        public string Status { get; private set; } = "";
        /// <summary>Where the air gets out of the room that the player looks from, in ship space. Null if there is no hole.</summary>
        public Vector3? Leak { get; private set; }

        // For the prompt
        static string TurnKey => $"    {Control.Turn.Key()} turn";
        static string ColourKey => $"    {Control.Colour.Key()} colour";
        static string RemoveKey => $"    {Control.Remove.Key()} remove";
        static string CancelKey => $"    {Control.Cancel.Key()} cancel";
        static string PutBackKey => $"    {Control.Cancel.Key()} put back";
        static string ClipKey => $"    {Control.Clip.Key()} clip";

        ShipKit Kit => structure.kit;
        ShipPlan Plan => structure.Plan;
        ShipSpace Space => structure.Space;
        Transform View => outside.Active ? outside.transform : player.head;

        void Start()
        {
            tools = BuildTool.All(Kit);
            preview = new BuildPreview(structure.transform, Kit);
            if (structure.Outdated) hud.ShowMessage($"Ships are built of blocks now, so you have a new one. Press {Control.Build.Key()} to change it.", 12f);
        }

        void Update()
        {
            if (GameSession.Paused || Time.deltaTime <= 0f) return;
            if (!player.ControlEnabled || !airlock.Idle)
            {
                if (Active) SetActive(false);
                return;
            }
            if (GameInput.BuildPressed) SetActive(!Active);
            if (!Active) return;

            if (GameInput.BuildViewPressed)
            {
                StopDragging();
                if (outside.Active) outside.Close();
                else outside.Open();
                player.Busy = outside.Active;
            }
            if (outside.Active) outside.Tick();
            Work();
            ShowStatus();
        }

        void SetActive(bool active)
        {
            Active = active;
            EmptyHand();
            outside.Close();
            player.Busy = false;
            Leak = null;
            if (active) hud.ShowMessage($"Scroll to choose something. {Control.BuildView.Key()} to fly around the ship.", 6f);
            else structure.RenderReflections();
        }

        void Work()
        {
            if (GameInput.ClipPressed) SwitchClipping();
            if (drag == Drag.None && !MixingColor) ChooseFromCatalogue();
            if (GameInput.UndoPressed)
            {
                if (IsMoving) EmptyHand();
                StopDragging();
                Tell(structure.Undo());
            }
            if (GameInput.NewShipPressed) StartOver();

            Target target = Look();
            if (drag != Drag.None) KeepDragging(target);
            else if (held == null) WorkEmptyHanded(target);
            else if (GameInput.CancelPressed) EmptyHand();
            else if (held.fitting != null) WorkWithFurniture(target);
            else if (held.part != null) WorkWithPart(target);
            else if (held.room) WorkWithRoom(target);
            else if (held.paint >= 0) WorkWithPaint(target);
            else if (held.neon >= 0) WorkWithNeon(target);
            else WorkWithBlock(target);
        }

        void SwitchClipping()
        {
            Clipping = !Clipping;
            knownChanges = -1; // the status names it
            hud.ShowMessage(Clipping ? "Clipping is on. Things can go through each other." : "Clipping is off.", 4f);
            sound.Play();
        }

        void StartOver()
        {
            EmptyHand();
            bool bare = Plan.grid.Count == 0 && Plan.parts.Count == 0;
            string problem = structure.Replace(bare ? ShipPlan.Standard() : ShipPlan.Bare());
            sound.Play();
            hud.ShowMessage(problem ?? (bare ? $"The default ship. Undo with {Control.Undo.Key()}." : $"Just the cockpit. Press {Control.NewShip.Key()} again for the default ship, or {Control.Undo.Key()} to undo."), 7f);
        }

        // ---------------------------------------------------------------- Looking

        Target Look()
        {
            Transform view = View;
            var target = new Target
            {
                eye = structure.transform.InverseTransformPoint(view.position),
                direction = structure.transform.InverseTransformDirection(view.forward)
            };
            float reach = outside.Active ? OutsideReach : InsideReach;
            target.any = Space.Look(target.eye, target.direction, reach, out target.hit);
            FittingData item = Space.Find(target.eye, target.direction, IsCounted, out float distance, out float top);
            float nearest = target.any ? target.hit.distance : reach;
            if (item != null && distance <= nearest)
            {
                nearest = distance;
                target.item = item;
                target.itemPoint = target.eye + target.direction * distance;
                target.onItem = target.itemPoint.y > top - 0.01f;
                target.itemPoint.y = top;
            }
            StripData strip = structure.Strips.Find(target.eye, target.direction, out distance);
            if (strip != null && distance < nearest + 0.02f) target.strip = strip;
            return target;
        }

        void WorkEmptyHanded(Target target)
        {
            if (target.strip != null)
            {
                WorkOnStrip(target.strip);
                return;
            }
            if (target.item != null)
            {
                WorkOnFurniture(target);
                return;
            }
            PartData part = target.any && Plan.grid[target.hit.cell].Empty ? Plan.PartAt(target.hit.cell) : null;
            if (part != null) WorkOnPart(part);
            else WorkOnBlock(target);
        }

        void Change(Action<ShipPlan> change) => Tell(structure.Change(change, Clipping));

        /// <param name="message">What the ship says about a change, or null.</param>
        void Tell(string message)
        {
            if (message != null) hud.ShowMessage(message, 5f);
            sound.Play();
        }

        // ---------------------------------------------------------------- Choosing

        void ChooseFromCatalogue()
        {
            int items = GameInput.NextItem, groups = GameInput.NextGroup;
            if (items != 0 || groups != 0)
            {
                // The first turn of the wheel picks up what was chosen last.
                bool started = held != null && !IsMoving;
                if (groups != 0) chosen = GroupStart(chosen, groups);
                else if (started) chosen = (chosen + items + tools.Count) % tools.Count;
                EmptyHand();
                TakeInHand(tools[chosen]);
            }
        }

        void TakeInHand(BuildTool tool)
        {
            held = tool;
            chosen = Mathf.Max(0, tools.IndexOf(tool));
            slopeTurn = -1;
            turnedByHand = false;
            swap = tool.block == BlockKind.Glass || tool.block == BlockKind.Light;
        }

        bool IsMoving => movedItem != null || movedPart != null;

        int GroupStart(int index, int step)
        {
            string group = tools[index].group;
            while (tools[index].group == group) index = (index + step + tools.Count) % tools.Count;
            group = tools[index].group;
            while (index > 0 && tools[index - 1].group == group) index--;
            return index;
        }

        void EmptyHand()
        {
            StopDragging();
            PutBack();
            movedPart = null;
            mixing = false;
            held = null;
            preview.Hide();
        }

        // ---------------------------------------------------------------- What the ship lacks

        void ShowStatus()
        {
            Vector3 eye = structure.transform.InverseTransformPoint(View.position);
            Vector3Int from = BlockGrid.CellAt(eye);
            bool changed = knownChanges != structure.Changes;
            if (changed || from != leakFrom)
            {
                leakFrom = from;
                Leak = structure.Air.FindLeak(eye, out Vector3 hole) ? hole : null;
            }
            if (!changed) return;
            knownChanges = structure.Changes;
            float power = Plan.Power;
            Status = $"#SHIP\nBLOCKS\t{Plan.grid.Count}\n" + (Plan.Thrust <= 0f ? "The ship has no engine" : $"ENGINE POWER\t{power * 100f:0}%{(power < 0.99f ? "\nMore engines make it faster" : "")}");
            if (Plan.LandingProblem != null) Status += "\n" + Plan.LandingProblem;
            if (Plan.Airlock == null) Status += "\nThe ship has no airlock";
            if (Clipping) Status += "\nCLIPPING\t<color=#ffb040>on</color>";
        }

        /// <summary>Rounds to a whole number of steps.</summary>
        static float Snap(float value, float step) => Mathf.Round(value / step) * step;
    }
}
