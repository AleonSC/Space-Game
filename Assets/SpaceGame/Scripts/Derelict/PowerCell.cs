using UnityEngine;

namespace SpaceGame
{
    /// <summary>Floats in a <see cref="Derelict"/>. The generator needs it.</summary>
    public class PowerCell : Interactable
    {
        public Derelict station;
        public Hud hud;
        public AudioSource sound;

        Vector3 place;

        public bool Taken
        {
            get => !gameObject.activeSelf;
            set => gameObject.SetActive(!value);
        }

        public override string Prompt => "Take the power cell";

        void Awake() => place = transform.localPosition;

        void Update()
        {
            if (station.Powered) return;
            transform.localPosition = place + Vector3.up * (Mathf.Sin(Time.time * 0.6f + place.x) * 0.08f);
            transform.Rotate(12f * Time.deltaTime, 21f * Time.deltaTime, 0f, Space.Self);
        }

        public override void Interact(PlayerController player)
        {
            station.TakeCell(this);
            sound.Play();
            hud.ShowMessage(station.Cells < station.cellsNeeded
                ? $"Power cell {station.Cells} of {station.cellsNeeded}"
                : "That should be enough for the generator.", 5f);
        }
    }
}
