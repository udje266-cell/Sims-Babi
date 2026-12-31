using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using Terms = SimsBabi.Core.Online.Deal;

namespace SimsBabi.Server
{
    /// <summary>Un contrat proposé ou signé, rangé dans le compte de celui qui paie les échéances.</summary>
    public sealed class SignedDeal
    {
        /// <summary>Fixés à la proposition : rien ne les change ensuite, sauf l'état et le compte des échéances.</summary>
        public Terms Terms { get; set; }
        public DateTime ProposedAt { get; set; }

        /// <summary>Minute de la journée de jeu où il a été signé : une échéance tombe toujours après une journée entière.</summary>
        public double Minute { get; set; }

        /// <summary>Location : la voiture louée, puis la journée payée d'avance, que le propriétaire ne reçoit qu'une fois passée.</summary>
        public string CarId { get; set; } = "";
        public int Held { get; set; }

        /// <summary>Temps réel, en millisecondes, où le locataire a pu se servir de la voiture pendant cette journée ; puis journées reportées de suite.</summary>
        public long Available { get; set; }
        public int Absent { get; set; }

        /// <summary>Une journée n'est due qu'après cinq minutes réelles de voiture disponible.</summary>
        public const long EnoughMilliseconds = 300000;
        internal bool IsServed => Available >= EnoughMilliseconds;
        internal long CountedFrom;

        /// <summary>Contrat d'avocat : celui qui l'a écrit, qui a déjà signé, puis honoraires encore à verser.</summary>
        public string LawyerId { get; set; } = "";
        public bool FromSigned { get; set; }
        public bool ToSigned { get; set; }
        public bool IsFeeDue { get; set; }

        /// <summary>Proposé, et pas encore signé par ce joueur. Sans avocat, celui qui propose a signé d'avance.</summary>
        internal bool Needs(string id) => Terms.State == DealState.Proposed && (id == Terms.ToId ? !ToSigned : id == Terms.FromId && Terms.IsDrafted && !FromSigned);

        internal Account Payer;
        internal double DueAt => (Terms.NextDay - 1) * GameClock.MinutesPerDay + Minute;
        internal bool Has(string id) => Terms.FromId == id || Terms.ToId == id;
    }

    /// <summary>Contrats entre deux joueurs : travail, prêt et location de voiture. Le serveur fait tomber les échéances, même sans eux.</summary>
    public sealed partial class GameServer
    {
        const int MaxMissedDays = 2, MaxAbsentDays = 2, MostMissed = 99;
        long lastDeals;

        readonly Dictionary<string, SignedDeal> deals = new Dictionary<string, SignedDeal>();
        readonly Dictionary<string, List<SignedDeal>> dealsOf = new Dictionary<string, List<SignedDeal>>();

        bool ApplyDeals(Player player, ClientAction action)
        {
            ResumeStuck();
            switch (action.Kind)
            {
                case ActionKind.ProposeDeal: ProposeDeal(player, Terms.Decode(action.Text)); return true;
                case ActionKind.DraftDeal: DraftDeal(player, action.Text, action.Value); return true;
                case ActionKind.AnswerDeal: AnswerDeal(player, action.Text, action.Value == 1); return true;
                case ActionKind.EndDeal: EndDeal(player, action.Text); return true;
                default: return false;
            }
        }

        void Track(SignedDeal deal, Account payer)
        {
            deal.Payer = payer;
            deals[deal.Terms.Id] = deal;
            AddTo(dealsOf, deal.Terms.FromId, deal);
            AddTo(dealsOf, deal.Terms.ToId, deal);
        }

        IReadOnlyList<SignedDeal> DealsOf(string id) => dealsOf.TryGetValue(id, out List<SignedDeal> mine) ? mine : Array.Empty<SignedDeal>();

        bool HasRunning(string id, DealKind kind, Func<Terms, string> side) =>
            DealsOf(id).Any(deal => deal.Terms.Kind == kind && deal.Terms.State != DealState.Proposed && side(deal.Terms) == id);

        /// <summary>Un contrat de location en cours lui donne le volant.</summary>
        bool IsRentedTo(string ownerId, string driverId) => DealsOf(driverId).Any(deal =>
            deal.Terms.Kind == DealKind.CarRent && deal.Terms.State != DealState.Proposed && deal.Terms.FromId == ownerId && deal.Terms.ToId == driverId);

        static string Describe(Terms terms) => terms.Kind switch
        {
            DealKind.Work => $"un travail, {Francs.Of(terms.Amount)} par jour, {Days(terms.Length)} : {terms.Task}",
            DealKind.Loan => $"un prêt de {Francs.Of(terms.Amount)}, à rendre en {terms.Length} mois, {Francs.Of(terms.Total)} en tout",
            _ => $"sa voiture à louer, {Francs.Of(terms.Amount)} par jour, {Days(terms.Length)}"
        };

        static string Days(int days) => days == 1 ? "1 jour" : $"{days} jours";

        // ---------------------------------------------------------------- Proposer et signer

        void ProposeDeal(Player player, Terms terms)
        {
            if (terms == null) return;
            string problem = terms.Refusal();
            if (problem.Length > 0)
            {
                player.Notify(problem);
                return;
            }
            if (terms.Kind == DealKind.Work && !MaySay(player, terms.Task) || !(Facing(player, terms.ToId) is { } other)) return;
            Account me = player.Account, signer = other.Account;
            string typed = terms.Task;
            Fill(terms, me, signer);
            problem = WhyCannotPropose(terms, me, signer);
            // Celui-ci finit déjà par un point.
            string pause = problem == null ? WhyCannotInsist(me, signer) : null;
            if (problem == null && pause == null && !IsUnder(paperAsks, me.Id, PaperAsksPerWindow)) problem = "Beaucoup de papiers d'un coup. Attends une minute";
            if (problem != null || pause != null)
            {
                player.Notify(pause ?? $"{problem}.");
                return;
            }

            Put(terms, me, signer, "");
            if (terms.Task.Length > 0) RememberText(other, me, "contrat", Cut(typed, Terms.MaxTaskLength));
            player.Notify($"Contrat proposé à {signer.Name}. Il a {Terms.ProposalMinutes} minutes pour signer.");
            other.Notify($"{me.Name} te propose {Describe(terms)}.");
            SendPapers(me.Id, signer.Id);
        }

        /// <summary>Complète des termes venus d'un téléphone avec ce que le serveur sait.</summary>
        void Fill(Terms terms, Account from, Account to)
        {
            // Ce qui ne regarde pas ce genre de contrat est effacé : l'autre ne lit que ce qu'il signe.
            terms.Task = terms.Kind == DealKind.Work ? Tidy(terms.Task, Terms.MaxTaskLength) : "";
            if (terms.Kind != DealKind.Loan) terms.Interest = 0;
            terms.FromId = from.Id;
            terms.FromName = from.Name;
            terms.ToName = to.Name;
            terms.CarId = terms.Kind == DealKind.CarRent ? from.World.Garage.Car?.Id ?? "" : "";
        }

        /// <summary>Ce qui empêche ce contrat d'attendre une signature, dit à celui qui propose, ou null.</summary>
        string WhyCannotPropose(Terms terms, Account me, Account signer) =>
            terms.Kind == DealKind.Work && !terms.Task.Any(char.IsLetterOrDigit) ? "Écris d'abord la tâche à faire"
            : DealsOf(me.Id).Count(deal => deal.Terms.State == DealState.Proposed && deal.Has(signer.Id)) > 0 ? $"Une proposition attend déjà entre {signer.Name} et toi"
            : DealsOf(me.Id).Count >= Terms.MaxDeals ? $"Tu as déjà {Terms.MaxDeals} contrats"
            : DealsOf(signer.Id).Count >= Terms.MaxDeals ? $"{signer.Name} a déjà trop de contrats"
            : WhyCannotOffer(terms, me, me.World)
            ?? (!IsWaveOpen(signer) ? $"{signer.Name} n'a pas de compte La Vague"
            : terms.Kind == DealKind.CarRent && !signer.World.Garage.HasLicence ? $"{signer.Name} n'a pas le permis" : null);

        /// <summary>Range la proposition chez celui qui paiera les échéances.</summary>
        void Put(Terms terms, Account from, Account to, string lawyerId)
        {
            terms.Id = Guid.NewGuid().ToString("N");
            terms.State = DealState.Proposed;
            Account payer = terms.PayerId == from.Id ? from : to;
            var deal = new SignedDeal { Terms = terms, ProposedAt = utcNow(), CarId = terms.CarId, LawyerId = lawyerId };
            payer.Deals.Add(deal);
            Track(deal, payer);
            Save(payer);
        }

        /// <summary>Ce qui empêche celui qui propose de tenir ces termes, dit à lui, ou null.</summary>
        string WhyCannotOffer(Terms terms, Account from, World world)
        {
            if (terms.Kind != DealKind.Work && !from.Friends.Contains(terms.ToId)) return "Seulement entre amis";
            if (!world.Wave.IsOpen) return "Il te faut un compte La Vague";
            if (terms.IsDrafted && WhyCannotPayFee(terms, world.Wave) is { } problem) return problem;
            if (terms.Kind != DealKind.CarRent) return world.Phone.IsSmart ? world.Wave.WhyCannotSend(terms.Amount) : NeedsSmart;
            Garage garage = world.Garage;
            if (garage.Car == null || garage.IsRented || garage.Car.IsWork) return "Il te faut une voiture personnelle, achetée";
            return HasRunning(from.Id, DealKind.CarRent, one => one.FromId) ? "Ta voiture est déjà louée" : null;
        }

        /// <summary>Ce qui empêche l'autre de signer, dit à lui, ou null.</summary>
        string WhyCannotSign(Terms terms, Account to)
        {
            World world = to.World;
            if (terms.Kind != DealKind.Work && !to.Friends.Contains(terms.FromId)) return "Seulement entre amis";
            if (!world.Wave.IsOpen) return "Il te faut un compte La Vague";
            if (terms.Kind == DealKind.Work) return null;
            if (!world.Phone.IsSmart) return NeedsSmart;
            if (terms.Kind == DealKind.Loan) return HasRunning(to.Id, DealKind.Loan, one => one.ToId) ? "Rends d'abord ton prêt en cours" : null;
            return world.Garage.HasLicence ? world.Wave.WhyCannotSend(terms.Amount) : "Il faut le permis";
        }

        void AnswerDeal(Player player, string id, bool isYes)
        {
            Account me = player.Account;
            SignedDeal deal = deals.GetValueOrDefault(id);
            if (deal == null || !deal.Needs(me.Id) || IsStale(deal))
            {
                player.Notify("Cette proposition n'attend plus.");
                SendPapers(player);
                return;
            }
            Terms terms = deal.Terms;
            if (terms.IsDrafted)
            {
                SignDrafted(player, deal, isYes);
                return;
            }
            Account from = store.Find(terms.FromId);
            if (from == null) return;
            if (!isYes)
            {
                refusals[$"{from.Id}>{me.Id}"] = Now + AfterRefusalMilliseconds;
                Drop(deal);
                Tell(from, $"{me.Name} refuse ton contrat.");
                return;
            }
            string problem = WhyCannotSign(terms, me);
            if (problem == null && With(from, world => WhyCannotKeep(deal, from, world)) is { } obstacle)
            {
                // La raison peut parler de son solde : elle ne se dit qu'à lui.
                Tell(from, $"{me.Name} voulait signer. {obstacle}.");
                problem = $"{from.Name} ne peut pas tenir ce contrat pour le moment";
            }
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }

            if (!Conclude(deal, from, me)) return;
            ShowMoney(from.Id);
            player.Notify("Contrat signé.");
            Tell(from, $"{me.Name} a signé ton contrat.");
            SendPapers(from.Id, me.Id);
        }

        /// <summary>Comme WhyCannotOffer, mais la voiture louée doit être celle du contrat.</summary>
        string WhyCannotKeep(SignedDeal deal, Account from, World world) =>
            WhyCannotOffer(deal.Terms, from, world) ?? (deal.Terms.Kind == DealKind.CarRent && world.Garage.Car.Id != deal.CarId ? "Ta voiture a changé" : null);

        /// <summary>Tout le monde a signé et tout est vérifié : le contrat commence. Faux si l'argent n'a pas pu partir.</summary>
        bool Conclude(SignedDeal deal, Account from, Account to)
        {
            Terms terms = deal.Terms;
            switch (terms.Kind)
            {
                case DealKind.Work:
                    Start(deal, 1);
                    Save(deal.Payer);
                    break;
                case DealKind.Loan:
                    // Le prêteur d'abord ; le contrat commence dans la même écriture que l'arrivée de la somme.
                    if (Transfer(from, to, terms.Amount, $"Prêt à {to.Name}", $"Prêt de {from.Name}", () => from.Owed[^1].DealId = terms.Id) != null) return false;
                    WarnRepeats(from, to);
                    break;
                default:
                    Start(deal, 0);
                    if (HoldDay(deal) != null) return false;
                    WarnRepeats(to, from);
                    ShowRentedCar(from.Id);
                    break;
            }
            return true;
        }

        bool IsStale(SignedDeal deal) => deal.Terms.State == DealState.Proposed && utcNow() >= deal.ProposedAt.AddMinutes(Terms.ProposalMinutes);

        void Start(SignedDeal deal, int days)
        {
            deal.Terms.State = DealState.Running;
            // Écrits avec le contrat : une panne juste après ne les oublie pas.
            deal.IsFeeDue = deal.Terms.IsDrafted;
            deal.Terms.NextDay = Today + days;
            deal.Minute = SharedTime.At(utcNow()) % GameClock.MinutesPerDay;
        }

        void Drop(SignedDeal deal)
        {
            Terms terms = deal.Terms;
            bool wasRunning = terms.State != DealState.Proposed;
            deals.Remove(terms.Id);
            RemoveFrom(dealsOf, terms.FromId, deal);
            RemoveFrom(dealsOf, terms.ToId, deal);
            deal.Payer.Deals.Remove(deal);
            Save(deal.Payer);
            if (wasRunning && terms.Kind == DealKind.CarRent) TakeWheelBack(terms);
            SendPapers(terms.FromId, terms.ToId);
        }

        // ---------------------------------------------------------------- Y mettre fin

        void EndDeal(Player player, string id)
        {
            Account me = player.Account;
            SignedDeal deal = deals.GetValueOrDefault(id);
            if (deal == null || !deal.Has(me.Id))
            {
                player.Notify("Ce contrat est déjà terminé.");
                SendPapers(player);
                return;
            }
            Terms terms = deal.Terms;
            if (terms.State == DealState.Proposed)
            {
                // Tant que les deux n'ont pas signé, chacun peut encore dire non, même après avoir signé.
                if (terms.IsDrafted)
                {
                    SignDrafted(player, deal, false);
                    return;
                }
                if (terms.ToId == me.Id)
                {
                    AnswerDeal(player, id, false);
                    return;
                }
                Drop(deal);
                player.Notify("Proposition retirée.");
                return;
            }
            if (terms.Kind != DealKind.Loan)
            {
                Break(deal, me);
                return;
            }
            Account lender = store.Find(terms.FromId), borrower = store.Find(terms.ToId);
            int left = LeftOf(terms);
            if (me == lender)
            {
                Drop(deal);
                player.Notify($"Tu effaces la dette de {borrower.Name} : {Francs.Of(left)}.");
                Tell(borrower, $"{lender.Name} efface ce que tu lui dois encore : {Francs.Of(left)}.");
                return;
            }
            string problem = Transfer(me, lender, left, $"Prêt de {lender.Name}, solde", $"Prêt à {me.Name}, solde", () => me.Deals.Remove(deal));
            if (problem != null)
            {
                player.Notify($"Pour finir ce prêt, il faut rendre {Francs.Of(left)} et {Francs.Of(Wave.FeeOf(left))} de frais. {problem}.");
                return;
            }
            Drop(deal);
            player.Notify($"Prêt remboursé : {Francs.Of(left)} à {lender.Name}.");
            Tell(lender, $"{me.Name} a tout remboursé : {Francs.Of(left)}.");
            WarnRepeats(me, lender);
        }

        static int LeftOf(Terms terms)
        {
            int left = 0;
            for (int i = terms.Paid; i < terms.Length; i++) left += terms.Due(i);
            return left;
        }

        /// <summary>Un travail ou une location s'arrête avant la fin. La journée commencée est pour celui qui n'a pas rompu.</summary>
        void Break(SignedDeal deal, Account by)
        {
            Terms terms = deal.Terms;
            Account from = store.Find(terms.FromId), to = store.Find(terms.ToId);
            Account other = by == from ? to : from;
            string day = "";
            if (terms.Kind == DealKind.CarRent)
            {
                bool isDue = by == to && deal.IsServed;
                CloseDay(deal, isDue, true);
                day = isDue ? "La journée commencée reste au propriétaire." : "La journée commencée est rendue au locataire.";
            }
            else if (by == from)
            {
                bool isPaid = Transfer(from, to, terms.Amount, $"Dernier jour de {to.Name}", $"Dernier jour chez {from.Name}", () => from.Deals.Remove(deal)) == null;
                day = isPaid ? "La journée commencée est payée." : "La journée commencée n'a pas pu être payée.";
            }
            Drop(deal);
            Tell(by, $"Contrat avec {other.Name} terminé. {day}".TrimEnd());
            Tell(other, $"{by.Name} met fin à votre contrat. {day}".TrimEnd());
        }

        // ---------------------------------------------------------------- Location de voiture

        /// <summary>Le locataire paie sa journée d'avance ; le propriétaire ne la reçoit qu'à la fin. Renvoie la raison du refus, ou null.</summary>
        string HoldDay(SignedDeal deal)
        {
            Terms terms = deal.Terms;
            string problem = With(deal.Payer, world =>
            {
                string why = world.Wave.WhyCannotSend(terms.Amount);
                if (why != null) return why;
                world.Wave.PayPlayer(terms.Amount, terms.FromId, $"Voiture de {terms.FromName}, un jour");
                deal.Held = terms.Amount + Wave.FeeOf(terms.Amount);
                deal.Available = 0;
                deal.CountedFrom = Now;
                deal.Absent = 0;
                terms.Paid++;
                terms.NextDay++;
                return null;
            });
            ShowMoney(terms.ToId);
            return problem;
        }

        /// <summary>La journée payée d'avance va au propriétaire, ou revient au locataire avec ses frais.</summary>
        /// <param name="isLast">Le contrat s'efface dans la même écriture : après une panne, il ne reprend pas.</param>
        void CloseDay(SignedDeal deal, bool isForOwner, bool isLast)
        {
            if (isLast) deal.Payer.Deals.Remove(deal);
            int held = deal.Held;
            Terms terms = deal.Terms;
            if (held == 0) return;
            deal.Held = 0;
            if (isForOwner)
            {
                DueMoney due = Owe(deal.Payer, store.Find(terms.FromId), terms.Amount, $"Voiture louée à {terms.ToName}");
                Save(deal.Payer);
                HandOver(deal.Payer, due);
            }
            else
                With(deal.Payer, world =>
                {
                    world.Wave.Refund(held, $"Voiture de {terms.FromName}, jour rendu");
                    return true;
                });
            ShowMoney(isForOwner ? terms.FromId : terms.ToId);
        }

        /// <summary>Vendue ou reprise par la banque : la location s'arrête, et la journée commencée est rendue.</summary>
        void LoseRentedCar(Account owner)
        {
            foreach (SignedDeal deal in DealsOf(owner.Id).Where(deal => deal.Terms.Kind == DealKind.CarRent && deal.Terms.FromId == owner.Id).ToList())
            {
                bool wasRunning = deal.Terms.State != DealState.Proposed;
                CloseDay(deal, false, true);
                Drop(deal);
                if (!wasRunning) continue;
                Tell(owner, $"Ta voiture n'est plus là : la location à {deal.Terms.ToName} s'arrête, sa journée lui est rendue.");
                Tell(deal.Payer, $"{owner.Name} n'a plus sa voiture : la location s'arrête, ta journée t'est rendue.");
            }
        }

        /// <summary>Montre à la rue, donc au locataire, qu'il peut prendre le volant ou ne le peut plus.</summary>
        void ShowRentedCar(string ownerId)
        {
            if (players.GetValueOrDefault(ownerId)?.OwnCar is { } car) ShowCar(car);
        }

        void TakeWheelBack(Terms terms)
        {
            Car car = players.GetValueOrDefault(terms.FromId)?.OwnCar;
            if (car == null) return;
            Player driver = car.Driver;
            if (driver != null && driver.Account.Id == terms.ToId && !car.Garage.IsLent)
            {
                StepOut(driver);
                ShowToAll(driver);
                PutAwayForgotten(car.Instance);
            }
            ShowRentedCar(terms.FromId);
        }

        // ---------------------------------------------------------------- Échéances

        /// <summary>Le retard se rattrape ici, une échéance après l'autre : chacune avance le contrat avant de passer à la suivante.</summary>
        void TickDeals(long now)
        {
            long last = lastDeals == 0 ? now : lastDeals;
            lastDeals = now;
            ResumeStuck();
            double game = SharedTime.At(utcNow());
            foreach (SignedDeal deal in deals.Values.ToList())
            {
                Terms terms = deal.Terms;
                if (terms.State == DealState.Proposed)
                {
                    if (IsStale(deal)) Drop(deal);
                    continue;
                }
                if (deal.IsFeeDue) PayFee(deal);
                if (terms.Kind == DealKind.CarRent && players.GetValueOrDefault(terms.FromId)?.Account is { } owner && (owner.World.Garage.Car?.Id != deal.CarId || owner.World.Garage.IsRented))
                {
                    LoseRentedCar(owner);
                    continue;
                }
                while (deals.ContainsKey(terms.Id) && game >= deal.DueAt)
                {
                    // Un compte effacé à la main ne doit pas arrêter le jeu.
                    if (store.Find(terms.FromId) == null || store.Find(terms.ToId) == null)
                    {
                        Drop(deal);
                        break;
                    }
                    bool isOnTime = game < deal.DueAt + GameClock.MinutesPerDay;
                    if (terms.Kind == DealKind.Work) FallWork(deal, isOnTime);
                    else if (terms.Kind == DealKind.Loan) FallLoan(deal, isOnTime);
                    else FallRent(deal);
                }
                // Après l'échéance : ce temps compte pour la journée qui court.
                if (terms.Kind != DealKind.CarRent || deal.IsServed || !IsAvailable(terms)) continue;
                deal.Available += now - Math.Max(last, deal.CountedFrom);
                if (deal.IsServed) Save(deal.Payer);
            }
        }

        void FallWork(SignedDeal deal, bool isOnTime)
        {
            Terms terms = deal.Terms;
            Account from = deal.Payer, to = store.Find(terms.ToId);
            string problem = Transfer(from, to, terms.Amount, $"Salaire de {to.Name}", $"Salaire de chez {from.Name}", () => Advance(deal, 1));
            if (problem == null)
            {
                players.GetValueOrDefault(from.Id)?.Notify($"Salaire versé à {to.Name} : {Francs.Of(terms.Amount)}.");
                players.GetValueOrDefault(to.Id)?.Notify($"{from.Name} te verse ta journée : {Francs.Of(terms.Amount)}.");
                if (isOnTime) WarnRepeats(from, to);
                if (terms.Paid >= terms.Length) Finish(deal, "Le contrat de travail");
                else SendPapers(from.Id, to.Id);
                return;
            }
            terms.Missed++;
            terms.State = DealState.Late;
            terms.NextDay++;
            if (terms.Missed >= MaxMissedDays)
            {
                Drop(deal);
                Tell(from, $"Deux salaires impayés : le contrat de {to.Name} s'arrête.");
                Tell(to, $"{from.Name} n'a pas payé deux jours de suite : le contrat s'arrête.");
                return;
            }
            Save(from);
            Tell(from, $"Salaire de {to.Name} impayé. {problem}. Encore un jour et le contrat s'arrête.");
            Tell(to, $"{from.Name} n'a pas pu payer ta journée. Encore une et le contrat s'arrête.");
            SendPapers(from.Id, to.Id);
        }

        void FallLoan(SignedDeal deal, bool isOnTime)
        {
            Terms terms = deal.Terms;
            Account borrower = deal.Payer, lender = store.Find(terms.FromId);
            int due = terms.Due(terms.Paid);
            string problem = Transfer(borrower, lender, due, $"Prêt de {lender.Name}", $"Prêt à {borrower.Name}", () => Advance(deal, GameClock.DaysPerMonth));
            if (problem == null)
            {
                players.GetValueOrDefault(borrower.Id)?.Notify($"Mensualité rendue à {lender.Name} : {Francs.Of(due)}.");
                players.GetValueOrDefault(lender.Id)?.Notify($"{borrower.Name} te rend {Francs.Of(due)}.");
                if (isOnTime) WarnRepeats(borrower, lender);
                if (terms.Paid >= terms.Length) Finish(deal, "Le prêt");
                else SendPapers(borrower.Id, lender.Id);
                return;
            }
            bool isFirst = terms.Missed == 0;
            terms.Missed = Math.Min(MostMissed, terms.Missed + 1);
            terms.State = DealState.Late;
            // Demain, même après une longue panne du serveur.
            terms.NextDay = Today + 1;
            Save(borrower);
            if (isFirst)
            {
                Tell(borrower, $"Mensualité de {Francs.Of(due)} impayée à {lender.Name}. {problem}. Nouvel essai chaque jour, sans rien de plus à payer.");
                Tell(lender, $"{borrower.Name} n'a pas pu rendre {Francs.Of(due)}. Nouvel essai chaque jour.");
            }
            SendPapers(borrower.Id, lender.Id);
        }

        static void Advance(SignedDeal deal, int days)
        {
            Terms terms = deal.Terms;
            terms.Paid++;
            terms.Missed = 0;
            terms.State = DealState.Running;
            terms.NextDay += days;
            // La dernière efface le contrat dans la même écriture que l'argent : une panne juste après ne la redemande pas.
            if (terms.Paid >= terms.Length) deal.Payer.Deals.Remove(deal);
        }

        /// <summary>La voiture est dans la rue avec son propriétaire, ou le locataire est au volant. Prise par un autre ami, elle ne compte pas.</summary>
        bool IsAvailable(Terms terms)
        {
            Player owner = players.GetValueOrDefault(terms.FromId);
            Car car = owner?.OwnCar;
            if (car == null) return false;
            Player driver = car.Driver;
            return driver != null && driver.Account.Id == terms.ToId || owner.IsConnected && owner.Instance == car.Instance && (driver == null || driver == owner);
        }

        void FallRent(SignedDeal deal)
        {
            Terms terms = deal.Terms;
            Account owner = store.Find(terms.FromId), renter = deal.Payer;
            if (!deal.IsServed)
            {
                // La voiture ne sort qu'avec son propriétaire : une journée sans elle n'est pas due, elle se reporte.
                deal.Available = 0;
                if (++deal.Absent < MaxAbsentDays)
                {
                    terms.NextDay++;
                    Save(renter);
                    Tell(renter, $"La voiture de {owner.Name} n'était pas disponible : ta journée est reportée.");
                    Tell(owner, $"{renter.Name} n'a pas pu se servir de ta voiture : la journée est reportée. Sors-la au moins cinq minutes, sinon la location s'arrête.");
                    SendPapers(owner.Id, renter.Id);
                    return;
                }
                CloseDay(deal, false, true);
                Drop(deal);
                Tell(renter, $"La voiture de {owner.Name} n'était pas disponible depuis {Days(MaxAbsentDays)} : la location s'arrête, ta journée t'est rendue.");
                Tell(owner, $"Ta voiture n'était pas disponible depuis {Days(MaxAbsentDays)} : la location à {renter.Name} s'arrête, sa journée lui est rendue.");
                return;
            }
            CloseDay(deal, true, terms.Paid >= terms.Length);
            if (terms.Paid >= terms.Length)
            {
                Finish(deal, "La location");
                return;
            }
            string problem = HoldDay(deal);
            if (problem == null)
            {
                SendPapers(owner.Id, renter.Id);
                return;
            }
            Drop(deal);
            Tell(renter, $"Location impayée. {problem}. Tu rends la voiture de {owner.Name}.");
            Tell(owner, $"{renter.Name} n'a pas pu payer sa journée : la location s'arrête.");
        }

        void Finish(SignedDeal deal, string what)
        {
            Terms terms = deal.Terms;
            Drop(deal);
            Tell(store.Find(terms.FromId), $"{what} avec {terms.ToName} est terminé{(terms.Kind == DealKind.CarRent ? "e" : "")}.");
            Tell(store.Find(terms.ToId), $"{what} avec {terms.FromName} est terminé{(terms.Kind == DealKind.CarRent ? "e" : "")}.");
        }
    }
}
