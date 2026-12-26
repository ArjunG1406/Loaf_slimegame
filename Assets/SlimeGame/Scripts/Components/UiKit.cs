using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlimeMechanics
{
    /// <summary>Builds uGUI widgets from the Kenney UI pack. Call while building screens only.</summary>
    public sealed class UiKit
    {
        public static readonly Color Ink = new Color(0.16f, 0.17f, 0.24f);

        private readonly Font _font;
        private readonly Sprite _panel, _blue, _green, _red, _grey, _yellow, _sliderBack, _sliderFill, _handle;

        public UiKit()
        {
            _font = Resources.Load<Font>("Fonts/kenvector_future");
            _panel = Slice("panel", 20f);
            _blue = Slice("button_blue", 18f);
            _green = Slice("button_green", 18f);
            _red = Slice("button_red", 18f);
            _grey = Slice("button_grey", 18f);
            _yellow = Slice("button_yellow", 18f);
            _sliderBack = Slice("slider_back", 7f);
            _sliderFill = Slice("slider_fill", 7f);
            _handle = Slice("slider_handle", 0f);
        }

        public Sprite Green => _green;
        public Sprite Red => _red;
        public Sprite Grey => _grey;
        public Sprite Yellow => _yellow;

        private static Sprite Slice(string name, float border)
        {
            Texture2D texture = Resources.Load<Texture2D>("UI/" + name);
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), Art.Center, 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        public Image Picture(Transform parent, Sprite sprite, Vector2 position, Vector2 size)
        {
            Image image = Rect("Image", parent, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        public RectTransform Panel(Transform parent, Vector2 position, Vector2 size)
        {
            Image image = Rect("Panel", parent, position, size).gameObject.AddComponent<Image>();
            image.sprite = _panel;
            image.type = Image.Type.Sliced;
            return image.rectTransform;
        }

        public Text Label(Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Text text = Rect("Text", parent, position, size).gameObject.AddComponent<Text>();
            text.font = _font;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public Button Button(Transform parent, string value, Vector2 position, Vector2 size, Action onClick,
            Sprite look = null)
        {
            RectTransform rect = Rect(value, parent, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = look != null ? look : _blue;
            image.type = Image.Type.Sliced;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.86f, 0.86f, 0.86f);
            colors.selectedColor = new Color(1f, 0.93f, 0.55f);
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.7f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick());

            Label(rect, value, new Vector2(0f, 3f), size, Mathf.RoundToInt(size.y * 0.36f), Color.white);
            return button;
        }

        public Slider Slider(Transform parent, Vector2 position, float width, float value, Action<float> onChange)
        {
            RectTransform root = Rect("Slider", parent, position, new Vector2(width, 32f));

            Image back = Rect("Back", root, Vector2.zero, new Vector2(width, 16f)).gameObject.AddComponent<Image>();
            back.sprite = _sliderBack;
            back.type = Image.Type.Sliced;

            RectTransform fillArea = Rect("FillArea", root, Vector2.zero, new Vector2(width, 16f));
            Image fill = Stretch("Fill", fillArea).gameObject.AddComponent<Image>();
            fill.sprite = _sliderFill;
            fill.type = Image.Type.Sliced;

            RectTransform handleArea = Rect("HandleArea", root, Vector2.zero, new Vector2(width - 24f, 32f));
            Image handle = Rect("Handle", handleArea, Vector2.zero, new Vector2(24f, 0f)).gameObject.AddComponent<Image>();
            handle.sprite = _handle;

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }
    }
}
