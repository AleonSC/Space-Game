using UnityEngine;

namespace SpaceGame
{
    /// <summary>The visible side of one room: its walls, lights and furniture.</summary>
    public class RoomView : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public Renderer[] surfaces;
        public Renderer[] strips;
        public Light[] lights;
        public Transform fittings;
        [Tooltip("Rooms of the original ship only: what closes the gap to an added room, in the order of WallKind.")]
        public GameObject[] seam;

        Material[][] original;
        float[] fullIntensity;
        MaterialPropertyBlock block;

        /// <param name="level">0 to 1, from the light switch.</param>
        public void Paint(RoomData room, ShipKit kit, float level)
        {
            if (original == null) Remember();
            WallStyle plain = kit.wallStyles[0], wall = kit.wallStyles[room.wallStyle];
            for (int i = 0; i < surfaces.Length; i++)
                surfaces[i].sharedMaterials = Swap(original[i], plain.wall, wall.wall, plain.dark, wall.dark,
                    plain.accent, wall.accent, kit.floorStyles[0].floor, kit.floorStyles[room.floorStyle].floor);

            LightStyle style = kit.lightStyles[room.lightStyle];
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].color = style.light;
                lights[i].intensity = fullIntensity[i] * level;
            }
            block.SetColor(EmissionColor, style.strip * level);
            foreach (Renderer strip in strips) strip.SetPropertyBlock(block);
        }

        /// <param name="kind">Null when no rooms were added there.</param>
        public void ShowSeam(WallKind? kind)
        {
            for (int i = 0; i < seam.Length; i++)
                if (seam[i] != null) seam[i].SetActive(kind == (WallKind)i);
        }

        void Remember()
        {
            block = new MaterialPropertyBlock();
            original = new Material[surfaces.Length][];
            for (int i = 0; i < surfaces.Length; i++) original[i] = surfaces[i].sharedMaterials;
            fullIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) fullIntensity[i] = lights[i].intensity;
        }

        /// <summary>A copy of the list with materials replaced. They are given in pairs: old, new, old, new...</summary>
        public static Material[] Swap(Material[] materials, params Material[] pairs)
        {
            var result = (Material[])materials.Clone();
            for (int i = 0; i < result.Length; i++)
                for (int j = 0; j < pairs.Length; j += 2)
                    if (materials[i] == pairs[j]) result[i] = pairs[j + 1];
            return result;
        }
    }
}
