using UnityEngine;

namespace SpaceGame
{
    public enum Mount { Floor, Wall, Rug }

    /// <summary>
    /// A piece of furniture. Floor items stand on their origin with their back towards -Z.
    /// Wall items hang from their origin and stick out towards +Z.
    /// </summary>
    public class Fitting : MonoBehaviour
    {
        public string id;
        public string label;
        public string category;
        public Mount mount;
        [Tooltip("Can stand on top of other furniture.")]
        public bool small;
        [Tooltip("Has parts that change with the chosen colour.")]
        public bool colored;
        [Tooltip("The space it takes up.")]
        public Bounds[] boxes;

        /// <summary>What this copy was made from. Null on the original in the kit.</summary>
        public FittingData Data { get; private set; }

        /// <summary>The colour that is shown.</summary>
        public int Color { get; private set; }

        public Bounds Extent
        {
            get
            {
                Bounds all = boxes[0];
                foreach (Bounds box in boxes) all.Encapsulate(box);
                return all;
            }
        }

        /// <summary>Colours only change the first time.</summary>
        public void Show(FittingData data, ShipKit kit)
        {
            Data = data;
            Color = data.color;
            transform.localPosition = data.position;
            transform.localRotation = Quaternion.Euler(0f, data.turn, 0f);
            ItemColor from = kit.itemColors[0], to = kit.itemColors[data.color];
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
                part.sharedMaterials = Swap(part.sharedMaterials, from.fabric, to.fabric, from.accent, to.accent);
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
