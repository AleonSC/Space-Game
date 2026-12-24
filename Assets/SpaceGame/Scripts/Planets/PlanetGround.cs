using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame
{
    /// <summary>
    /// Draws a planet's ground: big patches in the distance, and smaller and smaller ones towards the camera.
    /// New patches are worked out in the background. Until they are ready, the bigger one stays.
    /// </summary>
    public sealed class PlanetGround
    {
        const double FinestSquare = 1.4;     // metres
        const double SplitDistance = 1.25;   // in patch sizes. More is finer, and slower.
        const int UploadsPerFrame = 5;
        const int KeepFrames = 240;

        /// <summary>A patch, and the 4 smaller ones it can be split into.</summary>
        sealed class Node
        {
            public int side, level, column, row;
            public Vector3d center; // from the centre of the planet
            public double size;     // metres along one side
            public Node[] children;
            public Task<GroundPatch> work;
            public GameObject view;
            public Mesh mesh;
            public double distance;
            public int lastSplit, lastDrawn;
            public bool Ready => view != null;
        }

        readonly PlanetShape shape;
        readonly Transform holder;
        readonly Material material;
        readonly int finestLevel;
        readonly int workers = Math.Max(1, Math.Min(6, Environment.ProcessorCount - 2));
        readonly Node[] roots = new Node[6];
        readonly List<Node> wanted = new List<Node>(), working = new List<Node>();
        List<Node> drawn = new List<Node>(), drawnBefore = new List<Node>();
        int frame;
        Vector3d viewer;
        double hiddenBelow; // patches with a smaller cosine to the viewer are behind the horizon

        public bool Working => working.Count > 0 || wanted.Count > 0;

        public PlanetGround(PlanetShape shape, Transform universe, string name, Material material)
        {
            this.shape = shape;
            this.material = material;
            finestLevel = FinestLevel(shape.radius);
            holder = new GameObject(name).transform;
            holder.SetParent(universe, false);
            for (int side = 0; side < 6; side++) roots[side] = Create(side, 0, 0, 0);
        }

        public static int FinestLevel(double radius) =>
            Math.Max(0, (int)Math.Round(Math.Log(radius * Math.PI * 0.5 / GroundPatch.Cells / FinestSquare, 2.0)));

        Node Create(int side, int level, int column, int row)
        {
            double wide = 2.0 / (1 << level);
            Vector3d up = GroundPatch.Direction(side, -1.0 + (column + 0.5) * wide, -1.0 + (row + 0.5) * wide);
            float height = shape.Height(up, shape.radius * wide * 0.1);
            return new Node
            {
                side = side, level = level, column = column, row = row,
                center = up * (shape.radius + (shape.HasSea ? Math.Max(0f, height) : height)),
                size = shape.radius * wide * Math.PI / 4.0,
                lastSplit = frame
            };
        }

        /// <param name="viewer">The camera, from the centre of the planet and turning along with it.</param>
        /// <param name="ship">In universe space. What is far away shrinks towards it.</param>
        /// <returns>False while there is nothing to draw yet.</returns>
        public bool Refresh(Vector3d viewer, CelestialBody body, Vector3 ship)
        {
            this.viewer = viewer;
            frame++;
            FinishWork();

            // Mountains can stick out from behind the horizon
            double low = shape.radius - 2000.0, distance = Math.Max(low, viewer.magnitude);
            hiddenBelow = Math.Acos(low / distance) + Math.Acos(low / (shape.radius + Planet.HighestGround));

            List<Node> free = drawnBefore;
            drawnBefore = drawn;
            drawn = free;
            drawn.Clear();
            wanted.Clear();
            bool ready = true;
            foreach (Node root in roots)
            {
                if (root.Ready || !Visible(root)) continue;
                ready = false;
                Want(root);
            }
            if (ready)
                foreach (Node root in roots) Visit(root);

            foreach (Node node in drawnBefore)
                if (node.Ready && node.lastDrawn != frame) node.view.SetActive(false);
            foreach (Node node in drawn)
            {
                Transform view = node.view.transform;
                view.localPosition = (Vector3)(ship + (body.Center + body.ToSpace(node.center) - ship) * body.Scale);
                view.localRotation = body.Attitude;
                view.localScale = Vector3.one * body.Scale;
                if (!node.view.activeSelf) node.view.SetActive(true);
            }

            StartWork();
            return ready;
        }

        bool Visible(Node node)
        {
            double cosine = Vector3d.Dot(node.center, viewer) / (node.center.magnitude * Math.Max(1.0, viewer.magnitude));
            return Math.Acos(Math.Max(-1.0, Math.Min(1.0, cosine))) < hiddenBelow + node.size * 0.75 / shape.radius;
        }

        void Visit(Node node)
        {
            if (!Visible(node)) return;
            double distance = Math.Max(0.0, (viewer - node.center).magnitude - node.size * 0.7);
            if (node.level < finestLevel && distance < node.size * SplitDistance)
            {
                node.lastSplit = frame;
                if (node.children == null)
                {
                    int column = node.column * 2, row = node.row * 2, level = node.level + 1;
                    node.children = new[]
                    {
                        Create(node.side, level, column, row), Create(node.side, level, column + 1, row),
                        Create(node.side, level, column, row + 1), Create(node.side, level, column + 1, row + 1)
                    };
                }

                bool ready = true;
                foreach (Node child in node.children)
                {
                    if (child.Ready || !Visible(child)) continue;
                    ready = false;
                    child.distance = distance;
                    Want(child);
                }
                if (ready)
                {
                    foreach (Node child in node.children) Visit(child);
                    return;
                }
            }
            else if (node.children != null && frame - node.lastSplit > KeepFrames)
            {
                foreach (Node child in node.children) Drop(child);
                node.children = null;
            }
            if (!node.Ready) return;
            node.lastDrawn = frame;
            drawn.Add(node);
        }

        // ---------------------------------------------------------------- Work in the background

        void Want(Node node)
        {
            if (node.work == null) wanted.Add(node);
        }

        void StartWork()
        {
            if (working.Count >= workers || wanted.Count == 0) return;
            // Coarse ones first, then what is closest
            wanted.Sort((a, b) => a.level != b.level ? a.level.CompareTo(b.level) : a.distance.CompareTo(b.distance));
            for (int i = 0; i < wanted.Count && working.Count < workers; i++)
            {
                Node node = wanted[i];
                node.work = Task.Run(() => GroundPatch.Build(shape, node.side, node.level, node.column, node.row, node.center));
                working.Add(node);
            }
            wanted.RemoveAll(node => node.work != null);
        }

        void FinishWork()
        {
            int uploads = 0;
            for (int i = 0; i < working.Count && uploads < UploadsPerFrame; i++)
            {
                Node node = working[i];
                if (!node.work.IsCompleted) continue;
                working.RemoveAt(i--);
                Show(node, node.work.Result);
                node.work = null;
                uploads++;
            }
        }

        void Show(Node node, GroundPatch patch)
        {
            node.mesh = new Mesh { name = "Ground" };
            node.mesh.vertices = patch.vertices;
            node.mesh.normals = patch.normals;
            node.mesh.colors = patch.colors;
            node.mesh.SetUVs(0, patch.detail);
            node.mesh.triangles = GroundPatch.Triangles;
            node.mesh.RecalculateBounds();
            node.mesh.UploadMeshData(true);

            node.view = new GameObject("Ground", typeof(MeshFilter), typeof(MeshRenderer));
            node.view.transform.SetParent(holder, false);
            node.view.GetComponent<MeshFilter>().sharedMesh = node.mesh;
            var renderer = node.view.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            node.view.SetActive(false);
        }

        void Drop(Node node)
        {
            if (node.children != null)
                foreach (Node child in node.children) Drop(child);
            node.children = null;
            working.Remove(node); // what is still being worked out is not needed any more
            node.work = null;
            if (node.view != null) UnityEngine.Object.Destroy(node.view);
            if (node.mesh != null) UnityEngine.Object.Destroy(node.mesh);
            node.view = null;
            node.mesh = null;
        }

        /// <summary>Forgets everything. The next <see cref="Refresh"/> starts again.</summary>
        public void Clear()
        {
            foreach (Node root in roots) Drop(root);
            drawn.Clear();
            drawnBefore.Clear();
            wanted.Clear();
            working.Clear();
        }
    }
}
