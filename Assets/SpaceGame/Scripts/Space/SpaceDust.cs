using UnityEngine;

namespace SpaceGame
{
    /// <summary>Specks drifting past the ship, or its drone, stretched into streaks at speed. Gives a sense of motion in empty space.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public class SpaceDust : MonoBehaviour
    {
        public ShipFlight ship;
        public BlackHole blackHole;
        public Tesseract tesseract;
        public Drone drone;
        public int count = 350;
        public float range = 70f;
        [Tooltip("Around the ship (m).")]
        public float clearance = 3f;
        public float streakSeconds = 0.035f;
        [Tooltip("Longer ones would reach through the ship.")]
        public float maxStreak = 18f;
        [Tooltip("In warp they are only drawn as if the ship was this fast (m/s).")]
        public float topSpeed = 900f;
        public Color color = new Color(0.65f, 0.8f, 1f, 1f);
        [Tooltip("In the glowing gas around the black hole.")]
        public Color emberColor = new Color(1f, 0.62f, 0.25f, 1f);

        Mesh mesh;
        Vector3[] offsets;
        Vector3[] vertices;
        Color[] colors;

        void Awake()
        {
            offsets = new Vector3[count];
            vertices = new Vector3[count * 2];
            colors = new Color[count * 2];
            var indices = new int[count * 2];
            for (int i = 0; i < count; i++)
            {
                offsets[i] = new Vector3(Random.Range(-range, range), Random.Range(-range, range), Random.Range(-range, range));
                indices[i * 2] = i * 2;
                indices[i * 2 + 1] = i * 2 + 1;
            }

            mesh = new Mesh { name = "Space Dust" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy() => Destroy(mesh);

        void LateUpdate()
        {
            Vector3 velocity = Vector3.ClampMagnitude(ship.Velocity, topSpeed);
            float gas = blackHole.Gas;
            velocity = Vector3.Lerp(velocity, blackHole.Wind * -2f, gas); // embers go with the gas, but faster
            Color bright = Color.Lerp(color, emberColor, gas);
            // Fades on the way into the tesseract, where everything moves slowly
            float shown = tesseract.Inside ? Mathf.Clamp01(tesseract.InsideFor / 3f) : 1f - tesseract.Arriving;
            if (!tesseract.Inside) velocity *= shown;
            if (ship.docking.Docked) shown = 0f; // none of it in the station
            Vector3 center = Vector3.zero;
            if (drone.Controlled)
            {
                center = drone.transform.position;
                velocity += ship.Rotation * drone.Velocity;
            }
            Vector3 travelled = velocity * Time.deltaTime;
            Quaternion toShip = Quaternion.Inverse(ship.Rotation);
            // Never shorter than a few centimetres, so specks stay visible when drifting.
            Vector3 streak = Vector3.ClampMagnitude(toShip * velocity * streakSeconds, maxStreak) + new Vector3(0f, 0f, 0.05f);

            for (int i = 0; i < count; i++)
            {
                Vector3 offset = offsets[i] - travelled;
                offset.x = Wrap(offset.x);
                offset.y = Wrap(offset.y);
                offset.z = Wrap(offset.z);
                offsets[i] = offset;

                Vector3 point = toShip * offset;
                float distance = point.magnitude;
                point += center;
                float alpha = Mathf.InverseLerp(range, range * 0.5f, distance);
                if (InsideShip(point) || InsideShip(point + streak)) alpha = 0f;

                vertices[i * 2] = point;
                vertices[i * 2 + 1] = point + streak;
                colors[i * 2] = bright * (alpha * shown);
                colors[i * 2 + 1] = Color.clear;
            }

            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.bounds = new Bounds(center, Vector3.one * (range * 4f));
        }

        float Wrap(float value) => Mathf.Repeat(value + range, range * 2f) - range;

        bool InsideShip(Vector3 point)
        {
            Bounds whole = ship.Shape.whole;
            Vector3 offset = point - whole.center, reach = whole.extents + Vector3.one * clearance;
            return Mathf.Abs(offset.x) < reach.x && Mathf.Abs(offset.y) < reach.y && Mathf.Abs(offset.z) < reach.z;
        }
    }
}
