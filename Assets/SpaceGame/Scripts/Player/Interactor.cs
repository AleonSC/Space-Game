using UnityEngine;

namespace SpaceGame
{
    /// <summary>Finds what the player is looking at and uses it.</summary>
    public class Interactor : MonoBehaviour
    {
        public PlayerController player;
        public Spacewalk spacewalk;
        public BuildMode building;
        public float reach = 2.2f;

        /// <summary>The usable object under the crosshair, or null.</summary>
        public Interactable Current { get; private set; }

        void Update()
        {
            bool handsFree = player.ControlEnabled && !building.Active || spacewalk.Active;
            Current = handsFree && !GameSession.Paused ? Find() : null;
            if (Current != null && GameInput.ConsumeInteract()) Current.Interact(player);
        }

        Interactable Find()
        {
            var ray = new Ray(player.head.position, player.head.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore)) return null;
            var found = hit.collider.GetComponentInParent<Interactable>();
            return found != null && found.Available ? found : null;
        }
    }
}
