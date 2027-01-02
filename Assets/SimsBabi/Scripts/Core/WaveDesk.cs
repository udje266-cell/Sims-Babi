using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un client du guichet, géré par le jeu.</summary>
    public sealed class DeskCustomer
    {
        public string Name = "";
        public bool IsDeposit;
        public int Amount;

        /// <summary>Billets posés sur le comptoir pour un dépôt. Il en manque parfois, et l'un d'eux peut être faux.</summary>
        public List<int> Notes = new List<int>();
        public int Fake = None;
        public const int None = -1;

        /// <summary>Ce que valent vraiment les billets posés.</summary>
        public int RealSum
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Notes.Count; i++)
                    if (i != Fake) sum += Notes[i];
                return sum;
            }
        }

        public bool IsHonest => !IsDeposit || RealSum == Amount;
    }

    /// <summary>
    /// Le métier d'agent La Vague : un guichet, deux caisses à garder en équilibre et une commission.
    /// Un dépôt remplit la caisse et vide le compte ; un retrait fait l'inverse. Une erreur se paie de sa poche.
    /// </summary>
    public sealed class WaveDesk
    {
        public const int Price = 150000;
        public static readonly int[] Notes = { 10000, 5000, 2000, 1000, 500 };
        public static readonly string[] Grades = { "Agent débutant", "Agent confirmé", "Agent principal" };
        static readonly int[] ServedForGrade = { 0, 60, 200 };
        /// <summary>Commission en millièmes, et plus gros montant confié, selon le grade.</summary>
        static readonly int[] PerThousand = { 10, 15, 20 }, Largest = { 40000, 70000, 100000 };

        const int SmallestAmount = 2000, SmallestCommission = 100, MostNotes = 18;
        const double DepositChance = 0.55, ShortChance = 0.15, FakeChance = 0.12;
        const int GoodService = 1, GoodEye = 3, WrongRefusal = 8, LeftWaiting = 4, FullTrust = 100;
        static readonly string[] Names = { "Awa", "Yao", "Fatou", "Serge", "Aminata", "Kouassi", "Mariam", "Didier", "Affoué", "Moussa", "Grâce", "Ismaël", "Rokia", "Jean-Marc", "Salimata", "Franck" };

        readonly World world;
        int customers, net, earned;

        public bool IsOwned { get; private set; }

        /// <summary>Clients bien servis depuis le début.</summary>
        public int Served { get; private set; }

        /// <summary>De 0 à 100 : plus on lui fait confiance, plus les clients se suivent.</summary>
        public int Trust { get; private set; } = FullTrust / 2;

        /// <summary>Commission de la journée en cours, versée à la fermeture.</summary>
        public int Earned => earned;

        internal WaveDesk(World world) => this.world = world;

        public int Grade => Served >= ServedForGrade[2] ? 2 : Served >= ServedForGrade[1] ? 1 : 0;
        public double SecondsBetween => 14.0 - 8.0 * Trust / FullTrust;
        public int CommissionOn(int amount) => Math.Max(SmallestCommission, amount / 1000 * PerThousand[Grade]);

        /// <summary>Renvoie null si le guichet peut ouvrir ou s'acheter, sinon la raison du refus.</summary>
        public string WhyCannotOpen
        {
            get
            {
                if (!world.Wave.IsOpen) return "Achète d'abord une puce";
                if (world.Wave.IsBlocked) return "Compte bloqué pour vérification";
                if (world.Law.RecordDaysLeft > 0) return $"Casier judiciaire : encore {world.Law.RecordDaysLeft} jours";
                return !IsOwned && world.Funds < Price ? $"Il faut {Francs.Of(Price)}" : null;
            }
        }

        public bool Buy()
        {
            if (IsOwned || WhyCannotOpen != null || !world.TryPay(Price, "Guichet La Vague")) return false;
            IsOwned = true;
            world.Phone.Version++;
            world.Notify("Le guichet est à toi. Garde toujours du liquide et du solde.");
            return true;
        }

        // ---------------------------------------------------------------- Clients

        public DeskCustomer NextCustomer()
        {
            Random random = world.Random;
            var customer = new DeskCustomer
            {
                Name = Names[random.Next(Names.Length)], IsDeposit = random.NextDouble() < DepositChance, Amount = 500 * random.Next(SmallestAmount / 500, Largest[Grade] / 500 + 1)
            };
            if (!customer.IsDeposit) return customer;

            List<int> notes = customer.Notes;
            int left = customer.Amount;
            foreach (int note in Notes)
                for (; left >= note; left -= note) notes.Add(note);
            // Personne n'arrive avec le compte le plus simple.
            for (int i = random.Next(5); i > 0 && notes.Count < MostNotes; i--) Split(notes, random.Next(notes.Count));
            for (int i = notes.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1), moved = notes[i];
                notes[i] = notes[other];
                notes[other] = moved;
            }
            double trick = random.NextDouble();
            if (trick < ShortChance && notes.Count > 1) notes.RemoveAt(random.Next(notes.Count));
            else if (trick < ShortChance + FakeChance) customer.Fake = random.Next(notes.Count);
            return customer;
        }

        static void Split(List<int> notes, int index)
        {
            int note = notes[index];
            if (note == 500) return;
            notes.RemoveAt(index);
            if (note == 5000)
            {
                notes.Add(2000);
                notes.Add(2000);
                notes.Add(1000);
                return;
            }
            notes.Add(note / 2);
            notes.Add(note / 2);
        }

        /// <summary>Ce qui manque à l'agent pour servir ce client, ou null.</summary>
        public string WhyCannotServe(DeskCustomer customer)
        {
            if (customer.IsDeposit && customer.Amount > world.CashRoom) return $"Tu portes déjà presque {Francs.Of(World.CashLimit)} en espèces";
            if (customer.IsDeposit) return customer.Amount > world.Wave.Balance ? "Solde La Vague insuffisant" : null;
            // L'argent sale ne sort pas par ce guichet : La Vague compare les caisses chaque soir.
            return customer.Amount > world.Money - world.DirtyMoney ? "Pas assez de liquide propre" : null;
        }

        /// <param name="given">Pour un retrait, la somme remise au client.</param>
        /// <returns>Faux si le client attend encore.</returns>
        public bool Serve(DeskCustomer customer, int given)
        {
            string problem = WhyCannotServe(customer);
            if (problem == null && !customer.IsDeposit)
            {
                if (given < customer.Amount) problem = $"{customer.Name} recompte : il manque {Francs.Of(customer.Amount - given)}";
                else if (given > world.Money - world.DirtyMoney) problem = "Pas assez de liquide propre";
            }
            if (problem != null)
            {
                world.Notify($"{problem}.");
                return false;
            }

            int lost;
            if (customer.IsDeposit)
            {
                world.Earn(customer.RealSum, CashOrigin.Work);
                Move(-customer.Amount);
                lost = customer.Amount - customer.RealSum;
                if (lost > 0) world.Notify(customer.Fake >= 0 ? $"Un billet était faux : {Francs.Of(lost)} pour ta poche." : $"Il manquait {Francs.Of(lost)} sur le comptoir. C'est pour ta poche.");
            }
            else
            {
                world.TakeCash(given, 0);
                Move(customer.Amount);
                lost = given - customer.Amount;
                if (lost > 0) world.Notify($"{customer.Name} repart vite : tu as donné {Francs.Of(lost)} de trop.");
            }
            earned += CommissionOn(customer.Amount);
            if (lost == 0) Reward(GoodService);
            return true;
        }

        public void Refuse(DeskCustomer customer)
        {
            if (!customer.IsHonest)
            {
                world.Notify(customer.Fake >= 0 ? "Bien vu : un billet était faux." : $"Bien vu : il manquait {Francs.Of(customer.Amount - customer.RealSum)}.");
                Reward(GoodEye);
            }
            // Dire non faute de caisse n'est pas une faute.
            else if (WhyCannotServe(customer) == null)
            {
                world.Notify($"Le compte de {customer.Name} était bon. Il va le raconter.");
                Trust = Math.Max(0, Trust - WrongRefusal);
            }
        }

        public void Lose(DeskCustomer customer)
        {
            world.Notify($"{customer.Name} en a eu assez d'attendre.");
            Trust = Math.Max(0, Trust - LeftWaiting);
        }

        /// <summary>Un vrai joueur vient de passer au guichet.</summary>
        public void EarnFrom(int amount) => earned += CommissionOn(amount);

        void Reward(int trust)
        {
            int grade = Grade;
            Served++;
            customers++;
            Trust = Math.Min(FullTrust, Trust + trust);
            if (Grade > grade) world.Notify($"Te voilà {Grades[Grade].ToLowerInvariant()} : ta commission monte.");
        }

        void Move(int amount)
        {
            net += amount;
            world.Wave.MoveForDesk(amount);
        }

        /// <summary>Verse la commission et range la journée en deux lignes dans l'historique.</summary>
        public void Close()
        {
            if (customers == 0 && earned == 0) return;
            world.Wave.CloseDesk(net, earned, customers);
            world.Notify($"Guichet fermé : {customers} client{(customers > 1 ? "s" : "")}, {Francs.Of(earned)} de commission.");
            customers = net = earned = 0;
        }

        internal void SaveTo(SaveData.WaveState state)
        {
            state.hasDesk = IsOwned;
            state.deskServed = Served;
            state.deskTrust = Trust;
            state.deskEarned = earned;
        }

        internal void LoadFrom(SaveData.WaveState state)
        {
            IsOwned = state.hasDesk;
            Served = state.deskServed;
            Trust = state.deskTrust;
            earned = state.deskEarned;
        }
    }
}
