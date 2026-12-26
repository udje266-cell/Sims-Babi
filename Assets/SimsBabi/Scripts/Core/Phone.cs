using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une puce : son numéro, son crédit et ce qui reste du forfait.</summary>
    [Serializable]
    public sealed class SimCard
    {
        public string operatorId, number;

        /// <summary>Crédit en francs, utilisé quand il n'y a plus de forfait.</summary>
        public int credit;
        public int messages, minutes, megabytes;

        /// <summary>Fin du forfait, en minutes de jeu.</summary>
        public double validUntil;

        public Operator Operator => Operator.Find(operatorId);

        internal int Left(Usage usage) => usage == Usage.Message ? messages : usage == Usage.Call ? minutes : megabytes;

        internal void Use(Usage usage, int units)
        {
            if (usage == Usage.Message) messages -= units;
            else if (usage == Usage.Call) minutes -= units;
            else megabytes -= units;
        }
    }

    public enum UsageSource { None, FreeQuota, Plan, Credit }

    /// <summary>Ce que coûtera un message, une minute ou un mégaoctet, affiché avant l'envoi.</summary>
    public readonly struct UsageCost
    {
        public readonly UsageSource Source;
        /// <summary>Unités prises sur le quota ou le forfait.</summary>
        public readonly int Units;
        /// <summary>Francs pris sur le crédit.</summary>
        public readonly int Price;

        public UsageCost(UsageSource source, int units, int price)
        {
            Source = source;
            Units = units;
            Price = price;
        }

        public string Label(Usage usage)
        {
            string name = usage == Usage.Message ? "message" : usage == Usage.Call ? "minute" : "Mo";
            string units = $"{Units} {name}{(Units > 1 && usage != Usage.Data ? "s" : "")}";
            switch (Source)
            {
                case UsageSource.FreeQuota: return "Gratuit";
                case UsageSource.Plan: return $"{units} du forfait";
                case UsageSource.Credit: return $"{Price} F de crédit";
                default: return "Forfait et crédit épuisés";
            }
        }
    }

    /// <summary>Le téléphone du joueur : puces, forfaits, crédit et quota gratuit du jour.</summary>
    public sealed class Phone
    {
        public const int MaxSims = 2;
        const int FreeMessages = 5, FreeMinutes = 3, FreeMegabytes = 10;

        /// <summary>Vers un autre réseau, tout compte double.</summary>
        const int OtherNetwork = 2;
        public const int MaxSignal = 3;
        const double WeakCallFails = 0.35;
        public static readonly int[] Recharges = { 200, 500, 1000, 5000 };

        readonly World world;
        readonly List<SimCard> sims = new List<SimCard>();
        readonly int[] freeUsed = new int[3];
        int active, freeDay;

        /// <summary>Augmente quand une puce, un forfait ou le compte La Vague change.</summary>
        public int Version { get; internal set; }

        /// <summary>L'appareil ; null tant que le joueur n'en a pas acheté un.</summary>
        public Handset Handset { get; private set; }
        public bool IsSmart => Handset != null && Handset.IsSmart;
        public IReadOnlyList<SimCard> Sims => sims;
        public bool HasSim => sims.Count > 0;

        /// <summary>Puce utilisée pour envoyer et appeler ; null sans puce.</summary>
        public SimCard Sim => HasSim ? sims[active] : null;

        internal Phone(World world) => this.world = world;

        public bool Owns(Operator seller) => sims.Exists(sim => sim.operatorId == seller.Id);

        /// <summary>Barres de réseau là où habite le joueur ; 0 sans puce.</summary>
        public int Signal => HasSim ? Math.Min(MaxSignal, Sim.Operator.Signal(world.Commune?.Id, world.Clock.HourOfDay) + Handset.ExtraSignal) : 0;

        // ---------------------------------------------------------------- En agence

        public string WhyCannotBuy(Handset handset)
        {
            if (Handset == handset) return "C'est déjà ton téléphone";
            if (world.Money < handset.Price) return $"Il faut {Francs.Of(handset.Price)} en liquide";
            return null;
        }

        /// <summary>Achète un appareil en liquide. Les puces passent dans le nouveau.</summary>
        public bool BuyHandset(Handset handset)
        {
            string problem = WhyCannotBuy(handset);
            if (problem != null)
            {
                world.Notify(problem);
                return false;
            }
            world.TrySpend(handset.Price);
            Handset = handset;
            Version++;
            world.Notify(HasSim ? $"{handset.Name} : tes puces sont dedans." : $"{handset.Name} est à toi. Il te manque une puce.");
            return true;
        }

        public string WhyCannotBuy(Operator seller)
        {
            if (Handset == null) return "Achète d'abord un téléphone";
            if (Owns(seller)) return "Tu as déjà cette puce";
            if (sims.Count >= MaxSims) return "Deux puces au maximum";
            if (world.Money < seller.SimPrice) return $"Il faut {Francs.Of(seller.SimPrice)} en liquide";
            return null;
        }

        /// <summary>Achète une puce en liquide. La première ouvre aussi le compte La Vague.</summary>
        public bool BuySim(Operator seller)
        {
            string problem = WhyCannotBuy(seller);
            if (problem != null)
            {
                world.Notify(problem);
                return false;
            }
            world.TrySpend(seller.SimPrice);
            sims.Add(new SimCard { operatorId = seller.Id, number = $"{seller.Prefix}-{world.Random.Next(1000):000}-{world.Random.Next(1000):000}" });
            if (sims.Count == 1) world.Wave.Open();
            else active = sims.Count - 1;
            Version++;
            world.Notify($"Puce {seller.Name} achetée. Ton numéro : {Sim.number}");
            return true;
        }

        public void Select(int index)
        {
            if (index < 0 || index >= sims.Count) return;
            active = index;
            Version++;
        }

        /// <param name="withWave">Payer avec La Vague plutôt qu'en liquide, ce qui se fait depuis n'importe où.</param>
        public bool BuyPlan(Plan plan, bool withWave)
        {
            SimCard sim = sims.Find(card => card.operatorId == plan.Operator.Id);
            if (sim == null)
            {
                world.Notify($"Il te faut une puce {plan.Operator.Name}.");
                return false;
            }
            if (!Pay(plan.Price, withWave, $"Forfait {plan.Name}, {plan.Operator.Name}")) return false;
            EndPlan(sim);
            sim.messages += plan.Messages;
            sim.minutes += plan.Minutes;
            sim.megabytes += plan.Megabytes;
            // Le reste de l'ancien forfait profite de la durée la plus longue.
            sim.validUntil = Math.Max(sim.validUntil, world.Clock.TotalMinutes + plan.Days * GameClock.MinutesPerDay);
            Version++;
            world.Notify($"Forfait {plan.Name} activé pour {plan.Length}.");
            return true;
        }

        public bool BuyCredit(int amount, bool withWave)
        {
            if (!HasSim || Array.IndexOf(Recharges, amount) < 0 || !Pay(amount, withWave, $"Crédit {Sim.Operator.Name}")) return false;
            Sim.credit += amount;
            Version++;
            world.Notify($"{Francs.Of(amount)} de crédit ajoutés.");
            return true;
        }

        bool Pay(int amount, bool withWave, string label)
        {
            if (withWave ? world.Wave.TryPay(amount, label) : world.TrySpend(amount)) return true;
            world.Notify(withWave ? "Solde La Vague insuffisant." : "Pas assez de liquide.");
            return false;
        }

        // ---------------------------------------------------------------- Consommation

        void EndPlan(SimCard sim)
        {
            if (world.Clock.TotalMinutes < sim.validUntil) return;
            sim.messages = sim.minutes = sim.megabytes = 0;
        }

        static int FreeQuota(Usage usage) => usage == Usage.Message ? FreeMessages : usage == Usage.Call ? FreeMinutes : FreeMegabytes;

        /// <summary>Ce qui reste du quota gratuit d'aujourd'hui.</summary>
        public int FreeLeft(Usage usage) => FreeQuota(usage) - (freeDay == world.Clock.Day ? freeUsed[(int)usage] : 0);

        /// <summary>Unités du forfait encore valables sur une puce.</summary>
        public int PlanLeft(SimCard sim, Usage usage) => world.Clock.TotalMinutes < sim.validUntil ? sim.Left(usage) : 0;

        /// <param name="toOperatorId">Réseau du destinataire ; null pour internet.</param>
        public UsageCost CostOf(Usage usage, string toOperatorId = null)
        {
            if (!HasSim) return new UsageCost(UsageSource.None, 0, 0);
            int units = toOperatorId != null && toOperatorId != Sim.operatorId ? OtherNetwork : 1;
            int price = units * Sim.Operator.PriceOf(usage);
            UsageSource source = FreeLeft(usage) >= units ? UsageSource.FreeQuota : PlanLeft(Sim, usage) >= units ? UsageSource.Plan
                : Sim.credit >= price ? UsageSource.Credit : UsageSource.None;
            return new UsageCost(source, units, price);
        }

        /// <summary>Débite un message, une minute ou un mégaoctet. Faux, et rien n'est débité, s'il ne reste plus rien.</summary>
        public bool Use(Usage usage, string toOperatorId = null)
        {
            UsageCost cost = CostOf(usage, toOperatorId);
            switch (cost.Source)
            {
                case UsageSource.None: return false;
                case UsageSource.Credit: Sim.credit -= cost.Price; break;
                case UsageSource.Plan: Sim.Use(usage, cost.Units); break;
                default:
                    if (freeDay != world.Clock.Day) Array.Clear(freeUsed, 0, freeUsed.Length);
                    freeDay = world.Clock.Day;
                    freeUsed[(int)usage] += cost.Units;
                    break;
            }
            Version++;
            return true;
        }

        /// <summary>Une application prend un mégaoctet. Le téléphone à touches passe par un code et ne consomme rien.</summary>
        public bool UseApp()
        {
            if (!IsSmart || Use(Usage.Data)) return true;
            world.Notify("Plus d'internet : prends un forfait ou du crédit.");
            return false;
        }

        /// <summary>Un appel échoue parfois quand le réseau est faible. Il n'est alors pas facturé.</summary>
        public bool CallGoesThrough() => Signal > 1 || world.Random.NextDouble() >= WeakCallFails;

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            // Une copie : la partie continue pendant que le serveur écrit.
            foreach (SimCard sim in sims)
                data.sims.Add(new SimCard
                {
                    operatorId = sim.operatorId, number = sim.number, credit = sim.credit, messages = sim.messages, minutes = sim.minutes,
                    megabytes = sim.megabytes, validUntil = sim.validUntil
                });
            data.handsetId = Handset != null ? Handset.Id : "";
            data.activeSim = active;
            data.freeDay = freeDay;
            for (int i = 0; i < freeUsed.Length; i++) data.freeUsed[i] = freeUsed[i];
        }

        internal void LoadFrom(SaveData data)
        {
            sims.Clear();
            sims.AddRange(data.sims);
            Handset = Handset.Find(data.handsetId);
            active = data.activeSim;
            freeDay = data.freeDay;
            for (int i = 0; i < freeUsed.Length; i++) freeUsed[i] = data.freeUsed[i];
            Version++;
        }
    }
}
