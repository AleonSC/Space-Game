using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Where the ship ends up when it falls into the black hole. Out of the dark, an endless lattice of bookcases
    /// grows around it. The ship drifts through to a light, and through the light back to where the game started.
    /// Lives directly under the Universe object. Everything else in there is gone for as long as the ship is inside.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the ship has moved
    public class Tesseract : MonoBehaviour
    {
        static readonly int Frame = Shader.PropertyToID("_TesseractFrame");
        static readonly int Ship = Shader.PropertyToID("_TesseractShip");
        static readonly int WayOut = Shader.PropertyToID("_TesseractWayOut");
        static readonly int State = Shader.PropertyToID("_TesseractState");

        public ShipFlight ship;
        public Mission mission;
        public Hud hud;
        public Light sun;
        [Tooltip("Draws the lattice, all around the ship.")]
        public GameObject view;
        public NavPoint wayOut;
        public AudioSource music;

        [Header("Taking shape")]
        [Tooltip("Where the ship arrives. The lattice runs along the axes, the way out is ahead.")]
        public Vector3 arrival = new Vector3(0f, 22.5f, 0f);
        [Tooltip("The first lines appear this far ahead (m).")]
        public float firstLines = 260f;
        public float revealSeconds = 9f;
        [Tooltip("How fast the lattice then closes in behind the ship (m/s).")]
        public float growSpeed = 60f;

        [Header("Drifting (m/s)")]
        public float arrivalSpeed = 26f;
        public float driftSpeed = 14f;
        [Tooltip("How strong the ship's engines are in here.")]
        [Range(0f, 1f)] public float enginePower = 0.3f;

        [Header("Way out (m)")]
        public float whiteFrom = 190f;
        public float exitDistance = 45f;

        [Header("Light on the ship")]
        public Color lightColor = new Color(1f, 0.80f, 0.58f);
        public float lightIntensity = 1.7f;
        public Color ambientColor = new Color(0.42f, 0.33f, 0.25f);

        public bool Inside { get; private set; }
        /// <summary>0 is a clear view, 1 is a white screen.</summary>
        public float Whiteout { get; private set; }

        readonly List<GameObject> gone = new List<GameObject>();
        Color sunColor, spaceAmbient;
        float sunIntensity;
        NavPoint targetBefore;
        float time, whiteTime;
        bool greeted, signalLost;

        void Awake()
        {
            sunColor = sun.color;
            sunIntensity = sun.intensity;
            spaceAmbient = RenderSettings.ambientLight;
        }

        /// <summary>The slow current towards the light, in m/s.</summary>
        public Vector3 Flow(Vector3 position)
        {
            float speed = Mathf.Lerp(arrivalSpeed, driftSpeed, Mathf.InverseLerp(firstLines, firstLines + 330f, position.z));
            return (wayOut.transform.localPosition - position).normalized * speed;
        }

        /// <summary>From here on, the navigation has nothing to point at.</summary>
        public void LoseSignal()
        {
            if (signalLost) return;
            signalLost = true;
            targetBefore = mission.Target;
            mission.Target = null;
        }

        /// <summary>Takes the ship inside. Also in the component's menu in the inspector, for testing.</summary>
        [ContextMenu("Enter Now")]
        public void Enter()
        {
            if (!Application.isPlaying || Inside) return;
            Inside = true;
            greeted = false;
            time = whiteTime = 0f;

            foreach (Transform thing in transform.parent)
            {
                if (thing == transform || thing == sun.transform || !thing.gameObject.activeSelf) continue;
                gone.Add(thing.gameObject);
            }
            foreach (GameObject thing in gone) thing.SetActive(false);

            // It is dark, so nobody sees the ship turn to face the light.
            ship.Restart(arrival, Vector3.forward * arrivalSpeed);
            wayOut.gameObject.SetActive(true);
            LoseSignal();
            mission.Target = wayOut;
            view.SetActive(true);
            music.volume = 0f;
            music.Play();
        }

        void Leave()
        {
            Inside = false;
            view.SetActive(false);
            wayOut.gameObject.SetActive(false);
            music.Stop();
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            RenderSettings.ambientLight = spaceAmbient;

            ship.Restart(Vector3.zero, Vector3.zero);
            foreach (GameObject thing in gone) thing.SetActive(true);
            gone.Clear();
            mission.Target = targetBefore;
            signalLost = false;
            hud.ShowMessage("The light let you out. The ship is back where it started.", 8f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!Inside)
            {
                Whiteout = Mathf.MoveTowards(Whiteout, 0f, dt / 3f);
                return;
            }

            time += dt;
            float reveal = Mathf.SmoothStep(0f, 1f, time / revealSeconds);
            if (!greeted && ship.Position.z > firstLines * 0.75f)
            {
                greeted = true;
                hud.ShowMessage("A tesseract. Every moment of one room, side by side. Look around, then follow the light.", 9f);
            }

            float distance = wayOut.Distance;
            if (distance <= exitDistance || whiteTime > 0f) whiteTime += dt;
            float white = whiteTime > 0f ? 1f : Mathf.InverseLerp(whiteFrom, exitDistance, distance);
            Whiteout = Mathf.MoveTowards(Whiteout, white * white, dt);
            if (whiteTime > 0f && Whiteout >= 1f)
            {
                Leave();
                return;
            }

            sun.color = lightColor;
            sun.intensity = lightIntensity * reveal;
            RenderSettings.ambientLight = Color.Lerp(spaceAmbient, ambientColor, reveal);
            music.volume = 0.55f * reveal * (1f - Whiteout * 0.7f);
            Draw(reveal);
        }

        void Draw(float reveal)
        {
            // Added rooms make the ship longer to the back and wider to both sides.
            Vector3 middle = ship.Position + ship.Rotation * new Vector3(0f, 1f, -1.5f - ship.AddedLength * 0.5f);
            Vector4 room = middle;
            room.w = 9f + Mathf.Max(ship.AddedLength * 0.5f, ship.AddedWidth);

            // First the lattice starts ahead of the ship. Once the ship is in, it grows on behind it.
            float start = firstLines - Mathf.Max(0f, time - firstLines / arrivalSpeed) * growSpeed;

            Shader.SetGlobalMatrix(Frame, ship.universe.worldToLocalMatrix);
            Shader.SetGlobalVector(Ship, room);
            Shader.SetGlobalVector(WayOut, wayOut.transform.localPosition);
            Shader.SetGlobalVector(State, new Vector4(reveal, start, 0f, 0f));
        }
    }
}
