using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Ce que la police sait du joueur : indices, niveau de recherche, prison et casier.
    /// Le crime paie sur un coup, mais presque jamais sur la durée.
    /// </summary>
    public sealed class Law
    {
        public const int MaxWanted = 3;

        /// <summary>À partir de là, un policier peut fouiller le joueur, même s'il n'est pas recherché.</summary>
        public const float SuspectClues = 30f;
        /// <summary>À partir de là, la police connaît son nom.</summary>
        public const float KnownClues = 60f;
        const float MaxClues = 100f, CluesLostPerDay = 8f;
        const double WitnessChance = 0.15, CluesPerWitnessChance = 300.0;
        const double CaughtAtWorkChance = 0.15;

        /// <summary>Liquide qu'une fouille laisse au joueur.</summary>
        public const int SeizureLimit = 100000;

        const double GameMinutesPerMinute = GameClock.MinutesPerDay / 60;
        // En minutes réelles, par étoile. Doublé à chaque nouvelle arrestation.
        const int SentencePerStar = 10, MaxSentence = 60;
        const int FirstFine = 25000, MaxFine = 200000, MaxDoublings = 4;
        const int BailPerMinute = 6000;
        const int RecordDays = 3 * GameClock.DaysPerMonth;
        /// <summary>L'atelier : une minute de peine en moins, au plus une fois par demi-heure de jeu.</summary>
        const double WorkshopPause = 30.0;
        const float PrisonFloor = 30f;

        readonly World world;
        double nextWorkshop;
        int lastCrimeDay;

        /// <summary>De 0 (libre) à 3 (très recherché).</summary>
        public int Wanted { get; private set; }

        /// <summary>De 0 à 100 ; ils s'effacent avec le temps.</summary>
        public float Clues { get; private set; }
        public int Arrests { get; private set; }

        /// <summary>Heure de sortie, en minutes de jeu.</summary>
        public double JailUntil { get; private set; }
        public int RecordUntilDay { get; private set; }

        internal Law(World world) => this.world = world;

        public bool IsJailed => world.Clock.TotalMinutes < JailUntil;
        public bool IsSuspect => Wanted > 0 || Clues >= SuspectClues;

        /// <summary>Jours de casier restants ; 0 si le casier est vierge.</summary>
        public int RecordDaysLeft => Math.Max(0, RecordUntilDay - world.Clock.Day);

        /// <summary>Temps de prison restant, en secondes réelles.</summary>
        public int JailSeconds => (int)Math.Max(0.0, (JailUntil - world.Clock.TotalMinutes) / SharedTime.GameMinutesPerSecond);

        // ---------------------------------------------------------------- Le coup et ses suites

        /// <summary>Une journée de métier illégal vient de finir.</summary>
        internal void Commit(Job job)
        {
            lastCrimeDay = world.Clock.Day;
            Clues = Math.Min(MaxClues, Clues + job.Clues);
            if (world.Random.NextDouble() < WitnessChance + Clues / CluesPerWitnessChance) Raise("Un témoin a prévenu la police.");
            else if (Clues >= KnownClues && Wanted == 0) Raise("À force d'indices, la police a trouvé ton nom.");
        }

        /// <summary>Des questions restées sans réponse, une recette trop belle…</summary>
        internal void AddClues(float clues) => Clues = Math.Min(MaxClues, Clues + clues);

        internal void Raise(string reason)
        {
            Wanted = Math.Min(MaxWanted, Wanted + 1);
            world.Notify($"{reason} Tu es recherché !");
        }

        /// <summary>La police surveille le travail d'un joueur recherché, quel que soit son métier.</summary>
        internal void CheckAtWork(bool isOnline)
        {
            if (Wanted > 0 && isOnline && world.Random.NextDouble() < CaughtAtWorkChance * Wanted) Arrest("La police t'attendait à ton travail.");
        }

        internal void NewDay(bool isOnline)
        {
            Clues = Math.Max(0f, Clues - CluesLostPerDay);
            if (Wanted == 0) return;
            if (Wanted == MaxWanted && isOnline && !world.IsOutside)
            {
                Arrest("La police est entrée chez toi cette nuit.");
                return;
            }
            // Une étoile s'efface par journée tranquille.
            if (world.Clock.Day <= lastCrimeDay + 1) return;
            Wanted--;
            if (Wanted == 0) world.Notify("La police ne te cherche plus.");
        }

        // ---------------------------------------------------------------- Prison

        /// <param name="isSurrender">Se rendre divise la peine par deux.</param>
        public void Arrest(string reason, bool isSurrender = false)
        {
            if (IsJailed) return;
            int doubled = 1 << Math.Min(Arrests, MaxDoublings);
            int minutes = Math.Min(MaxSentence, SentencePerStar * Math.Max(1, Wanted) * doubled);
            if (isSurrender) minutes /= 2;
            int fine = Math.Min(MaxFine, FirstFine * doubled);
            int seized = world.SeizeAll(fine);
            world.Wave.LoseFront();
            JailUntil = world.Clock.TotalMinutes + minutes * GameMinutesPerMinute;
            nextWorkshop = 0;
            Arrests++;
            Wanted = 0;
            Clues = 0f;
            RecordUntilDay = world.Clock.Day + RecordDays;
            world.Notify($"{reason} {minutes} minutes de prison. {seized} F saisis, et {fine} F d'amende en fin de mois.");
        }

        /// <summary>Un policier fouille le joueur. Renvoie la somme saisie.</summary>
        public int Search()
        {
            int seized = Math.Max(0, world.Money - SeizureLimit);
            if (seized > 0) world.TrySpend(seized);
            world.Notify(seized > 0 ? $"Fouille : tu ne peux pas justifier ton liquide. {seized} F saisis."
                : "Contrôle d'identité : rien à signaler, pour cette fois.");
            return seized;
        }

        /// <summary>Prix de la sortie immédiate : il baisse avec la peine qui reste.</summary>
        public int Bail => (JailSeconds + 59) / 60 * BailPerMinute;

        /// <summary>La caution se paie avec La Vague : en prison, on n'a plus de liquide.</summary>
        public bool PayBail()
        {
            if (!IsJailed) return false;
            if (!world.Wave.TryPay(Bail, "Caution"))
            {
                world.Notify("Solde La Vague insuffisant pour la caution.");
                return false;
            }
            JailUntil = world.Clock.TotalMinutes;
            Release();
            return true;
        }

        void Release()
        {
            world.SetOutside(false);
            world.Notify("Tu es libre. Ton casier ferme certains métiers pendant trois mois de jeu.");
        }

        /// <summary>Un moment à l'atelier contre une minute de peine.</summary>
        public void WorkInPrison()
        {
            if (!IsJailed) return;
            if (world.Clock.TotalMinutes < nextWorkshop)
            {
                world.Notify("L'atelier est plein. Reviens dans une minute.");
                return;
            }
            nextWorkshop = world.Clock.TotalMinutes + WorkshopPause;
            JailUntil -= GameMinutesPerMinute;
            world.Notify("Travail fait : une minute de prison en moins.");
        }

        /// <summary>En prison, on est nourri et logé, sans plus.</summary>
        internal void Tick(double before)
        {
            if (before >= JailUntil) return;
            for (int i = 0; i < Needs.Count; i++) world.Player.Needs[(NeedType)i] = Math.Max(world.Player.Needs[(NeedType)i], PrisonFloor);
            if (!IsJailed) Release();
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.wanted = Wanted;
            data.clues = Clues;
            data.arrests = Arrests;
            data.jailUntil = JailUntil;
            data.recordUntilDay = RecordUntilDay;
            data.lastCrimeDay = lastCrimeDay;
        }

        internal void LoadFrom(SaveData data)
        {
            Wanted = data.wanted;
            Clues = data.clues;
            Arrests = data.arrests;
            JailUntil = data.jailUntil;
            RecordUntilDay = data.recordUntilDay;
            lastCrimeDay = data.lastCrimeDay;
        }
    }
}
