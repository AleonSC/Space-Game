using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Where the ship ends up when it falls into the black hole. While the sky still closes, an endless lattice of
    /// bookcases grows out of the dark around it, and the last point of sky turns into a light. The ship drifts
    /// through the lattice to that light, and through the light back to where the game started.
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
        public SolarSystem space;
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
        [Tooltip("How much of the sky is left when it starts, from 0 to 1.")]
        [Range(0f, 0.6f)] public float startsAtOpening = 0.55f;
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
        public float lightIntensity = 1.4f;
        public Color ambientColor = new Color(0.42f, 0.33f, 0.25f);

        public bool Inside { get; private set; }
        /// <summary>0 is a clear view, 1 is a white screen.</summary>
        public float Whiteout { get; private set; }
        /// <summary>Goes from 0 to 1 while the last of the sky closes and the lattice takes its place.</summary>
        public float Arriving { get; private set; }
        /// <summary>Seconds since the sky closed.</summary>
        public float InsideFor { get; private set; }

        readonly List<GameObject> gone = new List<GameObject>();
        Color spaceAmbient;
        NavPoint targetBefore;
        float time, whiteTime;
        bool greeted, signalLost, approached;

        // The ship in the space of the lattice. Before the sky has closed, the ship is still somewhere else as well.
        Vector3 place;
        Quaternion attitude, toLattice; // from universe space

        void Awake() => spaceAmbient = RenderSettings.ambientLight;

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

        /// <summary>
        /// Call it every frame while the last of the sky closes. The lattice lies so that its way out is
        /// where the last of the sky is.
        /// </summary>
        /// <param name="outward">The middle of the last of the sky, in universe space.</param>
        public void Approach(float opening, Vector3 outward)
        {
            if (Inside || opening > startsAtOpening) return;
            approached = true;
            if (Arriving <= 0f)
            {
                time = whiteTime = 0f;
                place = arrival;
                // The nose turns towards the last of the sky. After that the lattice is upright for the pilot.
                Quaternion turned = Quaternion.FromToRotation(ship.Rotation * Vector3.forward, outward) * ship.Rotation;
                toLattice = Quaternion.Inverse(turned);
                LoseSignal();
                Appear();
            }
            Arriving = Mathf.Max(Arriving, Mathf.InverseLerp(startsAtOpening, 0f, opening), 0.0001f);
            toLattice = Quaternion.FromToRotation(toLattice * outward, Vector3.forward) * toLattice;
        }

        void Appear()
        {
            view.SetActive(true);
            music.volume = 0f;
            music.Play();
        }

        void Disappear()
        {
            Arriving = 0f;
            view.SetActive(false);
            music.Stop();
        }

        /// <summary>Takes the ship inside. Also in the component's menu in the inspector, for testing.</summary>
        [ContextMenu("Enter Now")]
        public void Enter()
        {
            if (!Application.isPlaying || Inside) return;
            Inside = true;
            greeted = false;
            InsideFor = 0f;
            if (Arriving <= 0f)
            {
                // Without falling in first
                time = whiteTime = 0f;
                place = arrival;
                attitude = Quaternion.identity;
                Appear();
            }
            else attitude = (toLattice * ship.Rotation).normalized;
            Arriving = 1f;

            foreach (Transform thing in transform.parent)
            {
                if (thing == transform || thing == sun.transform || !thing.gameObject.activeSelf) continue;
                gone.Add(thing.gameObject);
            }
            foreach (GameObject thing in gone) thing.SetActive(false);

            // The view does not change: the lattice already looks like this from here.
            ship.Restart(place, attitude, Flow(place));
            wayOut.gameObject.SetActive(true);
            LoseSignal();
            mission.Target = wayOut;
        }

        void Leave()
        {
            Inside = false;
            Disappear();
            wayOut.gameObject.SetActive(false);

            space.GoToStart();
            ship.Restart(Vector3.zero, Quaternion.identity, Vector3.zero);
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
                if (Arriving <= 0f) return;
                if (!approached)
                {
                    Disappear(); // the ship is not falling any more
                    signalLost = false;
                    mission.Target = targetBefore;
                    return;
                }
                approached = false;
                time += dt;
                place += Flow(place) * dt;
                attitude = toLattice * ship.Rotation;
                music.volume = 0.55f * Reveal;
                Draw();
                return;
            }

            time += dt;
            InsideFor += dt;
            place = ship.Position;
            attitude = ship.Rotation;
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

            music.volume = 0.55f * Reveal * (1f - Whiteout * 0.7f);
            Draw();
        }

        float Reveal => Mathf.SmoothStep(0f, 1f, time / revealSeconds);

        /// <summary>The light of the lattice takes over from the light outside.</summary>
        void LateUpdate()
        {
            if (Arriving <= 0f) return;
            float reveal = Reveal;
            Vector3 toLight = (wayOut.transform.localPosition - place).normalized + Vector3.up * 2.5f;
            if (Inside)
            {
                sun.transform.localRotation = Quaternion.LookRotation(-toLight);
                sun.color = lightColor;
                sun.intensity = lightIntensity * reveal;
                RenderSettings.ambientLight = Color.Lerp(spaceAmbient, ambientColor, reveal);
                return;
            }
            // SolarSystem has just set the sun
            float share = reveal * lightIntensity / (reveal * lightIntensity + sun.intensity + 0.0001f);
            Vector3 from = Vector3.Slerp(sun.transform.localRotation * Vector3.back, Quaternion.Inverse(toLattice) * toLight.normalized, share);
            sun.transform.localRotation = Quaternion.LookRotation(-from);
            sun.color = Color.Lerp(sun.color, lightColor, share);
            sun.intensity = Mathf.Lerp(sun.intensity, lightIntensity, reveal);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, ambientColor, reveal);
        }

        void Draw()
        {
            // Added rooms make the ship longer to the back and wider to both sides.
            Vector3 middle = place + attitude * new Vector3(0f, 1f, -1.5f - ship.AddedLength * 0.5f);
            Vector4 room = middle;
            room.w = 9f + Mathf.Max(ship.AddedLength * 0.5f, ship.AddedWidth);

            // First the lattice starts ahead of the ship. Once the ship is in, it grows on behind it.
            float start = firstLines - Mathf.Max(0f, time - firstLines / arrivalSpeed) * growSpeed;

            Shader.SetGlobalMatrix(Frame, Matrix4x4.TRS(place, attitude, Vector3.one));
            Shader.SetGlobalVector(Ship, room);
            Shader.SetGlobalVector(WayOut, wayOut.transform.localPosition);
            Shader.SetGlobalVector(State, new Vector4(Reveal, start, Inside ? 1f : 0f, 0f));
        }
    }
}
