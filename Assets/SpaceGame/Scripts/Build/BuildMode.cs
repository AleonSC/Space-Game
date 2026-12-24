using System;
using System.Collections.Generic;
using System.Text;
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
        const string Gap = "   ";
        const int LineLength = 105; // letters that fit in the panel

        public PlayerController player;
        public ShipStructure structure;
        public BuildCamera outside;
        public Airlock airlock;
        public Hud hud;
        public AudioSource sound;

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
        public string Catalogue { get; private set; } = "";
        /// <summary>What the ship can and can't do.</summary>
        public string Status { get; private set; } = "";
        /// <summary>Where the air gets out of the room that the player looks from, in ship space. Null if there is no hole.</summary>
        public Vector3? Leak { get; private set; }

        ShipKit Kit => structure.kit;
        ShipPlan Plan => structure.Plan;
        ShipSpace Space => structure.Space;
        Transform View => outside.Active ? outside.transform : player.head;

        void Start()
        {
            tools = BuildTool.All(Kit);
            preview = new BuildPreview(structure.transform, Kit);
            if (structure.Outdated) hud.ShowMessage("Ships are built of blocks now, so you have a new one. Press B to change it.", 12f);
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
            if (active) hud.ShowMessage("Scroll to choose something. Tab to fly around the ship.", 6f);
            else structure.RenderReflections();
        }

        void Work()
        {
            if (drag == Drag.None) ChooseFromCatalogue();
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
            else WorkWithBlock(target);
        }

        void StartOver()
        {
            EmptyHand();
            bool bare = Plan.grid.Count == 0 && Plan.parts.Count == 0;
            string problem = structure.Replace(bare ? ShipPlan.Standard() : ShipPlan.Bare());
            sound.Play();
            hud.ShowMessage(problem ?? (bare ? "The default ship. Undo with Z." : "Just the cockpit. Press N again for the default ship, or Z to undo."), 7f);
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
            if (item == null || distance > (target.any ? target.hit.distance : reach)) return target;
            target.item = item;
            target.itemPoint = target.eye + target.direction * distance;
            target.itemPoint.y = top;
            return target;
        }

        void WorkEmptyHanded(Target target)
        {
            if (target.item != null)
            {
                WorkOnFurniture(target);
                return;
            }
            PartData part = target.any ? Plan.PartAt(target.hit.cell) : null;
            if (part != null) WorkOnPart(part);
            else WorkOnBlock(target);
        }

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
            Catalogue = Describe();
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

        /// <summary>The groups on two lines, and under them what is in the current one.</summary>
        string Describe()
        {
            var groups = new List<string>();
            foreach (BuildTool tool in tools)
                if (groups.Count == 0 || groups[groups.Count - 1] != tool.group) groups.Add(tool.group);
            string current = tools[chosen].group;
            var text = new StringBuilder("<size=17>");
            for (int i = 0; i < groups.Count; i++)
            {
                if (i > 0) text.Append(i == (groups.Count + 1) / 2 ? "\n" : Gap);
                Add(text, groups[i].ToUpper(), groups[i] == current);
            }
            text.Append("</size>\n");

            // A long group is shown in parts that fit on the line
            bool paint = tools[chosen].paint >= 0;
            int length = 0, page = 1, shown = 1;
            var line = new StringBuilder();
            for (int i = tools.FindIndex(tool => tool.group == current); i < tools.Count && tools[i].group == current; i++)
            {
                string label = tools[i].label;
                if (length > 0 && length + label.Length > (paint ? 2 : 1) * LineLength)
                {
                    page++;
                    length = 0;
                    if (i <= chosen) line.Clear();
                }
                if (i == chosen) shown = page;
                if (i <= chosen || page == shown)
                {
                    if (line.Length > 0) line.Append(Gap);
                    Add(line, label, held == tools[i]);
                }
                length += label.Length + Gap.Length;
            }
            text.Append(paint ? $"<size=17>{line}</size>" : line.ToString());
            if (page > 1) text.Append($"{Gap}<size=17>{shown} / {page}</size>");
            return text.ToString();

            static void Add(StringBuilder text, string word, bool selected) => text.Append(selected ? $"<color=#ffb060>{word}</color>" : word);
        }

        void EmptyHand()
        {
            StopDragging();
            PutBack();
            movedPart = null;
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
            Status = $"BLOCKS  {Plan.grid.Count}\n" + (Plan.Thrust <= 0f ? "The ship has no engine" : $"ENGINE POWER  {power * 100f:0}%{(power < 0.99f ? "\nMore engines make it faster" : "")}");
            if (Plan.LandingProblem != null) Status += "\n" + Plan.LandingProblem;
            if (Plan.Airlock == null) Status += "\nThe ship has no airlock";
        }

        /// <summary>Rounds to a whole number of steps.</summary>
        static float Snap(float value, float step) => Mathf.Round(value / step) * step;
    }
}
