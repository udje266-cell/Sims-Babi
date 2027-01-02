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

        const double GameMinutesPerMinute = SharedTime.GameMinutesPerMinute;
        // En minutes réelles, par étoile. Doublé à chaque nouvelle arrestation.
        const int SentencePerStar = 10, MaxSentence = 60;
        const int FirstFine = 25000, MaxFine = 200000, MaxDoublings = 4;
        const int BailPerMinute = 6000;
        const int RecordDays = 3 * GameClock.DaysPerWeek;
        /// <summary>Un travail retire une minute de peine, au plus une fois par demi-heure de jeu. Le reste revient plus vite.</summary>
        const double WorkshopPause = 30.0, LeisurePause = 8.0;
        const double SolvedChance = 0.45;
        const float TestimonyClues = 15f;
        const float PrisonFloor = 30f;

        readonly World world;
        double nextWorkshop, nextLeisure;
        int complaintAmount, lastAccusationDay = -1;
        int lastCrimeDay;

        /// <summary>De 0 (libre) à 3 (très recherché).</summary>
        public int Wanted { get; private set; }

        /// <summary>De 0 à 100 ; ils s'effacent avec le temps.</summary>
        public float Clues { get; private set; }
        public int Arrests { get; private set; }

        /// <summary>Heure de sortie, en minutes de jeu.</summary>
        public double JailUntil { get; private set; }
        public int RecordUntilDay { get; private set; }

        /// <summary>Un avocat a déjà plaidé pour cette peine, et ce qu'il a obtenu, en pour cent. La caution suit la peine qui reste : elle baisse d'autant.</summary>
        public bool WasDefended { get; private set; }
        public int BailCut { get; private set; }

        /// <summary>Ce que l'avocat peut dire de vrai sur la dernière arrestation. Pas enregistré : après une coupure du serveur, il plaide autre chose.</summary>
        public bool HasSurrendered { get; private set; }
        public bool HadJob { get; private set; }

        /// <summary>Somme volée au joueur, pour laquelle il peut encore porter plainte.</summary>
        public int Stolen { get; private set; }

        /// <summary>Jour de la réponse à la plainte en cours ; 0 sans plainte.</summary>
        public int ComplaintDay { get; private set; }

        /// <summary>Jour où il pourra de nouveau s'en prendre à un distributeur.</summary>
        public int NextRobberyDay { get; private set; }

        internal Law(World world) => this.world = world;

        /// <summary>Faux dans la ville des moins de 18 ans : ni indice, ni recherche, ni prison, ni métier illégal. Ce n'est pas dans la partie enregistrée.</summary>
        public bool IsOpen { get; private set; } = true;

        /// <summary>Le serveur ferme le crime à chaque connexion. Tout ce qui restait s'efface, sans rien coûter au joueur.</summary>
        public void Close()
        {
            IsOpen = false;
            Forget();
            world.LeaveCrime();
        }

        void Forget()
        {
            Wanted = Arrests = RecordUntilDay = 0;
            Clues = 0f;
            JailUntil = 0;
            WasDefended = HasSurrendered = HadJob = false;
            BailCut = 0;
            NextRobberyDay = 0;
        }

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
            if (!IsOpen) return;
            lastCrimeDay = world.Clock.Day;
            Clues = Math.Min(MaxClues, Clues + job.Clues);
            if (world.Random.NextDouble() < WitnessChance + Clues / CluesPerWitnessChance) Raise("Un témoin a prévenu la police.");
            else if (Clues >= KnownClues && Wanted == 0) Raise("À force d'indices, la police a trouvé ton nom.");
        }

        /// <summary>Null s'il peut s'en prendre à un distributeur, sinon pourquoi pas.</summary>
        public string WhyCannotRob => !IsOpen || IsJailed ? "Impossible ici" : world.Job != null && world.Job.IsPolice ? "Pas toi : tu es de la police"
            : world.Clock.Day < NextRobberyDay ? $"Trop tôt : on se souvient de toi. Encore {GameClock.RealTime(NextRobberyDay - world.Clock.Day)}" : null;

        /// <summary>Il s'y met : qu'il réussisse, rate ou abandonne, c'est son essai.</summary>
        public void StartRobbery()
        {
            NextRobberyDay = world.Clock.Day + Online.Atms.RestDays;
            lastCrimeDay = world.Clock.Day;
        }

        public void LeaveRobbery()
        {
            AddClues(Online.Atms.LeftClues);
            world.Notify("Tu laisses tomber. La caméra a tout de même vu quelqu'un.");
        }

        /// <summary>Une chance sur trois. Renvoie le gain, en liquide d'origine illégale, ou 0 : l'alarme donne son nom.</summary>
        public int FinishRobbery()
        {
            if (!IsOpen || IsJailed) return 0;
            if (world.Random.Next(Online.Atms.WinOdds) != 0)
            {
                Raise("L'alarme s'est déclenchée et la machine n'a rien lâché.");
                return 0;
            }
            int gain = world.Random.Next(Online.Atms.MinGain / Online.Atms.GainStep, Online.Atms.MaxGain / Online.Atms.GainStep + 1) * Online.Atms.GainStep;
            AddClues(Online.Atms.WonClues);
            world.Notify($"La machine s'est ouverte : {Francs.Of(gain)} en liquide. Ne traîne pas ici.");
            world.EarnDirty(gain);
            if (world.Random.NextDouble() < WitnessChance + Clues / CluesPerWitnessChance) Raise("Un témoin a prévenu la police.");
            else if (Clues >= KnownClues && Wanted == 0) Raise("À force d'indices, la police a trouvé ton nom.");
            return gain;
        }

        /// <summary>Un coup de groupe est fini, ou il l'a laissé tomber en route : des indices dans tous les cas, une étoile si le coup a raté.</summary>
        public void FinishHeist(int clues, bool hasFailed)
        {
            if (!IsOpen || IsJailed) return;
            lastCrimeDay = world.Clock.Day;
            AddClues(clues);
            if (hasFailed) Raise("Le coup a raté, et on t'a vu.");
            else if (Clues >= KnownClues && Wanted == 0) Raise("À force d'indices, la police a trouvé ton nom.");
        }

        /// <summary>Des questions restées sans réponse, une recette trop belle…</summary>
        internal void AddClues(float clues) => Clues = IsOpen ? Math.Min(MaxClues, Clues + clues) : 0f;

        internal void Raise(string reason)
        {
            if (!IsOpen) return;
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
            CloseComplaint();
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

        // ---------------------------------------------------------------- Plaintes

        /// <summary>On vient de voler ou d'arnaquer le joueur : l'argent est déjà parti.</summary>
        public void Robbed(int amount)
        {
            Stolen = amount;
            world.Feelings.Feel("vole");
        }

        /// <summary>Plainte contre X pour le dernier vol. C'est gratuit ; la réponse tombe le lendemain.</summary>
        public bool ReportTheft()
        {
            string problem = ComplaintDay > 0 ? "Ta plainte est déjà en cours." : Stolen == 0 ? "On ne t'a rien volé récemment." : null;
            if (problem != null)
            {
                world.Notify(problem);
                return false;
            }
            complaintAmount = Stolen;
            Stolen = 0;
            ComplaintDay = world.Clock.Day + 1;
            world.Notify("Plainte enregistrée, et c'est gratuit. Réponse demain.");
            return true;
        }

        /// <summary>Une plainte par jour contre quelqu'un. Vrai si elle est reçue.</summary>
        public bool Accuse()
        {
            if (!IsOpen)
            {
                world.Notify("Ici, un joueur se signale depuis sa fiche.");
                return false;
            }
            if (lastAccusationDay == world.Clock.Day)
            {
                world.Notify("Une seule plainte par jour contre quelqu'un.");
                return false;
            }
            lastAccusationDay = world.Clock.Day;
            // Même réponse pour un innocent : le plaignant n'apprend rien sur lui.
            world.Notify("Plainte enregistrée. La police va vérifier.");
            return true;
        }

        /// <summary>Quelqu'un a porté plainte contre ce joueur. Sans aucun indice contre lui, rien ne se passe.</summary>
        public void Accused()
        {
            if (!IsOpen || IsJailed || Clues <= 0f && Wanted == 0) return;
            Clues = Math.Min(MaxClues, Clues + TestimonyClues);
            if (Clues >= KnownClues && Wanted == 0) Raise("Une plainte a donné ton nom à la police.");
            else world.Notify("Quelqu'un a porté plainte contre toi. Fais-toi discret.");
        }

        void CloseComplaint()
        {
            if (ComplaintDay == 0 || world.Clock.Day < ComplaintDay) return;
            ComplaintDay = 0;
            if (world.Random.NextDouble() < SolvedChance)
            {
                world.Earn(complaintAmount);
                world.Notify($"Ta plainte a abouti : {complaintAmount} F retrouvés.");
            }
            else world.Notify("Ta plainte est classée sans suite : aucun coupable trouvé.");
            complaintAmount = 0;
        }

        // ---------------------------------------------------------------- Prison

        /// <param name="isSurrender">Se rendre divise la peine par deux.</param>
        public void Arrest(string reason, bool isSurrender = false)
        {
            if (IsJailed || !IsOpen) return;
            int doubled = 1 << Math.Min(Arrests, MaxDoublings);
            int minutes = Math.Min(MaxSentence, SentencePerStar * Math.Max(1, Wanted) * doubled);
            if (isSurrender) minutes /= 2;
            int fine = Math.Min(MaxFine, FirstFine * doubled);
            world.Arts.OnArrest();
            WasDefended = false;
            BailCut = 0;
            HasSurrendered = isSurrender;
            // Avant la saisie, qui fait perdre le travail.
            HadJob = world.Job != null && !world.Job.IsIllegal;
            int seized = world.SeizeAll(fine);
            world.Wave.LoseFront();
            JailUntil = world.Clock.TotalMinutes + minutes * GameMinutesPerMinute;
            nextWorkshop = nextLeisure = 0;
            Arrests++;
            Wanted = 0;
            Clues = 0f;
            RecordUntilDay = world.Clock.Day + RecordDays;
            world.Notify($"{reason} {minutes} minutes de prison. {seized} F saisis, et {fine} F d'amende en fin de mois.");
        }

        /// <summary>Un policier fouille le joueur. Renvoie la somme saisie.</summary>
        public int Search()
        {
            if (!IsOpen) return 0;
            int seized = Math.Max(0, world.Money - SeizureLimit);
            if (seized > 0) world.TrySpend(seized);
            world.Notify(seized > 0 ? $"Fouille : tu ne peux pas justifier ton liquide. {seized} F saisis."
                : "Contrôle d'identité : rien à signaler, pour cette fois.");
            return seized;
        }

        /// <summary>L'avocat a plaidé : la peine qui reste baisse, jamais deux fois pour la même arrestation.</summary>
        internal bool Defend(int percent)
        {
            if (!IsJailed || WasDefended) return false;
            WasDefended = true;
            BailCut = Math.Max(0, Math.Min(100, percent));
            double now = world.Clock.TotalMinutes;
            JailUntil = now + (JailUntil - now) * (100 - BailCut) / 100.0;
            return true;
        }

        /// <summary>Il a parlé : la peine qui reste baisse d'autant, en pour cent. Une fois par peine, au serveur de le vérifier.</summary>
        internal void ShortenFor(int percent)
        {
            if (!IsJailed) return;
            double now = world.Clock.TotalMinutes;
            JailUntil = now + (JailUntil - now) * (100 - percent) / 100.0;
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
            world.Notify("Tu es libre. Ton casier ferme certains métiers pendant trois semaines de jeu.");
        }

        /// <summary>S'occupe dans la cour. Renvoie faux s'il faut encore attendre.</summary>
        public bool DoInPrison(PrisonActivity activity)
        {
            if (!IsJailed) return false;
            double now = world.Clock.TotalMinutes;
            if (now < (activity.IsWork ? nextWorkshop : nextLeisure))
            {
                world.Notify(activity.IsWork ? "Les ateliers sont pleins. Reviens dans une minute." : "Souffle un peu avant de recommencer.");
                return false;
            }
            Needs needs = world.Player.Needs;
            needs[NeedType.Hunger] += activity.Hunger;
            needs[NeedType.Energy] += activity.Energy;
            needs[NeedType.Hygiene] += activity.Hygiene;
            needs[NeedType.Fun] += activity.Fun;
            needs[NeedType.Social] += activity.Social;
            if (activity.IsWork)
            {
                nextWorkshop = now + WorkshopPause;
                JailUntil -= GameMinutesPerMinute;
            }
            else nextLeisure = now + LeisurePause;
            world.Notify(activity.Result + (activity.IsWork ? " Une minute de prison en moins." : ""));
            return true;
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
            data.wasDefended = WasDefended;
            data.bailCut = BailCut;
            data.recordUntilDay = RecordUntilDay;
            data.lastCrimeDay = lastCrimeDay;
            data.stolen = Stolen;
            data.complaintDay = ComplaintDay;
            data.complaintAmount = complaintAmount;
            data.lastAccusationDay = lastAccusationDay;
            data.nextRobberyDay = NextRobberyDay;
        }

        internal void LoadFrom(SaveData data)
        {
            Wanted = data.wanted;
            Clues = data.clues;
            Arrests = data.arrests;
            JailUntil = data.jailUntil;
            WasDefended = data.wasDefended;
            BailCut = data.bailCut;
            RecordUntilDay = data.recordUntilDay;
            lastCrimeDay = data.lastCrimeDay;
            Stolen = data.stolen;
            ComplaintDay = data.complaintDay;
            complaintAmount = data.complaintAmount;
            lastAccusationDay = data.lastAccusationDay;
            NextRobberyDay = data.nextRobberyDay;
            if (!IsOpen) Forget();
        }
    }
}
