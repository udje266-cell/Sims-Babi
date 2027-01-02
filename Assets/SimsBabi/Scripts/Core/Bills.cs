using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum BillKind { Rent, Power, Water }

    /// <summary>Open : arrivée, à payer avant la fin du mois. Late : la fin du mois est passée sans argent.</summary>
    public enum BillState { Open, Paid, Late }

    /// <summary>Une facture du logement. Demandé par le créateur : l'électricité, l'eau et le loyer arrivent chacun à part.</summary>
    [Serializable]
    public sealed class Bill
    {
        public BillKind kind;
        public BillState state;
        public int amount;

        /// <summary>Le mois qu'elle compte, depuis le premier du jeu.</summary>
        public int month;

        /// <summary>Ce qu'un kilowattheure et un mètre cube coûtent ici, pour montrer la consommation : des prix de jeu.</summary>
        const int PowerUnit = 85, WaterUnit = 400;

        static readonly string[] Names = { "Loyer", "Électricité", "Eau" }, Senders = { "Ton propriétaire", "Babi Courant", "Babi Eau" }, Icons = { "maison", "energie", "eau" };

        public string Name => Names[(int)kind];

        /// <summary>Qui l'envoie : des fournisseurs inventés.</summary>
        public string Sender => Senders[(int)kind];
        public string Icon => Icons[(int)kind];
        public string Use => kind == BillKind.Power ? $"{amount / PowerUnit} kWh" : kind == BillKind.Water ? $"{amount / WaterUnit} m³" : "Le mois entier";
        public string MonthName => GameClock.NameOfMonth(month);
    }

    /// <summary>
    /// Les factures du mois. Elles arrivent un jour réel avant la fin du mois ; le joueur les paie quand il veut, sinon elles se paient seules le dernier jour.
    /// Sans assez d'argent, on paie ce qui peut l'être : le loyer d'abord, puis l'électricité, puis l'eau. Le reste est en retard.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Journée du mois où elles arrivent, et factures gardées.</summary>
        public const int BillDay = GameClock.DaysPerMonth - GameClock.DaysPerPayday;
        const int BillsKept = 12;

        readonly List<Bill> bills = new List<Bill>();

        /// <summary>De la plus ancienne à la plus récente.</summary>
        public IReadOnlyList<Bill> Bills => bills;

        int MonthIndex => (Clock.Day - 1) / GameClock.DaysPerMonth;

        /// <summary>L'eau du mois, puis l'électricité : à elles deux, UtilityBill.</summary>
        public int WaterCharge => Math.Min(UtilityBill, WaterBill + (IsStaying ? 0 : Household.ExtraBill / 2));
        public int PowerCharge => UtilityBill - WaterCharge;

        /// <summary>Ce qui reste à payer parmi les factures arrivées.</summary>
        public int OpenBills => Sum(BillState.Open);

        /// <summary>Les factures de ce mois déjà payées d'avance.</summary>
        int PaidEarly
        {
            get
            {
                int total = 0;
                foreach (Bill bill in bills)
                    if (bill.state == BillState.Paid && bill.month == MonthIndex) total += bill.amount;
                return total;
            }
        }

        int Sum(BillState state)
        {
            int total = 0;
            foreach (Bill bill in bills)
                if (bill.state == state) total += bill.amount;
            return total;
        }

        int LateMonths(BillKind kind)
        {
            int count = 0;
            foreach (Bill bill in bills)
                if (bill.kind == kind && bill.state == BillState.Late) count++;
            return count;
        }

        /// <summary>Deux factures d'eau en retard : plus de douche ni de lavabo jusqu'au paiement.</summary>
        public bool IsWaterCut => !IsStaying && LateMonths(BillKind.Water) >= MaxUnpaidMonths;

        /// <summary>Chaque journée : le courrier du mois, s'il n'est pas encore passé.</summary>
        void UpdateBills()
        {
            if (Debt == 0) SettleLate();
            if (Clock.DayOfMonth < BillDay || !HasHome || !IssueBills(MonthIndex) || !isOnline) return;
            string list = "";
            foreach (Bill bill in bills)
                if (bill.state == BillState.Open) list += (list.Length > 0 ? ", " : "") + $"{bill.Name.ToLowerInvariant()} {Francs.Of(bill.amount)}";
            Notify($"Tes factures sont dans ta boîte aux lettres : {list}.");
        }

        /// <summary>Écrit les factures de ce mois. Faux si elles le sont déjà, ou s'il n'y a rien à payer.</summary>
        bool IssueBills(int month)
        {
            if (bills.Exists(bill => bill.month == month)) return false;
            int before = bills.Count, water = WaterCharge, power = UtilityBill - water;
            void Write(BillKind kind, int amount)
            {
                if (amount > 0) bills.Add(new Bill { kind = kind, amount = amount, month = month });
            }
            Write(BillKind.Rent, Rent);
            Write(BillKind.Power, power);
            Write(BillKind.Water, water);
            bool isNew = bills.Count > before;
            while (bills.Count > BillsKept && bills.Exists(bill => bill.state == BillState.Paid)) bills.RemoveAt(bills.FindIndex(bill => bill.state == BillState.Paid));
            return isNew;
        }

        /// <summary>Paie une facture sans attendre la fin du mois, ou une facture en retard. Renvoie null, sinon la raison.</summary>
        public string PayBill(BillKind kind, int month)
        {
            Bill bill = bills.Find(one => one.kind == kind && one.month == month && one.state != BillState.Paid);
            if (bill == null) return "Cette facture est déjà payée.";
            string problem = WhyCannotPay(bill);
            if (problem != null) return problem;
            TryPay(bill.amount, bill.Name);
            if (bill.state == BillState.Late)
            {
                Debt = Math.Max(0, Debt - bill.amount);
                UnpaidMonths = Debt == 0 ? 0 : Math.Min(UnpaidMonths, Math.Max(1, IsOwner ? LateMonths(BillKind.Power) : LateMonths(BillKind.Rent)));
            }
            bill.state = BillState.Paid;
            if (kind == BillKind.Rent) OnOwnRentPaid();
            Notify($"{bill.Name} de {bill.MonthName.ToLowerInvariant()} : {Francs.Of(bill.amount)} payés.");
            return null;
        }

        /// <summary>Le loyer d'un joueur suit son contrat : il passe en entier, avec l'argent propre, le dernier jour.</summary>
        public string WhyCannotPay(Bill bill)
        {
            if (IsTenant && bill.state == BillState.Late) return "Règle tout ton retard d'un coup.";
            if (IsTenant && bill.kind == BillKind.Rent) return "Payé tout seul le dernier jour.";
            return bill.amount > Funds ? $"Il te faut {Francs.Of(bill.amount)}." : null;
        }

        void OnOwnRentPaid()
        {
            MonthsPaid++;
            Report(Wish.Deeds.RentPaid);
        }

        /// <summary>Plus rien en retard.</summary>
        void SettleLate()
        {
            foreach (Bill bill in bills)
                if (bill.state == BillState.Late) bill.state = BillState.Paid;
        }

        /// <summary>Il quitte ce logement : ses factures aussi. Les mois finis restent en mémoire.</summary>
        void ForgetBills()
        {
            int month = MonthIndex;
            bills.RemoveAll(bill => bill.month == month || bill.state != BillState.Paid);
        }

        /// <summary>
        /// Assez d'argent pour tout : chaque facture sort à son nom. Sinon, ce qui peut l'être dans l'ordre, et le reste devient du retard.
        /// Ne sert pas au locataire d'un joueur : son propriétaire attend un loyer entier, voir CloseMonth.
        /// </summary>
        /// <param name="help">La part de la maisonnée, déjà versée.</param>
        void PayMonth(List<Bill> open, int help)
        {
            int due = Debt + Sum(BillState.Open) - help;
            bool isAll = due <= Funds;
            if (isAll && Debt > 0)
            {
                int old = Math.Max(0, Debt - help);
                help -= Debt - old;
                TryPay(old, "Factures en retard");
                Debt = 0;
                SettleLate();
            }
            string paid = "", late = "";
            foreach (Bill bill in open)
            {
                int cost = Math.Max(0, bill.amount - help);
                if (TryPay(cost, bill.Name))
                {
                    help -= bill.amount - cost;
                    bill.state = BillState.Paid;
                    if (bill.kind == BillKind.Rent) OnOwnRentPaid();
                    paid += (paid.Length > 0 ? ", " : "") + $"{bill.Name.ToLowerInvariant()} {Francs.Of(bill.amount)}";
                    continue;
                }
                bill.state = BillState.Late;
                Debt += bill.amount;
                late += (late.Length > 0 ? ", " : "") + bill.Name.ToLowerInvariant();
            }
            if (help > 0)
            {
                int settled = Math.Min(help, Debt);
                Debt -= settled;
                if (help > settled) EarnSale(help - settled, "Part de ta maisonnée");
            }
            if (paid.Length > 0) Notify($"Payé ce mois-ci : {paid}.");
            if (Debt == 0)
            {
                SettleLate();
                UnpaidMonths = 0;
                return;
            }
            if (late.Length > 0) UnpaidMonths = Math.Min(UnpaidMonths + 1, MaxUnpaidMonths);
            if (late.Length == 0) return;
            Notify($"Impayé : {late}. Tu dois {Francs.Of(Debt)}. " + (IsPowerCutForDebt ? "Le courant est coupé jusqu'au paiement." : IsWaterCut ? "L'eau est coupée jusqu'au paiement."
                : IsOwner || LateMonths(BillKind.Rent) == 0 ? "Après deux mois en retard, c'est coupé." : "Le propriétaire s'impatiente."));
        }
    }
}
