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
        [Tooltip("The space it takes up.")]
        public Bounds[] boxes;

        /// <summary>What this copy was made from. Null on the original in the kit.</summary>
        public FittingData Data { get; private set; }

        public Bounds Extent
        {
            get
            {
                Bounds all = boxes[0];
                foreach (Bounds box in boxes) all.Encapsulate(box);
                return all;
            }
        }

        public void Show(FittingData data, ShipKit kit)
        {
            Data = data;
            transform.localPosition = data.position;
            transform.localRotation = Quaternion.Euler(0f, data.turn, 0f);
            ItemColor from = kit.itemColors[0], to = kit.itemColors[data.color];
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
                part.sharedMaterials = RoomView.Swap(part.sharedMaterials, from.fabric, to.fabric, from.accent, to.accent);
        }

        /// <summary>Turns this copy into a see-through preview that nothing bumps into.</summary>
        public void MakeGhost()
        {
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
            foreach (Light part in GetComponentsInChildren<Light>()) part.enabled = false;
            foreach (Canvas part in GetComponentsInChildren<Canvas>()) part.enabled = false;
        }

        public void SetMaterial(Material material)
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                Material[] materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                part.sharedMaterials = materials;
            }
        }
    }
}
