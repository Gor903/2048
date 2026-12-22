using System;
using UnityEngine;
using UnityEngine.UI;

namespace Tilevault.Game.UI
{
    // Layout lives in code, so changes are reviewable as a diff and the UI rebuilds headlessly for screenshots.
    public static class UIFactory
    {
        static Font cachedFont;

        // Legacy uGUI text over TextMeshPro, whose font assets would be editor-generated binaries.
        public static Font Font
        {
            get
            {
                if (cachedFont == null)
                {
                    cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (cachedFont == null)
                        cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return cachedFont;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Panel(Transform parent, Color colour, int cornerRadius = 0, string name = "Panel")
        {
            RectTransform rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = colour;

            if (cornerRadius > 0)
            {
                image.sprite = SpriteFactory.RoundedRect(cornerRadius);
                image.type = Image.Type.Sliced;
            }
            else
            {
                image.sprite = SpriteFactory.White;
            }

            return image;
        }

        public static Text Label(Transform parent, string text, int fontSize, Color colour,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold,
            string name = "Label")
        {
            RectTransform rt = Rect(name, parent);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = colour;
            label.alignment = anchor;
            label.fontStyle = style;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        public static UiButton Button(Transform parent, string text, Color fill, Color textColour,
            Action onClick, int fontSize = 34, int cornerRadius = 12, string name = null)
        {
            Image background = Panel(parent, fill, cornerRadius, name ?? $"Button_{text}");
            background.raycastTarget = true;

            Text label = Label(background.transform, text, fontSize, textColour);
            Fill(label.rectTransform, 12, 12, 4, 4);

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            if (onClick != null) button.onClick.AddListener(() => onClick());

            var colours = button.colors;
            colours.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
            colours.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colours.fadeDuration = 0.06f;
            button.colors = colours;

            return new UiButton(button, background, label);
        }

        public static VerticalLayoutGroup Column(Transform parent, float spacing, RectOffset padding = null,
            string name = "Column")
        {
            RectTransform rt = Rect(name, parent);
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            return layout;
        }

        public static HorizontalLayoutGroup Row(Transform parent, float spacing, RectOffset padding = null,
            string name = "Row")
        {
            RectTransform rt = Rect(name, parent);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            return layout;
        }

        public const float DimAlpha = 0.35f;

        public static Color Dimmed(Color colour)
        {
            colour.a = DimAlpha;
            return colour;
        }

        public static Text TopLabel(Transform parent, string text, int fontSize, Color colour, float top, float height,
            string name = "Heading")
        {
            Text label = Label(parent, text, fontSize, colour, TextAnchor.MiddleCenter, FontStyle.Bold, name);
            label.rectTransform.anchorMin = new Vector2(0, 1);
            label.rectTransform.anchorMax = new Vector2(1, 1);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0, -top);
            label.rectTransform.sizeDelta = new Vector2(0, height);
            return label;
        }

        // 150 units is over 44 pt on the narrowest iPhone, Apple's smallest comfortable tap target.
        public const float BackTapSize = 150;
        const float BackIconSize = 56, BackLeft = 10;

        // centreY is how far below the parent's top the arrow sits, so it lines up with the row it shares.
        public static Image BackArrow(Transform parent, Color colour, float centreY, Action onClick)
        {
            Image area = Panel(parent, Color.clear, 0, "Back");
            RectTransform rect = area.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = new Vector2(BackLeft, -centreY);
            rect.sizeDelta = new Vector2(BackTapSize, BackTapSize);

            RectTransform iconRect = Rect("Icon", rect);
            iconRect.sizeDelta = new Vector2(BackIconSize, BackIconSize);
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = SpriteFactory.BackArrow;
            icon.color = colour;
            icon.raycastTarget = false;

            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            button.onClick.AddListener(() => onClick());
            return icon;
        }

        public static LayoutElement SizedAs(GameObject go, float height = -1, float width = -1, float flexibleWidth = -1)
        {
            // Not ??: Unity's overloaded null means a missing component is not C# null in the editor.
            if (!go.TryGetComponent(out LayoutElement element)) element = go.AddComponent<LayoutElement>();
            if (height >= 0) element.preferredHeight = height;
            if (width >= 0) element.preferredWidth = width;
            if (flexibleWidth >= 0) element.flexibleWidth = flexibleWidth;
            return element;
        }
    }

    public sealed class UiButton
    {
        public readonly Button Button;
        public readonly Image Background;
        public readonly Text Label;

        public UiButton(Button button, Image background, Text label)
        {
            Button = button;
            Background = background;
            Label = label;
        }

        public GameObject GameObject => Button.gameObject;
        public RectTransform RectTransform => (RectTransform)Button.transform;

        public string Text
        {
            get => Label.text;
            set => Label.text = value;
        }

        public void Tint(Color fill, Color text)
        {
            Background.color = fill;
            Label.color = text;
        }
    }
}
