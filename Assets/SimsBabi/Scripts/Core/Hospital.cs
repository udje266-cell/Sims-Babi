using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// On ne meurt que de faim, et le même personnage se réveille à l'hôpital. Il garde tout, sauf le prix de la facture.
    /// Sa dette est à part : elle ne mène jamais à l'expulsion.
    /// </summary>
    public sealed class Hospital
    {
        // ---------------------------------------------------------------- Réglages
        /// <summary>Prix d'une hospitalisation, puis le plus que l'on rembourse à la fin de chaque mois de jeu.</summary>
        public const int Bill = 250000, MonthlyPayment = 25000;

        /// <summary>Temps passé la faim à zéro avant l'hôpital, puis dernier avertissement, en minutes de jeu.</summary>
        public const float FatalMinutes = 12 * 60, LastWarningMinutes = 2 * 60;
        const float HungerAfter = 60f, OtherNeedsAfter = 40f;

        readonly World world;
        float hungryMinutes;
        bool hasArrived;

        /// <summary>Ce qui reste dû, toutes hospitalisations comprises.</summary>
        public int Debt { get; private set; }

        /// <summary>Part de la dernière facture réglée en arrivant.</summary>
        public int Paid { get; private set; }

        /// <summary>Vrai tant que le joueur n'a pas fermé l'écran du réveil.</summary>
        public bool IsWakingUp { get; private set; }

        internal Hospital(World world) => this.world = world;

        /// <summary>La faim est à zéro, et le temps est compté.</summary>
        public bool IsStarving => hungryMinutes > 0f;

        /// <summary>Minutes de jeu avant l'hôpital, si rien n'est mangé.</summary>
        public float MinutesLeft => Math.Max(0f, FatalMinutes - hungryMinutes);

        /// <summary>Ce qui sera demandé à la fin du mois.</summary>
        public int Instalment => Math.Min(MonthlyPayment, Debt);

        internal void Tick(float minutes, bool isOnline)
        {
            if (world.Player.Needs[NeedType.Hunger] > 0f)
            {
                hungryMinutes = 0f;
                return;
            }
            // Hors connexion, en prison, au travail ou en sortie, le compteur attend.
            if (!isOnline || world.Law.IsJailed || world.Player.State == SimState.Away) return;
            float before = hungryMinutes;
            hungryMinutes += minutes;
            bool Crosses(float mark) => before < mark && hungryMinutes >= mark;
            if (hungryMinutes >= FatalMinutes) Admit();
            else if (before == 0f) world.Notify($"Tu n'as plus rien dans le ventre ! Mange, ou c'est l'hôpital dans {Hours(FatalMinutes)} heures de jeu.");
            else if (Crosses(FatalMinutes / 2f)) world.Notify($"Tu as très faim. Mange vite : l'hôpital dans {Hours(FatalMinutes / 2f)} heures de jeu.");
            else if (Crosses(FatalMinutes - LastWarningMinutes)) world.Notify($"Tu vas t'évanouir de faim ! Plus que {Hours(LastWarningMinutes)} heures de jeu pour manger.");
        }

        static int Hours(float minutes) => (int)(minutes / 60f);

        void Admit()
        {
            hungryMinutes = 0f;
            world.Player.Teleport(HomeTemplate.Entrance);
            Needs needs = world.Player.Needs;
            for (int i = 0; i < Needs.Count; i++) needs[(NeedType)i] = Math.Max(needs[(NeedType)i], OtherNeedsAfter);
            needs[NeedType.Hunger] = HungerAfter;

            int left = Bill;
            // Payer fait de la place : l'argent qui attendait arrive, et sert aussi.
            while (left > 0 && world.Funds > 0)
            {
                int part = Math.Min(left, world.Funds);
                if (!world.TryPay(part, "Hôpital")) break;
                left -= part;
            }
            Paid = Bill - left;
            Debt += left;
            IsWakingUp = hasArrived = true;
        }

        /// <summary>Un soignant l'a fait manger sur place : le compte à rebours s'arrête, sans hospitalisation ni facture.</summary>
        public void FeedOnSpot()
        {
            hungryMinutes = 0f;
            world.Player.Needs[NeedType.Hunger] = Math.Max(world.Player.Needs[NeedType.Hunger], OtherNeedsAfter);
        }

        /// <summary>Vrai une seule fois après une admission : le serveur sort alors le joueur de là où il était.</summary>
        public bool TakePatient()
        {
            bool result = hasArrived;
            hasArrived = false;
            return result;
        }

        /// <summary>Le joueur a lu sa facture et rentre.</summary>
        public void Leave() => IsWakingUp = false;

        /// <summary>Règle toute la dette. Un second appui ne trouve plus rien à payer.</summary>
        public bool PayAll()
        {
            if (Debt == 0) return false;
            if (!world.TryPay(Debt, "Hôpital"))
            {
                world.Notify($"Il te faut {Francs.Of(Debt)}.");
                return false;
            }
            Debt = 0;
            world.Notify("Tu ne dois plus rien à l'hôpital.");
            return true;
        }

        /// <summary>Sans de quoi payer ce mois-ci, rien n'est pris et rien ne s'ajoute.</summary>
        internal void CloseMonth()
        {
            int amount = Instalment;
            if (amount == 0 || !world.TryPay(amount, "Hôpital")) return;
            Debt -= amount;
            world.Notify(Debt > 0 ? $"Hôpital : {Francs.Of(amount)} remboursés, reste {Francs.Of(Debt)}." : "Hôpital : tu as fini de rembourser.");
        }

        internal void SaveTo(SaveData data)
        {
            data.hungryMinutes = hungryMinutes;
            data.hospitalDebt = Debt;
            data.hospitalPaid = Paid;
            data.isWakingUp = IsWakingUp;
        }

        internal void LoadFrom(SaveData data)
        {
            hungryMinutes = data.hungryMinutes;
            Debt = data.hospitalDebt;
            Paid = data.hospitalPaid;
            IsWakingUp = data.isWakingUp;
        }
    }
}
