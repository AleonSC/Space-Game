using System.Collections.Generic;

namespace SpaceGame
{
    /// <summary>Something that the player can choose while building. Only one of the fields is used, except for the names.</summary>
    public sealed class BuildTool
    {
        public string group, label;
        public BlockKind block;
        /// <summary>A whole room of blocks.</summary>
        public bool room;
        public ShipPart part;
        public Fitting fitting;
        /// <summary>To paint with, or -1.</summary>
        public int paint = -1;
        /// <summary>The colour of a neon strip, or -1.</summary>
        public int neon = -1;
        /// <summary>The player mixes this colour.</summary>
        public bool mixed;

        /// <summary>Everything there is, by group.</summary>
        public static List<BuildTool> All(ShipKit kit)
        {
            var all = new List<BuildTool>
            {
                Block("Hull", BlockKind.Hull), Block("Floor", BlockKind.Floor), Block("Glass", BlockKind.Glass), Block("Light", BlockKind.Light),
                Block("Slope", BlockKind.Slope), Block("Ladder", BlockKind.Ladder), new BuildTool { group = "Blocks", label = "Room", room = true }
            };
            foreach (ShipPart part in ShipPart.All) all.Add(new BuildTool { group = "Parts", label = part.name, part = part });
            for (int i = 0; i < SpaceGame.Block.Colors; i++) all.Add(new BuildTool { group = "Paint", label = ((BlockColor)i).ToString(), paint = i });
            foreach (var (name, color) in NeonColor.All) all.Add(new BuildTool { group = "Neon", label = name, neon = color });
            all.Add(new BuildTool { group = "Neon", label = "Own colour", neon = NeonColor.Turn(0xFF0000, 30), mixed = true });
            foreach (Fitting fitting in kit.fittings) all.Add(new BuildTool { group = fitting.category, label = fitting.label, fitting = fitting });
            return all;

            static BuildTool Block(string label, BlockKind kind) => new BuildTool { group = "Blocks", label = label, block = kind };
        }
    }
}
