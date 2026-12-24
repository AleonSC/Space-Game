using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>Builds the pause menu and its page with the keys.</summary>
    public static class MenuBuilder
    {
        const float RowHeight = 43f, ColumnWidth = 500f, ColumnGap = 26f, ColumnHeight = 720f;
        static readonly Vector2 TopLeft = new Vector2(0f, 1f), Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f);
        static readonly Color Night = new Color(0f, 0.015f, 0.03f);

        public static PauseMenu Build(GameSession game)
        {
            RectTransform root = HudBuilder.Canvas("Menu", 10);
            root.gameObject.AddComponent<GraphicRaycaster>();
            var menu = root.gameObject.AddComponent<PauseMenu>();
            menu.game = game;
            RectTransform screen = HudBuilder.Area(root, "Screen");
            menu.screen = screen.gameObject;
            Shade(screen, 0.45f);
            BuildMainPage(screen, menu);
            BuildKeysPage(screen, menu);
            menu.screen.SetActive(false);
            return menu;
        }

        static void BuildMainPage(Transform screen, PauseMenu menu)
        {
            RectTransform page = Page(screen, "Main Page", new Vector2(-40f, 0f));
            menu.mainPage = page.gameObject;
            Image dark = HudBuilder.Picture(page, "Dark Side", "fade", Left, Vector2.zero, Vector2.zero, new Color(Night.r, Night.g, Night.b, 0.92f));
            dark.rectTransform.anchorMin = new Vector2(0f, 0f);
            dark.rectTransform.anchorMax = new Vector2(0f, 1f);
            dark.rectTransform.sizeDelta = new Vector2(1250f, 0f);
            dark.rectTransform.anchoredPosition = new Vector2(-40f, 0f);

            Text name = Text(page, "Name", 21, Left, new Vector2(150f, 252f), new Vector2(600f, 30f), HudBuilder.Dim);
            name.text = "SPACE GAME";
            Text title = Text(page, "Title", 88, Left, new Vector2(146f, 186f), new Vector2(800f, 100f), Hud.Bright, true);
            title.text = "PAUSED";
            HudBuilder.Picture(page, "Line", null, Left, new Vector2(150f, 124f), new Vector2(120f, 4f), Hud.Accent);

            menu.resume = MakeButton(page, "Resume", Left, new Vector2(150f, 52f), new Vector2(400f, 64f), 26);
            menu.controls = MakeButton(page, "Controls", Left, new Vector2(150f, -26f), new Vector2(400f, 64f), 26);
            menu.quit = MakeButton(page, "Quit", Left, new Vector2(150f, -104f), new Vector2(400f, 64f), 26);
            Text saved = Text(page, "Saving", 18, Left, new Vector2(150f, -166f), new Vector2(600f, 30f), HudBuilder.Dim);
            saved.text = "The game saves by itself.";
        }

        static void BuildKeysPage(Transform screen, PauseMenu menu)
        {
            RectTransform page = Page(screen, "Keys Page", new Vector2(0f, -30f));
            menu.keysPage = page.gameObject;
            Shade(page, 0.86f);
            RectTransform sheet = menu.sheet = HudBuilder.Area(page, "Sheet");
            HudBuilder.Place(sheet, HudBuilder.Center, Vector2.zero, new Vector2(ColumnWidth * 3f + ColumnGap * 2f, 940f));

            Text title = Text(sheet, "Title", 54, TopLeft, new Vector2(0f, 0f), new Vector2(800f, 70f), Hud.Bright, true);
            title.text = "CONTROLS";
            HudBuilder.Picture(sheet, "Line", null, TopLeft, new Vector2(2f, -72f), new Vector2(90f, 4f), Hud.Accent);

            var rows = new List<KeyRow>();
            var groups = new[] { Controls.OnFoot, Controls.Flying, Controls.Building };
            for (int i = 0; i < groups.Length; i++)
            {
                var place = new Vector2(i * (ColumnWidth + ColumnGap), -104f);
                Transform column = HudBuilder.Sliced(sheet, groups[i], "panel", TopLeft, place, new Vector2(ColumnWidth, ColumnHeight), Color.white).transform;
                Text header = Text(column, "Header", 19, TopLeft, new Vector2(26f, -14f), new Vector2(450f, 32f), Hud.Accent, true);
                header.text = groups[i];
                float y = -52f;
                foreach (Controls.Entry entry in Controls.All)
                {
                    if (entry.group != groups[i]) continue;
                    rows.Add(BuildRow(column, entry, y));
                    y -= RowHeight;
                }
            }
            menu.rows = rows.ToArray();

            menu.note = Text(sheet, "Note", 20, Vector2.zero, new Vector2(4f, 12f), new Vector2(1000f, 60f), HudBuilder.Dim);
            menu.note.horizontalOverflow = HorizontalWrapMode.Wrap;
            menu.reset = MakeButton(sheet, "Reset all", new Vector2(1f, 0f), new Vector2(-226f, 12f), new Vector2(230f, 60f), 23);
            menu.back = MakeButton(sheet, "Back", new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(210f, 60f), 23);
            BuildQuestion(page, menu);
        }

        static KeyRow BuildRow(Transform column, Controls.Entry entry, float y)
        {
            Image back = HudBuilder.Picture(column, entry.control.ToString(), null, TopLeft, new Vector2(14f, y), new Vector2(ColumnWidth - 28f, RowHeight - 3f), Color.white);
            var row = back.gameObject.AddComponent<KeyRow>();
            row.control = entry.control;
            row.button = Clickable(back, new Color(0.45f, 0.85f, 1f, 0.05f), new Color(0.45f, 0.85f, 1f, 0.30f));
            row.title = Text(back.transform, "Title", 20, Left, new Vector2(12f, 0f), new Vector2(300f, 32f), Hud.Bright);
            row.title.text = entry.name;
            row.key = HudBuilder.Sliced(back.transform, "Key", "key", Right, new Vector2(-6f, 0f), new Vector2(156f, 33f), Color.white);
            row.label = Text(row.key.transform, "Label", 17, HudBuilder.Center, Vector2.zero, Vector2.zero, Color.white, true);
            row.label.alignment = TextAnchor.MiddleCenter;
            HudBuilder.Stretch(row.label.rectTransform);
            row.label.rectTransform.offsetMin = new Vector2(0f, 3f);
            return row;
        }

        /// <summary>Asks for a key. It covers the page, so that a click on it does nothing else.</summary>
        static void BuildQuestion(Transform page, PauseMenu menu)
        {
            RectTransform question = HudBuilder.Area(page, "Question");
            menu.question = question.gameObject;
            Shade(question, 0.82f).raycastTarget = true;
            Transform card = HudBuilder.Sliced(question, "Card", "panel", HudBuilder.Center, Vector2.zero, new Vector2(640f, 236f), Color.white).transform;
            menu.questionTitle = Text(card, "Title", 34, HudBuilder.Top, new Vector2(0f, -36f), new Vector2(600f, 46f), Hud.Accent, true);
            Text hint = Text(card, "Hint", 26, HudBuilder.Center, new Vector2(0f, -8f), new Vector2(600f, 40f), Hud.Bright);
            hint.text = "Press a key or a mouse button";
            menu.questionHint = hint.gameObject.AddComponent<CanvasGroup>();
            Text cancel = Text(card, "Cancel", 18, HudBuilder.Bottom, new Vector2(0f, 26f), new Vector2(600f, 30f), HudBuilder.Dim);
            cancel.text = "Esc to leave it as it is";
            foreach (Text text in new[] { menu.questionTitle, hint, cancel }) text.alignment = TextAnchor.MiddleCenter;
            question.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Pieces

        static RectTransform Page(Transform screen, string name, Vector2 from)
        {
            RectTransform page = HudBuilder.Area(screen, name);
            page.gameObject.AddComponent<FadeIn>().from = from;
            return page;
        }

        static Image Shade(Transform parent, float strength)
        {
            Image shade = HudBuilder.Picture(parent, "Shade", null, HudBuilder.Center, Vector2.zero, Vector2.zero, new Color(Night.r, Night.g, Night.b, strength));
            HudBuilder.Stretch(shade.rectTransform);
            // Pages slide in, and their edges stay out of sight
            shade.rectTransform.sizeDelta = new Vector2(100f, 100f);
            return shade;
        }

        static Text Text(Transform parent, string name, int size, Vector2 anchor, Vector2 position, Vector2 area, Color color, bool bold = false)
        {
            Text text = HudBuilder.Label(parent, name, size, TextAnchor.MiddleLeft, bold);
            text.color = color;
            HudBuilder.Place(text.rectTransform, anchor, position, area);
            return text;
        }

        static MenuButton MakeButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int letters)
        {
            Image back = HudBuilder.Sliced(parent, name, "button", anchor, position, size, Color.white);
            Text label = Text(back.transform, "Label", letters, Left, new Vector2(28f, 0f), size, Hud.Bright);
            label.text = name;
            return Clickable(back, new Color(0.45f, 0.85f, 1f, 0.45f), Hud.Accent);
        }

        static MenuButton Clickable(Image back, Color normal, Color lit)
        {
            back.raycastTarget = true;
            var button = back.gameObject.AddComponent<MenuButton>();
            button.targetGraphic = back;
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = colors.selectedColor = lit;
            colors.pressedColor = Color.Lerp(lit, Color.white, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            return button;
        }
    }
}
