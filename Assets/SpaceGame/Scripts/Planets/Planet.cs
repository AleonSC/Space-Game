using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// A planet you can land on: its ground, air, light and gravity. Sits next to its <see cref="CelestialBody"/>.
    /// Places on the ground turn along with it, see <see cref="CelestialBody.ToGround"/>.
    /// </summary>
    [RequireComponent(typeof(CelestialBody))]
    public class Planet : MonoBehaviour
    {
        /// <summary>No mountain is higher than this (m).</summary>
        public const float HighestGround = 3500f;

        static readonly int Place = Shader.PropertyToID("_Planet");
        static readonly int Turn = Shader.PropertyToID("_Turn");
        static readonly int AirDepth = Shader.PropertyToID("_AirDepth");
        static readonly int AirHeight = Shader.PropertyToID("_AirHeight");
        static readonly int Clouds = Shader.PropertyToID("_Clouds");
        static readonly int CloudHeight = Shader.PropertyToID("_CloudHeight");

        [Header("Ground")]
        public PlanetKind kind;
        public int seed = 1;
        [Tooltip("The whole planet as a smooth ball, for looking at it from far away.")]
        public Renderer ball;
        public Material groundMaterial;
        [Tooltip("What you weigh outside, in m/s². The ship makes its own gravity inside.")]
        public float gravity = 9.81f;

        [Header("Air")]
        public Renderer air;
        [Tooltip("How much red, green and blue light the air catches, looking straight up. All 0 for no air.")]
        public Vector3 airDepth;
        [Tooltip("The same, for dust and haze. Makes a bright glow around the sun.")]
        public float airDust;
        [Tooltip("Up here the air is about a third as dense as on the ground (m).")]
        public float airHeight = 1500f;
        [Range(0f, 1f)] public float clouds;
        public float cloudHeight = 2600f;

        CelestialBody body;
        PlanetShape shape;
        PlanetGround ground;
        Material[] materials;
        bool detailed; // drawing its ground

        // Also used in the editor, before Awake
        public CelestialBody Body => body != null ? body : body = GetComponent<CelestialBody>();
        public PlanetShape Shape => shape ??= new PlanetShape(kind, Body.radius, seed);
        public string Label => name;
        public bool HasAir => air != null;
        /// <summary>The ground around the camera is not finished yet.</summary>
        public bool Working => ground.Working;

        void Awake()
        {
            // Own copies, because they are changed while playing
            ball.sharedMaterial = new Material(ball.sharedMaterial);
            var onGround = new Material(groundMaterial);
            materials = air != null ? new[] { ball.sharedMaterial, onGround, air.sharedMaterial = new Material(air.sharedMaterial) }
                                    : new[] { ball.sharedMaterial, onGround };
            foreach (Material material in materials)
            {
                material.SetVector(AirDepth, HasAir ? new Vector4(airDepth.x, airDepth.y, airDepth.z, airDust) : Vector4.zero);
                material.SetFloat(AirHeight, airHeight / Body.radius);
                material.SetFloat(Clouds, HasAir ? clouds : 0f);
                material.SetFloat(CloudHeight, cloudHeight / Body.radius);
            }
            ground = new PlanetGround(Shape, transform.parent, name + " Ground", onGround);
        }

        void OnDisable()
        {
            if (ground == null) return;
            Simplify();
        }

        void Simplify()
        {
            detailed = false;
            ground.Clear();
            ball.enabled = true;
        }

        void OnDestroy()
        {
            ground?.Clear();
            if (materials == null) return;
            foreach (Material material in materials) Destroy(material);
        }

        /// <summary>Called every frame.</summary>
        /// <param name="nearest">The ship is closer to this planet than to any other.</param>
        /// <param name="eye">The camera, in world space.</param>
        public void Refresh(bool nearest, Vector3 eye, ShipFlight ship)
        {
            Vector4 place = transform.position;
            place.w = Body.radius * Body.Scale;
            Quaternion toGround = Quaternion.Inverse(Body.Attitude);
            var turn = new Vector4(toGround.x, toGround.y, toGround.z, toGround.w);
            foreach (Material material in materials)
            {
                material.SetVector(Place, place);
                material.SetVector(Turn, turn);
            }

            if (nearest && Body.FromShip.magnitude < Body.radius * 6.0)
            {
                Vector3d viewer = Body.ToGround(ship.Position + ship.Rotation * eye - Body.Center);
                detailed = true;
                ball.enabled = !ground.Refresh(viewer, Body, ship.Position);
            }
            else if (detailed)
            {
                Simplify();
            }
        }

        // ---------------------------------------------------------------- Ground

        /// <summary>How far the ground is from the centre in this direction, on the turning ground.</summary>
        /// <param name="height">Above the sea. Below 0 there is water on top.</param>
        public double Surface(Vector3d direction, out float height) => GroundPatch.SurfaceAt(Shape, direction, FinestLevel, out height);

        /// <summary>Metres above the ground or the sea.</summary>
        /// <param name="fromCenter">A place on the turning ground, relative to the centre of the planet.</param>
        public double Altitude(Vector3d fromCenter)
        {
            double distance = fromCenter.magnitude, above = distance - Body.radius;
            // Far up it does not matter how high the ground is
            if (above > 30000.0) return above;
            return distance - Surface(fromCenter / distance, out _);
        }

        /// <summary>Squares of about 1.4 m around the camera.</summary>
        int FinestLevel => PlanetGround.FinestLevel(Body.radius);

        // ---------------------------------------------------------------- Light

        /// <summary>How much of the sun is above the horizon, from 0 to 1.</summary>
        public float SunVisible(Vector3d fromCenter, Vector3 toSun, double sunDistance, double sunRadius)
        {
            double towards = -Vector3d.Dot(fromCenter, toSun);
            if (towards <= 0.0 || towards > sunDistance) return 1f;
            double miss = Math.Sqrt(Math.Max(0.0, fromCenter.sqrMagnitude - towards * towards));
            double blur = Math.Max(20.0, towards * sunRadius / sunDistance);
            return Mathf.SmoothStep(0f, 1f, (float)((miss - Body.radius + blur) / (2.0 * blur)));
        }

        /// <summary>What the air leaves of the sunlight. The same as in Air.hlsl.</summary>
        public Color SunThroughAir(Vector3d fromCenter, Vector3 toSun)
        {
            if (!HasAir) return Color.white;
            float path = Density(fromCenter) * AirPath(Up(fromCenter, toSun));
            return new Color(Mathf.Exp(-(airDepth.x + airDust) * path), Mathf.Exp(-(airDepth.y + airDust) * path), Mathf.Exp(-(airDepth.z + airDust) * path));
        }

        /// <summary>Light from the sky itself.</summary>
        public Color SkyLight(Vector3d fromCenter, Vector3 toSun)
        {
            if (!HasAir) return Color.black;
            float day = Mathf.SmoothStep(0f, 1f, (Up(fromCenter, toSun) + 0.12f) / 0.45f);
            Vector3 tint = airDepth / Mathf.Max(airDepth.x, Mathf.Max(airDepth.y, airDepth.z));
            float strength = 0.55f * day * Density(fromCenter);
            return new Color((0.35f + tint.x * 0.65f) * strength, (0.35f + tint.y * 0.65f) * strength, (0.35f + tint.z * 0.65f) * strength);
        }

        /// <summary>0 in space, 1 on the ground.</summary>
        public float Density(Vector3d fromCenter) =>
            HasAir ? Mathf.Min(1f, Mathf.Exp(-(float)(fromCenter.magnitude - Body.radius) / airHeight)) : 0f;

        /// <summary>How much more air there is on the way out than straight up.</summary>
        float AirPath(float up) => 1f / (Mathf.Max(0f, up) + 1f / Mathf.Sqrt(Mathf.PI * 0.5f * Body.radius / airHeight));

        static float Up(Vector3d fromCenter, Vector3 toSun) => (float)Vector3d.Dot(fromCenter.normalized, toSun);
    }
}
