using UnityEngine;

namespace SpaceGame
{
    /// <summary>Owns the mouse cursor and pausing.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameSession : MonoBehaviour
    {
        public PauseMenu menu;

        public static bool Paused { get; private set; }

        void OnEnable() => SetPaused(false);
        void OnDisable() => Time.timeScale = 1f;

        void Update()
        {
            if (GameInput.PausePressed && !(Paused && menu.GoBack())) SetPaused(!Paused);
        }

        public void Resume() => SetPaused(false);

        void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isEditor) SetPaused(true);
            else if (focused && !Paused) SetPaused(false);
        }

        void SetPaused(bool paused)
        {
            if (paused && !Paused) menu.Open();
            else if (!paused) menu.Close();
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }
    }
}
