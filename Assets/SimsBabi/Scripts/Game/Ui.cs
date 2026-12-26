using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Briques de l'interface. Les coordonnées partent du coin haut gauche du parent.</summary>
    public static class Ui
    {
        public const float Height = 900f;

        public static readonly Color Panel = new Color(0.07f, 0.16f, 0.24f, 0.94f);
        public static readonly Color Card = new Color(0.13f, 0.25f, 0.35f);
        public static readonly Color Accent = new Color(0.96f, 0.5f, 0.1f);
        public static readonly Color Green = new Color(0.16f, 0.66f, 0.42f);
        public static readonly Color Red = new Color(0.88f, 0.27f, 0.24f);
        public static readonly Color Muted = new Color(0.68f, 0.79f, 0.86f);
        public static readonly Color Disabled = new Color(0.25f, 0.33f, 0.4f);

        static readonly NumberFormatInfo Numbers = new NumberFormatInfo { NumberGroupSeparator = " ", NumberDecimalDigits = 0 };
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static Font font;

        public static string Money(int amount) => amount.ToString("N0", Numbers) + " F";

        /// <summary>Canevas en paysage : la hauteur vaut toujours 900 unités, la largeur suit l'écran.</summary>
        public static RectTransform CreateRoot(GameObject host)
        {
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, Height);
            scaler.matchWidthOrHeight = 1f;
            host.AddComponent<GraphicRaycaster>();

            // Marge pour l'encoche et les coins arrondis.
            RectTransform root = Rect(host.transform, "Zone sûre");
            Rect safe = Screen.safeArea;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            root.offsetMin = root.offsetMax = Vector2.zero;
            return root;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }

        public static RectTransform Fill(Transform parent, string name)
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <param name="anchor">Coin de l'écran auquel le panneau s'accroche : (0,0) bas gauche, (1,1) haut droit.</param>
        public static RectTransform Anchored(Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, Color color, string name = "Panneau")
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            if (color.a > 0f) Paint(rect, "_cadre", color);
            return rect;
        }

        public static Image Box(Transform parent, Rect area, Color color, string sprite = "_cadre")
        {
            RectTransform rect = Place(Rect(parent, "Boîte"), area);
            Image image = Paint(rect, sprite, color);
            image.raycastTarget = false;
            return image;
        }

        static Image Paint(RectTransform rect, string sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = Sprite(sprite);
            if (sprite == "_cadre")
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2f;
            }
            return image;
        }

        public static Image Icon(Transform parent, Rect area, string name, Color? color = null) =>
            Box(parent, area, color ?? Color.white, name);

        public static Text Label(Transform parent, Rect area, string content, int size, Color? color = null,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            if (font == null) font = Resources.Load<Font>("Police/Baloo2");
            var text = Place(Rect(parent, "Texte"), area).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.text = content;
            text.color = color ?? Color.white;
            text.alignment = alignment;
            text.lineSpacing = 0.8f;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Bouton arrondi. onClick nul = désactivé.</summary>
        public static Image Button(Transform parent, Rect area, string label, Color color, Action onClick, int size = 26, string icon = null)
        {
            Image image = Box(parent, area, color);
            MakeClickable(image, onClick);
            float left = 0f;
            if (icon != null)
            {
                float side = Mathf.Min(area.height - 20f, 44f);
                bool alone = string.IsNullOrEmpty(label);
                Icon(image.transform, new Rect(alone ? (area.width - side) / 2f : 18f, (area.height - side) / 2f, side, side), icon);
                left = side + 14f;
            }
            if (!string.IsNullOrEmpty(label))
                Label(image.transform, new Rect(left, 0f, area.width - left, area.height), label, size, null, TextAnchor.MiddleCenter);
            return image;
        }

        public static void MakeClickable(Image image, Action onClick)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.interactable = onClick != null;
            if (onClick != null) button.onClick.AddListener(() => onClick());
        }

        /// <summary>Zone à défilement ; renvoie le conteneur à remplir.</summary>
        public static RectTransform Scroll(Transform parent, Rect area, Vector2 contentSize, bool horizontal = false)
        {
            RectTransform view = Place(Rect(parent, "Défilement"), area);
            view.gameObject.AddComponent<RectMask2D>();
            // Fond invisible, pour attraper le doigt entre deux cartes.
            var catcher = view.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;
            RectTransform content = Place(Rect(view, "Contenu"), new Rect(Vector2.zero, contentSize));
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.scrollSensitivity = 30f;
            return content;
        }

        public static RectTransform Place(RectTransform rect, Rect area)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = area.size;
            return rect;
        }

        public static Sprite Sprite(string name)
        {
            if (Sprites.TryGetValue(name, out Sprite sprite) && sprite != null) return sprite;
            var texture = Resources.Load<Texture2D>("Icones/" + name);
            if (texture == null) return null;
            Vector4 border = name == "_cadre" ? Vector4.one * 48f : Vector4.zero;
            sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, border);
            Sprites[name] = sprite;
            return sprite;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }
    }
}
