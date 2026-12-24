using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>
    /// Text with pictures of keys in it, like "[F] Open the door". It fits its panel around the text, and hides it when
    /// there is none. Four spaces are a wide gap, a tab goes on at the column, and a line that starts with # is a title.
    /// </summary>
    public class KeyText : MonoBehaviour
    {
        const float Gap = 9f, WideGap = 26f, BetweenKeys = 3f, KeyMargin = 11f;

        [Tooltip("Copied for each piece of text.")]
        public Text word;
        [Tooltip("Copied for each key. Has a text in it.")]
        public Image key;
        public Font titleFont;
        public Color titleColor = Color.white;
        public float lineHeight = 34f;
        public Vector2 padding;
        [Range(0f, 1f), Tooltip("0 for left, 1 for right.")]
        public float align;
        [Tooltip("Where the text after a tab begins.")]
        public float column;
        [Tooltip("Longer lines are broken. 0 for never.")]
        public float widest;

        struct Piece
        {
            public RectTransform rect;
            public float x;
            public int line;
        }

        readonly List<Text> words = new List<Text>();
        readonly List<Image> keys = new List<Image>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly List<float> widths = new List<float>();
        string shown;
        int usedWords, usedKeys;
        float x;
        bool afterKey;
        int firstKey; // of the keys right before this place

        RectTransform Rect => (RectTransform)transform;

        public string text
        {
            get => shown;
            set
            {
                if (value == shown) return;
                shown = value;
                gameObject.SetActive(!string.IsNullOrEmpty(value));
                if (gameObject.activeSelf) Build();
            }
        }

        /// <summary>Breaks lines that are longer than this.</summary>
        public void Fit(float width)
        {
            if (Mathf.Abs(width - widest) < 1f) return;
            widest = width;
            if (gameObject.activeSelf && !string.IsNullOrEmpty(shown)) Build();
        }

        void Build()
        {
            usedWords = usedKeys = 0;
            pieces.Clear();
            widths.Clear();
            foreach (string line in shown.Split('\n'))
            {
                x = 0f;
                afterKey = false;
                bool title = line.StartsWith("#");
                AddLine(title ? line.Substring(1) : line, title);
                widths.Add(x);
            }

            float width = 0f;
            foreach (float line in widths) width = Mathf.Max(width, line);
            Rect.sizeDelta = new Vector2(width, widths.Count * lineHeight) + padding * 2f;
            foreach (Piece piece in pieces)
                piece.rect.anchoredPosition = new Vector2(padding.x + piece.x + (width - widths[piece.line]) * align, -padding.y - lineHeight * (piece.line + 0.5f));
            for (int i = usedWords; i < words.Count; i++) words[i].gameObject.SetActive(false);
            for (int i = usedKeys; i < keys.Count; i++) keys[i].gameObject.SetActive(false);
        }

        void AddLine(string line, bool title)
        {
            int i = 0;
            while (i < line.Length)
            {
                // The key between the brackets can be a bracket itself
                int end = line[i] == '[' && i + 2 < line.Length ? line.IndexOf(']', i + 2) : -1;
                if (end > 0)
                {
                    AddKey(line.Substring(i + 1, end - i - 1));
                    i = end + 1;
                }
                else if (line[i] == '\t')
                {
                    x = Mathf.Max(x + Gap, column);
                    i++;
                }
                else
                {
                    int from = i++;
                    while (i < line.Length && line[i] != '[' && line[i] != '\t') i++;
                    AddWords(line.Substring(from, i - from), title);
                }
            }
        }

        void AddWords(string text, bool title)
        {
            int i = 0;
            while (i < text.Length)
            {
                int from = i;
                while (i < text.Length && text[i] == ' ') i++;
                if (i > from && x > 0f) x += i - from >= 4 ? WideGap : Gap;
                from = i;
                while (i < text.Length && string.CompareOrdinal(text, i, "    ", 0, 4) != 0 && text.Substring(i).Trim() != "") i++;
                if (i > from) AddWord(text.Substring(from, i - from), title);
            }
        }

        void AddWord(string text, bool title)
        {
            if (usedWords == words.Count) words.Add(Instantiate(word, transform));
            Text label = words[usedWords++];
            label.gameObject.SetActive(true);
            label.font = title ? titleFont : word.font;
            label.color = title ? titleColor : word.color;
            label.text = text;
            float width = label.preferredWidth;
            string rest = null;
            if (widest > 0f && x + width > widest)
            {
                // As many words as fit
                int cut = text.Length;
                while (x + width > widest && (cut = text.LastIndexOf(' ', cut - 1)) > 0)
                {
                    label.text = text.Substring(0, cut);
                    width = label.preferredWidth;
                }
                if (cut > 0)
                {
                    rest = text.Substring(cut + 1);
                }
                else
                {
                    label.text = text;
                    width = label.preferredWidth;
                    if (x > 0f)
                    {
                        NextLine(afterKey);
                        usedWords--;
                        AddWord(text, title);
                        return;
                    }
                }
            }
            Add(label.rectTransform, width, lineHeight);
            afterKey = false;
            if (rest == null) return;
            NextLine();
            AddWord(rest, title);
        }

        void AddKey(string name)
        {
            if (usedKeys == keys.Count) keys.Add(Instantiate(key, transform));
            Image cap = keys[usedKeys++];
            cap.gameObject.SetActive(true);
            var label = cap.GetComponentInChildren<Text>();
            label.text = name;
            float height = key.rectTransform.sizeDelta.y, width = Mathf.Max(height, label.preferredWidth + KeyMargin * 2f);
            if (afterKey) x += BetweenKeys;
            if (widest > 0f && x + width > widest && x > 0f) NextLine();
            if (!afterKey) firstKey = pieces.Count;
            Add(cap.rectTransform, width, height);
            afterKey = true;
        }

        /// <param name="withKeys">Takes the keys before this place along, because they belong to what comes next.</param>
        void NextLine(bool withKeys = false)
        {
            // Keys that have the line for themselves stay there
            int first = withKeys && pieces[firstKey].x > 0f ? firstKey : pieces.Count;
            afterKey = first < pieces.Count;
            float from = afterKey ? pieces[first].x : x;
            widths.Add(first > 0 ? pieces[first - 1].x + pieces[first - 1].rect.sizeDelta.x : 0f);
            for (int i = first; i < pieces.Count; i++)
            {
                Piece piece = pieces[i];
                piece.x -= from;
                piece.line = widths.Count;
                pieces[i] = piece;
            }
            x -= from;
        }

        void Add(RectTransform rect, float width, float height)
        {
            rect.sizeDelta = new Vector2(width, height);
            pieces.Add(new Piece { rect = rect, x = x, line = widths.Count });
            x += width;
        }
    }
}
