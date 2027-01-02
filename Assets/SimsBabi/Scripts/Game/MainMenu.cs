using System;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le menu principal, posé sur la ville qui vit : jouer, retrouver son compte, réglages, crédits.</summary>
    public sealed class MainMenu
    {
        const float LogoWidth = 760f, Column = 640f, Gap = 16f;

        readonly RectTransform root;

        /// <param name="hasAccount">Un personnage vit déjà sur ce téléphone.</param>
        /// <param name="onRecover">Ouvrir un personnage gardé par Google : toujours possible, même quand un autre vit déjà ici.</param>
        public MainMenu(RectTransform parent, bool hasAccount, Action onPlay, Action onRecover)
        {
            root = Ui.Fill(parent, "Menu");
            root.gameObject.AddComponent<Daylight>();
            float logo = LogoWidth * 850f / 1244f, left = Ui.Margin + 60f;
            RectTransform column = Ui.Rect(root, "Colonne");
            column.anchorMin = column.anchorMax = column.pivot = new Vector2(0f, 0.5f);
            column.sizeDelta = new Vector2(LogoWidth, 860f);
            column.anchoredPosition = new Vector2(left, 0f);
            Image picture = Ui.Icon(column, new Rect(0f, 0f, LogoWidth, logo), "Objets/logo", Color.white);
            picture.preserveAspect = true;

            float x = (LogoWidth - Column) / 2f, y = logo + 18f, half = (Column - Gap) / 2f;
            Ui.Button(column, new Rect(x, y, Column, 122f), hasAccount ? "Continuer" : "Jouer", Ui.Accent, onPlay, 44);
            y += 122f + Gap;
            float quarter = (half - Gap) / 2f;
            Ui.Button(column, new Rect(x, y, half, 96f), hasAccount ? "Autre compte" : "J'ai un compte", Ui.Panel, onRecover, Ui.Body);
            Ui.Button(column, new Rect(x + half + Gap, y, quarter, 96f), "Réglages", Ui.Panel, () => new SettingsPanel(root), Ui.Small);
            Ui.Button(column, new Rect(x + half + 2f * Gap + quarter, y, quarter, 96f), "Crédits", Ui.Panel, () => new CreditsPanel(root), Ui.Small);
        }

        public void Dispose() => UnityEngine.Object.Destroy(root.gameObject);
    }

    /// <summary>Musique et sons. S'ouvre du menu principal et de « Ma porte ».</summary>
    public sealed class SettingsPanel
    {
        const float Width = 860f;

        static GameObject shown;

        /// <summary>Échap : ouvre les réglages, ou les referme.</summary>
        public static bool TryClose()
        {
            if (shown == null) return false;
            UnityEngine.Object.Destroy(shown);
            shown = null;
            return true;
        }

        /// <param name="onLeave">Revenir au menu principal ; null si l'on y est déjà.</param>
        /// <param name="onAccount">Lier son personnage à Google ; null dans le menu principal.</param>
        /// <param name="isLinked">C'est déjà fait.</param>
        public SettingsPanel(RectTransform parent, Action onLeave = null, Action onAccount = null, bool isLinked = false)
        {
            float top = onAccount != null ? 236f : 124f, keys = Desk.IsOn ? 112f : 0f;
            RectTransform shade = MenuWindow.Open(parent, "Réglages", new Vector2(Width, top + keys + (onLeave != null ? 376f : 256f)), out RectTransform panel);
            shown = shade.gameObject;
            if (Desk.IsOn) Ui.Button(panel, new Rect(36f, top + 232f, Width - 72f, 96f), "Touches du clavier", Ui.Card, () =>
            {
                TryClose();
                KeysPanel.Open(parent);
            });
            if (onAccount != null)
                Ui.Button(panel, new Rect(36f, 124f, Width - 72f, 96f), isLinked ? "Compte lié à Google" : "Lier mon compte Google", isLinked ? Ui.Card : Ui.Accent, () =>
                {
                    UnityEngine.Object.Destroy(shade.gameObject);
                    onAccount();
                }, Ui.Body, isLinked ? "ok" : "cadenas");
            Line(panel, top, "Musique", Sounds.Music, value => Sounds.Music = value);
            Line(panel, top + 112f, "Sons", Sounds.Effects, value => Sounds.Effects = value);
            if (onLeave == null) return;
            Ui.Button(panel, new Rect(36f, top + keys + 248f, Width - 72f, 96f), "Retour au menu principal", Ui.Card, () =>
            {
                UnityEngine.Object.Destroy(shade.gameObject);
                onLeave();
            }, Ui.Body, "sortie");
        }

        static void Line(RectTransform panel, float y, string label, float value, Action<float> onChange)
        {
            Ui.Label(panel, new Rect(36f, y, 220f, 88f), label, Ui.Body);
            Text shown = Ui.Label(panel, new Rect(Width - 146f, y, 110f, 88f), "", Ui.Body, null, TextAnchor.MiddleRight);
            void Show(float now) => shown.text = now < 0.005f ? "Coupé" : $"{Mathf.RoundToInt(now * 100f)} %";
            Show(value);
            Slide.Add(panel, new Rect(256f, y, Width - 420f, 88f), value, now =>
            {
                onChange(now);
                Show(now);
            });
        }
    }

    /// <summary>L'engrenage, en haut à gauche, à la maison comme dans la rue.</summary>
    public static class SettingsButton
    {
        public const float Space = 84f;

        /// <summary>Ouvre les réglages ; posé par le jeu.</summary>
        public static Action Open;

        public static void Add(Transform parent, float size)
        {
            RectTransform pill = Ui.Capsule(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin, -16f), new Vector2(size, size), "Réglages");
            Ui.Icon(pill, new Rect(size * 0.22f, size * 0.22f, size * 0.56f, size * 0.56f), "reglages");
            // La zone à toucher dépasse la pastille.
            Ui.MakeClickable(Ui.Box(pill, new Rect(-8f, -12f, size + 16f, Ui.Touch), Color.clear), () => Open?.Invoke());
        }
    }

    /// <summary>Ceux qui ont prêté leur travail au jeu. Leurs licences demandent qu'on les nomme.</summary>
    public sealed class CreditsPanel
    {
        const string Words =
            "Musiques de Kevin MacLeod (incompetech.com)\n« Beachfront Celebration », « Montauk Point », « Chill Wave », « Funky Chunk », « Carefree », « Smooth Lovin », « Miami Viceroy », « Fretless »\nLicence Creative Commons Attribution 4.0\nhttp://creativecommons.org/licenses/by/4.0/\n\n" +
            "Sons, domaine public (CC0)\nFreesound : felix.blume, babybus, uniuniversal\nOpenGameArt : Isaiah658, jasinski, boucles de moteur, rubberduck\nInterface : Kenney\n\nVoix : African Accented French, OpenSLR 57, licence Apache 2.0\n\n" +
            "Carte\n© les contributeurs d'OpenStreetMap, licence ODbL\n\n" +
            "Images, modèles et mouvements\nKenney et Quaternius (CC0), UMA, icônes Lucide (ISC)\nPolices Inter et Baloo 2 (OFL)";

        public CreditsPanel(RectTransform parent)
        {
            MenuWindow.Open(parent, "Crédits", new Vector2(1080f, 820f), out RectTransform panel);
            const float inside = 1008f, height = 900f;
            RectTransform list = Ui.Scroll(panel, new Rect(36f, 116f, inside, 676f), new Vector2(inside, height));
            Ui.Label(list, new Rect(0f, 0f, inside - 20f, height), Words, Ui.Small, null, TextAnchor.UpperLeft).lineSpacing = 1.15f;
        }
    }

    static class MenuWindow
    {
        public static RectTransform Open(RectTransform parent, string title, Vector2 size, out RectTransform panel)
        {
            RectTransform shade = Ui.Fill(parent, title);
            shade.offsetMin = Vector2.one * -200f;
            shade.offsetMax = Vector2.one * 200f;
            shade.gameObject.AddComponent<Daylight>();
            shade.gameObject.AddComponent<Image>().color = Ui.Veil;
            panel = Ui.Anchored(shade, Vector2.one * 0.5f, Vector2.zero, size, Ui.Window);
            Ui.Label(panel, new Rect(36f, 16f, size.x - 160f, 88f), title, Ui.Title);
            Ui.CloseButton(panel, size.x, () => UnityEngine.Object.Destroy(shade.gameObject));
            return shade;
        }
    }
}
