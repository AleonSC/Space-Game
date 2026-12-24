using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>What there is to build: a row of categories, and below it what is in the chosen one. A long category has pages.</summary>
    public class Catalogue : MonoBehaviour
    {
        const float TabGap = 24f, ChipGap = 8f, ChipMargin = 16f, Swatch = 22f, Side = 34f, LongestRow = 1240f;

        [Tooltip("Copied for each category. Has a line under it.")]
        public Text tab;
        [Tooltip("Copied for each thing in it. Has a text and a swatch in it.")]
        public Image chip;
        public KeyText previous, next;
        [Tooltip("Of the paint, in the order of BlockColor.")]
        public Color[] paint;
        public float smallest = 760f;

        readonly List<Text> tabs = new List<Text>();
        readonly List<Image> chips = new List<Image>();
        readonly List<string> groups = new List<string>();
        readonly List<int> pages = new List<int>(); // of the chips
        Text pageNumber;
        BuildTool shown;
        bool shownInHand;
        int shownNeon;
        int version = -1;

        public void Show(IReadOnlyList<BuildTool> tools, BuildTool chosen, bool inHand)
        {
            if (chosen == shown && inHand == shownInHand && chosen.neon == shownNeon && version == Controls.Version) return;
            shown = chosen;
            shownInHand = inHand;
            shownNeon = chosen.neon;
            version = Controls.Version;

            groups.Clear();
            pages.Clear();
            int lastPage = 0, page = 0;
            float row = 0f;
            foreach (BuildTool tool in tools)
            {
                if (groups.Count == 0 || groups[groups.Count - 1] != tool.group) groups.Add(tool.group);
                if (tool.group != chosen.group) continue;
                float chipWidth = SetChip(pages.Count, tool, tool == chosen && inHand) + ChipGap;
                if (row > 0f && row + chipWidth > LongestRow)
                {
                    lastPage++;
                    row = 0f;
                }
                row += chipWidth;
                pages.Add(lastPage);
                if (tool == chosen) page = lastPage;
            }
            float chipsWidth = -ChipGap;
            for (int i = 0; i < chips.Count; i++)
            {
                bool visible = i < pages.Count && pages[i] == page;
                chips[i].gameObject.SetActive(visible);
                if (visible) chipsWidth += ChipGap + chips[i].rectTransform.sizeDelta.x;
            }
            if (pageNumber == null) pageNumber = Instantiate(tab, transform);
            pageNumber.GetComponentInChildren<Image>(true).gameObject.SetActive(false);
            pageNumber.gameObject.SetActive(lastPage > 0);
            if (lastPage > 0)
            {
                pageNumber.text = $"{page + 1} / {lastPage + 1}";
                pageNumber.rectTransform.sizeDelta = new Vector2(pageNumber.preferredWidth, pageNumber.rectTransform.sizeDelta.y);
                chipsWidth += ChipMargin + pageNumber.preferredWidth;
            }

            float tabsWidth = -TabGap;
            for (int i = 0; i < groups.Count; i++) tabsWidth += TabGap + SetTab(i, groups[i], groups[i] == chosen.group);
            previous.text = Control.PreviousGroup.Key();
            next.text = Control.NextGroup.Key();

            float x = -tabsWidth * 0.5f;
            for (int i = 0; i < groups.Count; i++) x = PlaceNext(tabs[i].rectTransform, x) + TabGap;
            x = -chipsWidth * 0.5f;
            for (int i = 0; i < pages.Count; i++)
                if (pages[i] == page) x = PlaceNext(chips[i].rectTransform, x) + ChipGap;
            pageNumber.rectTransform.anchoredPosition = new Vector2(x - ChipGap + ChipMargin, chip.rectTransform.anchoredPosition.y);

            float keys = Mathf.Max(((RectTransform)previous.transform).sizeDelta.x, ((RectTransform)next.transform).sizeDelta.x) + 18f;
            var rect = (RectTransform)transform;
            float width = Mathf.Max(smallest, chipsWidth + Side * 2f, tabsWidth + (keys + Side) * 2f);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.localScale = Vector3.one * Mathf.Min(1f, (((RectTransform)rect.parent).rect.width - 40f) / width);
        }

        static float PlaceNext(RectTransform rect, float x)
        {
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            return x + rect.sizeDelta.x;
        }

        float SetTab(int index, string name, bool selected)
        {
            if (index == tabs.Count) tabs.Add(Instantiate(tab, transform));
            Text label = tabs[index];
            label.gameObject.SetActive(true);
            label.text = name.ToUpperInvariant();
            label.color = selected ? Hud.Accent : tab.color;
            label.GetComponentInChildren<Image>(true).gameObject.SetActive(selected);
            float width = label.preferredWidth;
            label.rectTransform.sizeDelta = new Vector2(width, label.rectTransform.sizeDelta.y);
            return width;
        }

        float SetChip(int index, BuildTool tool, bool selected)
        {
            if (index == chips.Count) chips.Add(Instantiate(chip, transform));
            Image back = chips[index];
            back.gameObject.SetActive(true);
            back.color = selected ? Hud.Accent : chip.color;
            var label = back.GetComponentInChildren<Text>(true);
            Image swatch = back.transform.Find("Swatch").GetComponent<Image>();
            bool isPaint = tool.paint >= 0 || tool.neon >= 0, named = !isPaint || selected;

            swatch.gameObject.SetActive(isPaint);
            if (isPaint) swatch.color = tool.neon >= 0 ? NeonColor.ToColor(tool.neon) : paint[tool.paint];
            label.gameObject.SetActive(named);
            label.text = tool.label;
            label.color = selected ? Color.white : tab.color;
            float left = isPaint ? ChipMargin * 0.6f + Swatch : 0f;
            label.rectTransform.offsetMin = new Vector2(left + (isPaint ? 9f : ChipMargin), 0f);
            float width = isPaint && !named ? Swatch + ChipMargin * 1.2f : left + label.preferredWidth + ChipMargin * 2f - (isPaint ? 7f : 0f);
            back.rectTransform.sizeDelta = new Vector2(width, back.rectTransform.sizeDelta.y);
            return width;
        }
    }
}
