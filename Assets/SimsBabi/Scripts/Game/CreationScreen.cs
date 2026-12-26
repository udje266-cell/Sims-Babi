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

        public CreationScreen(RectTransform parent, Action<Look> onLookChanged, Action<string, StartProfile, Look> onDone, Action onRecover)
        {
            lookChanged = onLookChanged;
            done = onDone;
            recover = onRecover;
            RectTransform screen = Ui.Fill(parent, "Création");
            root = screen.gameObject;
            Ui.Label(screen, new Rect(40f, 18f, 700f, 70f), "Ta nouvelle vie à Abidjan", 50).gameObject
                .AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
            panel = Ui.Anchored(screen, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(820f, 860f), Ui.Panel);
            Build();
            lookChanged(look);
        }

        void Build()
        {
            Ui.Label(panel, new Rect(32f, 20f, 160f, 64f), "Prénom", 26, Ui.Muted);
            Image field = Ui.Box(panel, new Rect(190f, 20f, 506f, 64f), Ui.Card);
            field.raycastTarget = true;
            nameField = field.gameObject.AddComponent<InputField>();
            nameField.textComponent = Ui.Label(field.transform, new Rect(22f, 0f, 460f, 64f), "", 30);
            nameField.characterLimit = Protocol.MaxNameLength;
            nameField.text = playerName;
            nameField.onValueChanged.AddListener(value => playerName = value);
            Ui.Button(panel, new Rect(712f, 20f, 76f, 64f), null, Ui.Accent, () =>
            {
                nameField.text = playerName = Names[UnityEngine.Random.Range(0, Names.Length)];
            }, 26, "hasard");

            Choice(100f, "Tenue", Look.OutfitNames[look.Outfit], null, Look.Outfits.Length, look.Outfit, i => look.Outfit = i);
            Choice(172f, "Peau", null, Look.Skins, Look.Skins.Length, look.Skin, i => look.Skin = i);
            Choice(244f, "Cheveux", null, Look.Hairs, Look.Hairs.Length, look.Hair, i => look.Hair = i);
            Choice(316f, "Haut", null, Look.Shirts, Look.Shirts.Length, look.Shirt, i => look.Shirt = i);

            Ui.Label(panel, new Rect(32f, 384f, 700f, 40f), "D'où pars-tu ?", 26, Ui.Muted);
            for (int i = 0; i < StartProfile.All.Count; i++)
            {
                StartProfile option = StartProfile.All[i];
                Image card = Ui.Box(panel, new Rect(24f + i % 2 * 390f, 428f + i / 2 * 166f, 382f, 156f), option == profile ? Ui.Accent : Ui.Card);
                Ui.MakeClickable(card, () => { profile = option; Rebuild(); });
                Ui.Label(card.transform, new Rect(20f, 8f, 345f, 36f), option.Name, 24);
                Ui.Label(card.transform, new Rect(20f, 42f, 345f, 36f), $"{Ui.Money(option.Money)} · {StartProfile.Label(option.Education)}", 22,
                    option == profile ? Color.white : new Color(0.55f, 0.92f, 0.68f));
                Ui.Label(card.transform, new Rect(20f, 80f, 345f, 70f), option.Description, 19, option == profile ? Color.white : Ui.Muted, TextAnchor.UpperLeft);
            }
            Ui.Button(panel, new Rect(24f, 768f, 450f, 74f), "Choisir mon quartier", Ui.Green, Finish, 30);
            Ui.Button(panel, new Rect(486f, 768f, 310f, 74f), "J'ai déjà un compte", Ui.Card, recover, 25);
        }

        void Choice(float y, string title, string label, Color[] swatches, int count, int current, Action<int> set)
        {
            void Pick(int index)
            {
                set((index + count) % count);
                lookChanged(look);
                Rebuild();
            }

            Ui.Label(panel, new Rect(32f, y, 150f, 60f), title, 26, Ui.Muted);
            if (swatches == null)
            {
                Ui.Button(panel, new Rect(190f, y, 70f, 60f), null, Ui.Card, () => Pick(current - 1), 26, "precedent");
                Ui.Label(panel, new Rect(270f, y, 440f, 60f), label, 26, null, TextAnchor.MiddleCenter);
                Ui.Button(panel, new Rect(718f, y, 70f, 60f), null, Ui.Card, () => Pick(current + 1), 26, "suivant");
                return;
            }
            for (int i = 0; i < count; i++)
            {
                int index = i;
                if (i == current) Ui.Box(panel, new Rect(186f + i * 72f, y, 60f, 60f), Color.white, "_rond");
                Image swatch = Ui.Box(panel, new Rect(192f + i * 72f, y + 6f, 48f, 48f), swatches[i], "_rond");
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
