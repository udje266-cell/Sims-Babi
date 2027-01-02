using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Fenêtres centrales : sorties, travail, études, budget et événements.</summary>
    public sealed class Sheet
    {
        /// <summary>Métiers qui ont leur propre image ; les autres montrent une mallette.</summary>
        static readonly Dictionary<string, string> JobPictures = new Dictionary<string, string>
        {
            { "apprenti", "gbaka" }, { "livreur", "colis" }, { "garba", "garba" }, { "caisse", "marche" }, { "police", "police" },
            { "billets", "billets" }, { "contrefacon", "contrefacon" }, { "arnaque", "desk" }, { "essence", "essence" },
            { "cuisinier", "plat_kedjenou" }, { "chef", "plat_graine" }, { "pecheur", "poisson_carpe" }, { "mareyeur", "poisson_thon" },
            { "frigoriste", "fridge" }, { "atelier", "outils" }, { "jardinier", "garden" }, { "maraicher", "culture_aubergine" },
            { "agent_immo", "logement_2_meuble" }, { "architecte", "pro_desk" }, { "chantier", "chantier_2" }, { "electricien", "lamp" }, { "plombier", "basin" }, { "docker", "colis" }, { "cariste", "colis" },
            { "chef_gare", "gbaka" }, { "journaliste", "laptop" }, { "radio", "radio" }, { "photographe", "art_portrait" }, { "dj", "hifi" }, { "vulcanisateur", "outils" }, { "couturier", "f_haut_4" },
            { "cireur", "h_chaussures_2" }, { "menuisier", "farm_table" }, { "soudeur", "outils" }, { "vendeur_marche", "marche" }, { "moniteur", "travail" },
        };
        /// <summary>Image de chaque compétence, puis comment la faire monter.</summary>
        static readonly string[] SkillPictures = { "plat_kedjenou", "poisson_capitaine", "outils", "culture_tomate", "printer_stand", "easel", "home_studio", "djembe", "whiteboard", "tv", "neon_sign", "ring_light", "framed_jersey", "gamer_set", "hifi", "art_portrait" };
        static readonly string[] SkillAdvice =
        {
            "Touche ta cuisinière et cuisine toi-même.", "Va au bord de l'eau et lance ta ligne.",
            "Répare toi-même tes appareils en panne.", "Pose un bac potager chez toi et arrose-le chaque jour.",
            "Écris un livre sur ton ordinateur, chez toi.", "Pose un chevalet chez toi et peins une toile.",
            "Chante avec un petit studio chez toi, ou en concert.", "Compose des instrus avec un petit studio chez toi.", "Écris un scénario sur ton ordinateur, puis tourne-le.", "Accepte des rôles : UriStar, onglet Scène.",
            "Écris un sketch sur ton ordinateur, puis joue-le.", "Filme des vidéos avec un anneau lumineux, ou passe à la télé.", "Joue des matchs : UriStar, onglet Scène.", "Joue des tournois : UriStar, onglet Scène.", "Danse devant un public : UriStar, onglet Scène.", "Prends des photos pour les autres : UriStar, onglet Scène."
        };
        static readonly Dictionary<string, string> EventIcons = new Dictionary<string, string>
        {
            { "delestage", "coupure" }, { "pluie", "pluie" }, { "eau", "hygiene" }, { "ecolage", "etudes" }, { "funerailles", "coeur" },
            { "mariage", "fete" }, { "tontine", "tontine" }, { "match", "trophee" }, { "arnaque", "alerte" }, { "riz", "courses" },
            { "plat", "repas" }, { "proprietaire", "maison" }, { "salubrite", "menage" }, { "independance", "drapeau" }, { "fin_annee", "cadeau" },
            { LifeEvents.Wedding, "fete" }, { LifeEvents.Dispute, "alerte" }, { LifeEvents.MovingIn, "maison" },
            { "coeur_orage", "alerte" }, { "coeur_mairie", "fete" },
        };

        const float WindowHeight = 856f, ContentTop = 112f, Pad = 20f;
        const float ContentHeight = WindowHeight - ContentTop - Pad;
        const float RowHeight = 98f, RowGap = 6f;

        /// <summary>Une ligne de la liste, et la fiche qui s'ouvre à côté quand on la touche.</summary>
        sealed class Entry
        {
            public string Picture, Title, Line, Price;
            public bool IsLocked, IsMine;
            public Action<Transform, float> ShowDetail;
        }

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform shade;
        readonly Action openMap;

        public bool IsOpen => shade.gameObject.activeSelf;

        /// <summary>Ouvre les questions du cours.</summary>
        public Action OnLesson;

        /// <summary>Événement affiché, ou null.</summary>
        public LifeEvent Event { get; private set; }

        public Sheet(RectTransform parent, OnlineClient client, Action openMap)
        {
            this.client = client;
            world = client.World;
            this.openMap = openMap;
            shade = Ui.Fill(parent, "Voile");
            shade.offsetMin = Vector2.one * -200f;
            shade.offsetMax = Vector2.one * 200f;
            shade.gameObject.AddComponent<Image>().color = Ui.Veil;
            shade.gameObject.SetActive(false);
        }

        public void Close()
        {
            Event = null;
            Ui.Clear(shade);
            shade.gameObject.SetActive(false);
        }

        RectTransform Open(Vector2 size)
        {
            Close();
            shade.gameObject.SetActive(true);
            shade.SetAsLastSibling();
            return Ui.Anchored(shade, Vector2.one * 0.5f, Vector2.zero, size, Ui.Window);
        }

        /// <summary>Ce que l'on peut dépenser : le liquide, et le solde La Vague quand il y en a un.</summary>
        string Pockets => world.Wave.Balance > 0 ? $"Avec La Vague : {Ui.Money(world.Wealth)}" : $"En poche : {Ui.Money(world.Money)}";

        static float WindowWidth => Mathf.Min(1380f, Ui.Width - 2f * Ui.Margin);
        static float ContentWidth => WindowWidth - 2f * Pad;

        /// <summary>Fenêtre à onglets : on passe des sorties au travail ou au budget sans la refermer.</summary>
        RectTransform OpenTab(int tab, string subtitle)
        {
            RectTransform panel = Open(new Vector2(WindowWidth, WindowHeight));
            const float step = 186f;
            void AddTab(int index, string label, string icon, Action open) =>
                Ui.Tab(panel, new Rect(Pad + index * step, 14f, step - 8f, 88f), label, tab == index, open, icon);
            AddTab(0, "Sorties", "sortie", ShowActivities);
            AddTab(1, "Travail", "travail", ShowJobs);
            AddTab(2, "Études", "etudes", ShowStudies);
            AddTab(3, "Budget", "argent", ShowBudget);
            float left = Pad + 4f * step;
            Ui.Label(panel, new Rect(left, 14f, WindowWidth - left - 124f, 88f), subtitle, Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            Ui.CloseButton(panel, WindowWidth, Close);
            return panel;
        }

        /// <summary>Liste à gauche, fiche du choix en cours à droite.</summary>
        void ShowList(int tab, string subtitle, List<Entry> entries, int current)
        {
            RectTransform panel = OpenTab(tab, subtitle);
            float listWidth = Mathf.Floor(ContentWidth * 0.52f), detailWidth = ContentWidth - listWidth - 16f;
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, ContentTop, listWidth, ContentHeight), new Vector2(listWidth, entries.Count * (RowHeight + RowGap)));
            Transform detail = Ui.Box(panel, new Rect(Pad + listWidth + 16f, ContentTop, detailWidth, ContentHeight), Ui.Card).transform;
            var rows = new List<Image>();

            void Select(int index)
            {
                for (int i = 0; i < rows.Count; i++) rows[i].color = i == index ? Daylight.Track : Color.clear;
                Ui.Clear(detail);
                entries[index].ShowDetail(detail, detailWidth);
            }

            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                Entry entry = entries[i];
                Image row = Ui.Box(list, new Rect(0f, i * (RowHeight + RowGap), listWidth, RowHeight), Color.clear);
                Ui.MakeClickable(row, () => Select(index));
                rows.Add(row);
                Ui.Picture(row.transform, new Rect(12f, 9f, 80f, 80f), entry.Picture, entry.IsLocked);
                Ui.Label(row.transform, new Rect(110f, 10f, listWidth - 124f, 44f), entry.Title, 29, entry.IsLocked ? Ui.Muted : Color.white);
                Ui.Label(row.transform, new Rect(110f, 52f, listWidth - 320f, 38f), entry.Line, Ui.Small, Ui.Muted);
                Ui.Label(row.transform, new Rect(listWidth - 206f, 50f, 190f, 40f), entry.Price, Ui.Body,
                    entry.IsLocked ? Ui.Warning : entry.IsMine ? Ui.Gain : Color.white, TextAnchor.MiddleRight);
            }
            Select(current);
        }

        /// <summary>Haut de la fiche : image, titre et texte.</summary>
        static void AddHead(Transform detail, float width, string picture, string title, string text)
        {
            Ui.Picture(detail, new Rect((width - 220f) / 2f, 12f, 220f, 180f), picture);
            Ui.Label(detail, new Rect(28f, 200f, width - 56f, 52f), title, 38);
            Ui.Label(detail, new Rect(28f, 256f, width - 56f, 96f), text, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
        }

        /// <summary>Petite case d'une fiche : ce que le choix rapporte ou demande.</summary>
        static void AddTile(Transform detail, float width, int index, int perRow, string icon, string value, string label, Color color)
        {
            float tileWidth = (width - 56f - (perRow - 1) * 10f) / perRow;
            Transform tile = Ui.Box(detail, new Rect(28f + index % perRow * (tileWidth + 10f), 360f + index / perRow * 108f, tileWidth, 98f), Ui.Card).transform;
            Ui.Icon(tile, new Rect(16f, 14f, 32f, 32f), icon);
            Ui.Label(tile, new Rect(56f, 8f, tileWidth - 60f, 44f), value, 30, color);
            Ui.Label(tile, new Rect(16f, 54f, tileWidth - 20f, 36f), label, Ui.Small, Ui.Muted);
        }

        /// <summary>Bouton du bas de la fiche. Quand c'est impossible, il dit pourquoi.</summary>
        static void AddAction(Transform detail, float width, string label, string price, string problem, Action onClick)
        {
            var area = new Rect(28f, ContentHeight - 124f, width - 56f, 100f);
            if (problem != null)
            {
                Image locked = Ui.Button(detail, area, null, Ui.Disabled, null);
                Ui.Icon(locked.transform, new Rect(24f, 32f, 36f, 36f), "cadenas", Ui.Warning);
                Ui.Label(locked.transform, new Rect(78f, 0f, area.width - 92f, 100f), problem, Ui.Body, Ui.Warning);
                return;
            }
            if (price.Length == 0)
            {
                Ui.Button(detail, area, label, Ui.Accent, onClick, Ui.Heading);
                return;
            }
            Image button = Ui.Button(detail, area, null, Ui.Accent, onClick);
            Ui.Label(button.transform, new Rect(28f, 0f, 220f, 100f), label, Ui.Heading, Ui.Ink);
            Ui.Label(button.transform, new Rect(200f, 0f, area.width - 228f, 100f), price, Ui.Body, Ui.Ink, TextAnchor.MiddleRight);
        }

        public void ShowActivities()
        {
            var entries = new List<Entry>();
            foreach (Activity activity in Activity.All)
            {
                string problem = world.WhyCannotDo(activity);
                int missing = activity.Cost - world.Money;
                if (missing > 0) problem = $"Il te manque {Ui.Money(missing)}";
                string cost = activity.Cost > 0 ? Ui.Money(activity.Cost) : "Gratuit";
                entries.Add(new Entry
                {
                    Picture = activity.Id, Title = activity.Name, Line = LengthOf(activity), Price = cost, IsLocked = problem != null,
                    ShowDetail = (detail, width) =>
                    {
                        AddHead(detail, width, activity.Id, activity.Name, activity.Description);
                        AddEffects(detail, width, activity);
                        AddAction(detail, width, activity.IsLesson ? "Commencer" : "Y aller", $"{cost} · {LengthOf(activity)}", problem, () =>
                        {
                            Close();
                            client.Do(ActionKind.DoActivity, activity.Id);
                        });
                    },
                });
            }
            ShowList(0, $"En poche : {Ui.Money(world.Money)}\n{world.Provisions} repas en réserve", entries, 0);
        }

        static void AddEffects(Transform detail, float width, Activity activity)
        {
            int count = 0;
            void Effect(string icon, string label, float amount)
            {
                if (amount == 0f) return;
                AddTile(detail, width, count++, 3, icon, (amount > 0f ? "+" : "−") + Mathf.Abs(amount).ToString("0"), label, amount > 0f ? Ui.Gain : Ui.Warning);
            }
            Effect("faim", "Faim", activity.Hunger);
            Effect("energie", "Énergie", activity.Energy);
            Effect("hygiene", "Hygiène", activity.Hygiene);
            Effect("loisirs", "Loisirs", activity.Fun);
            Effect("social", "Social", activity.Social);
            Effect("courses", "Repas", activity.Provisions);
        }

        public void ShowJobs()
        {
            var entries = new List<Entry>();
            int current = 0;
            foreach (Job job in Job.All)
            {
                bool isMine = world.Job == job;
                if (job.IsIllegal && client.Town == Town.Youth) continue;
                if (isMine) current = entries.Count;
                string problem = isMine ? null : world.WhyCannotTake(job);
                if (problem != null && world.Funds < job.Investment && HasCraft(job)) problem = $"Il te manque {Ui.Money(job.Investment - world.Funds)}";
                int pay = world.PayFor(job, isMine ? world.JobLevel : 1);
                int fare = 2 * world.City.Fare(world.Commune.Id, job.CommuneId);
                string commune = world.City.Find(job.CommuneId).Name;
                string picture = PictureOf(job);
                entries.Add(new Entry
                {
                    Picture = picture, Title = job.Name, Line = isMine ? "Ton poste" : NeedOf(job) ?? commune, Price = Ui.Money(pay), IsLocked = problem != null, IsMine = isMine,
                    ShowDetail = (detail, width) =>
                    {
                        string level = job.IsIllegal ? "Risque de prison : on y perd tout son liquide."
                            : job.ExamFee > 0 ? $"Concours à {Ui.Money(job.ExamFee)}, {world.ExamChance * 100:0} % de chances."
                            : job.Craft != null ? $"{Skills.NameOf(job.Craft.Value)} niveau {job.CraftLevel} demandé ; ce travail la fait monter."
                            : job.Field == null ? job.Required > Education.Bac ? $"Diplôme demandé : {Degree.Of(job.Required).Name}, toutes filières." : "Le bac suffit." : $"Diplôme demandé : {Degree.Of(job.Required).Name}, {job.Field.Name}.";
                        ShowGuide(detail, width, job, picture, $"{(commune == "Plateau" ? "Au" : "À")} {commune}. {level}" + (job.PaidDaily ? " Payé chaque soir." : ""), pay, fare, isMine);
                        if (isMine)
                        {
                            Ui.Badge(detail, new Rect(28f, ContentHeight - 124f, width - 56f, 100f), Promotion.IsEarned(job) && world.JobLevel < Job.MaxLevel ? $"{Promotion.TitleOf(job, world.JobLevel)} : {world.Merits} sur {Promotion.MissionsFor(world.JobLevel)} missions avant la promotion" : $"{Promotion.TitleOf(job, world.JobLevel)}, échelon {world.JobLevel} sur {Job.MaxLevel}", Ui.Card);
                            return;
                        }
                        AddAction(detail, width, job.ExamFee > 0 ? "Concours" : "Accepter", job.ExamFee > 0 ? Ui.Money(job.ExamFee) : "", problem, () =>
                        {
                            Close();
                            client.Do(ActionKind.TakeJob, job.Id);
                        });
                    },
                });
            }
            // Ce qui est ouvert d'abord ; l'ordre du catalogue est gardé dans chaque moitié.
            Entry chosen = entries[current];
            var sorted = new List<Entry>(entries.FindAll(entry => !entry.IsLocked));
            sorted.AddRange(entries.FindAll(entry => entry.IsLocked));
            ShowList(1, $"{Pockets}\nNiveau : {Degree.Of(world.Education).Name}", sorted, sorted.IndexOf(chosen));
        }

        /// <summary>La fiche d'un métier défile : ce qu'il est, ce qu'il rapporte, puis ce qu'il faut faire, pas à pas.</summary>
        void ShowGuide(Transform detail, float width, Job job, string picture, string need, int pay, int fare, bool isMine)
        {
            const float left = 24f, numberSize = 44f;
            float inside = width - 2f * left;
            RectTransform page = Ui.Scroll(detail, new Rect(0f, 8f, width, ContentHeight - 140f), new Vector2(width, ContentHeight));
            Ui.Picture(page, new Rect(left, 4f, 120f, 110f), picture);
            Ui.Fit(Ui.Label(page, new Rect(left + 136f, 4f, inside - 136f, 46f), job.Name, 36));
            float facts = Mathf.Max(126f, 58f + Write(page, new Rect(left + 136f, 50f, inside - 136f, 40f), JobGuide.Of(job), Ui.Muted)), y = facts + 106f;
            Fact(0, "argent", Ui.Money(pay), "par mois", Ui.Gain);
            Fact(1, "horloge", $"{job.StartHour}h-{job.EndHour}h", "horaires", Color.white);
            Fact(2, "carte", fare > 0 ? Ui.Money(fare) : "Gratuit", "trajet", fare > 0 ? Ui.Warning : Color.white);
            if (!isMine) y += Write(page, new Rect(left, y, inside, 40f), need, Ui.Muted) + 14f;
            Ui.Label(page, new Rect(left, y, inside, 44f), "Ce qu'il faut faire", 30);
            y += 52f;
            List<string> steps = JobGuide.Steps(job, isMine, Duty.Of(job) == DutyKind.Law && client.Town == Town.Youth ? DutyKind.None : Duty.Of(job));
            for (int i = 0; i < steps.Count; i++)
            {
                Ui.Badge(page, new Rect(left, y, numberSize, numberSize), (i + 1).ToString(), Ui.Accent);
                y += Mathf.Max(numberSize, Write(page, new Rect(left + numberSize + 14f, y + 4f, inside - numberSize - 14f, 40f), steps[i], Color.white)) + 18f;
            }
            page.sizeDelta = new Vector2(width, y + 10f);

            void Fact(int index, string icon, string value, string label, Color color)
            {
                float third = (inside - 20f) / 3f;
                Transform tile = Ui.Box(page, new Rect(left + index * (third + 10f), facts, third, 92f), Ui.Card).transform;
                Ui.Icon(tile, new Rect(12f, 14f, 28f, 28f), icon);
                Ui.Fit(Ui.Label(tile, new Rect(48f, 8f, third - 56f, 42f), value, 28, color));
                Ui.Label(tile, new Rect(14f, 50f, third - 18f, 34f), label, Ui.Small, Ui.Muted);
            }
        }

        /// <summary>Un texte sur autant de lignes qu'il faut ; renvoie sa hauteur.</summary>
        static float Write(Transform parent, Rect area, string text, Color color)
        {
            Text label = Ui.Label(parent, area, text, Ui.Small, color, TextAnchor.UpperLeft);
            float tall = label.preferredHeight;
            label.rectTransform.sizeDelta = new Vector2(area.width, tall);
            return tall;
        }

        /// <summary>Sert aussi à UriJob, dans le téléphone.</summary>
        internal static string PictureOf(Job job) => job.Field != null ? job.Field.Picture : JobPictures.TryGetValue(job.Id, out string own) ? own : "travail";
        internal static string AdviceFor(Skill skill) => SkillAdvice[(int)skill];

        bool HasCraft(Job job) => job.Craft == null || world.Skills.Level(job.Craft.Value) >= job.CraftLevel;

        /// <summary>Ce qu'un métier demande, en deux mots ; null si le bac suffit.</summary>
        static string NeedOf(Job job)
        {
            if (job.IsIllegal) return "Illégal, sans diplôme";
            if (job.ExamFee > 0) return "Sur concours";
            if (job.Craft != null) return $"{Skills.NameOf(job.Craft.Value)}, niveau {job.CraftLevel}";
            return job.Field == null ? job.Required > Education.Bac ? $"{Degree.Of(job.Required).Name}, toutes filières" : null : $"{Degree.Of(job.Required).Name}, {job.Field.Name}";
        }

        /// <summary>L'université : une filière par ligne, et ses quatre diplômes sur la fiche.</summary>
        public void ShowStudies()
        {
            var entries = new List<Entry>();
            int current = 0;
            foreach (StudyField field in StudyField.All)
            {
                Education level = world.LevelIn(field);
                bool isMine = world.StudyField == field && world.Study != null;
                if (isMine) current = entries.Count;
                Degree next = Degree.After(level);
                string line = isMine ? $"{world.Study.Name} : cours {world.LessonsDone} sur {world.Study.Lessons}"
                    : level > Education.Bac ? $"{Degree.Of(level).Name} obtenu" : $"4 diplômes, {Job.CountFor(field)} métiers";
                entries.Add(new Entry
                {
                    Picture = field.Picture, Title = field.Name, Line = line, IsMine = isMine,
                    Price = isMine ? "Inscrit" : next != null ? Ui.Money(next.Price) : "Terminé",
                    ShowDetail = (detail, width) => ShowField(detail, width, field, next, isMine),
                });
            }
            for (int i = 0; i < Skills.Count; i++)
            {
                var skill = (Skill)i;
                entries.Add(new Entry
                {
                    Picture = SkillPictures[i], Title = Skills.NameOf(skill), Line = "En pratiquant", Price = $"Niveau {world.Skills.Level(skill)}",
                    ShowDetail = (detail, width) => ShowSkill(detail, width, skill),
                });
            }
            ShowList(2, $"{Pockets}\nNiveau : {Degree.Of(world.Education).Name}", entries, current);
        }

        void ShowSkill(Transform detail, float width, Skill skill)
        {
            int level = world.Skills.Level(skill);
            AddHead(detail, width, SkillPictures[(int)skill], Skills.NameOf(skill), SkillAdvice[(int)skill]);
            Ui.Label(detail, new Rect(28f, 330f, width - 56f, 40f), level == Skills.MaxLevel ? "Niveau 10, le plus haut" : $"Niveau {level}, vers le {level + 1}", Ui.Small);
            Ui.Bar(detail, new Rect(28f, 374f, width - 56f, 24f), world.Skills.Progress(skill), Ui.Accent);
            float y = 420f;
            foreach (Job job in Job.All)
            {
                if (job.Craft != skill) continue;
                bool isOpen = level >= job.CraftLevel;
                Image row = Ui.Box(detail, new Rect(20f, y, width - 40f, 96f), Ui.Card);
                Ui.Icon(row.transform, new Rect(18f, 28f, 40f, 40f), isOpen ? "ok" : "cadenas", isOpen ? Ui.Gain : Ui.Muted);
                Ui.Label(row.transform, new Rect(76f, 6f, width - 140f, 44f), job.Name, Ui.Body, isOpen ? Color.white : Ui.Muted);
                Ui.Label(row.transform, new Rect(76f, 50f, width - 140f, 38f), $"Niveau {job.CraftLevel}, {Ui.Money(job.MonthlyPay)} par mois", Ui.Small, Ui.Muted);
                y += 106f;
            }
        }

        /// <summary>Le premier métier que ce diplôme ouvre, et combien d'autres.</summary>
        static string NamesFor(StudyField field, Education level)
        {
            int others = Job.CountFor(field, level) - 1;
            return Job.For(field, level).Name + (others > 0 ? $", +{others}" : "");
        }

        /// <summary>On quitte sa formation quand on veut, mais l'inscription n'est pas remboursée : on le redit avant.</summary>
        void ShowQuitStudy(Transform detail, float width, StudyField field)
        {
            if (world.Study == null) return;
            AddHead(detail, width, field.Picture, "Te désinscrire ?", $"{world.Study.Name}, {field.Name}. Tes diplômes déjà obtenus restent à toi, mais ces cours seront perdus.");
            AddTile(detail, width, 0, 2, "argent", "0 F rendu", $"Payé : {Ui.Money(world.Study.Price)}", Ui.Warning);
            AddTile(detail, width, 1, 2, "etudes", $"{world.LessonsDone} sur {world.Study.Lessons}", "cours perdus", Ui.Warning);
            Ui.Button(detail, new Rect(28f, ContentHeight - 232f, width - 56f, 96f), "Rester inscrit", Ui.Accent, ShowStudies, Ui.Heading);
            Ui.Button(detail, new Rect(28f, ContentHeight - 124f, width - 56f, 96f), "Me désinscrire", Ui.Red, () =>
            {
                Close();
                client.Do(ActionKind.QuitStudy);
            }, Ui.Heading);
        }

        void ShowField(Transform detail, float width, StudyField field, Degree next, bool isStudying)
        {
            Ui.Label(detail, new Rect(28f, 16f, width - 56f, 52f), field.Name, 38);
            Ui.Label(detail, new Rect(28f, 68f, width - 56f, 40f), field.Description, Ui.Small, Ui.Muted);
            for (int i = 1; i < Degree.All.Count; i++)
            {
                Degree degree = Degree.All[i];
                bool isDone = degree.Level <= world.LevelIn(field), isNext = degree == next;
                Image row = Ui.Box(detail, new Rect(20f, 122f + (i - 1) * 116f, width - 40f, 106f), isNext ? new Color(1f, 1f, 1f, 0.16f) : Ui.Card);
                Ui.Icon(row.transform, new Rect(18f, 33f, 40f, 40f), isDone ? "ok" : isNext ? "etudes" : "cadenas", isDone ? Ui.Gain : isNext ? Ui.GoldEdge : Ui.Muted);
                Color tint = isDone || isNext ? Color.white : Ui.Muted;
                Ui.Label(row.transform, new Rect(76f, 8f, width - 330f, 46f), degree.Name, 30, tint);
                bool isCurrent = isStudying && isNext;
                Ui.Label(row.transform, new Rect(76f, 54f, width - (isCurrent ? 340f : width < 580f ? 190f : 300f), 42f), NamesFor(field, degree.Level), Ui.Small, Ui.Muted);
                if (isCurrent)
                {
                    Ui.Button(row.transform, new Rect(width - 258f, 7f, 210f, Ui.Touch), "Se désinscrire", Ui.Card, () =>
                    {
                        Ui.Clear(detail);
                        ShowQuitStudy(detail, width, field);
                    }, Ui.Small);
                    continue;
                }
                Ui.Label(row.transform, new Rect(width - 260f, 8f, 202f, 46f), isDone ? "Obtenu" : Ui.Money(degree.Price), Ui.Small, isDone ? Ui.Gain : tint, TextAnchor.MiddleRight);
                Ui.Label(row.transform, new Rect(width - 260f, 54f, 202f, 42f), width < 580f ? $"+{degree.Bonus} %" : degree.Bonus == 100 ? "Salaire doublé" : $"Salaire +{degree.Bonus} %", Ui.Small, Ui.Gain, TextAnchor.MiddleRight);
            }
            if (isStudying)
            {
                if (world.Quiz.IsOpen)
                {
                    AddAction(detail, width, "Répondre", $"Question {world.Quiz.Step} sur {world.Quiz.Count}", null, () =>
                    {
                        Close();
                        OnLesson?.Invoke();
                    });
                    return;
                }
                Activity lesson = Activity.Find(Activity.Course);
                AddAction(detail, width, world.Quiz.IsFinal ? "L'examen" : "Le cours", $"{world.LessonsDone} sur {world.Study.Lessons} · {world.Quiz.Count} questions", world.WhyCannotDo(lesson), () =>
                {
                    Close();
                    client.Do(ActionKind.DoActivity, lesson.Id);
                });
                return;
            }
            string problem = world.WhyCannotEnroll(field);
            if (next != null && world.Study == null && next.Price > world.Funds) problem = $"Il te manque {Ui.Money(next.Price - world.Funds)}";
            AddAction(detail, width, "S'inscrire", next != null ? $"{next.Name} · {next.Lessons} cours" : "", problem, () =>
            {
                Close();
                client.Do(ActionKind.Enroll, "", field.Index);
            });
        }

        public void ShowBudget()
        {
            RectTransform panel = OpenTab(3, Pockets);
            float width = ContentWidth / 2f - 8f;
            const float height = ContentHeight;

            Transform bills = Ui.Box(panel, new Rect(Pad, ContentTop, width, height), Ui.Card).transform;
            Ui.Label(bills, new Rect(28f, 14f, width - 56f, 54f), "À payer en fin de mois", 32);
            float y = 84f;
            void Line(string label, string value, Color? color = null, int size = 26)
            {
                Ui.Label(bills, new Rect(28f, y, width - 210f, 48f), label, size, color ?? Ui.Muted);
                Ui.Label(bills, new Rect(width - 218f, y, 190f, 48f), value, size, color, TextAnchor.MiddleRight);
                y += 52f;
            }
            Line("Loyer", world.Rent > 0 ? Ui.Money(world.Rent) : "Hébergé");
            Line("Électricité", Ui.Money(world.PowerCharge));
            Line("Eau", Ui.Money(world.WaterCharge));
            if (world.Household.Contribution > 0) Line("Part de ta maisonnée", "- " + Ui.Money(world.Household.Contribution), Ui.Gain);
            // Payé à part, sur La Vague : hors du total.
            if (client.FlatmateId.Length > 0) Line(client.IsFlatHost ? "Loyer partagé, reçu à part" : "Loyer partagé, payé à part", Ui.Money(client.FlatShare), client.IsFlatHost ? Ui.Gain : (Color?)null);
            foreach (SaveData.CarState car in world.Garage.All())
                if (car.loanPayment > 0) Line($"Crédit auto, encore {car.loanMonths} mois", Ui.Money(car.loanPayment));
            if (world.Tontine.IsActive) Line($"Tontine, tour {world.Tontine.RoundsDone + 1} sur {Tontine.Members}", Ui.Money(Tontine.Contribution));
            Hospital hospital = world.Hospital;
            if (hospital.Debt > 0) Line("Hôpital, ce mois-ci", Ui.Money(hospital.Instalment));
            if (world.Debt > 0) Line("Impayés", Ui.Money(world.Debt), Ui.Warning);
            int total = world.MonthlyCharges + world.Debt;
            y += 8f;
            Ui.Box(bills, new Rect(28f, y, width - 56f, 3f), new Color(1f, 1f, 1f, 0.2f), "_rond");
            y += 10f;
            Line("Total", Ui.Money(total), Color.white, 32);

            // La réponse que le joueur vient chercher : est-ce que ça passe ?
            int left = world.Funds - total;
            y += 14f;
            if (total > 0) Ui.Bar(bills, new Rect(28f, y, width - 56f, 24f), world.Funds / (float)total, left >= 0 ? Ui.Accent : Ui.Level(0f));
            y += 36f;
            Ui.Label(bills, new Rect(28f, y, width - 56f, 48f), left >= 0 ? $"Il te restera {Ui.Money(left)}" : $"Il te manque {Ui.Money(-left)}", Ui.Body,
                left >= 0 ? Ui.Gain : Ui.Warning);
            if (hospital.Debt > 0)
            {
                bool canPay = world.Funds >= hospital.Debt;
                Ui.Button(bills, new Rect(28f, height - 118f, width - 56f, Ui.Touch), $"Payer l'hôpital, {Ui.Money(hospital.Debt)}", canPay ? Ui.Accent : Ui.Disabled,
                    canPay ? () => { client.Do(ActionKind.PayHospital); Close(); } : (Action)null, Ui.Body);
            }
            else Ui.Label(bills, new Rect(28f, height - 172f, width - 56f, 160f),
                world.IsOwner ? $"Un mois dure {GameClock.MonthLength}. Après deux mois impayés, le courant est coupé."
                    : $"Un mois dure {GameClock.MonthLength}. Après deux mois impayés, le propriétaire reprend le logement.", Ui.Small, Ui.Muted, TextAnchor.LowerLeft);

            Transform home = Ui.Box(panel, new Rect(Pad + width + 16f, ContentTop, width, height), Ui.Card).transform;
            Ui.Label(home, new Rect(28f, 14f, width - 56f, 54f), Mansions.Label(world.Housing, world.Parts), 32);
            string place = world.Commune.Name + (world.Deposit > 0 ? $" · caution {Ui.Money(world.Deposit)}" : "");
            Ui.Label(home, new Rect(28f, 64f, width - 56f, 44f), place, Ui.Small, Ui.Muted);
            void Gauge(float top, string icon, string label, string value, float amount)
            {
                Ui.Icon(home, new Rect(28f, top + 4f, 44f, 44f), icon);
                Ui.Label(home, new Rect(90f, top, width - 260f, 46f), label, 26);
                Ui.Label(home, new Rect(width - 188f, top, 160f, 46f), value, 26, Ui.Muted, TextAnchor.MiddleRight);
                Ui.Bar(home, new Rect(90f, top + 50f, width - 118f, 18f), amount, Ui.Level(amount * 100f));
            }
            Gauge(128f, "gaz", "Gaz", $"{world.GasPercent} %", world.GasPercent / 100f);
            Gauge(222f, "courses", "Provisions", $"{world.Provisions} repas", world.Provisions / 10f);
            int friends = world.Neighbours.FriendCount;
            Gauge(316f, "groupe", "Voisins", friends > 0 ? $"{friends} ami{(friends > 1 ? "s" : "")}" : world.Neighbours.Closest.LevelLabel, world.Neighbours.Closest.Friendship / Bond.Max);
            bool canBuyGas = world.Funds >= World.GasPrice && world.GasPercent < 100;
            Ui.Button(home, new Rect(28f, height - 232f, width - 56f, 96f), $"Changer le gaz, {Ui.Money(World.GasPrice)}",
                canBuyGas ? Ui.Card : Ui.Disabled, canBuyGas ? () => { client.Do(ActionKind.BuyGas); Close(); } : (Action)null, Ui.Body, "gaz");
            Ui.Button(home, new Rect(28f, height - 122f, width - 56f, 96f), "Déménager", Ui.Accent, () => { Close(); openMap(); }, Ui.Body, "carte");
        }

        public void ShowEvent(LifeEvent lifeEvent)
        {
            const float width = 940f, choiceHeight = 100f, choiceGap = 14f, choicesTop = 316f;
            RectTransform panel = Open(new Vector2(width, choicesTop + lifeEvent.Choices.Length * (choiceHeight + choiceGap) + 14f));
            Event = lifeEvent;
            Ui.Box(panel, new Rect(36f, 32f, 116f, 116f), new Color(1f, 1f, 1f, 0.14f), "_rond");
            Ui.Icon(panel, new Rect(63f, 59f, 62f, 62f), EventIcons.TryGetValue(lifeEvent.Id, out string icon) ? icon : "coeur");
            Ui.Label(panel, new Rect(176f, 32f, width - 200f, 116f), world.Quarter.Fill(lifeEvent.Title), Ui.Title);
            Ui.Label(panel, new Rect(44f, 168f, width - 88f, 136f), world.Quarter.Fill(lifeEvent.Text), 29, Ui.Muted, TextAnchor.UpperLeft);
            for (int i = 0; i < lifeEvent.Choices.Length; i++)
            {
                int index = i;
                EventChoice choice = lifeEvent.Choices[i];
                bool affordable = choice.Cost <= world.Money;
                Image button = Ui.Button(panel, new Rect(36f, choicesTop + i * (choiceHeight + choiceGap), width - 72f, choiceHeight), null,
                    affordable ? Ui.Card : Ui.Disabled, affordable ? () => { Close(); client.Do(ActionKind.AnswerEvent, lifeEvent.Id, index); } : (Action)null);
                Ui.Label(button.transform, new Rect(28f, 0f, width - 270f, choiceHeight), world.Quarter.Fill(choice.Label), 27, affordable ? Color.white : Ui.Muted);
                Ui.Label(button.transform, new Rect(width - 240f, 0f, 144f, choiceHeight), choice.Cost > 0 ? Ui.Money(choice.Cost) : "Gratuit", 27,
                    !affordable ? Ui.Warning : choice.Cost > 0 ? Color.white : Ui.Gain, TextAnchor.MiddleRight);
            }
        }

        string LengthOf(Activity activity) => !activity.IsLesson ? Duration(activity.Minutes) : world.Study != null ? $"{world.Quiz.Count} questions" : "Questions";

        static string Duration(float minutes) =>
            minutes < 60f ? $"{minutes:0} min" : minutes % 60f == 0f ? $"{minutes / 60f:0} h" : $"{(int)minutes / 60} h {minutes % 60f:00}";
    }
}
