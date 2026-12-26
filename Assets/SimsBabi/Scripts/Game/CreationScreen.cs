using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Création du personnage : identité, visage, cheveux, corps, tenue, persona, puis point de départ.</summary>
    public sealed class CreationScreen
    {
        enum Page { You, Face, Hair, Body, Clothes, Persona, Start }

        static readonly string[] PageNames = { "Toi", "Visage", "Cheveux", "Corps", "Tenue", "Persona" };
        static readonly string[][] SectionNames =
        {
            null, new[] { "Forme", "Regard", "Nez et bouche" }, new[] { "Coiffure", "Barbe", "Sourcils" }, new[] { "Corps" },
            new[] { "Haut", "Bas", "Chaussures" }, null, null
        };
        static readonly string[] SexNames = { "Femme", "Homme" };
        static readonly string[][] Names =
        {
            new[] { "Aya", "Adjoua", "Fatou", "Akissi", "Mariam", "Affoué", "Christelle", "Awa" },
            new[] { "Koffi", "Yao", "Moussa", "Kouadio", "Ibrahim", "Serge", "Kouamé", "Hervé" }
        };

        const float PanelWidth = 820f, Side = 24f, Inside = PanelWidth - 2f * Side;
        const float Top = 124f, Bottom = 748f;
        const float SwatchStep = 88f;
        const int Columns = 4;

        readonly GameObject root;
        readonly RectTransform panel;
        readonly Action<PlayerLook> lookChanged;
        readonly Action<bool> faceShown;
        readonly Action<string, StartProfile, PlayerLook, Persona> done;
        readonly Action recover;
        readonly System.Random random = new System.Random();
        StartProfile profile = StartProfile.All[1];
        Persona persona = Persona.All[0];
        PlayerLook look;
        string playerName;
        bool isNameTyped;
        Page page = Page.You;
        int section;

        /// <param name="onFaceShown">Vrai quand la page parle du visage : la caméra s'en approche.</param>
        public CreationScreen(RectTransform parent, Action<PlayerLook> onLookChanged, Action<bool> onFaceShown,
            Action<string, StartProfile, PlayerLook, Persona> onDone, Action onRecover)
        {
            lookChanged = onLookChanged;
            faceShown = onFaceShown;
            done = onDone;
            recover = onRecover;
            RectTransform screen = Ui.Fill(parent, "Création");
            root = screen.gameObject;
            // Sur tablette, le titre passe sur plusieurs lignes à côté du panneau.
            float room = Ui.Width - 880f;
            Vector2 size = room >= 680f ? new Vector2(680f, 96f) : new Vector2(room, 150f);
            RectTransform title = Ui.Anchored(screen, new Vector2(0f, 1f), new Vector2(Ui.Margin, -20f), size, Ui.Panel, "Titre");
            Ui.Label(title, new Rect(28f, 0f, size.x - 44f, size.y), "Ta nouvelle vie à Abidjan", room >= 680f ? 48 : Ui.Title);
            panel = Ui.Anchored(screen, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(PanelWidth, 860f), Ui.Window);
            Shuffle(random.Next(2));
            Build();
        }

        // ---------------------------------------------------------------- Pages

        void Show(Page next, int nextSection = 0)
        {
            page = next;
            section = nextSection;
            faceShown(page == Page.Face || page == Page.Hair);
            Rebuild();
        }

        void Rebuild()
        {
            Ui.Clear(panel);
            Build();
        }

        void Build()
        {
            if (page == Page.Start)
            {
                BuildStart();
                return;
            }
            float width = Inside / PageNames.Length;
            for (int i = 0; i < PageNames.Length; i++)
            {
                var target = (Page)i;
                Ui.Tab(panel, new Rect(Side + i * width, 20f, width - 4f, 88f), PageNames[i], page == target, () => Show(target));
            }
            string[] sections = SectionNames[(int)page];
            if (sections != null && sections.Length > 1)
                for (int i = 0; i < sections.Length; i++)
                {
                    int target = i;
                    float chip = Inside / sections.Length;
                    Ui.Tab(panel, new Rect(Side + i * chip, Top, chip - 8f, 88f), sections[i], section == target, () => Show(page, target));
                }

            switch (page)
            {
                case Page.You: BuildYou(); break;
                case Page.Face: BuildSliders(sections[section], Top + 96f); break;
                case Page.Hair: BuildHair(); break;
                case Page.Body: BuildBody(); break;
                case Page.Clothes: BuildClothes(); break;
                case Page.Persona: BuildPersona(); break;
            }

            if (page == Page.You) Ui.Button(panel, new Rect(Side, Bottom, 382f, 96f), "J'ai déjà un compte", Ui.Card, recover);
            else Ui.Button(panel, new Rect(Side, Bottom, 382f, 96f), "Au hasard", Ui.Card, () => Reshuffle(look.Sex), Ui.Body, "hasard");
            Ui.Button(panel, new Rect(414f, Bottom, 382f, 96f), "Continuer", Ui.Accent, () => Show(page + 1), 32);
        }

        void BuildYou()
        {
            Ui.Label(panel, new Rect(32f, Top + 8f, 150f, Ui.Touch), "Prénom", Ui.Body, Ui.Muted);
            Image field = Ui.Box(panel, new Rect(190f, Top + 8f, 486f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(26f, 0f, 434f, Ui.Touch), "", 34);
            input.characterLimit = Protocol.MaxNameLength;
            input.text = playerName;
            input.onValueChanged.AddListener(value =>
            {
                playerName = value;
                isNameTyped = true;
            });
            Ui.Button(panel, new Rect(692f, Top + 8f, 104f, Ui.Touch), null, Ui.Card, () =>
            {
                playerName = Any(Names[look.Sex]);
                isNameTyped = false;
                Rebuild();
            }, Ui.Body, "hasard");

            for (int i = 0; i < SexNames.Length; i++)
            {
                int sex = i;
                Ui.Tab(panel, new Rect(190f + i * 304f, Top + 118f, 296f, Ui.Touch), SexNames[i], look.Sex == i, () => { if (look.Sex != sex) Reshuffle(sex); });
            }
            Ui.Label(panel, new Rect(32f, Top + 118f, 150f, Ui.Touch), "Tu es", Ui.Body, Ui.Muted);
            Ui.Label(panel, new Rect(32f, Top + 236f, 600f, 40f), "Teint", Ui.Body, Ui.Muted);
            Swatches(Top + 280f, Wardrobe.Skins, look.Skin, i => look.Skin = i);
            Ui.Label(panel, new Rect(32f, Top + 396f, 600f, 40f), "Yeux", Ui.Body, Ui.Muted);
            float width = Inside / Wardrobe.Eyes.Count;
            for (int i = 0; i < Wardrobe.Eyes.Count; i++)
            {
                byte eyes = (byte)i;
                Ui.Tab(panel, new Rect(Side + i * width, Top + 444f, width - 6f, 88f), Wardrobe.Eyes[i].Name, look.Eyes == i, () => Change(() => look.Eyes = eyes));
            }
        }

        void BuildSliders(string group, float y, Action onChange = null)
        {
            for (int i = 0; i < Wardrobe.Sliders.Count; i++)
            {
                if (Wardrobe.Sliders[i].Group != group) continue;
                int index = i;
                Ui.Label(panel, new Rect(32f, y, 330f, 86f), Wardrobe.Sliders[i].Name, Ui.Body);
                Slide.Add(panel, new Rect(360f, y, 436f, 88f), look.Shape[i] / 256f, value =>
                {
                    look.Shape[index] = (byte)Mathf.Min(255, Mathf.RoundToInt(value * 256f));
                    onChange?.Invoke();
                    lookChanged(look);
                });
                y += 88f;
            }
        }

        /// <summary>Taille et poids se tapent ou se glissent. Les autres réglages gardent ce poids : plus de muscle, moins de gras.</summary>
        void BuildBody()
        {
            Measure height = null, weight = null;
            Action refresh = () =>
            {
                BodyMeasures.Clamp(look);
                height.Show(look.Height, BodyMeasures.MinHeight, BodyMeasures.MaxHeight);
                weight.Show(look.Weight, BodyMeasures.LightestFor(look), BodyMeasures.HeaviestFor(look));
            };
            height = new Measure(panel, Top + 4f, "Taille", "cm", value => ApplyMeasure(() => look.Height = (byte)value, refresh));
            weight = new Measure(panel, Top + 124f, "Poids", "kg", value => ApplyMeasure(() => look.Weight = (byte)value, refresh));
            refresh();
            BuildSliders("Corps", Top + 252f, refresh);
        }

        void ApplyMeasure(Action change, Action refresh)
        {
            change();
            refresh();
            lookChanged(look);
        }

        void BuildHair()
        {
            if (section == 0) Grid(Wardrobe.Hairs, look.Hair, i => look.Hair = i);
            else if (section == 1) Grid(Wardrobe.Beards, look.Beard, i => look.Beard = i);
            else Grid(Wardrobe.Brows, look.Brows, i => look.Brows = i);
            if (section < 2) Swatches(652f, Wardrobe.HairColors, look.HairColor, i => look.HairColor = i);
        }

        void BuildClothes()
        {
            if (section == 0) BuildCloth(Wardrobe.Tops(look.Sex), look.Top, i => look.Top = i, look.TopColor, i => look.TopColor = i);
            else if (section == 1 && Wardrobe.Tops(look.Sex)[look.Top].CoversLegs)
                Ui.Label(panel, new Rect(Side, Top + 200f, Inside, 120f), "Une robe se porte sans bas.\nChoisis un autre haut pour en mettre un.", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            else if (section == 1) BuildCloth(Wardrobe.Bottoms(look.Sex), look.Bottom, i => look.Bottom = i, look.BottomColor, i => look.BottomColor = i);
            else BuildCloth(Wardrobe.Shoes(look.Sex), look.Shoes, i => look.Shoes = i, look.ShoesColor, i => look.ShoesColor = i);
        }

        void BuildCloth(List<Wardrobe.Item> items, int current, Action<byte> set, int color, Action<byte> setColor)
        {
            Grid(items, current, set);
            if (items[current].CanTint) Swatches(652f, Wardrobe.Fabrics, color, setColor);
            else Ui.Label(panel, new Rect(Side, 652f, Inside, 88f), items[current].Parts.Length > 0 ? "Les couleurs de ce tissu ne changent pas." : "", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        void BuildPersona()
        {
            for (int i = 0; i < Persona.All.Count; i++)
            {
                Persona option = Persona.All[i];
                var area = new Rect(Side + i % 2 * 390f, Top + i / 2 * 178f, 382f, 168f);
                Image card = Ui.Box(panel, area, Ui.Card);
                Ui.MakeClickable(card, () => { persona = option; Rebuild(); });
                Ui.Label(card.transform, new Rect(24f, 12f, 334f, 46f), option.Name, 32);
                Ui.Label(card.transform, new Rect(24f, 60f, 334f, 96f), option.Description, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                if (option == persona) Ui.Outline(panel, area, Ui.Accent);
            }
            Ui.Label(panel, new Rect(Side, 664f, Inside, 70f), "Ton persona décide des souhaits qui te viennent.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        void BuildStart()
        {
            Ui.Label(panel, new Rect(32f, 20f, 700f, 88f), "Ton départ", Ui.Title);
            for (int i = 0; i < StartProfile.All.Count; i++)
            {
                StartProfile option = StartProfile.All[i];
                var area = new Rect(Side, Top + 4f + i * 150f, Inside, 140f);
                Image card = Ui.Box(panel, area, Ui.Card);
                Ui.MakeClickable(card, () => { profile = option; Rebuild(); });
                Ui.Label(card.transform, new Rect(26f, 8f, 480f, 46f), option.Name, 31);
                Ui.Label(card.transform, new Rect(516f, 8f, 232f, 46f), Ui.Money(option.Money), 32, Ui.Gain, TextAnchor.MiddleRight);
                Ui.Label(card.transform, new Rect(26f, 56f, 540f, 74f), option.Description, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                Ui.Label(card.transform, new Rect(576f, 56f, 172f, 40f), StartProfile.Label(option.Education), Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
                if (option == profile) Ui.Outline(panel, area, Ui.Accent);
            }
            Ui.Button(panel, new Rect(Side, Bottom, 220f, 96f), "Retour", Ui.Card, () => Show(Page.Persona), Ui.Body);
            Ui.Button(panel, new Rect(254f, Bottom, 542f, 96f), "Choisir mon quartier", Ui.Accent, Finish, 32);
        }

        // ---------------------------------------------------------------- Choix

        /// <summary>Choix en images, quatre par ligne ; la liste défile au doigt.</summary>
        void Grid(List<Wardrobe.Item> items, int current, Action<byte> set)
        {
            const float cellHeight = 208f, top = Top + 98f, height = 420f;
            float cell = Inside / Columns;
            int rows = (items.Count + Columns - 1) / Columns, currentRow = current / Columns;
            float full = Mathf.Max(height, rows * cellHeight);
            RectTransform content = Ui.Scroll(panel, new Rect(Side, top, Inside, height), new Vector2(Inside, full));
            // Le choix en cours reste visible après chaque appui.
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp((currentRow - 0.5f) * cellHeight, 0f, full - height));
            for (int i = 0; i < items.Count; i++)
            {
                byte index = (byte)i;
                var area = new Rect(i % Columns * cell + 4f, i / Columns * cellHeight + 4f, cell - 8f, cellHeight - 8f);
                Image card = Ui.Box(content, area, Ui.Card);
                Ui.MakeClickable(card, () => Change(() => set(index)));
                Ui.Picture(card.transform, new Rect(8f, 4f, area.width - 16f, 138f), items[i].Picture);
                Ui.Label(card.transform, new Rect(2f, 140f, area.width - 4f, 58f), items[i].Name, Ui.Small, null, TextAnchor.MiddleCenter);
                if (i == current) Ui.Outline(content, area, Ui.Accent);
            }
        }

        void Swatches(float y, List<Color> colors, int current, Action<byte> set)
        {
            RectTransform row = Ui.Scroll(panel, new Rect(Side, y, Inside, SwatchStep), new Vector2(Mathf.Max(Inside, colors.Count * SwatchStep), SwatchStep), true);
            row.anchoredPosition = new Vector2(-Mathf.Clamp((current - 4) * SwatchStep, 0f, row.sizeDelta.x - Inside), 0f);
            for (int i = 0; i < colors.Count; i++)
            {
                byte index = (byte)i;
                if (i == current) Ui.Box(row, new Rect(i * SwatchStep, 0f, SwatchStep, SwatchStep), Color.white, "_rond");
                // Le teint et les cheveux multiplient une texture : la pastille montre la couleur obtenue.
                Ui.Box(row, new Rect(i * SwatchStep + 6f, 6f, 76f, 76f), Shown(colors, i), "_rond");
                Ui.MakeClickable(Ui.Box(row, new Rect(i * SwatchStep, 0f, SwatchStep, SwatchStep), Color.clear), () => Change(() => set(index)));
            }
        }

        static Color Shown(List<Color> colors, int index)
        {
            Color c = colors[index];
            if (colors != Wardrobe.Skins) return c;
            return new Color(c.r * 0.86f, c.g * 0.60f, c.b * 0.48f);
        }

        void Change(Action change)
        {
            change();
            lookChanged(look);
            Rebuild();
        }

        // ---------------------------------------------------------------- Hasard

        void Reshuffle(int sex)
        {
            Shuffle(sex);
            Rebuild();
        }

        void Shuffle(int sex)
        {
            if (!isNameTyped && (look == null || look.Sex != sex)) playerName = Any(Names[sex]);
            look = Look.AtRandom(sex, random);
            lookChanged(look);
        }

        string Any(string[] list) => list[random.Next(list.Length)];

        void Finish()
        {
            string cleaned = playerName.Trim();
            Dispose();
            done(cleaned.Length > 0 ? cleaned : Names[look.Sex][0], profile, look, persona);
        }

        public void Dispose() => UnityEngine.Object.Destroy(root);
    }
}
