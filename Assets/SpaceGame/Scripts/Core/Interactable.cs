using UnityEngine;

namespace SpaceGame
{
    /// <summary>Anything the player can look at and use. Needs a collider on itself or a child.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public abstract string Prompt { get; }
        public virtual bool Available => true;
        public abstract void Interact(PlayerController player);
    }
}
