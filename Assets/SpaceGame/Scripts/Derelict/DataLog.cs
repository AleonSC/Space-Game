using UnityEngine;

namespace SpaceGame
{
    /// <summary>A note somebody left behind.</summary>
    public class DataLog : Interactable
    {
        public Hud hud;
        public string title;
        [TextArea] public string text;
        public AudioSource sound;

        public override string Prompt => hud.OpenLog == this ? "Put it away" : "Read the log";

        public override void Interact(PlayerController player)
        {
            hud.ShowLog(hud.OpenLog == this ? null : this);
            sound.Play();
        }
    }
}
