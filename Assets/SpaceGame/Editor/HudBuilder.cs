using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>Builds the screen overlay, and has the pieces that the <see cref="MenuBuilder"/> and the screens in the ship use too.</summary>
    public static class HudBuilder
    {
        public static readonly Color Line = new Color(0.45f, 0.85f, 1f, 0.9f), Dim = new Color(0.55f, 0.74f, 0.85f);
        static readonly Color Track = new Color(0.45f, 0.85f, 1f, 0.16f), Trail = new Color(1f, 1f, 1f, 0.55f);
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Bottom = new Vector2(0.5f, 0f), Top = new Vector2(0.5f, 1f);
        static readonly Vector2 TopLeft = new Vector2(0f, 1f), Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f);

        /// <param name="paint">The colours of the blocks.</param>
        public static Hud Build(Color[] paint)
        {
            RectTransform root = Canvas("HUD", 0);
            var hud = root.gameObject.AddComponent<Hud>();
            RectTransform all = Area(root, "Everything");
            hud.everything = all.gameObject.AddComponent<CanvasGroup>();
            RectTransform suit = BuildSuitPanel(all, hud); // first, so everything else is drawn over the visor
            RectTransform flight = BuildFlightPanel(all, hud), drone = BuildDronePanel(all, hud);
            hud.marker = BuildMarker(all, "Target Marker", new Color(1f, 0.65f, 0.25f));
            hud.homeMarker = BuildMarker(all, "Home Marker", Line);
            BuildCrosshair(all, hud);

            hud.prompt = Keyed(all, "Prompt", "panel", 23, 36f, new Vector2(20f, 9f), 0.5f);
            Place(hud.prompt, Top, Center, new Vector2(0f, -72f));
            hud.status = Keyed(all, "Status", "panel", 20, 28f, new Vector2(22f, 14f), 0f);
            hud.status.column = 160f;
            Place(hud.status, Vector2.one, Vector2.one, new Vector2(-36f, -32f));
            hud.help = Keyed(all, "Help", "panel", 18, 29f, new Vector2(18f, 14f), 0f);
            hud.help.column = 156f;
            Place(hud.help, Vector2.zero, Vector2.zero, new Vector2(36f, 36f));

            hud.cards = new[] { suit, flight, drone, BuildCatalogue(all, hud, paint) };
            BuildLogPanel(all, hud);
            hud.interference = Picture(all, "Interference", "static", Center, Vector2.zero, new Vector2(5000f, 2400f), Color.white);
            hud.interference.gameObject.SetActive(false);
            hud.blackout = Picture(root, "Blackout", null, Center, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(hud.blackout.rectTransform);

            hud.message = Keyed(root, "Message", "toast", 27, 38f, new Vector2(120f, 13f), 0.5f);
            hud.message.widest = 1000f;
            hud.messageGroup = hud.message.gameObject.AddComponent<CanvasGroup>();
            hud.messageGroup.alpha = 0f;
            Place(hud.message, Center, Top, new Vector2(0f, -140f));
            return hud;
        }

        static void BuildCrosshair(Transform parent, Hud hud)
        {
            hud.crosshair = Picture(parent, "Crosshair", "dot", Center, Vector2.zero, new Vector2(7f, 7f), Line).gameObject;
            hud.reticle = Picture(hud.crosshair.transform, "Reticle", "reticle", Center, Vector2.zero, new Vector2(44f, 44f), Color.clear);
        }

        /// <summary>Helmet visor and suit gauges.</summary>
        static RectTransform BuildSuitPanel(Transform parent, Hud hud)
        {
            Image visor = Picture(parent, "Suit Panel", "visor", Center, Vector2.zero, Vector2.zero, Color.white);
            Stretch(visor.rectTransform);
            hud.suitPanel = visor.gameObject;

            RectTransform card = Card(visor.transform, new Vector2(740f, 82f));
            hud.oxygen = Bar(card, "OXYGEN", new Vector2(-178f, 18f), 310f);
            hud.fuel = Bar(card, "RCS FUEL", new Vector2(178f, 18f), 310f);
            hud.tetherLabel = Keyed(card, "Tether", "panel", 20, 28f, new Vector2(20f, 6f), 0.5f);
            Place(hud.tetherLabel, Bottom, Top, new Vector2(0f, 10f));
            return card;
        }

        static RectTransform BuildFlightPanel(Transform parent, Hud hud)
        {
            RectTransform panel = Area(parent, "Flight Panel");
            hud.flightPanel = panel.gameObject;

            Image dial = Picture(panel, "Stick Area", "dial", Center, Vector2.zero, new Vector2(240f, 240f), new Color(0.45f, 0.85f, 1f, 0.42f));
            hud.stickArea = dial.rectTransform;
            hud.stickLine = Picture(dial.transform, "Stick Line", null, Center, Vector2.zero, new Vector2(0f, 2f), new Color(0.45f, 0.85f, 1f, 0.45f)).rectTransform;
            hud.stickLine.pivot = Left;
            hud.stickDot = Picture(dial.transform, "Stick", "dot", Center, Vector2.zero, new Vector2(16f, 16f), Hud.Bright).rectTransform;
            hud.throttle = Arc(panel, "THROTTLE", false);
            hud.hullGauge = Arc(panel, "HULL", true);

            RectTransform card = Card(panel, new Vector2(440f, 118f));
            hud.speed = Speed(card, out hud.speedNote);
            return card;
        }

        /// <summary>The picture of the drone's camera.</summary>
        static RectTransform BuildDronePanel(Transform parent, Hud hud)
        {
            Image feed = Picture(parent, "Drone Panel", "feed", Center, Vector2.zero, Vector2.zero, Color.white);
            Stretch(feed.rectTransform);
            hud.dronePanel = feed.gameObject;

            hud.recording = Picture(feed.transform, "Recording", "dot", TopLeft, new Vector2(44f, -42f), new Vector2(16f, 16f), Hud.Danger);
            Text title = OverlayLabel(feed.transform, "Title", 24, TextAnchor.MiddleLeft, true);
            title.text = "DRONE CAMERA";
            Place(title.rectTransform, TopLeft, new Vector2(70f, -34f), new Vector2(400f, 32f));

            RectTransform card = Card(feed.transform, new Vector2(980f, 118f));
            hud.droneSpeed = Speed(card, out hud.droneNote);
            hud.battery = Bar(card, "BATTERY", new Vector2(-330f, 34f), 260f);
            hud.signal = Bar(card, "SIGNAL", new Vector2(330f, 34f), 260f);
            return card;
        }

        static HudMarker BuildMarker(Transform parent, string name, Color color)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Place((RectTransform)root.transform, Center, Vector2.zero, new Vector2(56f, 56f));
            var marker = root.AddComponent<HudMarker>();
            marker.bracket = Picture(root.transform, "Bracket", "bracket", Center, Vector2.zero, new Vector2(56f, 56f), color);
            marker.arrow = Picture(root.transform, "Arrow", "arrow", Center, Vector2.zero, new Vector2(30f, 30f), color).rectTransform;
            marker.label = OverlayLabel(root.transform, "Label", 20, TextAnchor.UpperCenter);
            marker.label.color = Color.Lerp(color, Color.white, 0.35f);
            marker.label.lineSpacing = 0.9f;
            Place(marker.label.rectTransform, Bottom, new Vector2(0f, -6f), new Vector2(300f, 60f));
            marker.label.rectTransform.pivot = Top;
            return marker;
        }

        static RectTransform BuildCatalogue(Transform parent, Hud hud, Color[] paint)
        {
            RectTransform card = Card(parent, new Vector2(760f, 118f));
            card.name = "Build Panel";
            card.gameObject.AddComponent<FadeIn>();
            hud.buildPanel = card.gameObject;
            var catalogue = hud.catalogue = card.gameObject.AddComponent<Catalogue>();
            catalogue.paint = paint;

            catalogue.tab = Label(card, "Category", 17, TextAnchor.MiddleLeft, true);
            catalogue.tab.color = Dim;
            Place(catalogue.tab.rectTransform, Center, new Vector2(0f, 30f), new Vector2(80f, 26f));
            catalogue.tab.rectTransform.pivot = Left;
            Image under = Picture(catalogue.tab.transform, "Line", null, Bottom, new Vector2(0f, -3f), Vector2.zero, Hud.Accent);
            under.rectTransform.anchorMin = Vector2.zero;
            under.rectTransform.anchorMax = new Vector2(1f, 0f);
            under.rectTransform.sizeDelta = new Vector2(0f, 2f);

            catalogue.chip = Sliced(card, "Thing", "button", Center, new Vector2(0f, -20f), new Vector2(100f, 42f), new Color(0.45f, 0.85f, 1f, 0.38f));
            catalogue.chip.rectTransform.pivot = Left;
            Sliced(catalogue.chip.transform, "Swatch", "chip", Left, new Vector2(9.6f, 0f), new Vector2(22f, 22f), Color.white);
            Stretch(Label(catalogue.chip.transform, "Name", 20, TextAnchor.MiddleLeft).rectTransform);
            catalogue.tab.gameObject.SetActive(false);
            catalogue.chip.gameObject.SetActive(false);

            catalogue.previous = Keyed(card, "Previous", null, 16, 26f, Vector2.zero, 0f);
            Place(catalogue.previous, Left, Left, new Vector2(22f, 30f));
            catalogue.next = Keyed(card, "Next", null, 16, 26f, Vector2.zero, 0f);
            Place(catalogue.next, Right, Right, new Vector2(-22f, 30f));
            return card;
        }

        /// <summary>For the notes the crew of a station left behind.</summary>
        static void BuildLogPanel(Transform parent, Hud hud)
        {
            Image panel = Sliced(parent, "Log Panel", "panel", Center, new Vector2(0f, -280f), new Vector2(800f, 270f), Color.white);
            hud.logPanel = panel.gameObject;
            panel.gameObject.AddComponent<FadeIn>();
            Picture(panel.transform, "Edge", null, TopLeft, new Vector2(34f, -28f), new Vector2(5f, 24f), Hud.Accent);
            hud.logTitle = Label(panel.transform, "Title", 22, TextAnchor.MiddleLeft, true);
            hud.logTitle.color = Hud.Accent;
            Place(hud.logTitle.rectTransform, TopLeft, new Vector2(52f, -25f), new Vector2(700f, 30f));
            Picture(panel.transform, "Rule", null, TopLeft, new Vector2(34f, -66f), new Vector2(732f, 1f), new Color(0.45f, 0.85f, 1f, 0.35f));
            hud.logText = Label(panel.transform, "Text", 23, TextAnchor.UpperLeft);
            hud.logText.color = Hud.Bright;
            hud.logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(hud.logText.rectTransform, TopLeft, new Vector2(34f, -80f), new Vector2(732f, 176f));
            panel.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Pieces

        public static RectTransform Canvas(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            return (RectTransform)root.transform;
        }

        /// <summary>As large as its parent, and empty.</summary>
        public static RectTransform Area(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Stretch(rect);
            return rect;
        }

        /// <summary>In the middle at the bottom of the screen.</summary>
        static RectTransform Card(Transform parent, Vector2 size) => Sliced(parent, "Card", "panel", Bottom, new Vector2(0f, 30f), size, Color.white).rectTransform;

        /// <summary>A large number, and a line below it.</summary>
        static Text Speed(Transform card, out KeyText note)
        {
            Text speed = Label(card, "Speed", 54, TextAnchor.MiddleCenter, true);
            Place(speed.rectTransform, Center, new Vector2(0f, 16f), new Vector2(420f, 60f));
            note = Keyed(card, "Note", null, 19, 28f, Vector2.zero, 0.5f);
            Place(note, Bottom, Bottom, new Vector2(0f, 12f));
            return speed;
        }

        /// <summary>A straight gauge. The position is that of the middle of the bar, from the middle of the bottom of its parent.</summary>
        public static Gauge Bar(Transform parent, string name, Vector2 position, float width)
        {
            var gauge = MakeGauge(parent, name, "segments", Bottom, position, new Vector2(width, 14f), Image.FillMethod.Horizontal);
            Text caption = Label(gauge.transform, "Caption", 16, TextAnchor.LowerLeft);
            caption.text = name;
            caption.color = Dim;
            Place(caption.rectTransform, TopLeft, new Vector2(0f, 4f), new Vector2(width, 22f));
            caption.rectTransform.pivot = Vector2.zero;
            gauge.value = Label(gauge.transform, "Value", 20, TextAnchor.LowerRight, true);
            Place(gauge.value.rectTransform, Vector2.one, new Vector2(0f, 3f), new Vector2(width, 26f));
            gauge.value.rectTransform.pivot = new Vector2(1f, 0f);
            return gauge;
        }

        /// <summary>A curved gauge next to the dial in the middle of the screen.</summary>
        static Gauge Arc(Transform parent, string name, bool right)
        {
            float side = right ? 1f : -1f;
            var gauge = MakeGauge(parent, name, "arc", Center, new Vector2(135.5f * side, 0f), new Vector2(56f, 228f), Image.FillMethod.Vertical);
            foreach (Image image in gauge.GetComponentsInChildren<Image>()) image.rectTransform.localScale = new Vector3(-side, 1f, 1f);
            // Dark around the edges, to be seen in front of a bright planet
            var shadow = gauge.GetComponentInChildren<Image>().gameObject.AddComponent<Outline>();
            shadow.effectColor = new Color(0f, 0.03f, 0.06f, 0.45f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.useGraphicAlpha = false;
            TextAnchor alignment = right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            gauge.value = OverlayLabel(gauge.transform, "Value", 26, alignment, true);
            Text caption = OverlayLabel(gauge.transform, "Caption", 15, alignment);
            caption.text = name;
            caption.color = Dim;
            foreach (Text text in new[] { gauge.value, caption })
            {
                Place(text.rectTransform, Center, new Vector2(42f * side, text == caption ? -16f : 8f), new Vector2(200f, 30f));
                text.rectTransform.pivot = right ? Left : Right;
            }
            return gauge;
        }

        static Gauge MakeGauge(Transform parent, string name, string sprite, Vector2 anchor, Vector2 position, Vector2 size, Image.FillMethod method)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform;
            Place(rect, anchor, position, size);
            rect.pivot = Center;
            Picture(rect, "Track", sprite, Center, Vector2.zero, size, Track);
            var gauge = root.AddComponent<Gauge>();
            gauge.trail = Picture(rect, "Trail", sprite, Center, Vector2.zero, size, Trail);
            gauge.fill = Picture(rect, "Fill", sprite, Center, Vector2.zero, size, Line);
            foreach (Image image in new[] { gauge.trail, gauge.fill })
            {
                image.type = Image.Type.Filled;
                image.fillMethod = method;
                image.fillOrigin = 0; // left or bottom
            }
            return gauge;
        }

        /// <summary>Text with keys in it.</summary>
        /// <param name="background">A sprite, or null.</param>
        /// <param name="align">0 for left, 1 for right.</param>
        public static KeyText Keyed(Transform parent, string name, string background, int size, float lineHeight, Vector2 padding, float align)
        {
            GameObject root = background != null
                ? Sliced(parent, name, background, Center, Vector2.zero, Vector2.zero, Color.white).gameObject
                : new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var text = root.AddComponent<KeyText>();
            text.lineHeight = lineHeight;
            text.padding = padding;
            text.align = align;
            text.titleColor = Hud.Accent;

            text.word = background != null ? Label(root.transform, "Word", size, TextAnchor.MiddleLeft) : OverlayLabel(root.transform, "Word", size, TextAnchor.MiddleLeft);
            text.word.color = Hud.Bright;
            text.titleFont = AssetLibrary.Load<Font>(BoldFont);
            text.key = Sliced(root.transform, "Key", "key", TopLeft, Vector2.zero, Vector2.one * Mathf.Round(lineHeight * 0.84f), new Color(0.78f, 0.93f, 1f));
            Text letter = Label(text.key.transform, "Letter", Mathf.RoundToInt(size * 0.82f), TextAnchor.MiddleCenter, true);
            letter.color = new Color(0.78f, 0.93f, 1f);
            Stretch(letter.rectTransform);
            letter.rectTransform.offsetMin = new Vector2(0f, 3f); // on the top of the key
            foreach (RectTransform template in new[] { text.word.rectTransform, text.key.rectTransform })
            {
                Place(template, TopLeft, Vector2.zero, template.sizeDelta);
                template.pivot = Left;
                template.gameObject.SetActive(false);
            }
            return text;
        }

        public static Image Picture(Transform parent, string name, string sprite, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            if (sprite != null) image.sprite = AssetLibrary.Load<Sprite>($"Textures/UI/{sprite}.png");
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, anchor, position, size);
            return image;
        }

        /// <summary>A picture that keeps its corners at any size.</summary>
        public static Image Sliced(Transform parent, string name, string sprite, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            Image image = Picture(parent, name, sprite, anchor, position, size, color);
            image.type = Image.Type.Sliced;
            return image;
        }

        const string NormalFont = "Fonts/Oxanium-Medium.ttf", BoldFont = "Fonts/Oxanium-Bold.ttf";

        public static Text Label(Transform parent, string name, int size, TextAnchor alignment, bool bold = false)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = AssetLibrary.Load<Font>(bold ? BoldFont : NormalFont);
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Line;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>A label that stays readable over bright backgrounds.</summary>
        static Text OverlayLabel(Transform parent, string name, int size, TextAnchor alignment, bool bold = false)
        {
            Text text = Label(parent, name, size, alignment, bold);
            var shadow = text.gameObject.AddComponent<Outline>();
            shadow.effectColor = new Color(0f, 0.03f, 0.06f, 0.9f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        static void Place(Component component, Vector2 pivot, Vector2 anchor, Vector2 position)
        {
            var rect = (RectTransform)component.transform;
            Place(rect, anchor, position, rect.sizeDelta);
            rect.pivot = pivot;
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
