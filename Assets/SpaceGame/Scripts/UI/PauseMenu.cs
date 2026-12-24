using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>What is on the screen while the game is paused: a short menu, and a page to change the keys.</summary>
    public class PauseMenu : MonoBehaviour
    {
        const string Hint = "Choose a line to give it another key. Mouse movement, wheel and gamepad can't be changed.";

        public GameSession game;
        public GameObject screen, mainPage, keysPage;
        public MenuButton resume, controls, quit, reset, back;
        public KeyRow[] rows;
        [Tooltip("What has just changed.")]
        public Text note;
        [Tooltip("Made smaller when it does not fit on the screen.")]
        public RectTransform sheet;

        [Header("While waiting for a key")]
        public GameObject question;
        public Text questionTitle;
        public CanvasGroup questionHint;

        EventSystem events;
        KeyRow asking;
        int askedFrame;
        int version;

        void Awake()
        {
            var holder = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            holder.transform.SetParent(transform, false);
            events = holder.GetComponent<EventSystem>();
            holder.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;

            resume.onClick.AddListener(game.Resume);
            controls.onClick.AddListener(() => ShowKeys(true));
            quit.onClick.AddListener(Quit);
            back.onClick.AddListener(() => ShowKeys(false));
            reset.onClick.AddListener(ResetKeys);
            foreach (KeyRow row in rows) row.button.onClick.AddListener(() => Ask(row));
            Close();
        }

        public void Open()
        {
            screen.SetActive(true);
            ShowKeys(false);
            events.SetSelectedGameObject(resume.gameObject);
        }

        public void Close()
        {
            StopAsking();
            question.SetActive(false);
            screen.SetActive(false);
            if (events == null) return; // the game has only just started
            events.sendNavigationEvents = true;
            events.SetSelectedGameObject(null);
        }

        /// <returns>False if there is nothing to go back to but the game.</returns>
        public bool GoBack()
        {
            if (asking != null) StopAsking();
            else if (keysPage.activeSelf) ShowKeys(false);
            else return false;
            return true;
        }

        void ShowKeys(bool keys)
        {
            mainPage.SetActive(!keys);
            keysPage.SetActive(keys);
            events.SetSelectedGameObject(keys ? rows[0].button.gameObject : controls.gameObject);
            if (!keys) return;
            note.text = Hint;
            Rect space = ((RectTransform)transform).rect;
            sheet.localScale = Vector3.one * Mathf.Min(1f, (space.width - 40f) / sheet.rect.width);
            ShowRows();
        }

        void ShowRows()
        {
            version = Controls.Version;
            foreach (KeyRow row in rows) row.Show();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------------------------------------------------------------- Changing a key

        void Ask(KeyRow row)
        {
            asking = row;
            askedFrame = Time.frameCount;
            questionTitle.text = row.title.text.ToUpperInvariant();
            question.SetActive(true);
            // Otherwise Enter or Space would press the button again
            events.sendNavigationEvents = false;
        }

        void StopAsking() => asking = null;

        void Update()
        {
            if (!screen.activeSelf) return;
            if (version != Controls.Version && keysPage.activeSelf) ShowRows();
            if (!question.activeSelf) return;

            string pressed = Controls.Pressed();
            if (asking == null)
            {
                // It stays in front of the buttons until the key is up again, so that a click does not press one of them too
                if (pressed != null || Controls.AnyHeld) return;
                question.SetActive(false);
                events.sendNavigationEvents = true;
                return;
            }
            questionHint.alpha = 0.6f + 0.4f * Mathf.Cos(Time.unscaledTime * 5f);
            if (pressed == null || Time.frameCount == askedFrame) return;
            string changed = Controls.Change(asking.control, pressed);
            note.text = changed != null ? $"<color=#ffb040>{changed}</color>" : $"\"{asking.title.text}\" is on {Controls.Label(asking.control)} now.";
            ShowRows();
            StopAsking();
        }

        void ResetKeys()
        {
            Controls.Reset();
            ShowRows();
            note.text = "All keys are back to how they were.";
        }
    }
}
