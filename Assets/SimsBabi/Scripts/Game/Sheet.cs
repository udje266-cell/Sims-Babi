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
            return Ui.Anchored(shade, Vector2.one * 0.5f, Vector2.zero, size, Ui.Panel);
        }

        RectTransform OpenList(string title, string subtitle, int cards)
        {
            RectTransform panel = Open(new Vector2(1180f, 780f));
            Ui.Label(panel, new Rect(36f, 18f, 500f, 64f), title, 40);
            Ui.Label(panel, new Rect(420f, 18f, 630f, 64f), subtitle, 24, Ui.Muted, TextAnchor.MiddleRight);
            Ui.Button(panel, new Rect(1084f, 18f, 72f, 64f), null, Ui.Card, Close, 26, "fermer");
            return Ui.Scroll(panel, new Rect(24f, 100f, 1132f, 656f), new Vector2(1132f, (cards + 1) / 2 * 162f));
        }

        static void AddCard(RectTransform list, int index, string icon, string title, string line, string price, string problem, Action onClick)
        {
            bool enabled = problem == null;
            Image card = Ui.Box(list, new Rect(index % 2 * 570f, index / 2 * 162f, 560f, 150f), Ui.Card);
            Ui.MakeClickable(card, enabled ? onClick : null);
            Ui.Box(card.transform, new Rect(18f, 33f, 84f, 84f), enabled ? Ui.Accent : Ui.Disabled, "_rond");
            Ui.Icon(card.transform, new Rect(38f, 53f, 44f, 44f), icon);
            Ui.Label(card.transform, new Rect(120f, 10f, 425f, 38f), title, 27);
            Ui.Label(card.transform, new Rect(120f, 48f, 425f, 56f), line, 20, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Label(card.transform, new Rect(120f, 106f, 425f, 34f), problem ?? price, 22,
                enabled ? new Color(0.55f, 0.92f, 0.68f) : new Color(1f, 0.6f, 0.5f));
        }

        public void ShowActivities()
        {
            RectTransform list = OpenList("Que faire ?", $"{world.Provisions} repas en réserve", Activity.All.Count);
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
            RectTransform list = OpenList("Travail", subtitle, Job.All.Count);
            for (int i = 0; i < Job.All.Count; i++)
            {
                Job job = Job.All[i];
                int fare = 2 * world.City.Fare(world.Commune.Id, job.CommuneId);
                string line = $"{world.City.Find(job.CommuneId).Name}, {job.StartHour}h-{job.EndHour}h · transport {Ui.Money(fare)} par jour"
                    + (job.Investment > 0 ? $"\nMise de départ : {Ui.Money(job.Investment)}" : "");
                string problem = world.Job == job ? "Ton poste actuel" : world.WhyCannotTake(job);
                AddCard(list, i, job.Investment > 0 ? "repas" : "travail", job.Name, line,
                    $"{Ui.Money(job.MonthlyPay)} par mois" + (job.PaidDaily ? ", payé au jour" : ""), problem, () =>
                    {
                        Close();
                        client.Do(ActionKind.TakeJob, job.Id);
                    });
            }
        }

        public void ShowBudget()
        {
            RectTransform panel = Open(new Vector2(1180f, 720f));
            Ui.Label(panel, new Rect(36f, 18f, 700f, 64f), "Maison et budget", 40);
            Ui.Button(panel, new Rect(1084f, 18f, 72f, 64f), null, Ui.Card, Close, 26, "fermer");

            Image bills = Ui.Box(panel, new Rect(24f, 100f, 560f, 596f), Ui.Card);
            Ui.Label(bills.transform, new Rect(28f, 14f, 500f, 48f), "À payer dimanche soir", 28);
            float y = 74f;
            void Line(string label, string value, Color? color = null)
            {
                Ui.Label(bills.transform, new Rect(28f, y, 330f, 40f), label, 24, Ui.Muted);
                Ui.Label(bills.transform, new Rect(290f, y, 242f, 40f), value, 24, color, TextAnchor.MiddleRight);
                y += 48f;
            }
            Line("Loyer", world.Rent > 0 ? Ui.Money(world.Rent) : "Hébergé");
            Line("Eau et électricité", Ui.Money(world.UtilityBill));
            if (world.Tontine.IsActive) Line($"Tontine (tour {world.Tontine.RoundsDone + 1} sur {Tontine.Members})", Ui.Money(Tontine.Contribution));
            if (world.Debt > 0) Line("Impayés", Ui.Money(world.Debt), new Color(1f, 0.6f, 0.5f));
            Line("Total", Ui.Money(world.MonthlyCharges + world.Debt), Ui.Accent);
            y += 20f;
            Line("En poche", Ui.Money(world.Money), new Color(0.55f, 0.92f, 0.68f));
            Line("Caution versée", Ui.Money(world.Deposit));
            Ui.Label(bills.transform, new Rect(28f, 510f, 504f, 70f),
                "Un mois de jeu dure sept heures. Après deux mois impayés, le propriétaire reprend le logement.", 20, Ui.Muted, TextAnchor.UpperLeft);

            Image home = Ui.Box(panel, new Rect(596f, 100f, 560f, 596f), Ui.Card);
            Ui.Label(home.transform, new Rect(28f, 14f, 500f, 48f), $"{Housing.Label(world.Housing)}, {world.Commune.Name}", 28);
            Ui.Icon(home.transform, new Rect(28f, 84f, 40f, 40f), "gaz", Ui.Accent);
            Ui.Label(home.transform, new Rect(84f, 80f, 440f, 48f), $"Bouteille de gaz : {world.GasPercent} %", 24);
            Ui.Icon(home.transform, new Rect(28f, 140f, 40f, 40f), "courses", Ui.Accent);
            Ui.Label(home.transform, new Rect(84f, 136f, 440f, 48f), $"Provisions : {world.Provisions} repas", 24);
            Ui.Icon(home.transform, new Rect(28f, 196f, 40f, 40f), "groupe", Ui.Accent);
            Ui.Label(home.transform, new Rect(84f, 192f, 440f, 48f), $"Amitié du quartier : {world.Friendship:0} %", 24);
            bool canBuyGas = world.Money >= World.GasPrice && world.GasPercent < 100;
            Ui.Button(home.transform, new Rect(28f, 400f, 504f, 78f), $"Changer le gaz ({Ui.Money(World.GasPrice)})",
                canBuyGas ? Ui.Accent : Ui.Disabled, canBuyGas ? () => { client.Do(ActionKind.BuyGas); Close(); } : (Action)null, 26, "gaz");
            Ui.Button(home.transform, new Rect(28f, 492f, 504f, 78f), "Déménager", Ui.Green, () => { Close(); openMap(); }, 26, "carte");
        }

        public void ShowEvent(LifeEvent lifeEvent)
        {
            float height = 330f + lifeEvent.Choices.Length * 92f;
            RectTransform panel = Open(new Vector2(820f, height));
            Event = lifeEvent;
            Ui.Box(panel, new Rect(36f, 32f, 108f, 108f), Ui.Accent, "_rond");
            Ui.Icon(panel, new Rect(62f, 58f, 56f, 56f), EventIcons[lifeEvent.Id]);
            Ui.Label(panel, new Rect(170f, 32f, 620f, 108f), lifeEvent.Title, 42);
            Ui.Label(panel, new Rect(44f, 164f, 732f, 130f), lifeEvent.Text, 27, new Color(0.88f, 0.94f, 0.97f), TextAnchor.UpperLeft);
            for (int i = 0; i < lifeEvent.Choices.Length; i++)
            {
                int index = i;
                EventChoice choice = lifeEvent.Choices[i];
                bool affordable = choice.Cost <= world.Money;
                string label = choice.Cost > 0 ? $"{choice.Label} · {Ui.Money(choice.Cost)}" : choice.Label;
                Ui.Button(panel, new Rect(36f, 306f + i * 92f, 748f, 78f), label, !affordable ? Ui.Disabled : i == 0 ? Ui.Green : Ui.Card,
                    affordable ? () => { Close(); client.Do(ActionKind.AnswerEvent, lifeEvent.Id, index); } : (Action)null, 25);
            }
        }

        static string Duration(float minutes) =>
            minutes < 60f ? $"{minutes:0} min" : minutes % 60f == 0f ? $"{minutes / 60f:0} h" : $"{(int)minutes / 60} h {minutes % 60f:00}";
    }
}
