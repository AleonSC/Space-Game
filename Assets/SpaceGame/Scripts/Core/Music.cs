using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Plays the music that goes with where the player is. Your own music goes into the folders in
    /// Assets/Resources/My Music, and is played instead of what comes with the game. It is looked up when the game
    /// starts, so the scene does not have to be rebuilt for it.
    /// </summary>
    public class Music : MonoBehaviour
    {
        const string Folder = "My Music";

        public ShipFlight ship;

        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("How long it takes to get from one piece to another.")]
        public float fadeSeconds = 5f;
        [Tooltip("The player has to be somewhere for this long before the music changes.")]
        public float patience = 1.5f;

        [Header("Close to a planet (m)")]
        public float planetBelow = 8000f;
        public float spaceAbove = 12000f;

        [Header("Played if there is none of your own")]
        public AudioClip space;
        public AudioClip planet, station, blackHole, tesseract;

        /// <summary>One or more pieces of music, and how loud they are now.</summary>
        class Playlist
        {
            readonly AudioClip[] pieces;
            readonly AudioSource source;
            float level;
            int last = -1;
            bool held;

            public Playlist(AudioClip[] pieces, GameObject owner)
            {
                this.pieces = pieces;
                source = owner.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.priority = 0; // never dropped when there are many sounds
                source.loop = pieces.Length == 1;
            }

            /// <summary>Fades in or out. It goes on later from where it was.</summary>
            public void Play(bool wanted, float volume, float step)
            {
                level = Mathf.MoveTowards(level, wanted ? 1f : 0f, step);
                source.volume = volume * Mathf.Sin(level * Mathf.PI * 0.5f); // two at once are as loud as one
                if (level <= 0f)
                {
                    if (held) return;
                    held = true;
                    source.Pause();
                    return;
                }
                if (held) source.UnPause();
                held = false;
                if (!source.isPlaying) Next();
            }

            /// <summary>In any order, but never the same one twice in a row.</summary>
            void Next()
            {
                int next = Random.Range(0, pieces.Length);
                if (next == last) next = (next + 1) % pieces.Length;
                last = next;
                source.clip = pieces[next];
                source.Play();
            }
        }

        readonly List<Playlist> all = new List<Playlist>();
        Playlist inSpace, onPlanet, inStation, atBlackHole, inTesseract;
        Playlist current;
        float waited;
        bool nearPlanet;

        void Awake()
        {
            string[] folders = { "Space", "Planet", "Station", "Black Hole", "Tesseract" };
            AudioClip[][] own = folders.Select(folder => Resources.LoadAll<AudioClip>($"{Folder}/{folder}")).ToArray();
            // What is not in one of the folders is for everywhere
            AudioClip[] loose = Resources.LoadAll<AudioClip>(Folder).Except(own.SelectMany(pieces => pieces)).ToArray();
            Playlist everywhere = loose.Length > 0 ? Add(loose) : null;

            Playlist Choose(int folder, AudioClip standard) =>
                own[folder].Length > 0 ? Add(own[folder]) : everywhere ?? Add(standard);
            inSpace = Choose(0, space);
            onPlanet = Choose(1, planet);
            inStation = Choose(2, station);
            atBlackHole = Choose(3, blackHole);
            inTesseract = Choose(4, tesseract);
        }

        Playlist Add(params AudioClip[] pieces)
        {
            var playlist = new Playlist(pieces, gameObject);
            all.Add(playlist);
            return playlist;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused, and so is all sound

            Playlist wanted = Fitting();
            waited = wanted == current ? 0f : waited + dt;
            if (current == null || waited > patience) current = wanted;

            float loudness = volume * (1f - 0.7f * ship.tesseract.Whiteout);
            foreach (Playlist playlist in all) playlist.Play(playlist == current, loudness, dt / fadeSeconds);
        }

        Playlist Fitting()
        {
            if (ship.tesseract.Inside || ship.tesseract.Arriving > 0f) return inTesseract;
            if (ship.docking.Aboard) return inStation;
            if (ship.blackHole.Pulling) return atBlackHole;
            nearPlanet = ship.space.Altitude(ship.Position) < (nearPlanet ? spaceAbove : planetBelow);
            return nearPlanet ? onPlanet : inSpace;
        }
    }
}
