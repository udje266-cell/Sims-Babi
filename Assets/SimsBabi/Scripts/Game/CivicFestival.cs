using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// « Organiser une fête », à l'accueil de la mairie : le genre, le titre, l'heure, le billet et les agents, puis le total avant de payer.
    /// Une fête de quartier n'est proposée qu'au maire, un mariage qu'à qui est en couple ; aux autres, on n'en parle pas.
    /// </summary>
    public sealed partial class CivicPanel
    {
        static readonly (string Name, int Minutes)[] Starts = { ("10 min", 10), ("30 min", 30), ("1 h", 60), ("3 h", 180), ("Demain", 1440) };
        static readonly int[] TicketPrices = { 0, 500, 1000, 1500, 2000, 3000, 5000, 7500, 10000 };

        FestivalKind feast = FestivalKind.Find("concert");
        string feastTitle = "";
        int startRank = 1, priceRank, guards;

        /// <summary>L'autre joueur avec qui l'on est en couple, ou null.</summary>
        RomanceView Sweetheart
        {
            get
            {
                foreach (RomanceView romance in client.Romances)
                    if (romance.IsCouple) return romance;
                return null;
            }
        }

        bool HasSweetheart => Sweetheart != null || client.World.Love.Partner != null && client.World.Love.Stage != LoveStage.None;

        Festival MyFestival
        {
            get
            {
                foreach (Festival one in client.Festivals)
                    if (one.IsMine && one.EndsAt > client.Now) return one;
                return null;
            }
        }

        List<FestivalKind> Feasts(CivicView view)
        {
            var kinds = new List<FestivalKind>();
            foreach (FestivalKind kind in FestivalKind.All)
                if ((!kind.IsPublic || view.IsMayor) && (!kind.IsWedding || HasSweetheart)) kinds.Add(kind);
            return kinds;
        }

        /// <summary>Tout ce qui refait la rubrique, sans le titre : on tape tranquille.</summary>
        string FeastState => $"fête {client.CivicVersion} {client.FestivalVersion} {client.RomancesVersion} {feast.Id} {startRank} {priceRank} {guards} {choice?.Title} {IsBusy} {client.Now / MinuteMilliseconds} {client.World.Wave.Total}";

        /// <summary>Le bouton de la colonne du maire, à la place que sa fiche laisse libre.</summary>
        void AddFeastButton(Transform rail, CivicView view)
        {
            if (choice != null || IsBusy || tab == Tab.Feast) return;
            // En bas, un habitant a déjà « Demander son départ ».
            float y = view.MayorId.Length > 0 && !view.IsMayor ? 480f : Height - 20f - Ui.Touch;
            Ui.Button(rail, new Rect(Pad, y, sideWidth - 2f * Pad, Ui.Touch), "Organiser une fête", Ui.Selected, OpenFeast, Ui.Small);
        }

        /// <summary>Montre la rubrique, la mairie étant déjà ouverte.</summary>
        public void OpenFeast()
        {
            client.Do(ActionKind.AskFestivals);
            choice = null;
            tab = Tab.Feast;
        }

        void ForgetFeast()
        {
            feast = FestivalKind.Find("concert");
            feastTitle = "";
            startRank = 1;
            priceRank = guards = 0;
        }

        int FeastCost => feast.Hire + feast.Permit + guards * Festival.GuardPay;

        /// <summary>Sans titre tapé, la fête porte le nom de son genre.</summary>
        string FeastTitle => client.MayWrite && feastTitle.Trim().Length >= Festival.MinTitle ? feastTitle.Trim().Replace("|", " ") : feast.Name;

        /// <summary>Ce qui bloque déjà, dit avant de payer ; le serveur a le dernier mot.</summary>
        string FeastProblem(CivicView view)
        {
            long from = client.Now + Starts[startRank].Minutes * MinuteMilliseconds, to = from + feast.Minutes * MinuteMilliseconds;
            foreach (Festival one in client.Festivals)
                if (one.CommuneId == view.CommuneId && one.StartsAt < to && one.EndsAt > from) return "Un autre événement est prévu ici à cette heure.";
            if (feast.IsPublic) return view.Budget >= FeastCost ? "" : $"Le budget de la commune est trop court : {Ui.Money(view.Budget)}.";
            Wave wave = client.World.Wave;
            if (!wave.IsOpen) return "Il te faut un compte La Vague : achète un téléphone et une puce.";
            if (wave.IsBlocked) return "Ton compte La Vague est bloqué.";
            return wave.CanPay(FeastCost) ? "" : $"Il te faut {Ui.Money(FeastCost)} sur La Vague. Tu as {Ui.Money(wave.Total)}.";
        }

        void BuildFeast(CivicView view)
        {
            if (MyFestival is Festival mine)
            {
                BuildPlanned(mine);
                return;
            }
            List<FestivalKind> kinds = Feasts(view);
            if (!kinds.Contains(feast)) feast = kinds[0];
            float inside = width - 2f * Pad, half = (inside - Gap) / 2f, y = Head;
            for (int i = 0; i < kinds.Count; i++)
            {
                FestivalKind kind = kinds[i];
                // Seul sur la dernière ligne, il la prend en entier.
                bool isAlone = i == kinds.Count - 1 && i % 2 == 0;
                Ui.Tab(body, new Rect(Pad + i % 2 * (half + Gap), y + i / 2 * (Ui.Touch + 8f), isAlone ? inside : half, Ui.Touch), kind.Name, kind == feast, () =>
                {
                    feast = kind;
                    priceRank = 0;
                }, kind.Icon);
            }
            y += (kinds.Count + 1) / 2 * (Ui.Touch + 8f);
            string with = feast.IsWedding ? $" Avec {Protocol.FirstName(Sweetheart != null ? Sweetheart.OtherName : client.World.Love.Partner.Name)}." : "";
            Ui.Label(body, new Rect(Pad + 4f, y, inside, 40f), $"{feast.Effect}{with}", Ui.Small, Ui.Muted);
            y += 44f;
            if (client.MayWrite)
            {
                PhoneScreen.NameField(body, new Rect(Pad, y, inside, Ui.Touch), $"Titre, ou « {feast.Name} »", Festival.MaxTitle, feastTitle, text => feastTitle = text);
                y += Ui.Touch + 8f;
            }
            const float lead = 92f;
            float each = (inside - lead - (Starts.Length - 1) * Gap) / Starts.Length;
            Ui.Label(body, new Rect(Pad + 4f, y, lead, Ui.Touch), "Dans", Ui.Small, Ui.Muted);
            for (int i = 0; i < Starts.Length; i++)
            {
                int rank = i;
                Ui.Tab(body, new Rect(Pad + lead + i * (each + Gap), y, each, Ui.Touch), Starts[i].Name, i == startRank, () => startRank = rank);
            }
            y += Ui.Touch + 8f;

            int prices = 0;
            while (prices + 1 < TicketPrices.Length && TicketPrices[prices + 1] <= feast.MaxTicket) prices++;
            float agents = prices > 0 ? half : inside;
            if (prices > 0) Step(Pad, half, TicketPrices[priceRank] == 0 ? "Gratuit" : Ui.Money(TicketPrices[priceRank]), "le billet", priceRank > 0 ? () => priceRank-- : (Action)null, priceRank < prices ? () => priceRank++ : (Action)null);
            Step(prices > 0 ? Pad + half + Gap : Pad, agents, guards == 0 ? "Aucun" : guards.ToString(), guards > 1 ? "agents" : "agent", guards > 0 ? () => guards-- : (Action)null, guards < Festival.MaxGuards ? () => guards++ : (Action)null);

            const float foot = Height - 20f - Ui.Touch;
            Ui.Label(body, new Rect(Pad + 4f, foot, half, 38f), feast.IsPublic ? "En tout, sur le budget" : "En tout, avec La Vague", Ui.Small, Ui.Muted);
            Ui.Label(body, new Rect(Pad + 4f, foot + 36f, half, 50f), Ui.Money(FeastCost), Ui.Heading);
            var place = new Rect(Pad + half + Gap, foot, half, Ui.Touch);
            string problem = FeastProblem(view);
            if (problem.Length > 0) Ui.Label(body, place, problem, Ui.Small, Ui.Warning, TextAnchor.MiddleCenter);
            else Ui.Button(body, place, "Organiser", Ui.Accent, AskFeast);

            void Step(float x, float wide, string value, string detail, Action less, Action more)
            {
                void Side(float left, string sign, Action onClick) => Ui.Button(body, new Rect(left, y, Ui.Touch, Ui.Touch), sign, onClick != null ? Ui.Card : Ui.Disabled, onClick, Ui.Title);
                Side(x, "−", less);
                PaperCard.Shrink(Ui.Label(body, new Rect(x + Ui.Touch, y + 4f, wide - 2f * Ui.Touch, 46f), value, Ui.Body, null, TextAnchor.MiddleCenter));
                Ui.Label(body, new Rect(x + Ui.Touch, y + 48f, wide - 2f * Ui.Touch, 38f), detail, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                Side(x + wide - Ui.Touch, "+", more);
            }
        }

        /// <summary>Le détail de la somme, lu une dernière fois avant de payer.</summary>
        void AskFeast()
        {
            FestivalKind kind = feast;
            int price = kind.MaxTicket > 0 ? TicketPrices[priceRank] : 0;
            string other = kind.IsWedding && Sweetheart != null ? Sweetheart.OtherId : "", text = $"{kind.Id}|{guards}|{Starts[startRank].Minutes}|{other}|{FeastTitle}";
            var parts = new List<string> { $"lieu et matériel {Ui.Money(kind.Hire)}" };
            if (kind.Permit > 0) parts.Add($"mairie {Ui.Money(kind.Permit)}");
            if (guards > 0) parts.Add($"{(guards > 1 ? "agents" : "agent")} {Ui.Money(guards * Festival.GuardPay)}");
            string sum = string.Join(", ", parts);
            choice = new Choice
            {
                Title = $"« {FeastTitle} », {RealTime.When(client.Now + Starts[startRank].Minutes * MinuteMilliseconds, client.Now)}", Yes = $"Payer {Ui.Money(FeastCost)}", Color = Ui.Accent,
                Words = $"{char.ToUpperInvariant(sum[0])}{sum.Substring(1)}. Dure {kind.Minutes} minutes réelles.{(kind.IsPublic ? " Payé par le budget de la commune." : "")}{(price > 0 ? $" Sur les billets, {Festival.CityPercent} % vont à la commune." : "")}\nUn agent suffit pour {Festival.GuestsPerGuard} personnes. S'il en manque, la fête finit plus tôt.",
                Act = () =>
                {
                    client.Do(ActionKind.PlanFestival, text, price);
                    client.Do(ActionKind.AskFestivals);
                }
            };
        }

        /// <summary>Un seul événement prévu par joueur : on montre le sien, et on peut l'annuler.</summary>
        void BuildPlanned(Festival mine)
        {
            float inside = Mathf.Min(760f, width - 2f * Pad), x = (width - inside) / 2f;
            bool isOn = mine.IsOn(client.Now);
            PaperCard.Shrink(Ui.Label(body, new Rect(x, 200f, inside, 60f), mine.Title, Ui.Title, null, TextAnchor.MiddleCenter));
            Ui.Label(body, new Rect(x, 270f, inside, 160f), $"{(isOn ? "En ce moment" : RealTime.When(mine.StartsAt, client.Now))}, {RouteTo.NameOf(client, mine.CommuneId)}\n{(mine.Kind != null && mine.Kind.IsPublic ? "Entrée libre" : $"Billets pris : {mine.Sold} sur {Festival.Seats}")}",
                Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
            float half = (inside - Gap) / 2f;
            string id = mine.Id;
            Ui.Button(body, new Rect(isOn ? x : x + half + Gap, 460f, isOn ? inside : half, Ui.Touch), "Y aller", Ui.Accent, () =>
            {
                RouteTo.Go(client, mine.Title, mine.CommuneId, mine.Place);
                Close();
            });
            if (!isOn) Ui.Button(body, new Rect(x, 460f, half, Ui.Touch), "Annuler", Ui.Card, () => choice = new Choice
            {
                Title = "Annuler l'événement ?", Yes = "Annuler l'événement", Color = Ui.Red, Words = mine.Sold > 0 ? $"Les billets déjà pris, {mine.Sold} en tout, sont remboursés." : "Personne n'avait encore pris de billet.",
                Act = () =>
                {
                    client.Do(ActionKind.CancelFestival, id);
                    client.Do(ActionKind.AskFestivals);
                }
            });
        }
    }
}
