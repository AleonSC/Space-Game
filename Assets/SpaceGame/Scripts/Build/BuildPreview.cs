using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>The see-through preview of what is about to be built, changed or removed.</summary>
    public sealed class BuildPreview
    {
        readonly Transform ship;
        readonly ShipKit kit;

        // Blocks
        readonly GameObject blocks;
        readonly MeshFilter filter;
        readonly MeshRenderer renderer;
        readonly List<(Vector3Int cell, Block block)> shown = new List<(Vector3Int, Block)>();
        // Neon uses the same object
        readonly List<StripData> shownStrips = new List<StripData>();
        float shownWidth;

        // A part or furniture
        Transform model;
        object modelOf;
        bool modelBlocked;

        public BuildPreview(Transform ship, ShipKit kit)
        {
            this.ship = ship;
            this.kit = kit;
            blocks = new GameObject("Block Preview", typeof(MeshFilter), typeof(MeshRenderer));
            blocks.transform.SetParent(ship, false);
            filter = blocks.GetComponent<MeshFilter>();
            renderer = blocks.GetComponent<MeshRenderer>();
            blocks.SetActive(false);
        }

        public void ShowBlocks(List<(Vector3Int cell, Block block)> cells, bool blocked)
        {
            HideModel();
            if (cells.Count == 0)
            {
                HideBlocks();
                return;
            }
            Material material = blocked ? kit.blockedMaterial : kit.ghostMaterial;
            if (!blocks.activeSelf || !IsShown(cells))
            {
                shown.Clear();
                shownStrips.Clear();
                shown.AddRange(cells);
                var around = new Dictionary<Vector3Int, Block>();
                foreach (var (cell, block) in cells) around[cell] = block;
                var mesh = new BlockMesh((block, side) => kit.ghostMaterial);
                foreach (var (cell, block) in cells) mesh.Add(cell, block, at => around.TryGetValue(at, out Block next) ? next : default);
                Show(mesh);
            }
            renderer.sharedMaterial = material;
        }

        void Show(BlockMesh mesh)
        {
            if (filter.sharedMesh != null) Object.Destroy(filter.sharedMesh);
            filter.sharedMesh = mesh.ToMesh("Preview");
            blocks.SetActive(true);
        }

        /// <param name="around">Shown around strips that are there already, instead of in their place.</param>
        public void ShowStrips(List<StripData> strips, Material material, bool around = false)
        {
            HideModel();
            if (strips.Count == 0)
            {
                HideBlocks();
                return;
            }
            float width = StripData.HalfWidth + (around ? 0.02f : 0f);
            if (!blocks.activeSelf || width != shownWidth || !IsShown(strips))
            {
                shown.Clear();
                shownStrips.Clear();
                shownStrips.AddRange(strips);
                shownWidth = width;
                var mesh = new BlockMesh(null);
                foreach (StripData strip in strips) mesh.AddStrip(kit.ghostMaterial, strip, width, StripData.Thickness + (around ? 0.02f : 0.004f));
                Show(mesh);
            }
            renderer.sharedMaterial = material;
        }

        bool IsShown(List<StripData> strips)
        {
            if (strips.Count != shownStrips.Count) return false;
            for (int i = 0; i < strips.Count; i++)
                if (strips[i].from != shownStrips[i].from || strips[i].to != shownStrips[i].to || strips[i].side != shownStrips[i].side) return false;
            return true;
        }

        bool IsShown(List<(Vector3Int cell, Block block)> cells)
        {
            if (cells.Count != shown.Count) return false;
            for (int i = 0; i < cells.Count; i++)
                if (cells[i].cell != shown[i].cell || !cells[i].block.Same(shown[i].block)) return false;
            return true;
        }

        /// <param name="what">Anything that stays the same while the same thing is shown.</param>
        /// <param name="build">Puts the copies in place, relative to the preview. Only called for something new.</param>
        public void ShowModel(object what, Vector3 position, Quaternion rotation, bool blocked, System.Action<Transform> build)
        {
            HideBlocks();
            if (model == null || !Equals(modelOf, what))
            {
                HideModel();
                model = new GameObject("Preview").transform;
                model.SetParent(ship, false);
                modelOf = what;
                build(model);
                foreach (Behaviour part in model.GetComponentsInChildren<Behaviour>()) part.enabled = false;
                foreach (Collider part in model.GetComponentsInChildren<Collider>()) part.enabled = false;
                modelBlocked = !blocked;
            }
            model.localPosition = position;
            model.localRotation = rotation;
            if (modelBlocked == blocked) return;
            modelBlocked = blocked;
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = blocked ? kit.blockedMaterial : kit.ghostMaterial;
                part.sharedMaterials = materials;
            }
        }

        public void Hide()
        {
            HideBlocks();
            HideModel();
        }

        void HideBlocks()
        {
            if (blocks.activeSelf) blocks.SetActive(false);
        }

        void HideModel()
        {
            if (model == null) return;
            model.gameObject.SetActive(false);
            Object.Destroy(model.gameObject);
            model = null;
            modelOf = null;
        }
    }
}
