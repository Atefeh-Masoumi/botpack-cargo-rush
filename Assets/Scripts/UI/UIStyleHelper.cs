using BotPack.Visuals;
using UnityEngine;
using UnityEngine.UI;

namespace BotPack.UI
{
    public static class UIStyleHelper
    {
        private static Font _cachedFont;

        /// <summary>
        /// Safely resolves Unity's built-in font across BOTH Unity 2022.3 LTS+ (LegacyRuntime.ttf)
        /// and older Unity releases (Arial.ttf).
        /// </summary>
        public static Font GetFont()
        {
            if (_cachedFont != null) return _cachedFont;
            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
                _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return _cachedFont;
        }

        public static Image CreateRoundedPanel(Transform parent, string name, Color color, bool glossy3D = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = glossy3D ? IsometricSpriteFactory.GetRoundedCard3D() : IsometricSpriteFactory.GetRoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        public static Text CreateLabel(Transform parent, string name, string text, int size, Color color,
                                       TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = GetFont();
            txt.text = text;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.fontStyle = style;
            txt.raycastTarget = false;
            return txt;
        }

        public static Button CreateGlossyButton(Transform parent, string name, string label, Color bg, Color textColor,
                                                int fontSize = 26, bool addShadow = true)
        {
            var img = CreateRoundedPanel(parent, name, bg, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var cols = btn.colors;
            cols.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cols.highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f);
            btn.colors = cols;

            if (addShadow)
            {
                var sh = img.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.08f, 0.12f, 0.2f, 0.2f);
                sh.effectDistance = new Vector2(0f, -5f);
            }

            var txt = CreateLabel(img.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(txt.rectTransform, 10, 10, 4, 4);
            return btn;
        }

        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
