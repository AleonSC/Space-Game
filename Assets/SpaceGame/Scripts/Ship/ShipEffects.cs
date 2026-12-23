using UnityEngine;

namespace SpaceGame
{
    /// <summary>Everything you see and hear from the engines and hull impacts.</summary>
    public class ShipEffects : MonoBehaviour
    {
        static readonly int Intensity = Shader.PropertyToID("_Intensity");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public ShipFlight ship;
        public CameraRig cameraRig;
        public Spacewalk spacewalk;
        public Renderer[] exhausts;
        public Renderer nozzles;
        public AudioSource engineLoop;
        public AudioSource impactSound;

        MaterialPropertyBlock plume, glow;
        Color nozzleColor;
        float power;

        void Awake()
        {
            plume = new MaterialPropertyBlock();
            glow = new MaterialPropertyBlock();
            nozzleColor = nozzles.sharedMaterial.GetColor(EmissionColor);
        }

        void OnEnable() => ship.Impact += OnImpact;
        void OnDisable() => ship.Impact -= OnImpact;

        void Update()
        {
            float wanted = ship.Boosting ? 1.6f : Mathf.Abs(ship.Throttle);
            power = Mathf.Lerp(power, wanted, 1f - Mathf.Exp(-3f * Time.deltaTime));

            float flicker = 1f + 0.06f * Mathf.Sin(Time.time * 47f) * power;
            glow.SetColor(EmissionColor, nozzleColor * (0.03f + power * flicker));
            nozzles.SetPropertyBlock(glow);

            plume.SetFloat(Intensity, power * 2.2f * flicker);
            foreach (Renderer exhaust in exhausts)
            {
                exhaust.SetPropertyBlock(plume);
                exhaust.transform.localScale = new Vector3(1f, 1f, Mathf.Max(0.05f, power * flicker));
            }

            engineLoop.volume = spacewalk.Active ? 0f : 0.08f + 0.3f * power; // no sound in vacuum
            engineLoop.pitch = 0.75f + 0.45f * power;
            if (ship.Boosting) cameraRig.Shake(2.3f * Time.deltaTime);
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
