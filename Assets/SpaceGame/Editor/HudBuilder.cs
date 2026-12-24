using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>Builds the screen overlay.</summary>
    public static class HudBuilder
    {
        static readonly Color Line = new Color(0.45f, 0.85f, 1f, 0.9f);
        static readonly Color Shade = new Color(0.02f, 0.05f, 0.08f, 0.55f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Bottom = new Vector2(0.5f, 0f), Top = new Vector2(0.5f, 1f);

        public static Hud Build()
        {
            var root = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            Transform canvas = root.transform;
            var hud = root.AddComponent<Hud>();
            BuildSuitPanel(canvas, hud);

            hud.crosshair = Picture(canvas, "Crosshair", "dot", Center, Vector2.zero, new Vector2(8f, 8f), Line).gameObject;
            hud.prompt = OverlayLabel(canvas, "Prompt", 28, TextAnchor.MiddleCenter);
            Place(hud.prompt.rectTransform, Center, new Vector2(0f, -115f), new Vector2(800f, 50f));

            hud.message = OverlayLabel(canvas, "Message", 32, TextAnchor.MiddleCenter);
            Place(hud.message.rectTransform, Top, new Vector2(0f, -130f), new Vector2(1200f, 60f));

            hud.beaconCount = OverlayLabel(canvas, "Beacon Count", 24, TextAnchor.UpperRight);
            Place(hud.beaconCount.rectTransform, Vector2.one, new Vector2(-40f, -36f), new Vector2(700f, 70f));

            hud.help = OverlayLabel(canvas, "Help", 20, TextAnchor.LowerLeft);
            hud.help.color = new Color(0.8f, 0.9f, 1f, 0.75f);
            Place(hud.help.rectTransform, Vector2.zero, new Vector2(40f, 36f), new Vector2(460f, 400f));

            BuildFlightPanel(canvas, hud);
            BuildDronePanel(canvas, hud);
            hud.marker = BuildMarker(canvas, "Target Marker", new Color(1f, 0.65f, 0.25f));
            hud.homeMarker = BuildMarker(canvas, "Home Marker", Line);
            BuildCatalogue(canvas, hud);
            BuildLogPanel(canvas, hud);
            hud.interference = Picture(canvas, "Interference", "static", Center, Vector2.zero, new Vector2(5000f, 2400f), Color.white);
            hud.interference.gameObject.SetActive(false);
            hud.blackout = Picture(canvas, "Blackout", null, Center, Vector2.zero, Vector2.zero, Color.clear);
            Stretch(hud.blackout.rectTransform);
            hud.message.transform.SetAsLastSibling();
            BuildPausePanel(canvas, hud);
            return hud;
        }

        /// <summary>Helmet visor and suit gauges. Built first, so everything else is drawn over the visor.</summary>
        static void BuildSuitPanel(Transform canvas, Hud hud)
        {
            Image visor = Picture(canvas, "Suit Panel", "visor", Center, Vector2.zero, Vector2.zero, Color.white);
            Stretch(visor.rectTransform);
            hud.suitPanel = visor.gameObject;

            hud.tetherLabel = OverlayLabel(visor.transform, "Tether", 26, TextAnchor.LowerCenter);
            Place(hud.tetherLabel.rectTransform, Bottom, new Vector2(0f, 84f), new Vector2(700f, 40f));
            hud.oxygenFill = Bar(visor.transform, "OXYGEN", new Vector2(-170f, 48f), out hud.oxygenLabel);
            hud.fuelFill = Bar(visor.transform, "RCS FUEL", new Vector2(170f, 48f), out hud.fuelLabel);
        }

        static void BuildFlightPanel(Transform canvas, Hud hud)
        {
            var panel = new GameObject("Flight Panel", typeof(RectTransform));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(canvas, false);
            Stretch(rect);
            hud.flightPanel = panel;

            Image ring = Picture(rect, "Stick Area", "ring", Center, Vector2.zero, new Vector2(220f, 220f), new Color(0.45f, 0.85f, 1f, 0.35f));
            hud.stickArea = ring.rectTransform;
            hud.stickDot = Picture(ring.transform, "Stick", "dot", Center, Vector2.zero, new Vector2(14f, 14f), Line).rectTransform;

            hud.speed = OverlayLabel(rect, "Speed", 38, TextAnchor.LowerCenter);
            Place(hud.speed.rectTransform, Bottom, new Vector2(0f, 92f), new Vector2(700f, 100f));
            hud.throttleFill = Bar(rect, "THROTTLE", new Vector2(-170f, 48f), out _);
            hud.hullFill = Bar(rect, "HULL", new Vector2(170f, 48f), out _);
        }

        /// <summary>The picture of the drone's camera.</summary>
        static void BuildDronePanel(Transform canvas, Hud hud)
        {
            Image feed = Picture(canvas, "Drone Panel", "feed", Center, Vector2.zero, Vector2.zero, Color.white);
            Stretch(feed.rectTransform);
            hud.dronePanel = feed.gameObject;

            Text title = OverlayLabel(feed.transform, "Title", 24, TextAnchor.UpperLeft);
            title.text = "DRONE";
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -36f), new Vector2(400f, 40f));
            hud.droneSpeed = OverlayLabel(feed.transform, "Speed", 32, TextAnchor.LowerCenter);
            Place(hud.droneSpeed.rectTransform, Bottom, new Vector2(0f, 92f), new Vector2(700f, 90f));
            hud.batteryFill = Bar(feed.transform, "BATTERY", new Vector2(-170f, 48f), out hud.batteryLabel);
            hud.signalFill = Bar(feed.transform, "SIGNAL", new Vector2(170f, 48f), out _);
        }

        static HudMarker BuildMarker(Transform canvas, string name, Color color)
        {
            Image bracket = Picture(canvas, name, "bracket", Center, Vector2.zero, new Vector2(56f, 56f), color);
            var marker = bracket.gameObject.AddComponent<HudMarker>();
            marker.arrow = Picture(bracket.transform, "Arrow", "arrow", Center, Vector2.zero, new Vector2(30f, 30f), color).rectTransform;
            marker.label = OverlayLabel(bracket.transform, "Label", 20, TextAnchor.UpperCenter);
            marker.label.color = Color.Lerp(color, Color.white, 0.35f);
            Place(marker.label.rectTransform, Bottom, new Vector2(0f, -4f), new Vector2(300f, 60f));
            marker.label.rectTransform.pivot = new Vector2(0.5f, 1f);
            return marker;
        }

        static void BuildCatalogue(Transform canvas, Hud hud)
        {
            Image shade = Picture(canvas, "Build Panel", null, Bottom, new Vector2(0f, 36f), new Vector2(1180f, 100f), Shade);
            hud.buildPanel = shade.gameObject;
            hud.catalogue = OverlayLabel(shade.transform, "Catalogue", 24, TextAnchor.MiddleCenter);
            hud.catalogue.lineSpacing = 1.25f;
            Stretch(hud.catalogue.rectTransform);
        }

        /// <summary>For the notes the crew of a station left behind.</summary>
        static void BuildLogPanel(Transform canvas, Hud hud)
        {
            Image shade = Picture(canvas, "Log Panel", null, Center, new Vector2(0f, -290f), new Vector2(760f, 250f), new Color(0f, 0.03f, 0.05f, 0.86f));
            hud.logPanel = shade.gameObject;
            Picture(shade.transform, "Edge", null, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 250f), Line);
            hud.logTitle = OverlayLabel(shade.transform, "Title", 22, TextAnchor.UpperLeft);
            Place(hud.logTitle.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(700f, 30f));
            hud.logText = OverlayLabel(shade.transform, "Text", 24, TextAnchor.UpperLeft);
            hud.logText.color = new Color(0.9f, 0.96f, 1f);
            hud.logText.lineSpacing = 1.15f;
            hud.logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(hud.logText.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -60f), new Vector2(700f, 180f));
            shade.gameObject.SetActive(false);
        }

        static void BuildPausePanel(Transform canvas, Hud hud)
        {
            Image shade = Picture(canvas, "Pause Panel", null, Center, Vector2.zero, Vector2.zero, new Color(0f, 0.02f, 0.04f, 0.7f));
            Stretch(shade.rectTransform);
            Text text = OverlayLabel(shade.transform, "Text", 44, TextAnchor.MiddleCenter);
            text.text = "PAUSED\n<size=24>Esc to resume</size>";
            Stretch(text.rectTransform);
            hud.pausePanel = shade.gameObject;
        }

        static Image Bar(Transform parent, string name, Vector2 position, out Text label)
        {
            var size = new Vector2(300f, 12f);
            Image back = Picture(parent, name, null, Bottom, position, size, Shade);
            Image fill = Picture(back.transform, "Fill", "bar", Center, Vector2.zero, size, Line);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            label = OverlayLabel(back.transform, "Label", 16, TextAnchor.UpperCenter);
            label.text = name;
            Place(label.rectTransform, Bottom, new Vector2(0f, -4f), new Vector2(300f, 24f));
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            return fill;
        }

        static Image Picture(Transform parent, string name, string sprite, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            if (sprite != null) image.sprite = AssetLibrary.Load<Sprite>($"Textures/UI/{sprite}.png");
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, anchor, position, size);
            return image;
        }

        public static Text Label(Transform parent, string name, int size, TextAnchor alignment)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Line;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>A label that stays readable over bright backgrounds.</summary>
        static Text OverlayLabel(Transform parent, string name, int size, TextAnchor alignment)
        {
            Text text = Label(parent, name, size, alignment);
            var shadow = text.gameObject.AddComponent<Outline>();
            shadow.effectColor = new Color(0f, 0.03f, 0.06f, 0.75f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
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
