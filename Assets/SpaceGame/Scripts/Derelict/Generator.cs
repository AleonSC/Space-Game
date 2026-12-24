using UnityEngine;

namespace SpaceGame
{
    /// <summary>Gives a <see cref="Derelict"/> its power back, once the missing power cells are in.</summary>
    public class Generator : Interactable
    {
        public Derelict station;
        public Spacewalk spacewalk;
        public CameraRig cameraRig;
        public Hud hud;
        [Tooltip("Where the player's feet end up when gravity is back.")]
        public Transform standPoint;
        [Tooltip("The cells in their slots. The missing ones show when the player puts them in.")]
        public GameObject[] cells;
        public Transform rotor;
        public Renderer core;
        public Light glow;
        public AudioSource startSound;
        [Tooltip("Degrees per second.")]
        public float topSpin = 220f;

        float spin;

        int Missing => station.cellsNeeded - station.Cells;

        public override string Prompt => Missing > 0 ? $"Generator: {Missing} power cell{(Missing > 1 ? "s" : "")} missing" : "Restart the generator";
        public override bool Available => !station.Powered && spacewalk.Active;

        // Not in Awake, because the station may still have to find out that it already has power
        void Start()
        {
            glow.enabled = core.enabled = station.Powered;
            ShowCells(station.Powered ? cells.Length : cells.Length - station.cellsNeeded);
            if (station.Powered) spin = topSpin;
        }

        public override void Interact(PlayerController player)
        {
            if (Missing > 0)
            {
                hud.ShowMessage("The generator is dead. Power cells must have been taken out. They glow yellow.", 6f);
                return;
            }
            ShowCells(cells.Length);
            station.PowerUp();
            glow.enabled = core.enabled = true;
            startSound.Play();

            // Gravity is back: down on both feet, softly
            spacewalk.End(standPoint.position, standPoint.eulerAngles.y);
            cameraRig.Follow(player.head, 1.4f);
            cameraRig.Shake(0.8f);
            hud.ShowMessage("Power, air and gravity are back.", 5f);
        }

        void ShowCells(int count)
        {
            for (int i = 0; i < cells.Length; i++) cells[i].SetActive(i < count);
        }

        void Update()
        {
            if (!station.Powered) return;
            spin = Mathf.MoveTowards(spin, topSpin, topSpin / 5f * Time.deltaTime);
            rotor.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);
        }
    }
}
