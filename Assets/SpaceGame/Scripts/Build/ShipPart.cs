using System.Collections.Generic;

namespace SpaceGame
{
    /// <summary>Something the player can choose on the deck plan and build onto the ship.</summary>
    public sealed class ShipPart
    {
        public readonly string name, use;
        public readonly RoomKind kind;
        /// <summary>Only for a room.</summary>
        public readonly RoomPreset preset;

        /// <summary>Landing gear goes underneath a room and does not need a place of its own.</summary>
        public bool IsGear => this == Gear;

        ShipPart(string name, RoomKind kind, string use, RoomPreset preset = null)
        {
            this.name = name;
            this.kind = kind;
            this.use = use;
            this.preset = preset;
        }

        public static readonly ShipPart
            Engine = new ShipPart("Engine", RoomKind.Engine, $"Moves {ShipPlan.RoomsPerEngine} rooms at full speed. Behind or beside a room, with nothing behind it."),
            Gear = new ShipPart("Landing gear", RoomKind.Room, "To land on planets. Goes under a room or the cockpit."),
            Airlock = new ShipPart("Airlock", RoomKind.Airlock, "To go outside. On the left or right of a room. There is only one."),
            Wing = new ShipPart("Wing", RoomKind.Wing, "Only for looks. On the left or right of a room.");

        public static readonly ShipPart[] All = MakeList();

        static ShipPart[] MakeList()
        {
            var all = new List<ShipPart> { Engine, Gear, Airlock, Wing };
            foreach (RoomPreset preset in RoomPreset.All) all.Add(new ShipPart(preset.name, RoomKind.Room, "Behind the cockpit, or next to another room.", preset));
            return all.ToArray();
        }
    }
}
