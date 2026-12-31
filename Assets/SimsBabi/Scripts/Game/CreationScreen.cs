using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Création du personnage : identité, visage, cheveux, corps, tenue, persona et traits.</summary>
    public sealed class CreationScreen
    {
        enum Page { You, Face, Hair, Body, Clothes, Persona }

        static readonly string[] PageNames = { "Toi", "Visage", "Cheveux", "Corps", "Tenue", "Persona" };
        static readonly string[][] SectionNames =
        {
            null, new[] { "Forme", "Regard", "Nez et bouche" }, new[] { "Coiffure", "Barbe", "Sourcils" }, new[] { "Corps" },
            new[] { "Haut", "Bas", "Chaussures" }, new[] { "Persona", "Traits" }
        };
        static readonly string[] SexNames = { "Femme", "Homme" };
        static readonly string[][] Names =
        {
            new[] { "Aya", "Adjoua", "Fatou", "Akissi", "Mariam", "Affoué", "Christelle", "Awa" },
            new[] { "Koffi", "Yao", "Moussa", "Kouadio", "Ibrahim", "Serge", "Kouamé", "Hervé" }
        };

        static readonly string[] FamilyNames =
        {
            "Kouassi", "Konan", "Koné", "Traoré", "N'Guessan", "Coulibaly", "Bamba", "Diabaté", "Gnagne", "Zadi", "Dago", "Aka", "Touré", "Brou", "Tanoh", "Séri"
        };

        const float PanelWidth = 820f, Side = 24f, Inside = PanelWidth - 2f * Side;
        const float Top = 124f, Bottom = 748f;
        const float SwatchStep = 88f, LeastRoom = 340f;

        static float PanelScale => Mathf.Clamp((Ui.Width - 20f - LeastRoom) / PanelWidth, 0.6f, 1f);

        /// <summary>De combien la place libre est décalée du milieu de l'écran, où vise la caméra, en deux fois l'unité de l'interface.</summary>
        public static float PanelRoom => PanelWidth * PanelScale + 20f;
        const int Columns = 4;

        readonly GameObject root;
        readonly RectTransform panel;
        readonly Action<PlayerLook> lookChanged;
        readonly Action<bool> faceShown;
        readonly Action<string, PlayerLook, Persona, string> done;
        readonly TraitPicker traits;
        readonly Action recover;
        readonly System.Random random = new System.Random();
        Persona persona = Persona.All[0];
        PlayerLook look;
        string firstName, familyName;
        bool isNameTyped;
        Page page = Page.You;
        int section;

        /// <param name="onFaceShown">Vrai quand la page parle du visage : la caméra s'en approche.</param>
        /// <param name="onDone">Nom, apparence, persona et identifiants des trois traits.</param>
        public CreationScreen(RectTransform parent, Action<PlayerLook> onLookChanged, Action<bool> onFaceShown, Action<float> onTurn,
            Action<string, PlayerLook, Persona, string> onDone, Action onRecover)
        {
            traits = new TraitPicker(Rebuild);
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
            // Sur un écran presque carré, le panneau rapetisse pour laisser voir le personnage.
            panel.localScale = Vector3.one * PanelScale;
            // Au milieu de la place libre, sous les pieds.
            float middle = (Ui.Width - 20f - PanelWidth * PanelScale) / 2f;
            foreach (int way in new[] { -1, 1 })
            {
                RectTransform turn = Ui.Anchored(screen, Vector2.zero, new Vector2(middle + way * 60f - Ui.Touch / 2f, 20f), new Vector2(Ui.Touch, Ui.Touch), Ui.Panel, "Tourner");
                Ui.Button(turn, new Rect(0f, 0f, Ui.Touch, Ui.Touch), null, Color.clear, () => onTurn(way * 45f), Ui.Body, way < 0 ? "precedent" : "suivant");
            }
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
                case Page.Persona:
                    if (section == 0) BuildPersona();
                    else traits.Draw(panel, new Rect(Side, Top + 100f, Inside, Bottom - Top - 104f), look.Sex == 0);
                    break;
            }

            if (page == Page.You) Ui.Button(panel, new Rect(Side, Bottom, 382f, 96f), "J'ai déjà un compte", Ui.Card, recover);
            else Ui.Button(panel, new Rect(Side, Bottom, 382f, 96f), "Au hasard", Ui.Card, Draw, Ui.Body, "hasard");
            bool isLast = page == Page.Persona && section == 1, isWaiting = isLast && !traits.IsDone;
            Action next = () =>
            {
                if (isLast) Finish();
                else if (page == Page.Persona) Show(page, 1);
                else Show(page + 1);
            };
            Ui.Button(panel, new Rect(414f, Bottom, 382f, 96f), isWaiting ? traits.Missing : isLast ? "Choisir mon quartier" : "Continuer", isWaiting ? Ui.Disabled : Ui.Accent, isWaiting ? null : next, isLast ? Ui.Body : 32);
        }

        /// <summary>« Au hasard » : le caractère sur sa page, l'apparence sur les autres.</summary>
        void Draw()
        {
            if (page != Page.Persona) Reshuffle(look.Sex);
            else if (section == 1) traits.Shuffle(random);
            else
            {
                persona = Persona.All[random.Next(Persona.All.Count)];
                Rebuild();
            }
        }

        void BuildYou()
        {
            AddName(Top, "Prénom", firstName, value => firstName = value, () =>
            {
                firstName = Any(Names[look.Sex]);
                isNameTyped = false;
            });
            AddName(Top + 100f, "Nom", familyName, value => familyName = value, () => familyName = Any(FamilyNames));

            for (int i = 0; i < SexNames.Length; i++)
            {
                int sex = i;
                Ui.Tab(panel, new Rect(190f + i * 304f, Top + 200f, 296f, Ui.Touch), SexNames[i], look.Sex == i, () => { if (look.Sex != sex) Reshuffle(sex); });
            }
            Ui.Label(panel, new Rect(32f, Top + 200f, 150f, Ui.Touch), "Tu es", Ui.Body, Ui.Muted);
            Ui.Label(panel, new Rect(32f, Top + 300f, 600f, 40f), "Teint", Ui.Body, Ui.Muted);
            Swatches(Top + 340f, Wardrobe.Skins, look.Skin, i => look.Skin = i);
            Ui.Label(panel, new Rect(32f, Top + 438f, 600f, 40f), "Yeux", Ui.Body, Ui.Muted);
            float width = Inside / Wardrobe.Eyes.Count;
            for (int i = 0; i < Wardrobe.Eyes.Count; i++)
            {
                byte eyes = (byte)i;
                Ui.Tab(panel, new Rect(Side + i * width, Top + 480f, width - 6f, 88f), Wardrobe.Eyes[i].Name, look.Eyes == i, () => Change(() => look.Eyes = eyes));
            }
            // Des mineurs joueront : personne ne doit donner son identité.
            Ui.Label(panel, new Rect(Side, Top + 576f, Inside, 40f), "Invente un nom.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        void AddName(float y, string label, string value, Action<string> changed, Action draw)
        {
            Ui.Label(panel, new Rect(32f, y, 150f, Ui.Touch), label, Ui.Body, Ui.Muted);
            Image field = Ui.Box(panel, new Rect(190f, y, 486f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(26f, 0f, 434f, Ui.Touch), "", 34);
            input.characterLimit = Protocol.MaxNameLength;
            input.text = value;
            input.onValueChanged.AddListener(typed =>
            {
                changed(typed);
                isNameTyped = true;
            });
            Ui.Button(panel, new Rect(692f, y, 104f, Ui.Touch), null, Ui.Card, () =>
            {
                draw();
                Rebuild();
            }, Ui.Body, "hasard");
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
            if (section == 0) BuildCloth(GarmentSlot.Top, look.Top, i => look.Top = i, look.TopColor, i => look.TopColor = i);
            else if (section == 1 && Wardrobe.Tops(look.Sex)[look.Top].CoversLegs)
                Ui.Label(panel, new Rect(Side, Top + 200f, Inside, 120f), "Une robe se porte sans bas.\nChoisis un autre haut pour en mettre un.", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            else if (section == 1) BuildCloth(GarmentSlot.Bottom, look.Bottom, i => look.Bottom = i, look.BottomColor, i => look.BottomColor = i);
            else BuildCloth(GarmentSlot.Shoes, look.Shoes, i => look.Shoes = i, look.ShoesColor, i => look.ShoesColor = i);
        }

        /// <summary>Les premiers modèles de chaque liste ; les autres s'achètent dans les magasins.</summary>
        void BuildCloth(GarmentSlot slot, int current, Action<byte> set, int color, Action<byte> setColor)
        {
            List<Wardrobe.Item> items = Outfit.ListOf(look.Sex, slot);
            items = items.GetRange(0, Mathf.Min(items.Count, Closet.StartCount(look.Sex, slot)));
            Grid(items, current, set, color);
            if (items[current].CanTint) Swatches(652f, Wardrobe.Fabrics, color, setColor);
            else Ui.Label(panel, new Rect(Side, 652f, Inside, 88f), items[current].Parts.Length > 0 ? "Les couleurs de ce tissu ne changent pas." : "", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        void BuildPersona()
        {
            for (int i = 0; i < Persona.All.Count; i++)
            {
                Persona option = Persona.All[i];
                var area = new Rect(Side + i % 2 * 390f, Top + 98f + i / 2 * 152f, 382f, 144f);
                Image card = Ui.Box(panel, area, Ui.Card);
                Ui.MakeClickable(card, () => { persona = option; Rebuild(); });
                Ui.Label(card.transform, new Rect(24f, 8f, 334f, 46f), option.Name, 32);
                Ui.Label(card.transform, new Rect(24f, 56f, 334f, 84f), option.Description, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                if (option == persona) Ui.Outline(panel, area, Ui.Accent);
            }
            Ui.Label(panel, new Rect(Side, 676f, Inside, 68f), $"Ton persona décide de tes souhaits.\nTout le monde commence avec {Ui.Money(StartPoint.Default.Money)} et le bac.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        // ---------------------------------------------------------------- Choix

        /// <summary>Choix en images, quatre par ligne ; la liste défile au doigt.</summary>
        void Grid(List<Wardrobe.Item> items, int current, Action<byte> set, int color = -1)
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
                Image picture = Ui.Picture(card.transform, new Rect(8f, 4f, area.width - 16f, 138f), items[i].Picture);
                if (color >= 0) picture.color = Outfit.TintOf(items[i], (byte)color);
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
                // Le cercle gris fait voir le blanc sur le panneau blanc.
                Ui.Box(row, i == current ? new Rect(i * SwatchStep, 0f, SwatchStep, SwatchStep) : new Rect(i * SwatchStep + 4f, 4f, 80f, 80f), i == current ? Ui.Accent : Daylight.Track, "_rond");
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
            if (!isNameTyped && (look == null || look.Sex != sex)) firstName = Any(Names[sex]);
            familyName ??= Any(FamilyNames);
            look = Look.AtRandom(sex, random);
            Closet.KeepToStart(look);
            lookChanged(look);
        }

        string Any(string[] list) => list[random.Next(list.Length)];

        void Finish()
        {
            string cleaned = firstName.Trim();
            Dispose();
            done(Protocol.FullName(cleaned.Length > 0 ? cleaned : Names[look.Sex][0], familyName), look, persona, traits.Ids);
        }

        public void Dispose() => UnityEngine.Object.Destroy(root);
    }
}
