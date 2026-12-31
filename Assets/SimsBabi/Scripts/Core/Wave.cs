using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum WaveKind : byte { Deposit, Withdrawal, Sent, Received, Payment, Salary, Refund, Laundered }

    /// <summary>Une ligne de l'historique, qui sert aussi de reçu.</summary>
    [Serializable]
    public sealed class WaveEntry
    {
        public int id;
        public byte kind;
        public string label;

        /// <summary>Positif quand l'argent arrive, négatif quand il part, frais compris.</summary>
        public int amount;
        public int fee;

        /// <summary>Heure de jeu, en minutes.</summary>
        public double at;

        /// <summary>L'autre joueur, pour un envoi ou une réception.</summary>
        public string friendId = "";
        public bool isCanceled;

        public WaveKind Kind => (WaveKind)kind;
    }

    /// <summary>
    /// La Vague, l'application de paiement du jeu : dépôts, retraits, envois et paiements sans contact.
    /// C'est aussi là qu'arrive l'argent illégal une fois blanchi, ce qui doit rester pénible.
    /// </summary>
    public sealed class Wave
    {
        public const string Slogan = "Ton argent va et vient.";
        public const int FeePercent = 1;
        const double GameMinutesPerMinute = GameClock.MinutesPerDay / 60;
        /// <summary>Cinq minutes réelles pour annuler un envoi.</summary>
        const double CancelMinutes = 5 * GameMinutesPerMinute;
        /// <summary>Un compte neuf attend une journée de jeu avant d'envoyer.</summary>
        const double NewAccountMinutes = GameClock.MinutesPerDay;
        /// <summary>Dix secondes réelles.</summary>
        const double RepeatMinutes = GameMinutesPerMinute / 6;
        public const int HistoryKept = 30;

        // Blanchiment.
        public const int SmallDeposit = 50000, FrontPrice = 250000, FrontNormalDay = 60000, MiddlemanLimit = 200000;
        public const int FrontLoss = 30, MiddlemanLoss = 40;
        const int BlockedDays = 2;
        const float QuestionClues = 12f, FrontClues = 25f;
        /// <summary>Même un petit dépôt laisse une trace. Sans elle, le crime rapporterait plus qu'un travail honnête.</summary>
        const float SmallDepositClues = 8f;
        const double BlockChance = 0.35, VanishChance = 0.12, DenounceChance = 0.1;

        readonly World world;
        readonly List<WaveEntry> history = new List<WaveEntry>();
        double openedAt, blockedUntil;
        long total;
        int nextId = 1, questionDay, smallDeposits, frontDay, frontAmount, middlemanDay;

        public bool IsOpen { get; private set; }

        /// <summary>Tout le solde, sans plafond : c'est lui que l'on affiche et que l'on garde.</summary>
        public long Total
        {
            get => total;
            private set => total = value;
        }

        /// <summary>Le solde pour payer et comparer : aucun prix ne dépasse ce qui tient dans un int.</summary>
        public int Balance => Francs.Sum(total, 0);

        /// <summary>Le solde sans les envois que l'ami peut encore annuler. Tout le reste est au joueur, d'où que vienne l'argent.</summary>
        public int SettledBalance
        {
            get
            {
                long pending = 0;
                foreach (WaveEntry entry in history)
                {
                    // Du plus récent au plus ancien : au-delà du délai, plus rien ne s'annule.
                    if (world.Clock.TotalMinutes - entry.at >= CancelMinutes) break;
                    if (entry.Kind == WaveKind.Received && entry.friendId.Length > 0) pending += entry.amount;
                }
                return Francs.Sum(Math.Max(0, total - pending), 0);
            }
        }

        /// <summary>Un envoi reçu devient définitif avec le temps, sans autre mouvement sur le compte.</summary>
        internal void Settle()
        {
            if (total > Best) Best = Math.Max(Best, SettledBalance);
        }

        /// <summary>Le plus haut solde jamais atteint : c'est lui qui ouvre les maisons de luxe (voir Mansions).</summary>
        public int Best { get; private set; }

        /// <summary>Salaire versé ici plutôt qu'en liquide. L'argent illégal, lui, reste toujours en liquide.</summary>
        public bool GetsSalary { get; private set; }

        /// <summary>Le joueur possède un commerce qui sert de couverture.</summary>
        public bool HasFront { get; private set; }

        /// <summary>Du plus récent au plus ancien.</summary>
        public IReadOnlyList<WaveEntry> History => history;

        /// <summary>Le guichet du joueur, s'il devient agent.</summary>
        public WaveDesk Desk { get; }

        internal Wave(World world)
        {
            this.world = world;
            Desk = new WaveDesk(world);
        }

        public bool IsBlocked => world.Clock.TotalMinutes < blockedUntil;
        public bool IsNew => world.Clock.TotalMinutes < openedAt + NewAccountMinutes;

        /// <summary>1 %, arrondi au franc supérieur.</summary>
        public static int FeeOf(int amount) => (int)(((long)amount * FeePercent + 99) / 100);

        internal void Open()
        {
            IsOpen = true;
            openedAt = world.Clock.TotalMinutes;
            world.ClaimWaiting();
        }

        /// <summary>Au guichet, les échanges ne passent pas dans l'historique un par un.</summary>
        internal void MoveForDesk(int amount)
        {
            Total += amount;
            world.Phone.Version++;
        }

        internal void CloseDesk(int net, int earned, int customers)
        {
            Total -= net;
            if (net != 0) Add(WaveKind.Payment, $"Guichet, {customers} client{(customers > 1 ? "s" : "")}", net);
            if (earned > 0) Add(WaveKind.Received, "Commission d'agent", earned);
        }

        WaveEntry Add(WaveKind kind, string label, int amount, int fee = 0, string friendId = "")
        {
            Total += amount;
            var entry = new WaveEntry { id = nextId++, kind = (byte)kind, label = label, amount = amount, fee = fee, at = world.Clock.TotalMinutes, friendId = friendId };
            history.Insert(0, entry);
            if (history.Count > HistoryKept) history.RemoveAt(history.Count - 1);
            Settle();
            world.Phone.Version++;
            return entry;
        }

        // ---------------------------------------------------------------- À l'agence

        public string WhyCannotDeposit(int amount)
        {
            if (!IsOpen) return "Achète d'abord une puce";
            if (IsBlocked) return "Compte bloqué pour vérification";
            if (amount <= 0 || amount > world.Money) return "Pas assez de liquide";
            return null;
        }

        /// <summary>
        /// Dépôt gratuit. L'argent gagné honnêtement passe d'abord ; au-delà, l'agent accepte un petit dépôt par jour,
        /// puis demande d'où vient l'argent.
        /// </summary>
        public bool Deposit(int amount, bool isMachine = false)
        {
            string problem = WhyCannotDeposit(amount);
            if (problem != null)
            {
                world.Notify($"{problem}.");
                return false;
            }
            int dirty = Math.Max(0, amount - (world.Money - world.DirtyMoney));
            if (questionDay != world.Clock.Day) smallDeposits = 0;
            if (smallDeposits + dirty > SmallDeposit)
            {
                world.Law.AddClues(QuestionClues);
                bool isBlocked = world.Random.NextDouble() < BlockChance;
                if (isBlocked) blockedUntil = world.Clock.TotalMinutes + BlockedDays * GameClock.MinutesPerDay;
                world.Phone.Version++;
                world.Notify(isMachine ? isBlocked ? "Billets refusés : trop d'espèces d'un coup. La Vague bloque ton compte deux jours pour vérifier." : "La machine refuse tes billets et signale le dépôt. Tu repars avec."
                    : isBlocked ? "D'où vient cet argent ? Sans réponse, La Vague bloque ton compte deux jours."
                    : "L'agent demande d'où vient cet argent. Tu repars avec, et il s'en souviendra.");
                return false;
            }
            questionDay = world.Clock.Day;
            smallDeposits += dirty;
            world.Law.AddClues(SmallDepositClues * dirty / SmallDeposit);
            world.TakeCash(amount, dirty);
            Add(WaveKind.Deposit, isMachine ? "Dépôt au distributeur" : "Dépôt en agence", amount);
            world.Notify($"{Francs.Of(amount)} déposés sur La Vague.");
            return true;
        }

        public bool Withdraw(int amount, bool isMachine = false)
        {
            if (!IsOpen || amount <= 0) return false;
            if (IsBlocked || amount > Balance)
            {
                world.Notify(IsBlocked ? "Compte bloqué pour vérification." : "Solde La Vague insuffisant.");
                return false;
            }
            if (amount > world.CashRoom)
            {
                world.Notify($"Pas plus de {Francs.Of(World.CashLimit)} en espèces sur toi.");
                return false;
            }
            Add(WaveKind.Withdrawal, isMachine ? "Retrait au distributeur" : "Retrait en agence", -amount);
            world.Earn(amount);
            world.Notify($"{Francs.Of(amount)} retirés en liquide.");
            return true;
        }

        // ---------------------------------------------------------------- Payer et envoyer

        public bool CanPay(int amount) => IsOpen && !IsBlocked && amount <= Balance;

        /// <summary>Paiement sans frais. Faux si le solde ne suffit pas.</summary>
        public bool TryPay(int amount, string label)
        {
            if (!CanPay(amount)) return false;
            if (amount > 0) Add(WaveKind.Payment, label, -amount);
            return true;
        }

        /// <summary>Un commerçant rend l'argent d'un achat.</summary>
        internal void Refund(int amount, string label) => Add(WaveKind.Refund, label, amount);

        public string WhyCannotSend(int amount)
        {
            if (!IsOpen) return "Achète d'abord une puce";
            if (IsBlocked) return "Compte bloqué pour vérification";
            if (IsNew) return "Compte trop récent : envois possibles après un jour de jeu";
            if (amount <= 0) return "Choisis un montant";
            if (amount > Balance || FeeOf(amount) > Balance - amount) return "Solde insuffisant, frais compris";
            return null;
        }

        /// <summary>Même somme au même ami à l'instant : sans doute un double appui.</summary>
        public bool IsRepeat(string friendId, int amount) => history.Exists(entry => entry.Kind == WaveKind.Sent && entry.friendId == friendId
            && !entry.isCanceled && entry.amount == -amount - FeeOf(amount) && world.Clock.TotalMinutes - entry.at < RepeatMinutes);

        /// <summary>Envois, factures et échéances récents vers le même joueur, pour repérer les transferts répétés.</summary>
        public int SentTo(string friendId)
        {
            int count = 0;
            foreach (WaveEntry entry in history)
                if ((entry.Kind == WaveKind.Sent || entry.Kind == WaveKind.Payment) && entry.friendId == friendId && !entry.isCanceled && world.Clock.TotalMinutes - entry.at < GameClock.MinutesPerDay) count++;
            return count;
        }

        /// <summary>Côté expéditeur. Le serveur crédite l'ami dans le même geste.</summary>
        public WaveEntry Send(int amount, string friendId, string friendName)
        {
            int fee = FeeOf(amount);
            return Add(WaveKind.Sent, $"À {friendName}", -amount - fee, fee, friendId);
        }

        /// <summary>Facture ou échéance payée à un joueur : les frais d'un envoi, mais elle ne s'annule pas. À vérifier avant avec WhyCannotSend.</summary>
        public void PayPlayer(int amount, string friendId, string label)
        {
            int fee = FeeOf(amount);
            Add(WaveKind.Payment, label, -amount - fee, fee, friendId);
        }

        /// <summary>Côté ami. Toujours gratuit.</summary>
        public void Receive(int amount, string friendId, string friendName)
            => Add(WaveKind.Received, $"De {friendName}", amount, 0, friendId);

        /// <summary>Envoi encore annulable, ou null.</summary>
        public WaveEntry Cancelable(int id)
        {
            WaveEntry entry = history.Find(e => e.id == id);
            return entry != null && CanCancel(entry) ? entry : null;
        }

        public bool CanCancel(WaveEntry entry) => entry.Kind == WaveKind.Sent && !entry.isCanceled && world.Clock.TotalMinutes - entry.at < CancelMinutes;

        /// <summary>L'ami rend l'argent, s'il ne l'a pas dépensé.</summary>
        public bool GiveBack(int amount, string friendName)
        {
            if (amount > Balance) return false;
            Add(WaveKind.Refund, $"Annulé par {friendName}", -amount);
            return true;
        }

        public void Cancel(WaveEntry entry)
        {
            entry.isCanceled = true;
            Add(WaveKind.Refund, "Envoi annulé", -entry.amount);
        }

        public void SetSalary(bool here)
        {
            if (!IsOpen || GetsSalary == here) return;
            GetsSalary = here;
            world.Phone.Version++;
        }

        internal void EarnRide(int amount, string label) => Add(WaveKind.Received, label, amount);

        /// <summary>La caisse d'un commerce, ou son prix de vente.</summary>
        internal void EarnBusiness(int amount, string label) => Add(WaveKind.Received, label, amount);

        /// <summary>De l'argent d'un autre joueur, pour un service ou un partage.</summary>
        public void ReceiveShare(int amount, string label)
            => Add(WaveKind.Received, label, amount);

        /// <summary>Le pot d'une tontine, ou le prix d'une vente.</summary>
        public void ReceivePot(int amount, string label) => Add(WaveKind.Received, label, amount);

        /// <summary>Un cadeau du créateur du jeu, trop grand pour une ligne de l'historique. Il ne compte qu'une fois : le compte retient l'avoir reçu.</summary>
        internal bool Grant(long amount)
        {
            if (!IsOpen || amount <= 0) return false;
            Total = Math.Min(MostGiven, total + Math.Min(amount, MostGiven));
            return true;
        }

        /// <summary>Loin sous ce qu'un nombre peut tenir : salaires et ventes peuvent encore s'y ajouter sans fin.</summary>
        internal const long MostGiven = 999_000_000_000_000_000L;

        internal void PaySalary(int amount) => Add(WaveKind.Salary, "Salaire", amount);

        // ---------------------------------------------------------------- Blanchiment

        const string NotHere = "Ça n'existe pas ici";

        public bool BuyFront()
        {
            if (!world.Law.IsOpen)
            {
                world.Notify($"{NotHere}.");
                return false;
            }
            if (!IsOpen || HasFront) return false;
            if (!world.TrySpend(FrontPrice))
            {
                world.Notify($"Il faut {Francs.Of(FrontPrice)} en liquide.");
                return false;
            }
            HasFront = true;
            world.Phone.Version++;
            world.Notify("Le lavage auto est à toi. Il ne voit pas beaucoup de voitures.");
            return true;
        }

        /// <summary>Renvoie null si ce blanchiment est possible, sinon la raison du refus.</summary>
        public string WhyCannotLaunder(int amount, bool withFront)
        {
            if (!world.Law.IsOpen) return NotHere;
            if (!IsOpen || IsBlocked) return "Compte La Vague indisponible";
            if (withFront && !HasFront) return "Il te faut un commerce";
            if ((withFront ? frontDay : middlemanDay) == world.Clock.Day) return withFront ? "Une recette par jour, pas plus" : "Il ne répond plus aujourd'hui";
            if (amount <= 0 || amount > world.DirtyMoney) return "Pas autant d'argent à blanchir";
            if (!withFront && amount > MiddlemanLimit) return $"Pas plus de {Francs.Of(MiddlemanLimit)} à la fois";
            return null;
        }

        /// <summary>Glisse l'argent dans la recette du commerce : 70 % arrivent le lendemain. Une trop belle recette attire l'enquête.</summary>
        public bool UseFront(int amount)
        {
            string problem = WhyCannotLaunder(amount, true);
            if (problem != null)
            {
                world.Notify($"{problem}.");
                return false;
            }
            frontDay = world.Clock.Day;
            frontAmount = amount * (100 - FrontLoss) / 100;
            world.TakeCash(amount, amount);
            if (amount > FrontNormalDay) world.Law.AddClues(FrontClues * (amount - FrontNormalDay) / FrontNormalDay);
            world.Phone.Version++;
            world.Notify($"Recette déclarée : {Francs.Of(frontAmount)} arriveront demain sur La Vague.");
            return true;
        }

        /// <summary>L'intermédiaire verse 60 % tout de suite, sauf s'il disparaît. Et il parle parfois à la police.</summary>
        public bool UseMiddleman(int amount)
        {
            string problem = WhyCannotLaunder(amount, false);
            if (problem != null)
            {
                world.Notify($"{problem}.");
                return false;
            }
            middlemanDay = world.Clock.Day;
            world.TakeCash(amount, amount);
            world.Phone.Version++;
            if (world.Random.NextDouble() < VanishChance)
            {
                world.Notify($"L'intermédiaire a disparu avec tes {Francs.Of(amount)}. À qui te plaindre ?");
                return true;
            }
            int clean = amount * (100 - MiddlemanLoss) / 100;
            Add(WaveKind.Laundered, "Conseil en affaires", clean);
            world.Notify($"{Francs.Of(clean)} propres sur La Vague.");
            if (world.Random.NextDouble() < DenounceChance) world.Law.Raise("L'intermédiaire t'a dénoncé.");
            return true;
        }

        internal void NewDay()
        {
            if (frontAmount == 0) return;
            Add(WaveKind.Laundered, "Recette du lavage auto", frontAmount);
            frontAmount = 0;
        }


        /// <summary>L'arrestation ferme le commerce et garde ce qui était en route. Le solde, lui, reste.</summary>
        internal void LoseFront()
        {
            if (!HasFront) return;
            HasFront = false;
            frontAmount = 0;
            world.Phone.Version++;
        }

        /// <summary>Le crime est fermé : le commerce de couverture est repris à son prix, avec la recette en route.</summary>
        internal void EndLaundering()
        {
            int back = frontAmount + (HasFront ? FrontPrice : 0);
            blockedUntil = 0;
            HasFront = false;
            frontAmount = 0;
            if (back > 0) Add(WaveKind.Refund, "Commerce repris", back);
        }

        /// <summary>Le joueur change de ville : ses envois ne s'annulent plus, et l'historique ne mène plus à personne.</summary>
        internal void ForgetFriends()
        {
            foreach (WaveEntry entry in history) entry.friendId = "";
            Settle();
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.wave = new SaveData.WaveState
            {
                isOpen = IsOpen, balance = Total, best = Best, getsSalary = GetsSalary, hasFront = HasFront, openedAt = openedAt,
                blockedUntil = blockedUntil, nextId = nextId, questionDay = questionDay, smallDeposits = smallDeposits,
                frontDay = frontDay, frontAmount = frontAmount, middlemanDay = middlemanDay, history = new List<WaveEntry>(history)
            };
            Desk.SaveTo(data.wave);
        }

        internal void LoadFrom(SaveData data)
        {
            SaveData.WaveState state = data.wave ?? new SaveData.WaveState();
            IsOpen = state.isOpen;
            Total = state.balance;
            Best = state.best;
            GetsSalary = state.getsSalary;
            HasFront = state.hasFront;
            openedAt = state.openedAt;
            blockedUntil = state.blockedUntil;
            nextId = state.nextId;
            questionDay = state.questionDay;
            smallDeposits = state.smallDeposits;
            frontDay = state.frontDay;
            frontAmount = state.frontAmount;
            middlemanDay = state.middlemanDay;
            history.Clear();
            history.AddRange(state.history);
            Settle();
            Desk.LoadFrom(state);
        }
    }
}
