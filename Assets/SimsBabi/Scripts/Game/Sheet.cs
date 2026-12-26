using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Fenêtres centrales : sorties, travail, budget et événements.</summary>
    public sealed class Sheet
    {
        static readonly Dictionary<string, string> ActivityIcons = new Dictionary<string, string>
        {
            { "garba", "repas" }, { "marche", "courses" }, { "maquis", "loisirs" }, { "football", "trophee" },
            { "bassam", "sortie" }, { "cours", "etudes" }, { "appel", "telephone" },
        };
        static readonly Dictionary<string, string> EventIcons = new Dictionary<string, string>
        {
            { "delestage", "coupure" }, { "pluie", "pluie" }, { "eau", "hygiene" }, { "ecolage", "etudes" }, { "funerailles", "coeur" },
            { "mariage", "fete" }, { "tontine", "tontine" }, { "match", "trophee" }, { "arnaque", "alerte" }, { "riz", "courses" },
            { "plat", "repas" }, { "proprietaire", "maison" }, { "salubrite", "menage" }, { "independance", "drapeau" }, { "fin_annee", "cadeau" },
        };

        // Au-delà, deux colonnes de cartes ; en dessous (tablette), une seule.
        const float TwoColumnsWidth = 1100f;
        const float RailWidth = 216f, HeaderHeight = 116f, WindowHeight = 860f, CardHeight = 172f;

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform shade;
        readonly Action openMap;

        public bool IsOpen => shade.gameObject.activeSelf;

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
            shade.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.06f, 0.1f, 0.55f);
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

        static float WindowWidth => Mathf.Min(1520f, Ui.Width - 2f * Ui.Margin);
        static float ContentWidth => WindowWidth - RailWidth - 20f;

        /// <summary>Fenêtre à onglets : on passe des sorties au travail ou au budget sans la refermer.</summary>
        RectTransform OpenTab(int tab, string title, string subtitle)
        {
            RectTransform panel = Open(new Vector2(WindowWidth, WindowHeight));
            AddTab(panel, 0, tab, "Sorties", "sortie", ShowActivities);
            AddTab(panel, 1, tab, "Travail", "travail", ShowJobs);
            AddTab(panel, 2, tab, "Budget", "maison", ShowBudget);
            Ui.Label(panel, new Rect(RailWidth + 12f, 14f, 320f, 88f), title, Ui.Title);
            Ui.Label(panel, new Rect(RailWidth + 300f, 14f, WindowWidth - RailWidth - 440f, 88f), subtitle, Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            Ui.CloseButton(panel, WindowWidth, Close);
            return panel;
        }

        static void AddTab(RectTransform panel, int index, int current, string label, string icon, Action show)
        {
            bool isCurrent = index == current;
            Image tab = Ui.Box(panel, new Rect(16f, 16f + index * 156f, RailWidth - 32f, 144f), isCurrent ? Ui.Accent : Ui.Card);
            Ui.MakeClickable(tab, show);
            Color tint = isCurrent ? Color.white : Ui.Muted;
            Ui.Icon(tab.transform, new Rect(62f, 18f, 60f, 60f), icon, tint);
            Ui.Label(tab.transform, new Rect(0f, 84f, RailWidth - 32f, 48f), label, Ui.Body, tint, TextAnchor.MiddleCenter);
        }

        static int Columns => ContentWidth >= TwoColumnsWidth ? 2 : 1;

        RectTransform OpenList(int tab, string title, string subtitle, int cards)
        {
            RectTransform panel = OpenTab(tab, title, subtitle);
            float height = (cards + Columns - 1) / Columns * (CardHeight + 12f);
            return Ui.Scroll(panel, new Rect(RailWidth, HeaderHeight, ContentWidth, WindowHeight - HeaderHeight - 12f), new Vector2(ContentWidth, height + 8f));
        }

        /// <param name="badge">Étiquette d'une carte déjà choisie, ou null.</param>
        static void AddCard(RectTransform list, int index, string icon, string title, string line, string price, string problem, Action onClick, string badge = null)
        {
            bool enabled = problem == null && badge == null;
            float width = ContentWidth / Columns - 12f;
            var area = new Rect(4f + index % Columns * (width + 12f), 4f + index / Columns * (CardHeight + 12f), width, CardHeight);
            Image card = Ui.Box(list, area, Ui.Card);
            Ui.MakeClickable(card, enabled ? onClick : null);
            Ui.Box(card.transform, new Rect(20f, 38f, 96f, 96f), badge != null ? Ui.Green : enabled ? Ui.Accent : Ui.Disabled, "_rond");
            Ui.Icon(card.transform, new Rect(42f, 60f, 52f, 52f), problem != null ? "cadenas" : icon);
            float textWidth = width - 152f;
            Ui.Label(card.transform, new Rect(136f, 10f, textWidth - (badge != null ? 160f : 0f), 46f), title, 30, problem != null ? Ui.Muted : Color.white);
            Ui.Label(card.transform, new Rect(136f, 54f, textWidth, 66f), line, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Label(card.transform, new Rect(136f, 120f, textWidth, 42f), problem ?? price, 27, problem != null ? Ui.Warning : Ui.Gain);
            if (badge == null) return;
            Ui.Badge(card.transform, new Rect(width - 168f, 10f, 156f, 42f), badge, Ui.Green);
            Ui.Outline(list, area, Ui.Green);
        }

        public void ShowActivities()
        {
            RectTransform list = OpenList(0, "Que faire ?", $"{world.Provisions} repas en réserve", Activity.All.Count);
            for (int i = 0; i < Activity.All.Count; i++)
            {
                Activity activity = Activity.All[i];
                string price = (activity.Cost > 0 ? Ui.Money(activity.Cost) : "Gratuit") + $" · {Duration(activity.Minutes)}";
                AddCard(list, i, ActivityIcons[activity.Id], activity.Name, activity.Description, price, world.WhyCannotDo(activity), () =>
                {
                    Close();
                    client.Do(ActionKind.DoActivity, activity.Id);
                });
            }
        }

        public void ShowJobs()
        {
            string subtitle = world.Job != null
                ? $"{world.Job.Name}, échelon {world.JobLevel} : {Ui.Money(world.Job.PayAtLevel(world.JobLevel))} par mois"
                : $"Niveau : {StartProfile.Label(world.Education)}";
            RectTransform list = OpenList(1, "Travail", subtitle, Job.All.Count);
            for (int i = 0; i < Job.All.Count; i++)
            {
                Job job = Job.All[i];
                int fare = 2 * world.City.Fare(world.Commune.Id, job.CommuneId);
                string line = $"{world.City.Find(job.CommuneId).Name}, {job.StartHour}h-{job.EndHour}h · trajet {Ui.Money(fare)}/jour"
                    + (job.Investment > 0 ? $"\nMise de départ : {Ui.Money(job.Investment)}" : "");
                bool isMine = world.Job == job;
                string problem = isMine ? null : world.WhyCannotTake(job);
                if (problem != null && world.Education >= job.Required) problem = $"Il te manque {Ui.Money(job.Investment - world.Money)}";
                AddCard(list, i, job.Investment > 0 ? "repas" : "travail", job.Name, line,
                    $"{Ui.Money(isMine ? job.PayAtLevel(world.JobLevel) : job.MonthlyPay)} par mois" + (job.PaidDaily ? ", payé au jour" : ""), problem, () =>
                    {
                        Close();
                        client.Do(ActionKind.TakeJob, job.Id);
                    }, isMine ? "Ton poste" : null);
            }
        }

        public void ShowBudget()
        {
            RectTransform panel = OpenTab(2, "Budget", $"En poche : {Ui.Money(world.Money)}");
            float width = ContentWidth / 2f - 8f;
            const float height = WindowHeight - HeaderHeight - 16f;

            Transform bills = Ui.Box(panel, new Rect(RailWidth, HeaderHeight, width, height), Ui.Card).transform;
            Ui.Label(bills, new Rect(28f, 14f, width - 56f, 54f), "À payer dimanche soir", 32);
            float y = 84f;
            void Line(string label, string value, Color? color = null, int size = 26)
            {
                Ui.Label(bills, new Rect(28f, y, width - 210f, 48f), label, size, color ?? Ui.Muted);
                Ui.Label(bills, new Rect(width - 218f, y, 190f, 48f), value, size, color, TextAnchor.MiddleRight);
                y += 52f;
            }
            Line("Loyer", world.Rent > 0 ? Ui.Money(world.Rent) : "Hébergé");
            Line("Eau et électricité", Ui.Money(world.UtilityBill));
            if (world.Tontine.IsActive) Line($"Tontine, tour {world.Tontine.RoundsDone + 1} sur {Tontine.Members}", Ui.Money(Tontine.Contribution));
            if (world.Debt > 0) Line("Impayés", Ui.Money(world.Debt), Ui.Warning);
            int total = world.MonthlyCharges + world.Debt;
            y += 8f;
            Ui.Box(bills, new Rect(28f, y, width - 56f, 3f), new Color(1f, 1f, 1f, 0.2f), "_rond");
            y += 10f;
            Line("Total", Ui.Money(total), Color.white, 32);

            // La réponse que le joueur vient chercher : est-ce que ça passe ?
            int left = world.Money - total;
            y += 14f;
            if (total > 0) Ui.Bar(bills, new Rect(28f, y, width - 56f, 24f), world.Money / (float)total, left >= 0 ? Ui.Green : Ui.Red);
            y += 36f;
            Ui.Label(bills, new Rect(28f, y, width - 56f, 48f), left >= 0 ? $"Il te restera {Ui.Money(left)}" : $"Il te manque {Ui.Money(-left)}", Ui.Body,
                left >= 0 ? Ui.Gain : Ui.Warning);
            Ui.Label(bills, new Rect(28f, height - 172f, width - 56f, 160f),
                "Un mois de jeu dure sept heures. Après deux mois impayés, le propriétaire reprend le logement.", Ui.Small, Ui.Muted, TextAnchor.LowerLeft);

            Transform home = Ui.Box(panel, new Rect(RailWidth + width + 16f, HeaderHeight, width, height), Ui.Card).transform;
            Ui.Label(home, new Rect(28f, 14f, width - 56f, 54f), Housing.Label(world.Housing), 32);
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
            Gauge(316f, "groupe", "Quartier", $"{world.Friendship:0} %", world.Friendship / 100f);
            bool canBuyGas = world.Money >= World.GasPrice && world.GasPercent < 100;
            Ui.Button(home, new Rect(28f, height - 232f, width - 56f, 96f), $"Changer le gaz, {Ui.Money(World.GasPrice)}",
                canBuyGas ? Ui.Accent : Ui.Disabled, canBuyGas ? () => { client.Do(ActionKind.BuyGas); Close(); } : (Action)null, Ui.Body, "gaz");
            Ui.Button(home, new Rect(28f, height - 122f, width - 56f, 96f), "Déménager", Ui.Green, () => { Close(); openMap(); }, Ui.Body, "carte");
        }

        public void ShowEvent(LifeEvent lifeEvent)
        {
            const float width = 940f, choiceHeight = 100f, choiceGap = 14f, choicesTop = 316f;
            RectTransform panel = Open(new Vector2(width, choicesTop + lifeEvent.Choices.Length * (choiceHeight + choiceGap) + 14f));
            Event = lifeEvent;
            Ui.Box(panel, new Rect(36f, 32f, 116f, 116f), Ui.Accent, "_rond");
            Ui.Icon(panel, new Rect(63f, 59f, 62f, 62f), EventIcons[lifeEvent.Id]);
            Ui.Label(panel, new Rect(176f, 32f, width - 200f, 116f), lifeEvent.Title, Ui.Title);
            Ui.Label(panel, new Rect(44f, 168f, width - 88f, 136f), lifeEvent.Text, 29, new Color(0.88f, 0.94f, 0.97f), TextAnchor.UpperLeft);
            for (int i = 0; i < lifeEvent.Choices.Length; i++)
            {
                int index = i;
                EventChoice choice = lifeEvent.Choices[i];
                bool affordable = choice.Cost <= world.Money;
                Image button = Ui.Button(panel, new Rect(36f, choicesTop + i * (choiceHeight + choiceGap), width - 72f, choiceHeight), null,
                    affordable ? Ui.Card : Ui.Disabled, affordable ? () => { Close(); client.Do(ActionKind.AnswerEvent, lifeEvent.Id, index); } : (Action)null);
                Ui.Label(button.transform, new Rect(28f, 0f, width - 270f, choiceHeight), choice.Label, 27, affordable ? Color.white : Ui.Muted);
                Ui.Label(button.transform, new Rect(width - 240f, 0f, 144f, choiceHeight), choice.Cost > 0 ? Ui.Money(choice.Cost) : "Gratuit", 27,
                    !affordable ? Ui.Warning : choice.Cost > 0 ? new Color(1f, 0.82f, 0.5f) : Ui.Gain, TextAnchor.MiddleRight);
            }
        }

        static string Duration(float minutes) =>
            minutes < 60f ? $"{minutes:0} min" : minutes % 60f == 0f ? $"{minutes / 60f:0} h" : $"{(int)minutes / 60} h {minutes % 60f:00}";
    }
}
