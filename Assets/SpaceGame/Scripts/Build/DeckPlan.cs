using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>The map of the ship where rooms are added and removed. The front of the ship is at the top.</summary>
    public class DeckPlan : MonoBehaviour
    {
        public ShipStructure structure;
        public Hud hud;
        public AudioSource sound;

        [Header("Screen")]
        public GameObject panel;
        [Tooltip("Enough for the biggest ship.")]
        public Image[] cells;
        public Text[] labels;
        public RectTransform pointer;
        public RectTransform hereMarker;
        public Text details;
        public Vector2 cellSize = new Vector2(120f, 66f);
        public float gap = 6f;

        /// <summary>A room, or a place where one can be added.</summary>
        struct Cell
        {
            public RoomData room;
            public int column, row, line;
        }

        static readonly Color Room = new Color(0.12f, 0.32f, 0.42f, 0.95f), Original = new Color(0.12f, 0.17f, 0.22f, 0.95f);
        static readonly Color Free = new Color(0.1f, 0.3f, 0.2f, 0.45f), Selected = new Color(0.85f, 0.45f, 0.12f, 0.95f);

        readonly List<Cell> list = new List<Cell>();
        int selected = -1; // nothing
        int preset = 1;
        int hereId;
        Vector2 pointerPosition;
        bool stickHeld;

        public bool IsOpen { get; private set; }

        /// <param name="here">Where the player is, or null.</param>
        public void Open(RoomData here)
        {
            IsOpen = true;
            hereId = here != null ? here.id : -1;
            pointerPosition = Vector2.zero;
            pointer.gameObject.SetActive(false);
            MakeList();
            // Start on the place behind the last room, where most ships grow.
            selected = list.FindIndex(cell => cell.room == null && cell.column == 0);
            if (selected < 0) selected = 0;
            Show();
            panel.SetActive(true);
        }

        public void Close()
        {
            IsOpen = false;
            panel.SetActive(false);
        }

        /// <summary>Called every frame while it is open.</summary>
        public void Tick()
        {
            if (GameInput.DeckPlanPressed || GameInput.CancelPressed)
            {
                Close();
                return;
            }
            Point();
            Step();

            int next = GameInput.NextItem + GameInput.NextGroup;
            preset = (preset + next + RoomPreset.All.Length) % RoomPreset.All.Length;

            if (GameInput.UndoPressed)
            {
                if (structure.Undo()) Changed(null);
                else hud.ShowMessage("Nothing to undo", 2f);
            }
            else if (selected >= 0)
            {
                Cell cell = list[selected];
                if (GameInput.PlacePressed && cell.room == null)
                    Changed(structure.AddRoom(cell.column, cell.row, RoomPreset.All[preset]));
                else if (GameInput.RemovePressed && cell.room != null)
                    TryRemove(cell.room);
            }
            Show();
        }

        void TryRemove(RoomData room)
        {
            string reason = structure.Plan.WhyNotRemove(room);
            if (reason != null) hud.ShowMessage(reason, 3f);
            else Changed(structure.RemoveRoom(room));
        }

        void Changed(List<string> removedFurniture)
        {
            sound.Play();
            RoomData here = structure.PlayerRoom;
            hereId = here != null ? here.id : -1;
            int column = selected >= 0 ? list[selected].column : 0, line = selected >= 0 ? list[selected].line : 0;
            MakeList();
            selected = list.FindIndex(cell => cell.column == column && cell.line == line);
            if (removedFurniture != null) BuildMode.Report(hud, removedFurniture);
        }

        void MakeList()
        {
            list.Clear();
            ShipPlan plan = structure.Plan;
            int rows = plan.Rows, last = Mathf.Min(rows + 1, ShipPlan.MaxRows);
            Add(RoomKind.Cockpit, 0);
            Add(RoomKind.FrontCabin, 1);
            for (int row = 0; row < last; row++)
                for (int column = -ShipPlan.MaxColumn; column <= ShipPlan.MaxColumn; column++)
                {
                    RoomData room = plan.At(column, row);
                    if (room != null || plan.CanAdd(column, row))
                        list.Add(new Cell { room = room, column = column, row = row, line = row + 2 });
                }
            Add(RoomKind.RearCabin, last + 2);
            Add(RoomKind.EngineRoom, last + 3);

            void Add(RoomKind kind, int line) => list.Add(new Cell { room = plan.Get(kind), line = line });
        }

        Vector2 PositionOf(Cell cell)
        {
            float middle = list[list.Count - 1].line * 0.5f;
            return new Vector2(cell.column * (cellSize.x + gap), (middle - cell.line) * (cellSize.y + gap));
        }

        // ---------------------------------------------------------------- Choosing a place

        void Point()
        {
            Vector2 moved = GameInput.MouseDelta;
            if (moved == Vector2.zero) return;
            pointer.gameObject.SetActive(true);
            pointerPosition += moved;
            pointerPosition.x = Mathf.Clamp(pointerPosition.x, -480f, 480f);
            pointerPosition.y = Mathf.Clamp(pointerPosition.y, -460f, 460f);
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
            pointer.gameObject.SetActive(false);
            if (selected < 0)
            {
                selected = 0;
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
            pointer.anchoredPosition = pointerPosition;
            hereMarker.gameObject.SetActive(false);
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].gameObject.SetActive(i < list.Count);
                if (i >= list.Count) continue;
                Cell cell = list[i];
                Vector2 position = PositionOf(cell);
                cells[i].rectTransform.anchoredPosition = position;
                cells[i].color = i == selected ? Selected : cell.room == null ? Free : cell.room.kind == RoomKind.Added ? Room : Original;
                labels[i].text = cell.room == null ? "<size=34>+</size>" : cell.room.name;
                if (cell.room == null || cell.room.id != hereId) continue;
                hereMarker.gameObject.SetActive(true);
                hereMarker.anchoredPosition = position + new Vector2(cellSize.x * 0.5f - 12f, cellSize.y * 0.5f - 12f);
            }
            details.text = Describe();
        }

        string Describe()
        {
            if (selected < 0) return "Point at a <b>+</b> to add a room.";
            RoomData room = list[selected].room;
            if (room != null)
            {
                string reason = structure.Plan.WhyNotRemove(room);
                return $"<size=30>{room.name}</size>\n\n{(reason == null ? "[X]  remove this room" : reason)}";
            }
            var text = new StringBuilder("<size=30>New room</size>\n\n");
            for (int i = 0; i < RoomPreset.All.Length; i++)
                text.Append(i == preset ? $"<color=#ffb060>{RoomPreset.All[i].name}</color>\n" : $"{RoomPreset.All[i].name}\n");
            text.Append("\n[Wheel]  choose\n[Click]  build it here");
            return text.ToString();
        }
    }
}
