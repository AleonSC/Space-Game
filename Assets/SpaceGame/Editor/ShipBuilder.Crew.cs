using UnityEditor;
using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>The android on board. It is modelled and animated in Blender, by Models/android.py.</summary>
    public sealed partial class ShipBuilder
    {
        const string AndroidModel = "Models/Android.fbx";

        void BuildCrew()
        {
            const float height = 1.74f, radius = 0.2f;
            Transform root = Child(ship, "Iris");
            root.localPosition = new Vector3(-0.25f, 0f, -0.25f);
            root.localRotation = Quaternion.Euler(0f, 20f, 0f);
            var capsule = root.gameObject.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, height * 0.5f, 0f);
            capsule.height = height;
            capsule.radius = radius;
            root.gameObject.AddComponent<Rigidbody>().isKinematic = true;

            GameObject model = Object.Instantiate(LoadAndroid(), root);
            model.name = "Android";
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                // Each part of the model has the name of what it is made of
                part.sharedMaterial = part.name == "Chrome" ? assets.chrome : part.name == "Joint" ? assets.androidJoint : part.name == "Visor" ? assets.androidVisor : assets.androidGlow;
                part.gameObject.layer = SpaceGame.Tether.IgnoredLayer; // it would stand still in the reflections
            }

            Crew = root.gameObject.AddComponent<CrewMember>();
            Crew.structure = Structure;
            Crew.ship = Flight;
            Crew.player = player.GetComponent<PlayerController>();
            Crew.body = model.GetComponent<Animation>();
            Crew.shape = capsule;
            Crew.footsteps = Sound(root, "Audio/footstep.wav", 0.22f, 1f);
            foreach (Transform bone in model.GetComponentsInChildren<Transform>())
            {
                if (bone.name == "Neck") Crew.neck = bone;
                if (bone.name == "Head") Crew.head = bone;
            }

            Structure.cockpitDoor.crew = root;
            foreach (GameObject part in Structure.kit.parts)
                if (part != null && part.TryGetComponent(out SlidingDoor door)) door.crew = root;
        }

        /// <summary>Its clips have to be imported for the Animation component, which is not what Unity does by itself.</summary>
        static GameObject LoadAndroid()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath($"{AssetLibrary.Root}/{AndroidModel}");
            if (importer != null && importer.animationType != ModelImporterAnimationType.Legacy)
            {
                importer.animationType = ModelImporterAnimationType.Legacy;
                importer.SaveAndReimport();
            }
            return AssetLibrary.Load<GameObject>(AndroidModel);
        }
    }
}
