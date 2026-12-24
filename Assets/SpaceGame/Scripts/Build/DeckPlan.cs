using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>
    /// The map of the ship where parts are added and removed, next to a view of the ship from outside.
    /// The front of the ship is at the top.
    /// </summary>
    public class DeckPlan : MonoBehaviour
    {
        public ShipStructure structure;
        public ShipyardView view;
        public CameraRig cameraRig;
        public PlayerController player;
        public Hud hud;
        public AudioSource sound;

        [Header("Screen")]
        public GameObject panel;
        [Tooltip("The map. The cells are in here.")]
        public RectTransform map;
        [Tooltip("Enough for the biggest ship.")]
        public Image[] cells;
        public Text[] labels;
        public RectTransform pointer;
        public RectTransform hereMarker;
        public Text status, details;
        public Vector2 cellSize = new Vector2(100f, 58f);
        public float gap = 5f;

        /// <summary>A part of the ship, or a place where the chosen part can be added.</summary>
        struct Cell
        {
            public RoomData room;
            public int column, row;
            /// <summary>The chosen part can go here.</summary>
            public bool free;
            /// <summary>There is a room here, which would move back to make space for the chosen one.</summary>
            public bool between;
        }

        static readonly Color Room = new Color(0.12f, 0.32f, 0.42f, 0.95f), Outside = new Color(0.17f, 0.22f, 0.28f, 0.95f);
        static readonly Color Free = new Color(0.12f, 0.42f, 0.24f, 0.7f), Selected = new Color(0.85f, 0.45f, 0.12f, 0.95f);
        const string Orange = "#ffb060", Missing = "#ff7a50";

        readonly List<Cell> list = new List<Cell>();
        int selected = -1; // nothing
        int partIndex;
        int hereId;
        int builtId = -1; // so that a double click does not build two rooms
        Vector2 pointerPosition;
        bool pointing, stickHeld;
        Renderer marker;

        public bool IsOpen { get; private set; }

        ShipPart Chosen => ShipPart.All[partIndex];
        ShipPlan Plan => structure.Plan;

        public void Open()
        {
            IsOpen = true;
            pointing = false;
            selected = -1;
            partIndex = System.Array.IndexOf(ShipPart.All, FirstNeeded());
            MakeList();
            SelectFree();
            Show();
            panel.SetActive(true);
            hud.ShowMessage("", 0f);
            view.Show(true);
            cameraRig.Follow(view.viewPoint, 0.9f);
        }

        /// <summary>A ship needs a room or two first, and then what it takes to fly.</summary>
        ShipPart FirstNeeded()
        {
            if (Plan.Count(RoomKind.Room) > 0)
            {
                if (Plan.Count(RoomKind.Engine) == 0) return ShipPart.Engine;
                if (!Plan.HasGear) return ShipPart.Gear;
                if (Plan.Airlock == null) return ShipPart.Airlock;
            }
            return System.Array.Find(ShipPart.All, part => part.preset != null);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            panel.SetActive(false);
            view.Show(false);
            if (marker != null) marker.gameObject.SetActive(false);
            cameraRig.Follow(player.head, 0.7f);
        }

        /// <summary>Called every frame while it is open.</summary>
        public void Tick()
        {
            if (GameInput.DeckPlanPressed || GameInput.CancelPressed)
            {
                Close();
                return;
            }
            view.Turn(GameInput.NextGroup);
            int next = GameInput.NextItem;
            if (next != 0)
            {
                partIndex = (partIndex + next + ShipPart.All.Length) % ShipPart.All.Length;
                builtId = -1;
                Refresh();
            }
            Point();
            Step();
            if (selected < 0 || list[selected].room?.id != builtId) builtId = -1;

            if (GameInput.UndoPressed) Done(structure.Undo());
            else if (GameInput.NewShipPressed) StartOver();
            else if (GameInput.PlacePressed) Build();
            else if (GameInput.RemovePressed) Remove();
            Show();
        }

        void Build()
        {
            if (selected < 0) return;
            Cell cell = list[selected];
            if (!cell.free || cell.room != null && cell.room.id == builtId)
            {
                hud.ShowMessage(Chosen.IsGear && cell.room.gear ? "There is landing gear already" : $"{Chosen.name}: choose a green place", 3f);
                return;
            }
            Done(Chosen.IsGear ? structure.SetGear(cell.room, true) : structure.Add(Chosen, cell.column, cell.row));
            builtId = Chosen.IsGear ? -1 : Plan.At(cell.column, cell.row).id;
        }

        void Remove()
        {
            if (selected < 0) return;
            RoomData room = list[selected].room;
            if (room == null) return;
            bool gear = Chosen.IsGear && room.gear;
            string reason = gear ? null : Plan.WhyNotRemove(room);
            if (reason != null) hud.ShowMessage(reason, 3f);
            else Done(gear ? structure.SetGear(room, false) : structure.Remove(room));
        }

        /// <summary>First just the cockpit. Once more for a ship that has everything.</summary>
        void StartOver()
        {
            bool bare = Plan.rooms.Count == 1;
            Done(structure.Replace(bare ? ShipPlan.ReadyMade() : ShipPlan.New()) ??
                 (bare ? "A ready-made ship. Undo with Z." : "Just the cockpit. Press N again for a ready-made ship. Undo with Z."));
        }

        void Done(string message)
        {
            if (message != null) hud.ShowMessage(message, 5f);
            sound.Play();
            Refresh();
        }

        // ---------------------------------------------------------------- Places

        /// <summary>After the ship or the chosen part has changed. Keeps the same place selected.</summary>
        void Refresh()
        {
            Cell before = selected >= 0 ? list[selected] : default;
            bool any = selected >= 0;
            MakeList();
            if (pointing) return; // Point() looks again
            selected = any ? list.FindIndex(cell => cell.column == before.column && cell.row == before.row) : -1;
            if (selected < 0) SelectFree();
        }

        void SelectFree()
        {
            selected = list.FindIndex(cell => cell.free && !cell.between && cell.column == 0);
            if (selected < 0) selected = list.FindIndex(cell => cell.free && !cell.between);
            if (selected < 0) selected = 0;
        }

        void MakeList()
        {
            list.Clear();
            hereId = structure.PlayerRoom?.id ?? -1;
            foreach (RoomData room in Plan.rooms)
            {
                bool free = Chosen.IsGear ? room.IsRoom && !room.gear : Plan.CanAdd(Chosen.kind, room.column, room.row);
                bool between = free && !Chosen.IsGear && room.IsRoom;
                list.Add(new Cell { room = room, column = room.column, row = room.row, free = free, between = between });
            }
            if (Chosen.IsGear) return;
            for (int row = 0; row < ShipPlan.MaxRows; row++)
                for (int column = -ShipPlan.MaxColumn; column <= ShipPlan.MaxColumn; column++)
                    if (Plan.At(column, row) == null && Plan.CanAdd(Chosen.kind, column, row))
                        list.Add(new Cell { column = column, row = row, free = true });
        }

        /// <summary>On the map.</summary>
        Vector2 PositionOf(Cell cell)
        {
            float middle = (ShipPlan.MaxRows - 2) * 0.5f;
            return new Vector2(cell.column * (cellSize.x + gap), (middle - cell.row) * (cellSize.y + gap));
        }

        void Point()
        {
            Vector2 moved = GameInput.MouseDelta;
            if (moved != Vector2.zero)
            {
                pointing = true;
                Vector2 half = map.rect.size * 0.5f;
                pointerPosition += moved;
                pointerPosition.x = Mathf.Clamp(pointerPosition.x, -half.x, half.x);
                pointerPosition.y = Mathf.Clamp(pointerPosition.y, -half.y, half.y);
            }
            if (!pointing) return;
            selected = list.FindIndex(cell =>
            {
                Vector2 offset = pointerPosition - PositionOf(cell);
                return Mathf.Abs(offset.x) <= (cellSize.x + gap) * 0.5f && Mathf.Abs(offset.y) <= (cellSize.y + gap) * 0.5f;
            });
        }

        /// <summary>Moves the selection with the walking keys or the left stick.</summary>
        void Step()
        {
            Vector2 move = GameInput.Move;
            bool held = move.magnitude > 0.5f;
            bool pressed = held && !stickHeld;
            stickHeld = held;
            if (!pressed) return;
            pointing = false;
            if (selected < 0)
            {
                SelectFree();
                return;
            }

            Vector2 from = PositionOf(list[selected]);
            Vector2 direction = Mathf.Abs(move.x) > Mathf.Abs(move.y) ? new Vector2(Mathf.Sign(move.x), 0f) : new Vector2(0f, Mathf.Sign(move.y));
            int best = selected;
            float bestScore = float.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                Vector2 offset = PositionOf(list[i]) - from;
                float along = Vector2.Dot(offset, direction), aside = Mathf.Abs(offset.x * direction.y) + Mathf.Abs(offset.y * direction.x);
                if (along < 1f || along + aside * 3f >= bestScore) continue;
                best = i;
                bestScore = along + aside * 3f;
            }
            selected = best;
        }

        // ---------------------------------------------------------------- Showing it

        void Show()
        {
            pointer.gameObject.SetActive(pointing);
            pointer.anchoredPosition = pointerPosition;
            hereMarker.gameObject.SetActive(false);
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].gameObject.SetActive(i < list.Count);
                if (i >= list.Count) continue;
                Cell cell = list[i];
                Vector2 position = PositionOf(cell);
                cells[i].rectTransform.anchoredPosition = position;
                cells[i].color = i == selected ? Selected : cell.free && !cell.between ? Free : cell.room.IsRoom ? Room : Outside;
                labels[i].text = cell.room == null ? "<size=30>+</size>" : cell.room.name + (cell.room.gear ? "\n<size=11>LANDING GEAR</size>" : "");
                if (cell.room == null || cell.room.id != hereId) continue;
                hereMarker.gameObject.SetActive(true);
                hereMarker.anchoredPosition = position + new Vector2(cellSize.x * 0.5f - 10f, cellSize.y * 0.5f - 10f);
            }
            status.text = Status();
            details.text = Describe();
            ShowMarker();
        }

        /// <summary>A frame around the selected place on the ship.</summary>
        void ShowMarker()
        {
            if (marker == null) marker = Instantiate(structure.kit.marker, structure.transform);
            marker.gameObject.SetActive(selected >= 0);
            if (selected < 0) return;
            Cell cell = list[selected];
            marker.sharedMaterial = cell.free ? structure.kit.ghostMaterial : structure.kit.blockedMaterial;
            bool cockpit = cell.row < 0, under = Chosen.IsGear;
            float length = cockpit ? 5.3f : ShipPlan.RoomLength;
            Vector3 middle = cockpit ? new Vector3(0f, 0f, ShipPlan.CockpitRear + length * 0.5f) : ShipPlan.Origin(cell.column, cell.row);
            marker.transform.localPosition = middle + Vector3.up * (under ? -0.7f : 1.2f);
            marker.transform.localScale = new Vector3(ShipPlan.RoomWidth + 0.1f, under ? 0.6f : 3.2f, length + 0.1f);
        }

        string Status()
        {
            int engines = Plan.Count(RoomKind.Engine);
            var text = new StringBuilder("<size=26>DECK PLAN</size>\n");
            Line("ENGINES", engines == 0 ? "none: the ship can't fly" : Plan.Power < 1f ? $"{engines}: too few, speed {Plan.Power * 100f:0}%" : $"{engines}", Plan.Power < 1f);
            Line("LANDING GEAR", Plan.HasGear ? "ready" : "none: the ship can't land", !Plan.HasGear);
            Line("AIRLOCK", Plan.Airlock != null ? "ready" : "none: you can't go outside", Plan.Airlock == null);
            return text.ToString();

            void Line(string name, string state, bool problem) =>
                text.Append($"\n{name}  {(problem ? $"<color={Missing}>{state}</color>" : state)}");
        }

        string Describe()
        {
            var text = new StringBuilder();
            for (int i = 0; i < ShipPart.All.Length; i++)
            {
                ShipPart part = ShipPart.All[i];
                if (i > 0 && part.preset != null && ShipPart.All[i - 1].preset == null) text.Append('\n');
                text.Append(i == partIndex ? $"<color={Orange}>{part.name}</color>\n" : $"{part.name}\n");
            }
            RoomData there = selected >= 0 && list[selected].free && !Chosen.IsGear ? list[selected].room : null;
            text.Append($"\n<size=16>{(there == null || there.id == builtId ? Chosen.use : $"Goes in here. {there.name} moves back.")}</size>");
            return text.ToString();
        }
    }
}
