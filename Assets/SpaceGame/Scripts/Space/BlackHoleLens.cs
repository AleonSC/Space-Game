using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// The look of a black hole. The shader follows the bent light on past the hole, so it has to know
    /// where the planets are.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the universe has moved
    public class BlackHoleLens : MonoBehaviour
    {
        static readonly int LensedPlanets = Shader.PropertyToID("_LensedPlanets");
        static readonly int LensedRings = Shader.PropertyToID("_LensedRings");

        [Tooltip("Spheres of radius 1, in the order of the planet maps in the material.")]
        public Transform[] planets;
        public Transform rings;

        Matrix4x4[] toPlanets;

        void Awake() => toPlanets = new Matrix4x4[planets.Length];

        void LateUpdate()
        {
            for (int i = 0; i < planets.Length; i++) toPlanets[i] = planets[i].worldToLocalMatrix;
            Shader.SetGlobalMatrixArray(LensedPlanets, toPlanets);
            Shader.SetGlobalMatrix(LensedRings, rings.worldToLocalMatrix);
        }
    }
}
