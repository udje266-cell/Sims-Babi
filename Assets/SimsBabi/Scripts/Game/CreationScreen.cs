using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Création du personnage : prénom, apparence et point de départ.</summary>
    public sealed class CreationScreen
    {
        static readonly string[] Names = { "Aya", "Koffi", "Adjoua", "Yao", "Fatou", "Moussa", "Akissi", "Kouadio", "Mariam", "Ibrahim", "Affoué", "Serge" };

        readonly GameObject root;
        readonly RectTransform panel;
        readonly Action<Look> lookChanged;
        readonly Action<string, StartProfile, Look> done;
        readonly Action recover;
        InputField nameField;
        StartProfile profile = StartProfile.All[1];
        Look look = new Look { Shirt = 0 };
        string playerName = "Aya";
        bool isChoosingStart;

        public CreationScreen(RectTransform parent, Action<Look> onLookChanged, Action<string, StartProfile, Look> onDone, Action onRecover)
        {
            lookChanged = onLookChanged;
            done = onDone;
            recover = onRecover;
            RectTransform screen = Ui.Fill(parent, "Création");
            root = screen.gameObject;
            // Sur tablette, le titre passe sur plusieurs lignes à côté du panneau.
            float room = Ui.Width - 880f;
            Vector2 size = room >= 680f ? new Vector2(680f, 96f) : new Vector2(room, 150f);
            RectTransform title = Ui.Anchored(screen, new Vector2(0f, 1f), new Vector2(Ui.Margin, -20f), size, Ui.Panel, "Titre");
            Ui.Label(title, new Rect(28f, 0f, size.x - 44f, size.y), "Ta nouvelle vie à Abidjan", room >= 680f ? 48 : Ui.Title);
            panel = Ui.Anchored(screen, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(820f, 860f), Ui.Window);
            Build();
            lookChanged(look);
        }

        void Build()
        {
            AddStep(0, "1. Ton personnage", !isChoosingStart, false);
            AddStep(1, "2. Ton départ", isChoosingStart, true);
            if (isChoosingStart) BuildStart();
            else BuildLook();
        }

        void AddStep(int index, string label, bool isCurrent, bool start) =>
            Ui.Tab(panel, new Rect(24f + index * 390f, 20f, 382f, 88f), label, isCurrent, () => ShowStep(start));

        void ShowStep(bool start)
        {
            isChoosingStart = start;
            Rebuild();
        }

        void BuildLook()
        {
            Ui.Label(panel, new Rect(32f, 136f, 150f, Ui.Touch), "Prénom", Ui.Body, Ui.Muted);
            Image field = Ui.Box(panel, new Rect(190f, 136f, 486f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            nameField = field.gameObject.AddComponent<InputField>();
            nameField.textComponent = Ui.Label(field.transform, new Rect(26f, 0f, 434f, Ui.Touch), "", 34);
            nameField.characterLimit = Protocol.MaxNameLength;
            nameField.text = playerName;
            nameField.onValueChanged.AddListener(value => playerName = value);
            Ui.Button(panel, new Rect(692f, 136f, 104f, Ui.Touch), null, Ui.Card, () =>
            {
                nameField.text = playerName = Names[UnityEngine.Random.Range(0, Names.Length)];
            }, Ui.Body, "hasard");

            Choice(250f, "Tenue", Look.OutfitNames[look.Outfit], null, Look.Outfits.Length, look.Outfit, i => look.Outfit = i);
            Choice(364f, "Peau", null, Look.Skins, Look.Skins.Length, look.Skin, i => look.Skin = i);
            Choice(478f, "Cheveux", null, Look.Hairs, Look.Hairs.Length, look.Hair, i => look.Hair = i);
            Choice(592f, "Haut", null, Look.Shirts, Look.Shirts.Length, look.Shirt, i => look.Shirt = i);

            Ui.Button(panel, new Rect(24f, 744f, 382f, 96f), "J'ai déjà un compte", Ui.Card, recover, Ui.Body);
            Ui.Button(panel, new Rect(414f, 744f, 382f, 96f), "Continuer", Ui.Accent, () => ShowStep(true), 32);
        }

        void BuildStart()
        {
            for (int i = 0; i < StartProfile.All.Count; i++)
            {
                StartProfile option = StartProfile.All[i];
                bool isChosen = option == profile;
                var area = new Rect(24f, 128f + i * 150f, 772f, 140f);
                Image card = Ui.Box(panel, area, Ui.Card);
                Ui.MakeClickable(card, () => { profile = option; Rebuild(); });
                Ui.Label(card.transform, new Rect(26f, 8f, 480f, 46f), option.Name, 31);
                Ui.Label(card.transform, new Rect(516f, 8f, 232f, 46f), Ui.Money(option.Money), 32, Ui.Gain, TextAnchor.MiddleRight);
                Ui.Label(card.transform, new Rect(26f, 56f, 540f, 74f), option.Description, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                Ui.Label(card.transform, new Rect(576f, 56f, 172f, 40f), StartProfile.Label(option.Education), Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
                if (isChosen) Ui.Outline(panel, area, Ui.Accent);
            }
            Ui.Button(panel, new Rect(24f, 744f, 220f, 96f), "Retour", Ui.Card, () => ShowStep(false), Ui.Body);
            Ui.Button(panel, new Rect(254f, 744f, 542f, 96f), "Choisir mon quartier", Ui.Accent, Finish, 32);
        }

        void Choice(float y, string title, string label, Color[] swatches, int count, int current, Action<int> set)
        {
            void Pick(int index)
            {
                set((index + count) % count);
                lookChanged(look);
                Rebuild();
            }

            Ui.Label(panel, new Rect(32f, y, 150f, Ui.Touch), title, Ui.Body, Ui.Muted);
            if (swatches == null)
            {
                Ui.Button(panel, new Rect(190f, y, 104f, Ui.Touch), null, Ui.Card, () => Pick(current - 1), Ui.Body, "precedent");
                Ui.Label(panel, new Rect(300f, y, 386f, Ui.Touch), label, 30, null, TextAnchor.MiddleCenter);
                Ui.Button(panel, new Rect(692f, y, 104f, Ui.Touch), null, Ui.Card, () => Pick(current + 1), Ui.Body, "suivant");
                return;
            }
            for (int i = 0; i < count; i++)
            {
                int index = i;
                if (i == current) Ui.Box(panel, new Rect(184f + i * 88f, y + 2f, 88f, 88f), Color.white, "_rond");
                Image swatch = Ui.Box(panel, new Rect(190f + i * 88f, y + 8f, 76f, 76f), swatches[i], "_rond");
                Ui.MakeClickable(swatch, () => Pick(index));
            }
        }

        void Rebuild()
        {
            Ui.Clear(panel);
            Build();
        }

        void Finish()
        {
            string cleaned = playerName.Trim();
            Dispose();
            done(cleaned.Length > 0 ? cleaned : Names[0], profile, look);
        }

        public void Dispose() => UnityEngine.Object.Destroy(root);
    }
}
