using UnityEngine;

namespace SpaceGame
{
    /// <summary>A place on the hull where the suit's line can be clipped on. Clipping on here releases the previous spot.</summary>
    public class TetherSpot : Interactable
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public string label = "Hull";
        public Spacewalk spacewalk;
        [Tooltip("Where the line attaches.")]
        public Transform clip;
        public Renderer ring;
        public AudioSource sound;
        [ColorUsage(false, true)] public Color inUseColor = new Color(2.4f, 0.7f, 0.1f);

        MaterialPropertyBlock block;

        public override string Prompt => "Clip on";
        public override bool Available => spacewalk.Active && spacewalk.tether.Spot != this;

        public override void Interact(PlayerController player)
        {
            spacewalk.ClipTo(this);
            sound.Play();
        }

        public void ShowInUse(bool inUse)
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(EmissionColor, inUse ? inUseColor : ring.sharedMaterial.GetColor(EmissionColor));
            ring.SetPropertyBlock(block);
        }
    }
}
