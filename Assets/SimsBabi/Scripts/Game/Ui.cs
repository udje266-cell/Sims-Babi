using System;
using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Briques de l'interface. Les coordonnées partent du coin haut gauche du parent.</summary>
    public static class Ui
    {
        /// <summary>Hauteur de l'écran en unités : 900 sur un téléphone, davantage sur un ordinateur, où tout peut être plus petit.</summary>
        public static float Height => Desk.IsOn ? Desk.Tall : 900f;

        // Un téléphone tenu en paysage fait environ 390 dp de haut : 1 dp vaut à peu près 2,3 unités.
        /// <summary>Côté minimal d'une zone à toucher.</summary>
        public const float Touch = 92f;
        public const float Margin = 20f;
        /// <summary>Tailles de texte ; rien en dessous de Small.</summary>
        public const int Small = 25, Body = 28, Heading = 34, Title = 44;

        // Panneaux gris foncé, plus clairs en haut et cerclés de gris perle ; le vert vif sert à agir, l'or aux souhaits.
        public static readonly Color Panel = new Color(0.245f, 0.245f, 0.285f, 0.94f);
        /// <summary>Fond des fenêtres : presque opaque, le texte du dessous ne doit pas gêner la lecture.</summary>
        public static readonly Color Window = new Color(0.165f, 0.165f, 0.2f, 0.98f);
        /// <summary>Carte ou bouton secondaire, posé sur une vitre.</summary>
        public static readonly Color Card = new Color(1f, 1f, 1f, 0.1f);
        public static readonly Color Disabled = new Color(1f, 1f, 1f, 0.05f);
        /// <summary>Onglet ou choix en cours.</summary>
        public static readonly Color Selected = new Color(1f, 1f, 1f, 0.95f);
        /// <summary>Le bouton qui fait avancer ; un seul par écran si possible.</summary>
        public static readonly Color Accent = new Color(0.43f, 0.86f, 0.2f);
        /// <summary>Souhaits.</summary>
        public static readonly Color Gold = new Color(0.46f, 0.36f, 0.13f, 0.97f), GoldEdge = new Color(1f, 0.86f, 0.38f);
        static readonly Color Edge = new Color(0.835f, 0.835f, 0.89f);
        public static readonly Color Red = new Color(0.8f, 0.25f, 0.24f);
        public static readonly Color Muted = new Color(0.765f, 0.8f, 0.855f);
        /// <summary>Textes d'argent et de refus, clairs sur fond sombre.</summary>
        public static readonly Color Gain = Accent;
        public static readonly Color Warning = new Color(1f, 0.7f, 0.65f);
        public static readonly Color Ink = new Color(0.06f, 0.09f, 0.13f);
        /// <summary>Assombrit le jeu derrière une fenêtre.</summary>
        public static readonly Color Veil = new Color(0.02f, 0.04f, 0.07f, 0.45f);

        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static Font font, boldFont;

        /// <summary>Largeur utile de l'écran : 1200 sur une tablette, 1600 en 16:9, 2000 sur un téléphone allongé.</summary>
        public static float Width => Height * Screen.safeArea.width / Screen.height;

        /// <summary>Où poser un bouton accroché à un point de la rue : jamais hors de l'écran, ni sous le joystick ou la barre du bas.</summary>
        public static Vector2 Float(Vector3 screen, float scale, float width)
        {
            float x = Mathf.Clamp(screen.x * scale, Margin + width / 2f, Width - Margin - width / 2f);
            float lowest = !Desk.IsOn && x - width / 2f < Joystick.Reach ? Joystick.Reach : 160f;
            return new Vector2(x, Mathf.Clamp(screen.y * scale, lowest, Height - 220f));
        }

        public static string Money(long amount) => Core.Francs.Of(amount);

        /// <summary>Canevas en paysage : la hauteur vaut toujours Height unités, la largeur suit l'écran.</summary>
        public static RectTransform CreateRoot(GameObject host)
        {
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Height * 16f / 9f, Height);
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

        /// <summary>Vitre aux bouts ronds, pour les infos posées sur le jeu.</summary>
        public static RectTransform Capsule(Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, string name = "Capsule")
        {
            RectTransform rect = Anchored(parent, anchor, offset, size, Panel, name);
            if (!Daylight.Covers(parent)) rect.GetComponent<Glass>().Shape(size.y / 2f, Line, Edge);
            return rect;
        }

        /// <param name="anchor">Coin de l'écran auquel le panneau s'accroche : (0,0) bas gauche, (1,1) haut droit.</param>
        public static RectTransform Anchored(Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, Color color, string name = "Panneau")
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            if (color.a > 0f) AddGlass(rect, color, Corner, Edge);
            return rect;
        }

        const float Corner = 40f, Line = 2.5f;

        /// <summary>Panneau cerclé, posé dans un autre.</summary>
        public static Glass Pane(Transform parent, Rect area, Color color, float corner, Color edge)
        {
            Glass glass = AddGlass(Place(Rect(parent, "Panneau"), area), color, corner, edge);
            if (Daylight.Covers(parent)) glass.ShapeFlat(Mathf.Min(corner, Daylight.Corner), edge.a > 0f ? edge : glass.color, false);
            glass.raycastTarget = false;
            return glass;
        }

        static Glass AddGlass(RectTransform rect, Color color, float corner, Color edge)
        {
            var glass = rect.gameObject.AddComponent<Glass>();
            glass.color = Daylight.Surface(rect.parent, color);
            if (Daylight.Covers(rect)) glass.ShapeFlat(Daylight.Corner, glass.color, true);
            else glass.Shape(corner, Line, edge);
            return glass;
        }

        public static Image Box(Transform parent, Rect area, Color color, string sprite = "_cadre") => Plain(parent, area, Daylight.Surface(parent, color), sprite);

        /// <summary>Boîte dont la couleur est déjà celle de l'écran : la traduire deux fois la fausserait.</summary>
        static Image Plain(Transform parent, Rect area, Color color, string sprite = "_cadre")
        {
            RectTransform rect = Place(Rect(parent, "Boîte"), area);
            Image image = Paint(rect, sprite, color);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Contour d'un choix en cours, posé juste autour de la zone.</summary>
        public static Image Outline(Transform parent, Rect area, Color color) =>
            Box(parent, new Rect(area.x - 3f, area.y - 3f, area.width + 6f, area.height + 6f), color, "_contour");

        static Image Paint(RectTransform rect, string sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = Sprite(sprite);
            if (IsSliced(sprite))
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2f;
            }
            return image;
        }

        static bool IsSliced(string sprite) => sprite == "_cadre" || sprite == "_contour";

        public static Image Icon(Transform parent, Rect area, string name, Color? color = null) =>
            Plain(parent, area, Daylight.Writing(parent, color ?? Color.white), name);

        /// <summary>Image 3D d'un meuble, d'une sortie ou d'un métier, sans la déformer.</summary>
        public static Image Picture(Transform parent, Rect area, string name, bool isLocked = false)
        {
            Image image = Box(parent, area, isLocked ? new Color(0.5f, 0.5f, 0.55f, 0.7f) : Color.white, "Objets/" + name);
            image.preserveAspect = true;
            return image;
        }

        /// <summary>Couleur d'un meuble, pour sa pastille et pour sa matière.</summary>
        public static Color ColorOf(Shade shade) => ColorUtility.TryParseHtmlString(shade.Hex, out Color color) ? color : Color.white;

        /// <summary>Texte lisible sur ce fond : sombre sur une couleur claire, blanc sur une vitre.</summary>
        public static Color On(Color background) =>
            background.a > 0.6f && background.r * 0.3f + background.g * 0.6f + background.b * 0.1f > 0.55f ? Ink : Color.white;

        /// <summary>Réduit un texte trop long pour sa place, comme un nom complet, au lieu de le couper.</summary>
        public static void Fit(Text text)
        {
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = Mathf.Min(18, text.fontSize);
            text.resizeTextForBestFit = true;
            // Sans cette limite, Unity passe à la ligne au lieu de rétrécir, et le texte déborde sur ce qui suit.
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        public static Text Label(Transform parent, Rect area, string content, int size, Color? color = null,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            if (font == null) font = Resources.Load<Font>("Police/Inter-SemiBold");
            if (boldFont == null) boldFont = Resources.Load<Font>("Police/Inter-Bold");
            var text = Place(Rect(parent, "Texte"), area).gameObject.AddComponent<EmojiText>();
            text.font = size >= Heading ? boldFont : font;
            text.fontSize = size;
            text.text = content;
            text.color = Daylight.Writing(parent, color ?? Color.white);
            text.alignment = alignment;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// Donne au texte sa vraie taille, mesurée avec la police : des lignes plus étroites que longest, et toutes dedans.
        /// Compter une largeur moyenne par lettre coupait « Coucou », dont les lettres sont larges.
        /// </summary>
        public static Vector2 Fit(Text text, float longest)
        {
            // Deux unités de marge : au ras du mot, un arrondi suffirait à le couper.
            float width = Mathf.Min(longest, Mathf.Ceil(text.preferredWidth) + 2f);
            text.rectTransform.sizeDelta = new Vector2(width, 0f);
            return text.rectTransform.sizeDelta = new Vector2(width, Mathf.Ceil(text.preferredHeight));
        }

        /// <summary>Bouton arrondi. onClick nul = désactivé.</summary>
        public static Image Button(Transform parent, Rect area, string label, Color color, Action onClick, int size = Body, string icon = null)
        {
            color = Daylight.Surface(parent, color);
            Image image = Plain(parent, area, color);
            MakeClickable(image, onClick);
            Color tint = onClick != null ? On(color) : Muted;
            float left = 0f;
            if (icon != null)
            {
                float side = Mathf.Min(area.height - 36f, 48f);
                bool alone = string.IsNullOrEmpty(label);
                Icon(image.transform, new Rect(alone ? (area.width - side) / 2f : 24f, (area.height - side) / 2f, side, side), icon, tint);
                left = side + 28f;
            }
            if (!string.IsNullOrEmpty(label))
                Label(image.transform, new Rect(left + 8f, 0f, area.width - left - 16f, area.height), label, size, tint, TextAnchor.MiddleCenter);
            return image;
        }

        /// <summary>Croix de fermeture, en haut à droite d'une fenêtre.</summary>
        public static void CloseButton(Transform parent, float parentWidth, Action onClick) =>
            Button(parent, new Rect(parentWidth - Touch - 16f, 14f, Touch, Touch - 4f), null, Card, onClick, Body, "fermer");

        const float DockStep = 116f, DockHeight = 116f;

        public static float DockWidth(int count) => count * DockStep + 24f;

        /// <summary>Barre de menus en bas de l'écran, à remplir avec DockButton.</summary>
        public static RectTransform Dock(Transform parent, float anchorX, float x, int count) =>
            Anchored(parent, new Vector2(anchorX, 0f), new Vector2(x, 16f), new Vector2(DockWidth(count), DockHeight), Panel, "Menus");

        /// <summary>Renvoie la zone du bouton, pour y poser une pastille.</summary>
        public static Transform DockButton(RectTransform dock, int index, string label, string icon, Action onClick, string key = null)
        {
            Image area = Box(dock, new Rect(12f + index * DockStep, 0f, DockStep, DockHeight), Color.clear);
            Image picture = Icon(area.transform, new Rect((DockStep - 48f) / 2f, 15f, 48f, 48f), icon);
            Label(area.transform, new Rect(0f, 67f, DockStep, 38f), label, Small, null, TextAnchor.MiddleCenter);
            MakeClickable(area, onClick);
            // La zone est invisible : c'est l'icône qui réagit au doigt.
            area.GetComponent<Button>().targetGraphic = picture;
            if (key != null) Desk.Hint(area.transform, key);
            return area.transform;
        }

        /// <summary>Onglet : blanc quand il est ouvert.</summary>
        public static void Tab(Transform parent, Rect area, string label, bool isCurrent, Action onClick, string icon = null)
        {
            Image tab = Box(parent, area, isCurrent ? Daylight.Covers(parent) ? Accent : Selected : Disabled);
            tab.pixelsPerUnitMultiplier = 96f / area.height;
            MakeClickable(tab, onClick);
            Color tint = isCurrent ? Ink : Muted;
            float left = 0f;
            if (icon != null)
            {
                Icon(tab.transform, new Rect(24f, (area.height - 38f) / 2f, 38f, 38f), icon, tint);
                left = 56f;
            }
            Label(tab.transform, new Rect(left, 0f, area.width - left - (icon != null ? 14f : 0f), area.height), label, icon != null ? Body : Small, tint, TextAnchor.MiddleCenter);
        }

        /// <summary>Petite étiquette arrondie, à droite d'un titre par exemple.</summary>
        public static void Badge(Transform parent, Rect area, string text, Color color)
        {
            Image image = Box(parent, area, color);
            Label(image.transform, new Rect(0f, 0f, area.width, area.height), text, Small, On(image.color), TextAnchor.MiddleCenter);
        }

        /// <summary>Jauge horizontale, remplie de 0 à 1.</summary>
        public static void Bar(Transform parent, Rect area, float value, Color color)
        {
            Segment(area, new Color(1f, 1f, 1f, 0.12f));
            // En dessous de sa hauteur, le bout arrondi se déformerait.
            float width = Mathf.Max(area.height, area.width * Mathf.Clamp01(value));
            if (value > 0f) Segment(new Rect(area.x, area.y, width, area.height), color);

            // Les coins du cadre (48 pixels) sont ramenés à la moitié de la hauteur : les bouts sont ronds.
            void Segment(Rect place, Color tint) => Box(parent, place, tint).pixelsPerUnitMultiplier = 96f / area.height;
        }

        /// <summary>Anneau de l'humeur ; renvoie la partie à remplir.</summary>
        public static Image Ring(Transform parent, Rect area, string icon)
        {
            Plain(parent, area, Daylight.Covers(parent) ? Daylight.Track : new Color(0.09f, 0.09f, 0.115f), "_anneau");
            Image ring = Box(parent, area, Color.white, "_anneau");
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            float side = area.width * 0.5f;
            Icon(parent, new Rect(area.x + (area.width - side) / 2f, area.y + (area.height - side) / 2f, side, side), icon);
            return ring;
        }

        /// <summary>Rouge quand c'est urgent, jaune, puis vert.</summary>
        public static Color Level(float value)
        {
            if (value >= 50f) return Accent;
            return value >= 25f ? new Color(0.965f, 0.79f, 0.21f) : new Color(1f, 0.42f, 0.32f);
        }

        public static void MakeClickable(Graphic image, Action onClick)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.interactable = onClick != null;
            if (onClick != null) button.onClick.AddListener(() =>
            {
                Sounds.Play("toucher", 0.5f);
                onClick();
            });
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
            var texture = Resources.Load<Texture2D>(name.Contains("/") ? name : "Icones/" + name);
            if (texture == null) return null;
            Vector4 border = IsSliced(name) ? Vector4.one * 48f : Vector4.zero;
            sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, border);
            Sprites[name] = sprite;
            return sprite;
        }

        /// <summary>Vide un panneau.</summary>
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
