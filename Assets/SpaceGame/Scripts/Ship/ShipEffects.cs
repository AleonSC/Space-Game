using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SpaceGame
{
    /// <summary>Everything you see and hear from the engines and hull impacts.</summary>
    public class ShipEffects : MonoBehaviour
    {
        static readonly int Intensity = Shader.PropertyToID("_Intensity");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        static readonly int Travelled = Shader.PropertyToID("_Travelled");

        public ShipFlight ship;
        public CameraRig cameraRig;
        public PlayerController player;
        public Spacewalk spacewalk;
        public Drone drone;
        [Tooltip("What a nozzle looks like at full power.")]
        public Material nozzleMaterial;
        [NonSerialized] public ShipEngine[] engines = new ShipEngine[0];
        public AudioSource engineLoop;
        public AudioSource impactSound;

        [Header("Warp")]
        [Tooltip("A tube of streaks around the ship.")]
        public Renderer streaks;
        [Tooltip("How much wider the view gets at top speed (degrees).")]
        public float widerView = 22f;

        MaterialPropertyBlock plume, glow, tube;
        Camera view;
        float normalView, warp, travelled;
        Color nozzleColor;
        float power;

        void Awake()
        {
            plume = new MaterialPropertyBlock();
            glow = new MaterialPropertyBlock();
            tube = new MaterialPropertyBlock();
            view = cameraRig.cameraTransform.GetComponent<Camera>();
            normalView = view.fieldOfView;
            nozzleColor = nozzleMaterial.GetColor(EmissionColor);
        }

        void OnEnable() => ship.Impact += OnImpact;
        void OnDisable() => ship.Impact -= OnImpact;

        void Update()
        {
            Warp();
            bool hovering = ship.OnAutopilot && !ship.AtRest;
            float wanted = ship.warp.Engaged ? 1.7f + warp * 0.8f : ship.Boosting ? 1.6f : hovering ? 0.25f : Mathf.Abs(ship.Throttle);
            power = Mathf.Lerp(power, wanted, 1f - Mathf.Exp(-3f * Time.deltaTime));

            float flicker = 1f + 0.06f * Mathf.Sin(Time.time * 47f) * power;
            glow.SetColor(EmissionColor, nozzleColor * (0.03f + power * flicker));
            plume.SetFloat(Intensity, power * 2.2f * flicker);
            foreach (ShipEngine engine in engines)
            {
                engine.nozzle.SetPropertyBlock(glow);
                engine.exhaust.SetPropertyBlock(plume);
                engine.exhaust.transform.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, power * flicker));
            }

            bool silent = engines.Length == 0 || spacewalk.Active || player.Outside || drone.Controlled || ship.docking.Open; // no sound in vacuum
            engineLoop.volume = silent ? 0f : 0.08f + 0.3f * power;
            engineLoop.pitch = 0.75f + 0.45f * power;
            if (ship.Boosting) cameraRig.Tremble(0.4f);
        }

        void Warp()
        {
            float dt = Time.deltaTime;
            warp = Mathf.Lerp(warp, ship.warp.Strength, 1f - Mathf.Exp(-5f * dt));
            view.fieldOfView = normalView + widerView * warp * warp;
            if (ship.warp.Fast) cameraRig.Tremble(0.25f + 0.25f * warp);

            bool visible = warp > 0.02f;
            if (streaks.gameObject.activeSelf != visible) streaks.gameObject.SetActive(visible);
            if (!visible) return;
            travelled = Mathf.Repeat(travelled + (0.6f + 2.4f * warp) * dt, 1000f);
            tube.SetFloat(Intensity, Mathf.Min(1f, warp * 1.6f));
            tube.SetFloat(Travelled, travelled);
            streaks.SetPropertyBlock(tube);
            // Wide enough for the whole ship
            Bounds whole = ship.Shape.whole;
            float width = Mathf.Max(1f, (Mathf.Max(whole.extents.x, whole.extents.y) + 12f) / 26f);
            streaks.transform.localScale = new Vector3(width, width, 1f);
        }

        void OnImpact(float speed)
        {
            float strength = Mathf.InverseLerp(0f, 90f, speed);
            cameraRig.Shake(0.5f + strength);
            impactSound.pitch = Random.Range(0.85f, 1.05f);
            impactSound.PlayOneShot(impactSound.clip, 0.4f + 0.6f * strength);
        }
    }
}
