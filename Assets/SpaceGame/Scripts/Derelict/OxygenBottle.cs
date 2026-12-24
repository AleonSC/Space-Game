using UnityEngine;

namespace SpaceGame
{
    /// <summary>On the wall of a <see cref="Derelict"/>. Fills up the suit, once.</summary>
    public class OxygenBottle : Interactable
    {
        public Spacewalk spacewalk;
        public Hud hud;
        [Tooltip("Green while there is something in it.")]
        public GameObject lamp;
        public AudioSource sound;

        public bool Empty
        {
            get => !lamp.activeSelf;
            set => lamp.SetActive(!value);
        }

        public override string Prompt => "Fill up the suit";
        public override bool Available => !Empty && spacewalk.Active;

        public override void Interact(PlayerController player)
        {
            GetComponentInParent<Derelict>().EmptyBottle();
            spacewalk.Refill();
            sound.Play();
            hud.ShowMessage("Oxygen and fuel are full again.", 4f);
        }
    }
}
