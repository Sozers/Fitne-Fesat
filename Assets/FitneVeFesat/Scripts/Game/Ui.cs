using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FitneFesat.Game
{
    // Arayüzü koddan kurmak için küçük yardımcılar (uGUI). Ölçüler 1080 × 1920 dikey ekrana göredir.
    public static class Ui
    {
        // Palet: koyu lacivert zemin, parşömen panolar, Osmanlı altını; taraflar için zeytin yeşili, Osmanlı kızılı, mürdüm.
        public static readonly Color Gece = new Color32(0x0B, 0x10, 0x21, 0xFF);
        public static readonly Color Lacivert = new Color32(0x1B, 0x2A, 0x5C, 0xFF);
        public static readonly Color Krem = new Color32(0xF4, 0xEB, 0xD0, 0xFF);
        public static readonly Color Parsomen = new Color32(0xE9, 0xD9, 0xAE, 0xFF);
        public static readonly Color Altin = new Color32(0xD4, 0xAF, 0x37, 0xFF);
        public static readonly Color KasabaRengi = new Color32(0x4A, 0x5D, 0x23, 0xFF);
        public static readonly Color KumpasRengi = new Color32(0x80, 0x00, 0x00, 0xFF);
        public static readonly Color TarafsizRengi = new Color32(0x4A, 0x14, 0x8C, 0xFF);
        public static readonly Color Kirmizi = new Color32(0x9E, 0x2B, 0x25, 0xFF);
        public static readonly Color Yesil = new Color32(0x3F, 0x6B, 0x3A, 0xFF);
        public static readonly Color Gri = new Color32(0x77, 0x77, 0x77, 0xFF);
        public static readonly Color Murekkep = new Color32(0x2A, 0x1E, 0x12, 0xFF);
        public static readonly Color Beyaz = Color.white;
        public static readonly Color Golge = new Color(0f, 0f, 0f, 0.6f);

        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        static Font BodyFont => Art != null ? Art.bodyFont : null;
        // Alegreya'nın küçük harfleri aynı puntoda daha küçük durur; okunurluk için biraz büyütülür.
        const float BodyScale = 1.08f;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Fill(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Image Panel(Transform parent, Color color, string name = "Panel")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect("Yazi", parent);
            var t = rt.gameObject.AddComponent<Text>();
            bool heading = style == FontStyle.Bold && size >= 40 && Art != null && Art.headingFont != null;
            t.font = heading ? Art.headingFont : (BodyFont != null ? BodyFont : Font);
            t.text = text;
            t.fontSize = heading || BodyFont == null ? size : Mathf.RoundToInt(size * BodyScale);
            t.color = color;
            t.alignment = align;
            t.fontStyle = heading ? FontStyle.Normal : style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public enum Look { Normal, Selected, Primary, Confirm, Danger, Muted }

        public static ArtLibrary Art;
        public static Sprite ButtonSprite => Art != null ? Art.buttonWide : null;
        public static Sprite PanelSprite => Art != null ? Art.panelVertical : null;
        public static Sprite ProgressSprite => Art != null ? Art.progressFrame : null;
        public static Sprite BannerSprite => Art != null ? Art.titleBanner : null;

        public static void Fit(Text label, int minimum, int maximum)
        {
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minimum;
            label.resizeTextMaxSize = maximum;
        }

        public static Image Decoration(Transform parent, Sprite sprite, float left, float bottom, float right, float top)
        {
            var image = Panel(parent, Color.white, sprite != null ? sprite.name : "Resim");
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            Region(image.rectTransform, left, bottom, right, top);
            return image;
        }

        public static void Region(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = new Vector2(left, bottom);
            rt.anchorMax = new Vector2(right, top);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Color Flat(Look look)
        {
            switch (look)
            {
                case Look.Selected: return Altin;
                case Look.Primary: return Altin;
                case Look.Confirm: return Yesil;
                case Look.Danger: return Kirmizi;
                case Look.Muted: return Gri;
                default: return Krem;
            }
        }

        // Parşömen çerçeveli sprite: kenar dilimleri korunarak istenen yüksekliğe ölçeklenir.
        public static void Skin(Image img, Sprite sprite, float height)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = sprite.rect.height / Mathf.Max(1f, height);
        }

        public static Button Button(Transform parent, string label, UnityAction onClick, Look look = Look.Normal,
            int size = 46, float height = 130, bool interactable = true, Sprite icon = null)
        {
            bool dark = look == Look.Confirm || look == Look.Danger;
            var img = Panel(parent, Color.white, "Dugme");
            if (ButtonSprite != null)
            {
                Sprite skin = look == Look.Confirm ? Art.buttonConfirm :
                    look == Look.Danger ? Art.buttonDanger : ButtonSprite;
                Skin(img, skin, height);
                if (look == Look.Selected) img.color = new Color(1f, .72f, .32f);
                if (look == Look.Muted) img.color = new Color(.85f, .84f, .78f);
            }
            else img.color = Flat(look);

            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            img.gameObject.AddComponent<PressScale>();
            if (!dark && interactable && Art != null && Art.buttonPressed != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { pressedSprite = Art.buttonPressed };
            }
            var colors = button.colors;
            colors.disabledColor = new Color(0.74f, 0.74f, 0.74f, 0.86f);
            button.colors = colors;
            button.interactable = interactable;
            if (onClick != null) button.onClick.AddListener(onClick);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.minWidth = le.preferredWidth = 0;
            le.flexibleWidth = 1;

            var text = Label(img.transform, label, size, dark ? Color.white : Murekkep,
                TextAnchor.MiddleCenter, look == Look.Normal || look == Look.Muted ? FontStyle.Normal : FontStyle.Bold);
            text.supportRichText = false;
            Fit(text, 20, size);
            float inset = height * 0.58f;
            if (icon != null)
            {
                var glyph = Decoration(img.transform, icon, 0, 0.5f, 0, 0.5f).rectTransform;
                glyph.name = "Simge";
                glyph.sizeDelta = new Vector2(height * 0.88f, height * 0.88f);
                glyph.anchoredPosition = new Vector2(height * 1.02f, 0);
            }
            Fill(text.rectTransform, icon == null ? inset : height * 1.42f, 10, inset, 10);
            return button;
        }

        public static Text ButtonText(Button b)
        {
            return b.GetComponentInChildren<Text>();
        }

        public static RectTransform Column(Transform parent, float spacing = 20, int padding = 0, string name = "Sutun")
        {
            var rt = Rect(name, parent);
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Row(Transform parent, float spacing = 20, float height = 130)
        {
            var rt = Rect("Satir", parent);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return rt;
        }

        public static RectTransform Grid(Transform parent, int columns, float cellHeight, float spacing = 16)
        {
            var rt = Rect("Izgara", parent);
            var grid = rt.gameObject.AddComponent<GridLayoutGroup>();
            float width = (1080 - 2 * 48 - (columns - 1) * spacing) / columns;
            grid.cellSize = new Vector2(width, cellHeight);
            grid.spacing = new Vector2(spacing, spacing);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            var fitter = rt.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        // Kaydırılabilir alan; içerik sütun olarak döner.
        public static ScrollRect Scroll(Transform parent, out RectTransform content, float spacing = 20, int padding = 48)
        {
            var root = Rect("Kaydirma", parent);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60f;

            var viewport = Rect("Pencere", root);
            Fill(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);

            content = Column(viewport, spacing, padding, "Icerik");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        public static InputField Input(Transform parent, string placeholder, string value, int size = 48, float height = 130)
        {
            var bg = Panel(parent, Krem, "Giris");
            if (ButtonSprite != null) { Skin(bg, ButtonSprite, height); bg.color = Color.white; }
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            var text = Label(bg.transform, "", size, Murekkep);
            text.supportRichText = false;
            text.raycastTarget = false;
            Fill(text.rectTransform, height * 0.72f, 10, height * 0.72f, 10);

            var ph = Label(bg.transform, placeholder, size, new Color(0.35f, 0.3f, 0.25f, 0.6f), TextAnchor.MiddleLeft, FontStyle.Italic);
            Fill(ph.rectTransform, height * 0.72f, 10, height * 0.72f, 10);

            var input = bg.gameObject.AddComponent<InputField>();
            input.textComponent = text;
            input.placeholder = ph;
            input.text = value ?? "";
            input.lineType = InputField.LineType.SingleLine;
            return input;
        }

        public static Image Picture(Transform parent, Sprite sprite, float height)
        {
            var img = Panel(parent, Color.white, "Resim");
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (sprite == null) img.color = new Color(1, 1, 1, 0.1f);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return img;
        }

        public static void Space(Transform parent, float height)
        {
            var rt = Rect("Bosluk", parent);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        public static Color FactionColor(FitneFesat.Core.Faction faction)
        {
            switch (faction)
            {
                case FitneFesat.Core.Faction.Kumpas: return KumpasRengi;
                case FitneFesat.Core.Faction.Tarafsiz: return TarafsizRengi;
                default: return KasabaRengi;
            }
        }

        public static string Hex(Color c)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(c);
        }
    }

    // Düğmeye basılınca hafifçe küçülür, bırakınca yerine döner.
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Pressed = 0.94f;
        const float Speed = 18f;
        float target = 1f;
        Selectable selectable;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (selectable == null || selectable.IsInteractable()) target = Pressed;
        }

        public void OnPointerUp(PointerEventData e) { target = 1f; }
        public void OnPointerExit(PointerEventData e) { target = 1f; }

        void Update()
        {
            float s = transform.localScale.x;
            if (s == target) return;
            s = Mathf.Lerp(s, target, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime));
            if (Mathf.Abs(s - target) < 0.002f) s = target;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    // Ölen oyuncunun portresi: sepyaya döner, kızıl örtü ve çapraz hançerler belirir.
    // animate false ise son hâli hemen gösterilir (önceden ölmüş oyuncular).
    public class DeathMark : MonoBehaviour
    {
        public static readonly Color Sepia = new Color(0.6f, 0.5f, 0.4f, 1f);
        public static readonly Color ShadeColor = new Color(0.35f, 0.06f, 0.04f, 0.38f);
        public const float Duration = 1.1f;

        Image portrait;
        Image shade;
        RectTransform blades;
        Graphic[] bladeImages;
        float t;

        public void Setup(Image portrait, Image shade, RectTransform blades, bool animate)
        {
            this.portrait = portrait;
            this.shade = shade;
            this.blades = blades;
            bladeImages = blades.GetComponentsInChildren<Graphic>();
            t = animate ? 0f : Duration;
            Apply();
        }

        void Update()
        {
            if (t >= Duration) return;
            t = Mathf.Min(Duration, t + Time.unscaledDeltaTime);
            Apply();
        }

        void Apply()
        {
            // İlk yarıda portre sepyaya döner, ikinci yarıda hançerler yukarıdan iner.
            float a = Mathf.Clamp01(t / (Duration * 0.5f));
            float b = Mathf.Clamp01((t - Duration * 0.35f) / (Duration * 0.65f));
            float ease = 1f - (1f - b) * (1f - b);
            portrait.color = Color.Lerp(Color.white, Sepia, a);
            var sc = ShadeColor;
            shade.color = new Color(sc.r, sc.g, sc.b, sc.a * a);
            float scale = Mathf.Lerp(1.8f, 1f, ease);
            blades.localScale = new Vector3(scale, scale, 1f);
            foreach (var g in bladeImages)
            {
                var c = g.color;
                g.color = new Color(c.r, c.g, c.b, ease);
            }
        }
    }
}
