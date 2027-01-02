using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SimsBabi.Core.Online
{
    public static class Protocol
    {
        /// <summary>À augmenter à chaque changement incompatible : le serveur refuse les anciennes versions.</summary>
        public const int Version = 62;

        /// <summary>
        /// Ce que ce jeu sait faire en plus, sans gêner ceux d'avant : il le dit à la fin de son salut, et le serveur s'y adapte. Un jeu de la 0.5.0 ne dit rien (0).
        /// 1 : ramasse et range ses colis.
        /// </summary>
        public const byte Edition = 1;
        public static int EncodeWork(Art art, int style, int size) => ((int)art << 8) | (style << 4) | size;
        public static (Art Art, int Style, int Size) DecodeWork(int value) => ((Art)Math.Min(ArtKind.Count - 1, (value >> 8) & 255), (value >> 4) & 15, value & 15);

        /// <summary>Code public d'un joueur : six signes sans voyelle ni signe qui se confond avec un autre, écrits « BABI-7K3M9Q ».</summary>
        public const string CodePrefix = "BABI-", CodeSigns = "23456789BCDFGHJKMNPQRSTVWXZ";
        public const int CodeLength = 6;

        /// <summary>Recherche d'un joueur : trois lettres au moins, vingt réponses au plus.</summary>
        public const int MinSearchLength = 3, MaxSearchLength = 32, MaxFound = 20;

        /// <summary>Lit un code tapé avec ou sans « BABI », en majuscules ou non. Null si ce n'en est pas un.</summary>
        public static string ReadCode(string text)
        {
            string code = (text ?? "").Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
            if (code.Length == CodeLength + 4 && code.StartsWith("BABI", StringComparison.Ordinal)) code = code.Substring(4);
            if (code.Length != CodeLength) return null;
            foreach (char c in code)
                if (CodeSigns.IndexOf(c) < 0) return null;
            return code;
        }

        public const int MaxPacketBytes = 16 * 1024;
        /// <summary>Longueur du prénom, et du nom de famille.</summary>
        public const int MaxNameLength = 14;

        /// <summary>« Prénom Nom ». Le nom de famille est toujours le dernier mot.</summary>
        public static string FullName(string first, string family)
        {
            first = Cut(first);
            family = Cut((family ?? "").Trim().Replace(' ', '-'));
            return family.Length == 0 ? first : first + " " + family;
        }

        /// <summary>Le prénom seul, pour les étiquettes et les bulles.</summary>
        public static string FirstName(string fullName)
        {
            int space = fullName.LastIndexOf(' ');
            return space > 0 ? fullName.Substring(0, space) : fullName;
        }

        public static string FamilyName(string fullName)
        {
            int space = fullName.LastIndexOf(' ');
            return space > 0 ? fullName.Substring(space + 1) : "";
        }

        static string Cut(string word)
        {
            word = (word ?? "").Trim();
            return word.Length > MaxNameLength ? word.Substring(0, MaxNameLength).Trim() : word;
        }
        public const int MaxChatLength = 120;

        /// <summary>À taper pour supprimer son compte : rien d'aussi définitif ne se fait d'un seul appui.</summary>
        public const string EraseWord = "SUPPRIMER";
        public static bool IsEraseWord(string typed) => typed != null && typed.Trim().ToUpperInvariant() == EraseWord;

        /// <summary>« cherche ses clés » : le nom du personnage s'écrit devant.</summary>
        public const int MaxActLength = 80;

        /// <summary>Histoire du personnage, sur sa fiche.</summary>
        public const int MaxStoryLength = 200;

        /// <summary>On montre un papier, on tend une facture ou un contrat à quelqu'un d'aussi près.</summary>
        public const float HandMeters = 6f;

        /// <summary>Au-delà de cette distance, on n'entend plus quelqu'un parler dans la rue.</summary>
        public const float HearingMeters = 15f;

        /// <summary>La voix porte moins loin que le texte : on se parle face à face. Elle baisse jusque-là, puis se tait.</summary>
        public const int VoiceMeters = 5;

        /// <summary>Longueur du mot que le téléphone envoie quand la voix échoue.</summary>
        public const int MaxVoiceReport = 200;

        /// <summary>On sert un client qui se tient à cette distance de l'agence ou du kiosque.</summary>
        public const float CounterMeters = 4.5f;

        /// <summary>Messages gardés par conversation : de quoi tenir dans un seul paquet.</summary>
        public const int TalkLength = 40;

        /// <summary>Le téléphone parle au moins toutes les 3 s ; après 10 s de silence, la connexion est jugée perdue.</summary>
        public const int PingMilliseconds = 3000;
        public const int SilenceMilliseconds = 10000;

        /// <summary>Une case, un mur ou un meuble tournent dans un seul nombre.</summary>
        /// <param name="extra">Jusqu'à 99 : ses dizaines passent devant le niveau.</param>
        public static int Encode(Cell cell, int extra = 0) => cell.X + 1 + (cell.Y + 1) * 100 + extra % 10 * 10000 + (cell.Level + 10) % 10 * 100000 + extra / 10 * 1000000;

        public static Cell DecodeCell(int value)
        {
            // Le sous-sol, au niveau -1, s'écrit 9.
            int level = value / 100000 % 10;
            return new Cell(value % 100 - 1, value / 100 % 100 - 1, level > 5 ? level - 10 : level);
        }

        public static int DecodeExtra(int value) => value / 10000 % 10 + value / 1000000 * 10;

        /// <summary>Quarts de tour et couleur d'un meuble, pour Encode.</summary>
        public static int TurnAndShade(int rotation, int shade) => rotation + shade * 4;
    }

    /// <summary>Du téléphone vers le serveur.</summary>
    public enum ClientMessage : byte { Hello, Ping, Move, Action,
        /// <summary>Commandes du conducteur : numéro du premier pas, nombre de pas, puis pédales et volant de chacun.</summary>
        Drive,
        /// <summary>Le joystick, à pied : où l'on est, le cap en degrés, et l'allure (0 arrêté, 1 marche, 2 course).</summary>
        Stroll }

    /// <summary>
    /// Actions numérotées : renvoyées après une coupure, elles ne s'appliquent qu'une fois.
    /// Text et Number dépendent de l'action.
    /// </summary>
    public enum ActionKind : ushort
    {
        /// <summary>Text = message.</summary>
        Say,
        /// <summary>Text = joueur, pour les six actions suivantes.</summary>
        AskFriend, AcceptFriend, RemoveFriend, Block, Unblock, JoinFriend,
        /// <summary>Text = joueur, Number = motif.</summary>
        Report,
        /// <summary>Text = commune, Number = type de logement.</summary>
        MoveHome,
        /// <summary>Text = métier.</summary>
        TakeJob,
        /// <summary>Text = activité.</summary>
        DoActivity,
        /// <summary>Text = meuble, Number = case, rotation et couleur (Protocol.Encode et TurnAndShade).</summary>
        BuyFurniture,
        BuyGas,
        /// <summary>Text = événement, Number = numéro du choix.</summary>
        AnswerEvent,
        /// <summary>Number = une case du meuble, pour les deux actions suivantes. Text = rang de ce que l'on en fait (FurnitureUse), pour la seconde.</summary>
        SellFurniture, UseFurniture,
        /// <summary>Text = geste de l'éditeur (Stroke), puis annuler et refaire.</summary>
        EditHome, UndoEdit, RedoEdit,
        /// <summary>Number = case de la maison.</summary>
        WalkHome,
        /// <summary>Text = joueur présent dans la maison, parent ou voisin qui y habite, ou vide pour le voisin de passage.</summary>
        TalkTo,
        /// <summary>Arrête ce que l'habitant fait.</summary>
        CancelOrders,
        StayWithFamily,
        /// <summary>Passer de la maison à la rue de sa commune, et retour.</summary>
        GoOut, GoHome,
        /// <summary>Rentrer du travail avant l'heure : payé pour les heures faites.</summary>
        EndWorkDay,
        /// <summary>Text = souhait à remplacer par un autre.</summary>
        DropWish,
        /// <summary>Number = chaise (rang dans StreetMap.Seats).</summary>
        Sit,
        StandUp,
        /// <summary>Text = plat. Pour les deux actions suivantes, Number = 1 pour payer par QR code avec La Vague.</summary>
        OrderDish,
        /// <summary>Text = boisson, offerte aux autres joueurs de la table.</summary>
        TreatTable,
        /// <summary>S'inscrire au diplôme suivant d'une filière. Number = rang dans StudyField.All.</summary>
        Enroll,
        /// <summary>Se livrer à la police : la peine est divisée par deux.</summary>
        Surrender,
        /// <summary>Text = joueur recherché, à portée de main. Réservé aux policiers.</summary>
        Arrest,
        /// <summary>Text = joueur recherché : les policiers du quartier viennent vers lui.</summary>
        CallPolice,
        /// <summary>Text = occupation (PrisonActivity), devant l'endroit où elle se fait.</summary>
        DoInPrison,
        /// <summary>Entrer au commissariat devant sa porte, en ressortir.</summary>
        EnterStation, LeaveStation,
        /// <summary>À l'accueil du commissariat : plainte contre X pour le dernier vol, ou contre un joueur (Text).</summary>
        ReportTheft, Accuse,
        /// <summary>Devant la prison : Text = ami détenu, à qui l'on apporte un repas.</summary>
        VisitPrisoner,
        /// <summary>La caution, avec La Vague.</summary>
        PayBail,

        /// <summary>En agence. Text = appareil, puis opérateur.</summary>
        BuyHandset, BuySim,
        /// <summary>Number = puce à utiliser.</summary>
        SelectSim,
        /// <summary>Text = forfait. Number = 1 pour payer avec La Vague, 0 en liquide et en agence.</summary>
        BuyPlan,
        /// <summary>Text = « vague » ou vide (liquide, en agence), Number = montant.</summary>
        BuyCredit,
        /// <summary>Number = montant, dans une agence La Vague, pour les deux actions suivantes.</summary>
        Deposit, Withdraw,
        /// <summary>Text = ami, Number = montant, pour les deux actions suivantes.</summary>
        SendMoney, AskMoney,
        /// <summary>Number = envoi à annuler (WaveEntry.id).</summary>
        CancelSend,
        /// <summary>Number = 1 pour recevoir son salaire sur La Vague, 0 en liquide.</summary>
        ChooseSalary,

        /// <summary>Text = ami. Demande la conversation, et la marque comme lue.</summary>
        OpenTalk,
        /// <summary>Text = ami, une espace, puis le message.</summary>
        SendText,
        /// <summary>Text = ami.</summary>
        Call,
        AnswerCall, HangUp,
        /// <summary>Text = paroles, pendant un appel.</summary>
        SayInCall,

        /// <summary>Le commerce qui sert de couverture, puis sa recette (Number = montant).</summary>
        BuyFront, UseFront,
        /// <summary>Number = montant confié à l'intermédiaire.</summary>
        UseMiddleman,

        /// <summary>Text = ami chez qui aller.</summary>
        Visit,
        /// <summary>Text = visiteur à raccompagner à la porte.</summary>
        SeeOff,
        /// <summary>Number = 1 pour une maison ouverte aux amis, plus 2 pour prêter le lit et la douche.</summary>
        SetAccess,

        /// <summary>UrImmobilier. Text = commune, Number = Estate.Encode(type, 1 s'il est meublé).</summary>
        BuyHome,
        SellHome,
        /// <summary>Text = commune, Number = Estate.Encode(type, nombre de nuits).</summary>
        BookStay,
        /// <summary>Une nuit de plus, puis départ avant l'heure.</summary>
        ExtendStay,
        EndStay,
        /// <summary>Règle les factures en retard.</summary>
        PayDebt,

        /// <summary>Entrer dans un centre commercial devant sa porte, en ressortir.</summary>
        EnterShop, LeaveShop,
        /// <summary>À la caisse. Text = panier (Basket.Write), Number = 1 pour payer avec La Vague.</summary>
        BuyBasket,
        /// <summary>À la caisse. Text = article, Number = reçu.</summary>
        ReturnGood,
        /// <summary>Text = article du sac.</summary>
        UseGood,
        /// <summary>Range chez soi tous les ingrédients du sac.</summary>
        UnpackBag,
        /// <summary>Text = vêtement de la garde-robe (Garment).</summary>
        Wear,
        /// <summary>Au rayon d'une friperie. Text = article, Number = prix proposé.</summary>
        Haggle,
        /// <summary>L'examen du permis. Number = question fois 4, plus la réponse.</summary>
        StartExam, AnswerExam,
        /// <summary>Text = modèle, Number = l'achat (CarLoan.Encode).</summary>
        BuyCar,
        SellCar, Refuel, RepairCar,
        /// <summary>Solde le crédit auto. Loue un véhicule (Text = modèle) pour un jour de jeu, ou un de plus ; puis le rend.</summary>
        RepayCar, RentCar, ReturnCar,
        /// <summary>Number = couleur.</summary>
        PaintCar,
        /// <summary>Number = 1 pour laisser le volant à ses amis.</summary>
        LendCar,
        /// <summary>Faire venir sa voiture dans la rue, et la renvoyer au garage, où qu'elle soit.</summary>
        TakeCar, StoreCar,
        /// <summary>Text = propriétaire de la voiture, Number = 1 pour conduire, 0 pour monter en passager.</summary>
        Board,
        LeaveCar, Honk,

        /// <summary>UriGo, côté client. Text = commune, Number = 1 pour La Vague, plus 2 pour une voiture Confort.</summary>
        OrderRide,
        CancelRide,
        /// <summary>Passer le trajet, avec un chauffeur géré par le jeu.</summary>
        SkipRide,
        /// <summary>Number = étoiles, plus 8 fois le pourboire.</summary>
        RateRide,
        /// <summary>UriGo, côté chauffeur. Number = 1 pour se mettre en ligne.</summary>
        SetWorking,
        /// <summary>Number = course proposée, pour les deux actions suivantes.</summary>
        AcceptRide, RefuseRide,
        /// <summary>Gbaka, woro-woro ou taxi. Text = commune, ou lieu de la commune pour un woro-woro ; Number = rang dans Service.</summary>
        TakeTransport,
        /// <summary>UriDeliver. Text = le maquis, une barre, puis les plats ; Number = 1 pour La Vague.</summary>
        OrderMeal,
        /// <summary>Au volant d'un gbaka ou d'un woro-woro. Text = commune voisine, ou lieu de la commune pour un woro-woro ; CancelRide pour finir.</summary>
        StartLine,
        /// <summary>UrImmobilier. Text = commune, Number = type de maison ; puis payer l'étape suivante, revendre, emménager.</summary>
        BuyLand, Build, SellLand, MoveIn,
        /// <summary>Number = partie à construire dans sa maison (HomeParts).</summary>
        Extend,
        /// <summary>La tontine du quartier, puis celles entre amis. Number = cotisation ; Text = ami ; Number = 1 pour accepter l'invitation.</summary>
        JoinTontine, CreateCircle, InviteToCircle, AnswerCircle, LaunchCircle, LeaveCircle,
        /// <summary>Chez un agent La Vague : acheter son guichet, l'ouvrir (Number = 1) ou le fermer, servir (Number = somme remise pour un retrait), refuser.</summary>
        BuyDesk, SetDesk, ServeCustomer, RefuseCustomer,
        /// <summary>Cuisiner soi-même : Text = recette, puis Number = la note du mini-jeu, de 0 à 100.</summary>
        StartCooking, FinishCooking,
        /// <summary>Value = télé ou ordinateur, Text = « 1 » pour l'allumer, sinon l'éteindre.</summary>
        SwitchScreen,
        /// <summary>Répond à une question du cours. Number = question fois 4, plus la réponse.</summary>
        AnswerLesson,
        /// <summary>Pêcher au bord de l'eau : acheter la canne, lancer, rendre la note, puis Number = 1 pour vendre la prise, 0 pour la garder.</summary>
        BuyRod, CastLine, ReelIn, TakeCatch,
        /// <summary>Panne d'un appareil : l'ouvrir (Number = sa case), rendre la note, ou payer le technicien (Number = sa case).</summary>
        StartRepair, FinishRepair, CallTechnician,
        /// <summary>Potager : semer (Text = culture), arroser (Number = la note), récolter (Number = 1 pour vendre, 0 pour garder).</summary>
        PlantCrop, WaterGarden, Harvest,
        /// <summary>Laissez-passer pour la voix. Text = « login » ou « join », une espace, l'adresse du joueur, une espace, celle du salon ; Number = le ticket.</summary>
        AskVoice,
        /// <summary>Quitter son travail sans en prendre un autre.</summary>
        QuitJob,
        /// <summary>Text = commerce (BusinessKind), et pour l'achat une espace puis la commune.</summary>
        BuyBusiness, SellBusiness,
        /// <summary>Number = la formule, puis 1 pour prendre un gérant et 0 pour s'en passer.</summary>
        SetBusiness, SetManager,
        /// <summary>Devant le commerce : vider la caisse, remplir la réserve (Number = jours), régler un ennui, agrandir.</summary>
        CollectBusiness, StockBusiness, FixBusiness, UpgradeBusiness,
        /// <summary>Règle toute la dette d'hôpital, puis ferme l'écran du réveil.</summary>
        PayHospital, LeaveHospital,
        /// <summary>Text = les trois traits, séparés par des virgules. Une seule fois.</summary>
        ChooseTraits,
        /// <summary>Number = 1 si le personnage suit ses goûts quand on ne lui demande rien, 0 sinon.</summary>
        SetAutonomy,
        /// <summary>Text = ce que l'on dit ou offre au voisin présent chez soi (Topic) ; Number = rang plus un de celui qui habite ici, ou 0.</summary>
        SayToNeighbour,
        /// <summary>Text = voisin (Neighbour), pour les trois actions suivantes : l'appeler, l'inviter chez soi, le retrouver au maquis.</summary>
        CallNeighbour, InviteNeighbour, MeetNeighbour,
        /// <summary>Text = joueur de la même rue, ou vide pour tout le monde ; Number = geste (Gesture), sauf les gestes tendres, qui se demandent (Court).</summary>
        MakeGesture,
        /// <summary>Text = l'un des rêves que le caractère propose (Dream).</summary>
        ChooseDream,
        /// <summary>Text = avantage payé en bonheur (Perk).</summary>
        TakePerk,
        /// <summary>Les nouvelles du quartier sont lues.</summary>
        ReadNews,
        /// <summary>Text = parent ou voisin (Household.Person), pour les quatre actions suivantes : lui proposer d'habiter ici, lui demander de partir, le retenir, lui demander la vaisselle.</summary>
        InviteHousemate, SendHousemateAway, KeepHousemate, AskChore,
        /// <summary>Faire soi-même la vaisselle.</summary>
        WashDishes,
        /// <summary>Habiter avec un autre joueur. Text = ami à inviter ; puis Number = 1 pour accepter l'invitation, 0 pour refuser ; puis fin de la colocation.</summary>
        InviteFlatmate, AnswerFlatmate, EndFlat,
        /// <summary>Voyage rapide depuis la rue. Text = commune, Number = 1 pour payer avec La Vague.</summary>
        FastTravel,
        /// <summary>UrImmobilier, à une adresse précise. Text = Lot.Id, Number = type du logement ou de la maison à construire, meublé ou non (Estate.Encode).</summary>
        BuyLot,
        /// <summary>Text = commune ou quartier : demande les adresses libres de tous les quartiers et cités de cette commune.</summary>
        AskLots,
        /// <summary>Changer de quartier dans la commune, à pied ou au volant. Text = commune, quartier ou cité ; Number = tranche.</summary>
        GoToArea,
        /// <summary>Répond à la question sur la naissance, une seule fois. Number = année, mois et jour (20001231), ou 0 pour ne pas répondre. Le serveur ne garde pas la date.</summary>
        TellBirth,
        /// <summary>Avec un voisin du jeu (Text), pour un joueur adulte : un mot ou un geste, un rendez-vous (Number = rang dans LoveAct.All ou DatePlace.All), puis rompre.</summary>
        LoveAct, AskOnDate, BreakUp,
        /// <summary>Fonder une famille, pour un joueur adulte : en parler avec son compagnon, ou déposer un dossier d'adoption (Number = âge, ChildStage).</summary>
        PlanBaby, AdoptChild,
        /// <summary>Le petit cousin, ouvert à tous : proposer de l'accueillir, puis le raccompagner (Text = Child.Id).</summary>
        OfferCousin, TakeCousinHome,
        /// <summary>Text = Child.Id et prénom, séparés par une espace.</summary>
        NameChild,
        /// <summary>Text = Child.Id. Number = rang dans CareAct.All ; puis 1 pour l'école privée, 0 pour la publique.</summary>
        CareForChild, ChooseSchool,
        /// <summary>Au pied d'un escalator ou devant un ascenseur : change de niveau.</summary>
        TakeLift,
        /// <summary>Text = nom ou code d'un joueur, où qu'il soit. Puis Number = 1 si l'on accepte d'être trouvé par son nom, 0 sinon.</summary>
        SearchPlayers, SetFindable,
        /// <summary>Number = réglage (PrivacySetting) fois 4, plus le public choisi (Audience).</summary>
        SetPrivacy,
        /// <summary>Text = joueur dont on ouvre la fiche.</summary>
        SeePlayer,
        /// <summary>Annule la demande d'amitié envoyée à Text ; puis les nouvelles de l'onglet « Demandes » sont vues.</summary>
        CancelRequest, SeeRequests,
        /// <summary>L'écran social s'ouvre : visage et lieu de chaque ami.</summary>
        SeeFriends,
        /// <summary>Invite Text à venir tout de suite là où l'on est ; puis répond à l'invitation de Text : voir InviteAnswer.</summary>
        InviteFriend, AnswerInvite,
        /// <summary>Text = commune, lieu et amis séparés par « | » ; Number = minutes réelles d'ici là (Meetup.Delays).</summary>
        PlanMeetup,
        /// <summary>Text = rendez-vous. Number = 1 pour venir. Puis l'annuler, pour celui qui l'a proposé, et s'y rendre.</summary>
        AnswerMeetup, CancelMeetup, GoToMeetup,
        /// <summary>Action écrite, lue par les gens proches. Text = la suite du prénom, « cherche ses clés ».</summary>
        DoAct,
        /// <summary>Number = phrase toute faite (rang dans Phrase.All), dite comme un message.</summary>
        SayPhrase,
        /// <summary>Text = histoire de son personnage ; vide pour l'effacer.</summary>
        SetStory,
        /// <summary>Text = joueur juste à côté, Number = papier (PaperKind).</summary>
        ShowPaper,
        /// <summary>Text = joueur juste à côté et motif, séparés par « | » ; Number = somme.</summary>
        SendBill,
        /// <summary>Text = facture. Number = 0 pour refuser, 1 pour payer en liquide, 2 avec La Vague. Puis la retirer, pour celui qui l'a faite.</summary>
        AnswerBill, CancelBill,
        /// <summary>Text = Deal.Encode.</summary>
        ProposeDeal,
        /// <summary>Text = contrat. Number = 1 pour signer, 0 pour refuser. Puis y mettre fin, ou retirer sa proposition.</summary>
        AnswerDeal, EndDeal,
        /// <summary>Prendre (1) ou finir (0) son service ; puis sortir (1) ou rendre (0) la voiture de service.</summary>
        SetDuty, TakeServiceCar,
        /// <summary>Number = raison (HelpKind). Puis annuler son appel, et noter l'intervention (Number = 1 à 5).</summary>
        CallHelp, CancelHelp, RateHelp,
        /// <summary>En service. Text = appel ; Number = 1 pour y aller, 0 pour le laisser. Puis Text = appel, pour passer à l'étape suivante une fois sur place.</summary>
        AnswerHelp, NextStep,
        /// <summary>Text = appel, Number = soin choisi (rang dans Case.Cares).</summary>
        GiveCare,
        /// <summary>Policier en service, Text = joueur : lui demander un papier (Number = PaperKind), le verbaliser (Number = OffenceKind), le fouiller, l'emmener au commissariat.</summary>
        AskPaper, GiveFine, FriskPlayer, EscortPlayer,
        /// <summary>Répond à la question de quelqu'un en service. Text = ce joueur, Number = 1 pour oui.</summary>
        AnswerAsked,
        /// <summary>Entre deux joueurs adultes et amis, l'un près de l'autre. Text = ce joueur, Number = ce que l'on dit ou demande (CourtKind).</summary>
        Court,
        /// <summary>Répond à sa question. Text = ce joueur, Number = rang de la question (CourtKind) fois 4, plus 1 pour oui, 0 pour non, 2 pour ne plus recevoir ses questions.</summary>
        AnswerCourt,
        /// <summary>Met fin à l'histoire avec Text, sans son accord ; puis Number = 1 pour ne plus recevoir ses questions, 0 pour les rouvrir.</summary>
        LeaveLove, CloseCourt,
        /// <summary>Entrer dans un lieu de travail devant sa porte (Workplace), en ressortir.</summary>
        EnterWork, LeaveWork,
        /// <summary>Number = 1 pour prendre son poste, 0 pour le quitter. Puis faire la tâche demandée, une fois devant.</summary>
        TakePost, DoTask,
        /// <summary>Number = 1 pour porter la tenue de son métier, 0 pour remettre ses habits.</summary>
        WearUniform,
        /// <summary>Mécanicien en service. Text = joueur à côté de sa voiture, Number = couleur : lui propose de la repeindre.</summary>
        OfferPaint,
        /// <summary>À l'accueil d'une mairie : demande l'état de la commune (réponse Civic).</summary>
        SeeCivic,
        /// <summary>Se présenter : Text = trois promesses (Promise.Id) séparées par « | ». Puis retirer sa candidature.</summary>
        RunForMayor, QuitRace,
        /// <summary>Text = candidat (identifiant du joueur).</summary>
        VoteMayor,
        /// <summary>Maire : Number = taxe en pour cent ; puis Text = travaux (CivicWork.Id) à payer sur le budget.</summary>
        SetTax, OrderWork,
        /// <summary>Habitant : demande le départ du maire de sa commune.</summary>
        VoteRecall,
        /// <summary>UrImmobilier. Demande mes biens (réponse Properties), puis les annonces des joueurs d'une commune (Text = commune, réponse Market).</summary>
        AskProperties, AskMarket,
        /// <summary>Achète un terrain à la ville (Text = commune, Value = taille en mètres carrés).</summary>
        BuyParcel,
        /// <summary>À l'accueil de la mairie de la commune du terrain : permis de construire (Text = « bien|BuildingKind.Id », Value = finition).</summary>
        AskPermit,
        /// <summary>Text = bien, pour toute la suite. Paie l'étape suivante ; vend à l'agence.</summary>
        BuildProperty, SellProperty,
        /// <summary>Le propose aux joueurs (Value = prix, 0 = retire l'annonce), puis achète celui d'un joueur (Value = prix lu : refusé s'il a changé).</summary>
        OfferProperty, BuyProperty,
        /// <summary>Loyer ou prix d'une nuit (Value, 0 = ne plus louer), puis caution en mois.</summary>
        SetAsk, SetDeposit,
        /// <summary>Loue un logement libre d'un joueur (Value = loyer lu), puis donne son congé quand on est locataire.</summary>
        RentUnit, LeaveUnit,
        /// <summary>Propriétaire : fin de bail d'un logement (Value = son rang), un mois de jeu plus tard.</summary>
        EndLease,
        /// <summary>Remet le bien en état, puis retire ses loyers sur La Vague.</summary>
        RepairProperty, CollectRent,
        /// <summary>Habite sa propre maison.</summary>
        LiveInProperty,
        /// <summary>Hôtel : équipement suivant, puis nombre d'employés (Value).</summary>
        UpgradeHotel, SetHotelStaff,
        /// <summary>Client : dort dans l'hôtel d'un joueur (Text = « bien|prix lu », Value = nuits), puis le note de 1 à 5 (Text = bien).</summary>
        BookHotel, RateHotel,
        /// <summary>Entreprise. Demande la sienne et les propositions reçues (réponses Company et CompanyOffers).</summary>
        AskCompany,
        /// <summary>À l'accueil de la mairie : Text = « CompanyKind.Id|logo|nom », Value = 1 pour une société. Mise et déclaration payées avec La Vague. Jeunes : le nom vaut « rang du premier mot|rang du second ».</summary>
        CreateCompany,
        /// <summary>À un ami, ou à quelqu'un juste à côté. Text = « joueur|CompanyRole », Value = salaire d'un jour réel ; puis Text = « joueur|pour cent », Value = prix.</summary>
        OfferJob, OfferShares,
        /// <summary>Text = proposition, Value = 1 pour accepter.</summary>
        AnswerCompany,
        /// <summary>Text = « joueur|CompanyRole », Value = salaire. Un salaire ne baisse pas : on propose un autre contrat.</summary>
        SetMember,
        /// <summary>Renvoie (Text = joueur), puis s'en va soi-même : un associé reprend la valeur de ses parts.</summary>
        FireMember, LeaveCompany,
        /// <summary>Value = somme. Verse dans la caisse, retire (plafond selon le rôle), partage un bénéfice selon les parts.</summary>
        PayIntoCompany, TakeFromCompany, ShareProfit,
        /// <summary>Value = marchandises, en francs de vente.</summary>
        StockCompany,
        /// <summary>Patron : vend le matériel, règle les salaires puis partage le reste.</summary>
        CloseCompany,
        /// <summary>Devant son entreprise : prend (Value = 1) ou finit son service ; puis sert le client (Text = CompanyOrder.Number, Value = article * 8 + façon).</summary>
        WorkInCompany, ServeOrder,
        /// <summary>Client : achète à quelqu'un en service (Text = « entreprise|article », Value = 1 avec La Vague).</summary>
        BuyFromCompany,
        /// <summary>Avocat en service, devant les deux joueurs : écrit un contrat entre eux (Text = « celui qui propose|Deal.Encode() », Value = honoraires). Chacun signe avec AnswerDeal.</summary>
        DraftDeal,
        /// <summary>Arrêté devant une pompe : du carburant pour cette somme, ou le plein si Value = 0. Text = « vague » pour payer avec La Vague.</summary>
        BuyFuel,
        /// <summary>Au volant, devant l'entrée d'un quartier (voir Turnings) : tourner sans s'arrêter. Text = quartier, Value = tranche.</summary>
        TurnInto,
        /// <summary>Devant un distributeur : commence à le forcer (Value = 1), ou laisse tomber (Value = 0). Adultes seulement.</summary>
        RobAtm,
        /// <summary>Un habitant du jeu (voir Citizens), dans la rue, à sa porte ou chez lui. Text = habitant, Value = rang dans Topic.All.</summary>
        SayToCitizen,
        /// <summary>Entre chez un habitant du jeu dont on est l'ami. Text = habitant.</summary>
        VisitCitizen,
        /// <summary>Devant un panneau « À vendre » ou « À louer ». Text = commune, Value = parcelle * 2 + 1 si meublé.</summary>
        TakeDwelling,
        /// <summary>Déplace un meuble déjà posé. Text = une case du meuble, Number = nouvelle case, rotation et couleur, comme pour BuyFurniture.</summary>
        MoveFurniture,
        /// <summary>Le coffre de sa voiture garée : va derrière et l'ouvre (Value = 1), ou le ferme.</summary>
        OpenTrunk,
        /// <summary>Coffre ouvert : y met (Value = 1) ou en sort (Value = 0) un article, ou tout ce qui tient si Text est vide.</summary>
        UseTrunk,
        /// <summary>Le GPS mène à ce quartier : il y arrivera par la route, dans cette tranche. Text = quartier, vide pour rien, Value = tranche.</summary>
        HeadTo,
        /// <summary>Son groupe illégal, adultes seulement (réponse Gang, vide s'il n'en a pas). Puis le fonde : Text = nom.</summary>
        AskGang, FoundGang,
        /// <summary>Chef : le propose à un ami ou à quelqu'un à côté (Text = joueur), puis renvoie (Text = joueur).</summary>
        InviteToGang, KickFromGang,
        /// <summary>Répond à une invitation (Text = groupe, Value = 1 pour accepter), puis s'en va. Le chef parti, le plus ancien prend la suite ; à moins de trois jours vide, le groupe ferme.</summary>
        AnswerGang, LeaveGang,
        /// <summary>Chef : loue une planque dans la commune choisie (Text, vide pour celle de la rue où il se trouve), ou paie un mois de plus. En liquide.</summary>
        RentHideout,
        /// <summary>Devant la planque : verse (Value positive) ou retire (Value négative) du liquide de la caisse.</summary>
        MoveGangCash,
        /// <summary>Chef, devant la planque : lance un coup (Text = GangJob.Id). Puis chacun prend un rôle (Value = rang), à la planque.</summary>
        StartHeist, TakeRole,
        /// <summary>À son poste : sa façon de faire (Value = rang dans GangRole.Ways). Puis laisse tomber le coup.</summary>
        PlayRole, QuitHeist,
        /// <summary>Policier en service : demande les enquêtes de sa commune (réponse Inquiries), relève les traces sur place (Text = enquête), puis perquisitionne la planque.</summary>
        AskInquiries, TakeTraces, RaidHideout,
        /// <summary>En cellule : parle contre une peine plus courte, une fois par peine.</summary>
        TalkToPolice,
        /// <summary>Les événements de la ville (réponse Festivals).</summary>
        AskFestivals,
        /// <summary>À l'accueil d'une mairie : Text = « FestivalKind.Id|agents|minutes avant le début|autre marié (ami, ou vide)|titre », Value = prix du billet.</summary>
        PlanFestival,
        /// <summary>Organisateur : annule (Text = événement). Tous les billets sont remboursés.</summary>
        CancelFestival,
        /// <summary>Prend un billet avec La Vague (Text = « événement|prix lu »), puis le rend avant le début.</summary>
        BuyTicket, ReturnTicket,
        /// <summary>UriEx : paie une commande livrée chez soi (Text = OnlineBasket, Value = 1 avec La Vague).</summary>
        OrderOnline,
        /// <summary>« Me voir » quand il est au travail : va droit sur son lieu de travail et prend son poste.</summary>
        GoToWork,
        /// <summary>Répond à la question de fin de mission (Value = rang dans WorkMission.Answers).</summary>
        AnswerTask,
        /// <summary>MyBusiness : ouvre son entreprise depuis le téléphone (Text = « CompanyKind.Id|logo|architecture (Premises.Encode)|commune|parcelle|nom », parcelle -1 pour la première libre, Value = 1 pour une société).</summary>
        FoundCompany,
        /// <summary>Patron : paie les travaux et passe au niveau suivant (Value = le niveau voulu).</summary>
        UpgradeCompany,
        /// <summary>Gérant ou plus : embauche un PNJ (Value = 1), ou le laisse partir (Value = -1).</summary>
        SetHelpers,
        /// <summary>Patron : refait la façade (Value = Premises.Encode), payé par la caisse.</summary>
        RepaintCompany,
        /// <summary>Voyage rapide : devant son entreprise, puis devant un terrain (Text = « commune|parcelle », -1 pour le premier libre). Value = 1 avec La Vague.</summary>
        GoToCompany, VisitPlot,

        /// <summary>Text : l'hôtel (CompanyId), depuis sa porte.</summary>
        EnterHotel,

        /// <summary>UriEx, chez soi : ramasse le colis devant la porte, puis le range.</summary>
        TakeParcel, StoreParcel,
        /// <summary>Quitte la formation en cours, sans remboursement.</summary>
        QuitStudy,
        /// <summary>La voix marche, ou pourquoi elle ne marche pas : pour le journal du serveur. Value = étape (VoiceStep), Text = l'erreur.</summary>
        ReportVoice,
        /// <summary>UriMairie, en lecture seule : sa commune et son élection (TownView), puis « j'ai lu les annonces ». Rien ne s'y décide : cela reste à l'accueil (SeeCivic et la suite).</summary>
        AskTownHall, ReadTownNotes,

        /// <summary>Répondre à l'agent La Vague qui demande d'où vient l'argent. Value = CashOrigin.</summary>
        AnswerAgent,

        /// <summary>Commence une œuvre. Value = art, genre et format (voir Protocol.EncodeWork), Text = titre, puis le rythme d'une instru ou l'instru d'une chanson (un nombre), puis la description ; une ligne chacun.</summary>
        StartWork,
        /// <summary>Jette une œuvre, puis l'envoie : Value = son numéro, Text = où (Outlet.Id) ; PostWork la met dans la boîte aux lettres, devant chez soi.</summary>
        DropWork, SendWork, PostWork,
        /// <summary>UriStar, en lecture seule : la une et le classement, puis la fiche d'une star (Text = qui).</summary>
        AskStars, SeeStar,

        /// <summary>Paie une facture avant la fin du mois, ou en retard (Value = genre + 4 fois son mois).</summary>
        PayBill,
        /// <summary>Entre en scène (Text = ShowKind.Id, Value = l'œuvre jouée), puis choisit sa réponse (Value = 0 à 2, ou -1 pour partir).</summary>
        StartShow, PlayShow,
        /// <summary>Text = un joueur qui joue en ce moment : a un rôle dans le film qu'il tourne, ou va le regarder.</summary>
        JoinShoot, WatchStar,
        /// <summary>Achète l'instru d'un autre joueur (Text = lui, Value = l'instru).</summary>
        BuyBeat,
        /// <summary>Va voir un film au cinéma (Text = StarWork.StarId, retour à la ligne, titre).</summary>
        SeeFilm,

        /// <summary>Value = numéro dans la file d'attente ; 0 : seulement ce qu'il fait.</summary>
        CancelOrder,

        /// <summary>Son repas (voir Meals) : va manger à table ; prend les assiettes sales, Value = case de la table ou 0 ; lave ce qu'il porte.</summary>
        EatPlate, ClearTable, WashPlate,

        /// <summary>La discussion générale (voir TownLine) : la suivre et en relire la fin, puis y écrire. Text = le message, ou Value = le numéro d'une phrase toute faite, plus un.</summary>
        AskTownTalk, SayToTown,

        /// <summary>Supprime son compte pour toujours. Text = Protocol.EraseWord, tapé par le joueur.</summary>
        EraseAccount,

        /// <summary>Prend une autre de ses voitures (Value = son rang dans Garage.Others). Depuis chez lui, elle sort avec lui.</summary>
        UseCar,
    }

    /// <summary>Un geste du corps. Les gestes tendres demandent l'accord de l'autre ; tous les autres sont libres.</summary>
    public enum Gesture : byte { Wave, Dance, Laugh, Refuse,
        /// <summary>Entre un joueur adulte et son voisin, chez lui seulement (voir Love).</summary>
        HoldHand, Hug, CheekKiss,
        /// <summary>Applaudir, montrer du doigt, lever les mains, se fâcher, téléphoner, s'adosser, faire signe de venir, s'incliner.</summary>
        Clap, Point, HandsUp, Anger, OnPhone, Lean, Beckon, Bow,
        /// <summary>Un vrai baiser, court, entre deux adultes en couple (voir Romance).</summary>
        Kiss }

    /// <summary>Du serveur vers le téléphone.</summary>
    public enum ServerMessage : byte { Welcome, Refused, Pong, PlayerHere, PlayerGone, PlayerWalks, Chat, Life, Friends, Notice, ActionDone, Place, Home, Sims, Chase, Phone, Talk, Text, Call, CallText, HomeChat, Bag, Shelves,
        /// <summary>Une voiture dans la rue, sa disparition, son mouvement et son klaxon.</summary>
        CarHere, CarGone, CarMoves, Honk,
        /// <summary>Sa course en cours, et une course proposée à un chauffeur.</summary>
        Trip, Offer,
        /// <summary>La façade d'un voisin sur sa parcelle ; sans nom, la parcelle se libère.</summary>
        Facade,
        /// <summary>Sa tontine entre amis, et celle où on l'invite.</summary>
        Circle,
        /// <summary>Le guichet La Vague du joueur : ouvert ou non, et le client devant lui.</summary>
        Desk,
        /// <summary>Mini-jeu en cours : son genre, la recette ou le poisson, et l'heure où il commence.</summary>
        Pastime,
        /// <summary>Le salon où l'on peut se parler de vive voix, puis un laissez-passer demandé.</summary>
        Voice, VoicePass,
        /// <summary>Les relations avec les huit voisins, puis le geste d'un joueur vers un autre.</summary>
        Neighbours, Gesture,
        /// <summary>L'autre joueur avec qui l'on habite, et l'invitation reçue.</summary>
        Flat,
        /// <summary>Les adresses libres des quartiers et des cités d'une commune (voir AreaSales).</summary>
        Lots,
        /// <summary>Vrai s'il faut encore demander la date de naissance.</summary>
        AskBirth,
        /// <summary>L'histoire d'amour, puis un geste tendre à montrer dans la maison. Jamais envoyés à un joueur qui n'est pas adulte.</summary>
        Love, Tender,
        /// <summary>Son code public et s'il est trouvable par son nom, puis la réponse à une recherche.</summary>
        Card, Found,
        /// <summary>La fiche d'un joueur (PlayerCard).</summary>
        Profile,
        /// <summary>Demandes d'amitié reçues, envoyées, puis acceptées par d'autres : trois listes de PlayerNote.</summary>
        Requests,
        /// <summary>Visage, lieu et dernier message de chaque ami, pour l'écran social et le téléphone.</summary>
        FriendDetails,
        /// <summary>Invitations reçues, puis rendez-vous à venir.</summary>
        Outings,
        /// <summary>Action écrite d'un joueur : son identifiant, son nom et le texte. Dans la rue comme à la maison.</summary>
        Act,
        /// <summary>Un papier que quelqu'un montre (Paper).</summary>
        Paper,
        /// <summary>Ses factures en attente, puis ses contrats.</summary>
        Papers,
        /// <summary>Sa ville (Town), puis s'il peut écrire librement et parler de vive voix.</summary>
        Town,
        /// <summary>Son compte est dans l'autre ville : s'y reconnecter avec le même secret.</summary>
        MoveTown,
        /// <summary>Son service (DutyState), son propre appel (HelpStatus), puis une question à laquelle répondre (Asked).</summary>
        Duty, Help, Asked,
        /// <summary>Ses histoires avec d'autres joueurs (RomanceView), puis une question à laquelle répondre (CourtAsked). Jamais envoyés à un joueur qui n'est pas adulte.</summary>
        Romances, Courted,
        /// <summary>Son poste, quand il travaille sur place (ShiftState).</summary>
        Shift,
        /// <summary>L'état d'une mairie (CivicView), puis les travaux visibles dans la rue où l'on est (Number = CivicWork.Bit additionnés).</summary>
        Civic, Works,
        /// <summary>Mes biens (PropertyBook), puis les annonces d'une commune : son identifiant, leur nombre, puis chaque Listing.</summary>
        Properties, Market,
        /// <summary>Mon entreprise (Company, vide si je n'en ai pas), les propositions reçues (nombre, puis CompanyOffer), puis mon service et le client à servir (CompanyOrder).</summary>
        Company, CompanyOffers, CompanyOrder,
        /// <summary>Les distributeurs de la rue (AtmState).</summary>
        Atms,
        /// <summary>Son groupe (Gang, Id vide sans groupe), ses invitations (nombre, puis identifiant, nom du groupe et nom de l'invitant), puis le coup en cours (HeistView).</summary>
        Gang, GangInvites, Heist,
        /// <summary>Les enquêtes ouvertes, pour un policier en service (nombre, puis InquiryView).</summary>
        Inquiries,
        /// <summary>Les événements prévus et en cours (nombre, puis Festival).</summary>
        Festivals,
        /// <summary>Ses colis UriEx en route et ses cartons pas encore ouverts (OnlineOrders). Envoyé seulement à qui a commandé.</summary>
        Orders,
        /// <summary>Sa mairie vue du téléphone (TownView), puis les annonces reçues (nombre, puis TownNote).</summary>
        TownHall, TownNotes,
        /// <summary>Ses œuvres et sa notoriété, puis UriStar (StarsView) et la fiche d'une star (StarCard).</summary>
        Arts, Stars, StarCard,
        /// <summary>Sa prestation en cours (ShowState).</summary>
        Show,
        /// <summary>La discussion générale : 1 pour tout reprendre depuis le début, sinon 0 ; les joueurs en ligne ; puis chaque TownLine, de la plus ancienne à la plus récente.</summary>
        TownTalk }

    /// <summary>Une phrase de la discussion générale, que lisent tous ceux qui sont en ligne.</summary>
    public sealed class TownLine
    {
        public const int Kept = 60;
        public string Id = "", Name = "", Text = "";

        /// <summary>L'heure du serveur, en millisecondes.</summary>
        public long At;

        public void Write(PacketWriter packet) => packet.Add(Id).Add(Name).Add(Text).Add(At);
        public static TownLine Read(PacketReader packet) => new TownLine { Id = packet.Text(), Name = packet.Text(), Text = packet.Text(), At = packet.Long() };
    }

    public enum PastimeKind : byte { None, Cooking, Fishing, Catch, Repair }

    /// <summary>Blocked n'est pas un ami : c'est un joueur que l'on a bloqué.</summary>
    public enum FriendState : byte { Offline, Online, AskedMe, Blocked, Jailed,
        /// <summary>Connecté mais sans rien toucher depuis quelques minutes, puis : ce joueur ne montre pas son état.</summary>
        Away, Hidden }

    public enum PrivacySetting : byte { Place, State, Requests,
        /// <summary>Histoire de son personnage.</summary>
        Story }

    /// <summary>À qui un réglage s'ouvre. Known = ses amis ; pour les demandes d'amitié, ceux que l'on a déjà croisés.</summary>
    public enum Audience : byte { Everyone, Known, Nobody }

    /// <summary>Apparence d'un personnage : des numéros dans les listes de l'affichage, qui ramène les valeurs inconnues dans ses listes.</summary>
    public sealed class PlayerLook
    {
        /// <summary>Nombre de curseurs du visage et du corps.</summary>
        public const int ShapeCount = 19;
        public const byte NeutralShape = 128;

        /// <summary>0 = femme, 1 = homme.</summary>
        public byte Sex;
        public byte Skin, Eyes, Brows, Hair, HairColor, Beard;
        public byte Top, TopColor, Bottom, BottomColor, Shoes, ShoesColor;

        /// <summary>Taille en centimètres et poids en kilos.</summary>
        public byte Height = 170, Weight = 65;

        /// <summary>Un curseur par octet, de 0 à 255.</summary>
        public byte[] Shape = NewShape();

        static byte[] NewShape()
        {
            var shape = new byte[ShapeCount];
            for (int i = 0; i < shape.Length; i++) shape[i] = NeutralShape;
            return shape;
        }
    }

    public sealed class ClientAction
    {
        public int Number;
        public ActionKind Kind;
        public string Text = "";
        public int Value;
    }

    public sealed class RemotePlayer
    {
        public string Id;
        public string Name;
        public PlayerLook Look;

        /// <summary>Persona et métier, montrés sur sa fiche ; le métier peut être vide.</summary>
        public string PersonaId = "", JobId = "";
        public Walk Walk;

        /// <summary>Chaise occupée, ou NoSeat. Il s'assoit une fois arrivé au bout de son trajet.</summary>
        public byte Seat = NoSeat;
        public const byte NoSeat = 255;

        /// <summary>Plat sur sa table : rang dans Dish.All plus un, ou 0.</summary>
        public byte Dish;

        /// <summary>Niveau de recherche, de 0 à 3 (voir Law).</summary>
        public byte Wanted;

        /// <summary>Rue où il habite : sa commune, ou son quartier s'il y a une adresse ; vide sans logement.</summary>
        public string HomeId = "";

        /// <summary>Occupation en prison (PrisonActivity.Number), ou 0.</summary>
        public byte Doing;

        /// <summary>Propriétaire de la voiture où il est assis, ou vide, et sa place : 0 au volant.</summary>
        public string CarId = "";
        public byte CarSeat;

        /// <summary>En service : il porte la tenue de son métier. Puis sa posture.</summary>
        public DutyKind OnDuty;
        public BodyState Body;

        /// <summary>La tenue de travail qu'il porte, ou None : ses propres habits.</summary>
        public Uniform Uniform;

        /// <summary>Ses courses, voir Bag.Carry : rien, un petit sac, ou un sac dans chaque main.</summary>
        public byte Carry;
        public bool IsInCar => CarId.Length > 0;

        /// <summary>Un policier géré par le serveur, pas un joueur.</summary>
        public bool IsOfficer => Id.StartsWith(OfficerPrefix, StringComparison.Ordinal);
        public const string OfficerPrefix = "police-", InmatePrefix = "detenu-", ClerkPrefix = "vendeur-";

        /// <summary>Un chauffeur, un client, un détenu ou un vendeur géré par le serveur : il ne se demande pas en ami.</summary>
        public bool IsNpc => IsOfficer || Id.StartsWith(NpcPrefix, StringComparison.Ordinal)
            || Id.StartsWith(InmatePrefix, StringComparison.Ordinal) || Id.StartsWith(ClerkPrefix, StringComparison.Ordinal);
        public const string NpcPrefix = "pnj-";
    }

    public sealed class Friend
    {
        public string Id;
        public string Name;
        public FriendState State;

        /// <summary>Son réseau et son numéro ; vides s'il n'a pas de puce.</summary>
        public string OperatorId = "", Number = "";

        /// <summary>Commune où il habite, et si l'on peut entrer chez lui en ce moment.</summary>
        public string HomeId = "";
        public bool IsHomeOpen;

        /// <summary>Messages privés pas encore lus.</summary>
        public int Unread;

        /// <summary>Il laisse ses amis le rejoindre.</summary>
        public bool SharesPlace;
        public bool IsHere => State == FriendState.Online || State == FriendState.Away;
        public bool HasPhone => OperatorId.Length > 0;
    }

    /// <summary>Ce que l'écran social et le téléphone montrent d'un ami en plus de la liste. Envoyé seulement quand l'un d'eux est ouvert.</summary>
    public sealed class FriendDetail
    {
        /// <summary>Longueur gardée du dernier message : de quoi remplir une ligne.</summary>
        public const int PreviewLength = 60;

        public PlayerLook Look;

        /// <summary>Commune ou quartier ; vide si l'ami ne le montre pas ou n'est pas là.</summary>
        public string Place = "";

        /// <summary>Dernier message échangé, pour le téléphone ; null s'il n'y en a pas.</summary>
        public PrivateMessage Last;
    }

    /// <summary>Réponse à une recherche ; More = il y en a d'autres, à préciser.</summary>
    public enum SearchState : byte { Done, More, TooShort, TooMany }

    /// <summary>Un joueur trouvé dans l'annuaire. Rien d'autre ne sort du serveur.</summary>
    public sealed class FoundPlayer
    {
        public string Id, Name, Code;
        public PlayerLook Look;

        /// <summary>Hidden tant qu'il ne le montre pas à tout le monde.</summary>
        public FriendState State;
        /// <summary>On lui a déjà demandé d'être ami, sans réponse.</summary>
        public bool IsAsked;
    }

    /// <summary>Une ligne de l'onglet « Demandes ».</summary>
    public sealed class PlayerNote
    {
        /// <summary>Demande d'avant que les dates soient gardées.</summary>
        public const byte NoDate = 255;

        public string Id, Name, Code;
        public PlayerLook Look;

        /// <summary>Âge en jours réels, ou NoDate.</summary>
        public int Days;

        /// <summary>Demande envoyée : on peut la refaire. Demande acceptée : déjà vue.</summary>
        public bool Flag;
    }

    public enum ProfileState : byte { Unknown, Shown, TooMany }

    /// <summary>La fiche d'un joueur. Le serveur n'y met que ce que ce joueur laisse voir à celui qui la demande.</summary>
    public sealed class PlayerCard
    {
        public string Id = "", Name = "", Code = "";
        public ProfileState Status;
        public PlayerLook Look;
        public FriendState State;

        /// <summary>Pour un ami seulement : commune ou quartier où il se trouve, caractère et métier. Vides sinon.</summary>
        public string Place = "", PersonaId = "", JobId = "";

        /// <summary>Histoire de son personnage ; vide s'il ne la montre pas.</summary>
        public string Story = "";

        public bool IsFriend, IsAsked, TakesRequests;
    }

    /// <summary>Un message privé, tel qu'un des deux amis le garde.</summary>
    public sealed class PrivateMessage
    {
        public bool IsMine { get; set; }
        public string Text { get; set; }

        /// <summary>Heure du serveur, en millisecondes.</summary>
        public long At { get; set; }

        /// <summary>Somme demandée avec La Vague, ou 0.</summary>
        public int Amount { get; set; }
    }

    /// <summary>Calling = ça sonne chez l'autre ; Ringing = ça sonne ici.</summary>
    public enum CallState : byte { None, Calling, Ringing, Talking }

    /// <summary>Écriture et lecture compactes des messages.</summary>
    public sealed class PacketWriter
    {
        readonly MemoryStream stream = new MemoryStream();
        readonly BinaryWriter writer;

        public PacketWriter(ClientMessage type) : this((byte)type) { }
        public PacketWriter(ServerMessage type) : this((byte)type) { }

        PacketWriter(byte type)
        {
            writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write(type);
        }

        public PacketWriter Add(byte value) { writer.Write(value); return this; }
        public PacketWriter Add(short value) { writer.Write(value); return this; }
        public PacketWriter Add(int value) { writer.Write(value); return this; }
        public PacketWriter Add(long value) { writer.Write(value); return this; }
        public PacketWriter Add(float value) { writer.Write(value); return this; }
        public PacketWriter Add(string value) { writer.Write(value ?? ""); return this; }

        public PacketWriter Add(PlayerLook look)
        {
            Add(look.Sex).Add(look.Skin).Add(look.Eyes).Add(look.Brows).Add(look.Hair).Add(look.HairColor).Add(look.Beard);
            Add(look.Top).Add(look.TopColor).Add(look.Bottom).Add(look.BottomColor).Add(look.Shoes).Add(look.ShoesColor).Add(look.Height).Add(look.Weight);
            for (int i = 0; i < PlayerLook.ShapeCount; i++) Add(look.Shape[i]);
            return this;
        }

        public PacketWriter Add(Walk walk)
        {
            Add(walk.StartedAt).Add((byte)Math.Round(walk.Speed * 10f)).Add((byte)walk.Points.Length);
            foreach (MapPoint p in walk.Points) Add(p.X).Add(p.Y);
            return this;
        }

        public PacketWriter Add(RemotePlayer player) => 
            Add(player.Id).Add(player.Name).Add(player.Look).Add(player.PersonaId).Add(player.JobId).Add(player.Walk).Add(player.Seat).Add(player.Dish).Add(player.Wanted).Add(player.Doing).Add(player.HomeId).Add(player.CarId).Add(player.CarSeat).Add((byte)player.OnDuty).Add((byte)player.Body).Add((byte)player.Uniform).Add(player.Carry);

        public PacketWriter Add(RemoteTrip trip)
        {
            Add((byte)trip.Phase);
            if (trip.Phase == TripPhase.None) return this;
            Add((byte)trip.Service).Add((byte)((trip.IsDriver ? 1 : 0) | (trip.WithWave ? 2 : 0) | (trip.CanSkip ? 4 : 0))).Add(trip.PartnerName).Add(trip.Rating);
            Add(trip.CarId).Add(trip.ModelId).Add(trip.CarCommuneId).Add(trip.Color).Add(trip.From).Add(trip.To).Add(trip.Price);
            Add(trip.TargetCommuneId).Add(trip.Target.X).Add(trip.Target.Y).Add(trip.Until);
            if (trip.IsLine) return Add(trip.Aboard).Add(trip.Places).Add(trip.Waiting);
            return trip.IsDelivery ? Add(trip.Kitchen).Add(trip.Meal).Add(trip.Food).Add(trip.Place.X).Add(trip.Place.Y) : this;
        }

        public PacketWriter Add(CarState car) => Add(car.X).Add(car.Y).Add(car.Heading).Add(car.Speed).Add(car.Wheel).Add(car.Slide);

        /// <summary>Situation du joueur, pour World.ShowLife. Les prochains événements restent secrets.</summary>
        public PacketWriter AddLife(SaveData data)
        {
            writer.Write(data.totalMinutes);
            Add((byte)((data.homeOpen ? 1 : 0) | (data.lendsBedAndShower ? 2 : 0)));
            Add(data.money).Add(data.dirtyMoney).Add(data.provisions).Add(data.gas).Add((byte)(data.studyField + 1)).Add((byte)data.lessonsDone);
            Add((byte)data.lessonState).Add((byte)(data.lessonMistakes | (data.lessonAttended ? 128 : 0))).Add(data.lessonSeed);
            foreach (int diploma in data.diplomas) Add((byte)diploma);
            Add(data.rent).Add(data.deposit).Add(data.debt).Add((byte)data.unpaidMonths);
            Add((byte)(data.isOwner ? 1 : 0)).Add(data.homePrice).Add(data.homeLot).Add((short)data.homePlot);
            writer.Write(data.stayUntil);
            Add(data.siteCommuneId).Add((byte)data.siteHousing).Add((byte)data.siteStage).Add(data.siteLot);
            writer.Write(data.worksUntil);
            Add((byte)data.extension);
            writer.Write(data.extensionUntil);
            Add(data.main.communeId).Add((byte)data.main.housing).Add(data.main.bill).Add((byte)data.main.parts);
            Add((byte)data.bills.Count);
            foreach (HomeBill bill in data.bills) Add((byte)((int)bill.kind * 4 + (int)bill.state)).Add(bill.amount).Add(bill.month).Add(bill.interest);
            Add(data.jobId).Add(data.jobLevel).Add(data.daysWorked);
            Add((byte)data.wanted).Add((byte)data.arrests).Add(data.recordUntilDay).Add(data.clues).Add(data.stolen).Add(data.complaintDay);
            writer.Write(data.jailUntil);
            Add((byte)(data.tontine.IsActive ? 1 : 0)).Add((byte)data.tontine.RoundsDone);
            Add(data.persona).Add(data.pendingEventId);
            writer.Write(data.blackoutDay);
            SaveData.GarageState garage = data.garage;
            Add((byte)((garage.hasLicence ? 1 : 0) | (garage.isLent ? 2 : 0) | (garage.isUsed ? 4 : 0) | (garage.hasMotor ? 8 : 0))).Add((byte)garage.examStep).Add((byte)garage.mistakes).Add(garage.examSeed);
            Add(garage.car).Add(garage.lineCommuneId ?? "").Add((byte)garage.color).Add(garage.fuel).Add(garage.wear).Add(garage.kilometers);
            Add(garage.loanLeft).Add(garage.loanPayment).Add((byte)garage.loanMonths).Add((byte)garage.loanMissed);
            writer.Write(garage.rentedUntil);
            Add(garage.rides).Add(garage.deliveries).Add(garage.stars).Add(garage.rated);
            foreach (float need in data.needs) Add((byte)Math.Round(need));
            foreach (int points in data.skills) Add((short)points);
            Add((byte)(data.hasRod ? 1 : 0));
            Add(data.cropId ?? "").Add((byte)data.cropDays).Add((short)data.cropCare).Add(data.wateredDay);
            List<SaveData.Item> broken = data.furniture.FindAll(item => item.broken);
            Add((byte)broken.Count);
            foreach (SaveData.Item item in broken) Add(Protocol.Encode(item.At(), FurnitureCatalog.Get(item.id).IsHung ? 1 : 0));
            Add((byte)data.wishes.Count);
            foreach (SaveData.WishState wish in data.wishes) Add(wish.id).Add(wish.done);
            Add((byte)(data.hasBusinesses ? 1 : 0)).Add((byte)data.businesses.Count);
            foreach (Business business in data.businesses)
            {
                Add(business.kindId).Add(business.communeId).Add((byte)business.level).Add((byte)business.option).Add(business.till).Add((byte)business.stock);
                Add(business.visitDay).Add(business.optionDay).Add((byte)business.trouble).Add(business.troubleDay).Add((byte)(business.hasManager ? 1 : 0)).Add(business.lastProfit).Add(business.totalProfit);
            }
            Add(data.hungryMinutes).Add(data.hospitalDebt).Add(data.hospitalPaid).Add((byte)(data.isWakingUp ? 1 : 0));
            return AddFeelings(data).AddDreams(data).AddHousehold(data.household).AddFamily(data.family).Add((byte)Math.Min(byte.MaxValue, data.merits)).AddCars(data.garage.others);
        }

        PacketWriter AddFamily(SaveData.FamilyState family)
        {
            Add((byte)family.children.Count);
            foreach (SaveData.ChildState child in family.children)
            {
                Add((byte)child.slot).Add((byte)child.stage).Add((byte)child.origin).Add((byte)((child.isGirl ? 1 : 0) | (child.isNamed ? 2 : 0) | (child.isPrivate ? 4 : 0))).Add(child.look).Add(child.name).Add(child.traits)
                    .Add((float)child.minutes).Add((byte)Math.Round(child.closeness)).Add(child.grade).Add((byte)child.homework).Add(child.schoolDay).Add(child.praiseDay).Add(child.scoldDay).Add(child.due);
                foreach (float need in child.needs) Add((byte)Math.Round(need));
            }
            Add((byte)((family.isExpecting ? 1 : 0) | (family.hasNanny ? 2 : 0)));
            if (family.isExpecting) Add((byte)family.expectedOrigin).Add((byte)family.expectedStage).Add((float)family.expectedMinutes);
            return Add((byte)(family.told & 255)).Add((byte)(family.cousin & 255)).Add(family.askedDay);
        }

        /// <summary>Ceux qui habitent ici. Un rang absent vaut 255.</summary>
        PacketWriter AddHousehold(SaveData.HouseholdState household)
        {
            Add((byte)household.mates.Count);
            foreach (SaveData.HousemateState mate in household.mates)
            {
                Add((byte)mate.who).Add(mate.since).Add(mate.leaves).Add((byte)(mate.ownChoice ? 1 : 0)).Add((byte)Math.Round(mate.spirit)).Add((byte)Math.Min(255, mate.missed)).Add(mate.choreDay);
                foreach (float need in mate.needs) Add((byte)Math.Round(need));
            }
            return Add((byte)household.dishes).Add((byte)(household.asker & 255)).Add((byte)(household.refused & 255)).Add(household.refusedDay).Add(household.flatmateId).Add(household.flatmateName);
        }

        PacketWriter AddCars(List<SaveData.CarState> cars)
        {
            Add((byte)cars.Count);
            foreach (SaveData.CarState car in cars)
            {
                Add(car.car).Add(car.lineCommuneId ?? "").Add((byte)((car.isUsed ? 1 : 0) | (car.isLent ? 2 : 0))).Add((byte)car.color).Add(car.fuel).Add(car.wear).Add(car.kilometers);
                Add(car.loanLeft).Add(car.loanPayment).Add((byte)car.loanMonths).Add((byte)car.loanMissed);
                writer.Write(car.rentedUntil);
            }
            return this;
        }

        PacketWriter AddDreams(SaveData data)
        {
            Add((byte)(Dream.IndexOf(Dream.Find(data.dream)) + 1));
            foreach (int done in data.dreamSteps) Add(done);
            Add((byte)data.dreamsLived.Count);
            foreach (string id in data.dreamsLived) Add((byte)Dream.IndexOf(Dream.Find(id)));
            Add(data.joy).Add(data.treatDay).Add((byte)data.perks.Count);
            foreach (string id in data.perks) Add((byte)Perk.IndexOf(Perk.Find(id)));
            return this;
        }

        /// <summary>Traits et émotions, en peu d'octets : la vie part quatre fois par seconde.</summary>
        PacketWriter AddFeelings(SaveData data)
        {
            List<Trait> traits = Traits.Parse(data.traits);
            Add((byte)((traits != null ? 1 : 0) | (data.isPassive ? 2 : 0)));
            if (traits != null)
                foreach (Trait trait in traits) Add((byte)Trait.IndexOf(trait));
            Add((byte)data.feelings.Count);
            foreach (SaveData.FeelingState feeling in data.feelings) Add((byte)Emotion.IndexOf(Emotion.Find(feeling.id))).Add((short)Math.Ceiling(feeling.minutes));
            return this;
        }

        /// <summary>Logement, murs, sols et meubles, pour World.ShowHome.</summary>
        public PacketWriter AddHome(SaveData data)
        {
            Add(data.communeId).Add((byte)data.housing).Add((byte)data.homeParts).Add(data.furniture.Count);
            foreach (SaveData.Item item in data.furniture)
                Add(item.id).Add(Protocol.Encode(new Cell(item.x, item.y, item.level), Protocol.TurnAndShade(item.rotation, item.shade))).Add((byte)((item.included ? 1 : 0) | (item.broken ? 2 : 0) | (item.on ? 4 : 0)));
            Add(data.walls.Count);
            foreach (SaveData.Wall wall in data.walls)
                Add(Protocol.Encode(new Cell(wall.x, wall.y, wall.level), wall.vertical ? 1 : 0)).Add((byte)(wall.kind | wall.style << 2)).Add((byte)wall.paintA).Add((byte)wall.paintB);
            Add(data.floors.Count);
            foreach (SaveData.Floor floor in data.floors) Add(Protocol.Encode(new Cell(floor.x, floor.y, floor.level), floor.style));
            Add((byte)data.roof).Add((byte)data.stairs).Add((byte)data.lift).Add((byte)-data.lowestLevel).Add((byte)data.highestLevel).Add((byte)data.undoCount).Add((byte)data.redoCount);
            // Ses voitures, pour un visiteur ; seulement leur modèle et leur couleur. En dernier : un jeu d'avant ne les lit pas.
            SaveData.GarageState garage = data.garage;
            Add((byte)(garage.car.Length == 0 ? 0 : 1 + garage.others.Count));
            if (garage.car.Length == 0) return this;
            Add(garage.car).Add((byte)garage.color).Add(garage.lineCommuneId ?? "");
            foreach (SaveData.CarState car in garage.others) Add(car.car).Add((byte)car.color).Add(car.lineCommuneId ?? "");
            return this;
        }

        /// <summary>Puces et compte La Vague, pour World.ShowPhone.</summary>
        public PacketWriter AddPhone(SaveData data)
        {
            Add(data.handsetId).Add((byte)data.sims.Count);
            foreach (SimCard sim in data.sims)
            {
                Add(sim.operatorId).Add(sim.number).Add(sim.credit).Add(sim.messages).Add(sim.minutes).Add(sim.megabytes);
                writer.Write(sim.validUntil);
            }
            Add((byte)data.activeSim).Add(data.freeDay);
            foreach (int used in data.freeUsed) Add((byte)used);
            SaveData.WaveState wave = data.wave;
            Add((byte)((wave.isOpen ? 1 : 0) | (wave.getsSalary ? 2 : 0) | (wave.hasFront ? 4 : 0) | (wave.hasDesk ? 8 : 0)));
            Add(wave.deskServed).Add((byte)wave.deskTrust).Add(wave.deskEarned);
            Add(wave.balance).Add(wave.best).Add(wave.frontDay).Add(wave.frontAmount).Add(wave.middlemanDay).Add(wave.askedAmount);
            writer.Write(wave.openedAt);
            writer.Write(wave.blockedUntil);
            Add((byte)wave.history.Count);
            foreach (WaveEntry entry in wave.history)
            {
                Add(entry.id).Add(entry.kind).Add(entry.label).Add(entry.amount).Add(entry.fee).Add(entry.friendId).Add((byte)(entry.isCanceled ? 1 : 0));
                writer.Write(entry.at);
            }
            return this;
        }

        /// <summary>Sac et reçus, pour World.ShowBag.</summary>
        public PacketWriter AddBag(SaveData data)
        {
            foreach (List<BagItem> list in new[] { data.bag, data.trunk, data.shelf })
            {
                Add((byte)list.Count);
                foreach (BagItem item in list) Add(item.id).Add((byte)item.uses).Add(item.ticket);
            }
            Add((byte)data.receipts.Count);
            foreach (Receipt receipt in data.receipts)
            {
                Add(receipt.ticket).Add(receipt.total).Add(receipt.shopId).Add((byte)(receipt.withWave ? 1 : 0));
                writer.Write(receipt.at);
                Add((byte)receipt.lines.Count);
                foreach (ReceiptLine line in receipt.lines) Add(line.id).Add((byte)line.count).Add(line.price).Add((byte)line.returned);
            }
            Add((byte)data.closet.Count);
            foreach (string garment in data.closet) Add(garment);
            return this;
        }

        /// <summary>Commandes UriEx, pour World.ShowOrders.</summary>
        /// <summary>Ses œuvres et sa notoriété. L'accueil du public reste secret tant qu'il n'a pas tranché.</summary>
        public PacketWriter AddArts(SaveData data)
        {
            ArtsState arts = data.arts;
            Add((byte)arts.works.Count);
            foreach (Work work in arts.works)
            {
                Add(work.id).Add((byte)work.art).Add(work.title).Add(work.about).Add((byte)work.style).Add((byte)work.size).Add((byte)work.stage).Add(work.done).Add(work.quality);
                Add((byte)((work.isReread ? 1 : 0) | (work.isByPost ? 2 : 0) | (work.isKnown ? 4 : 0) | (work.isShot ? 8 : 0) | (work.isBought ? 16 : 0))).Add(work.outlet).Add(work.word).Add((byte)work.refusedBy.Count);
                foreach (string one in work.refusedBy) Add(one);
                Add((long)work.due).Add((long)work.outAt).Add((byte)work.Seen).Add(work.sold).Add(work.price).Add(work.earned).Add((byte)work.day);
                Add((byte)work.plays).Add(work.groove).Add(work.beat).Add(work.maker).Add((byte)work.partners.Count);
                foreach (Partner one in work.partners) Add(one.name);
            }
            Add((long)arts.opensAt).Add(arts.fame).Add(arts.image).Add(arts.best).Add((byte)arts.notes.Count);
            foreach (FameNote note in arts.notes) Add((long)note.at).Add(note.text).Add(note.change);
            Add(arts.trade).Add((byte)arts.rests.Count);
            foreach (ShowRest rest in arts.rests) Add(rest.id).Add((long)rest.until);
            return this;
        }

        public PacketWriter AddOrders(SaveData data)
        {
            Add((byte)data.orders.Count);
            foreach (OnlineOrder order in data.orders)
            {
                Add(order.ticket).Add(order.total);
                writer.Write(order.arrivesAt);
                Add((byte)order.items.Count);
                foreach (string item in order.items) Add(item);
            }
            Add((byte)data.boxes.Count);
            foreach (string box in data.boxes) Add(box);
            Add(data.lastOrder);
            // Ajouté en 0.5.2, à la fin : un jeu d'avant s'arrête de lire ici.
            Add((byte)data.parcels.Count);
            foreach (OnlineOrder order in data.parcels)
            {
                Add((byte)order.items.Count);
                foreach (string item in order.items) Add(item);
            }
            return Add((byte)(data.holdsParcel ? 1 : 0));
        }

        /// <summary>Relations avec les voisins, pour World.ShowNeighbours.</summary>
        public PacketWriter AddNeighbours(SaveData data)
        {
            Add((byte)data.bonds.Count);
            foreach (SaveData.BondState bond in data.bonds)
            {
                Add(bond.id).Add(bond.friendship).Add((byte)(bond.known | (bond.hasMet ? 4 : 0))).Add(bond.calmDay).Add(bond.invitedDay).Add(bond.saidDay).Add((short)bond.said).Add((byte)bond.memories.Count);
                foreach (int memory in bond.memories) Add((byte)memory);
            }
            return AddQuarter(data.quarter);
        }

        /// <summary>Ce que le téléphone montre du quartier : les amitiés entre voisins restent sur le serveur. Un rang absent vaut 255.</summary>
        PacketWriter AddQuarter(SaveData.QuarterState quarter)
        {
            foreach (int trade in quarter.trades) Add((byte)trade);
            foreach (int spouse in quarter.spouses) Add((byte)(spouse & 255));
            Add((byte)quarter.feuds.Count);
            foreach (SaveData.FeudState feud in quarter.feuds) Add((byte)feud.a).Add((byte)feud.b).Add((byte)feud.reason);
            Add((byte)quarter.news.Count);
            foreach (SaveData.NewsState news in quarter.news) Add(news.day).Add((byte)news.kind).Add((byte)news.a).Add((byte)news.b).Add((byte)news.detail);
            return Add((byte)(quarter.groom & 255)).Add((byte)(quarter.bride & 255)).Add(quarter.weddingDay).Add((byte)quarter.unread)
                .Add((byte)(quarter.askA & 255)).Add((byte)(quarter.askB & 255)).Add((byte)quarter.askReason);
        }

        /// <summary>L'histoire d'amour du joueur. Un rang absent vaut 255.</summary>
        public PacketWriter AddLove(SaveData.LoveState love)
        {
            Add((byte)love.hearts.Length);
            for (int i = 0; i < love.hearts.Length; i++) Add(love.hearts[i]).Add(love.outings[i]).Add(love.askedDay[i]).Add(love.actDay[i]).Add(love.acts[i]);
            return Add((byte)(love.partner & 255)).Add((byte)love.stage).Add(love.since).Add(love.weddingDay).Add((byte)(love.former & 255)).Add(love.coolUntil)
                .Add((byte)(love.sceneWith & 255)).Add((byte)(love.quarrel & 255));
        }

        public PacketWriter Add(PrivateMessage message) => Add((byte)(message.IsMine ? 1 : 0)).Add(message.Text).Add(message.At).Add(message.Amount);

        /// <summary>L'enfant de la maison, tel qu'on le voit : sa place, son âge, d'où il vient et son visage ; 255 s'il n'y en a pas.</summary>
        PacketWriter Add(Child child) =>
            child == null ? Add((byte)255) : Add((byte)(child.Slot | (int)child.Stage << 2 | (int)child.Origin << 4 | (child.IsGirl ? 64 : 0))).Add(child.LookSeed);

        public PacketWriter Add(SimPose pose)
        {
            Add(pose.Name).Add((byte)(pose.IsGuest ? 1 : 0)).Add((byte)(Household.CodeOf(pose.Housemate) & 255)).Add(pose.Child).Add(pose.Id);
            if (pose.Id.Length > 0) Add(pose.Look);
            return Add((byte)pose.State).Add((byte)(pose.Level + 1)).Add((byte)(pose.NextLevel + 1)).Add(pose.Activity).Add(pose.Furniture).Add(pose.Seat).Add((byte)pose.Use).Add(pose.Since).Add(pose.Until).Add((byte)(pose.Other + 1))
                .Add((byte)pose.Queue.Count).Add(Protocol.Encode(pose.Facing)).Add(pose.Walk).AddQueue(pose.Queue);
        }

        PacketWriter AddQueue(List<QueuedOrder> queue)
        {
            foreach (QueuedOrder order in queue) Add(order.Ticket).Add(order.Title).Add(order.Icon);
            return this;
        }

        /// <summary>Les assiettes de la maison, à la suite des habitants.</summary>
        public PacketWriter AddPlates(IReadOnlyList<Plate> plates)
        {
            Add((byte)plates.Count);
            foreach (Plate plate in plates) Add(plate.recipe).Add((byte)(100f * plate.eaten)).Add((byte)((plate.isDirty ? 1 : 0) | (plate.isHeld ? 2 : 0))).Add(plate.table).Add((byte)plate.spot);
            return this;
        }

        /// <summary>Une tontine, ou null.</summary>
        public PacketWriter Add(Circle circle)
        {
            if (circle == null) return Add((byte)0);
            Add((byte)circle.Members.Count).Add(circle.OrganizerId).Add(circle.Amount).Add((byte)(circle.IsRunning ? 1 : 0)).Add((byte)circle.RoundsDone).Add((long)circle.NextRoundAt);
            foreach (CircleMember member in circle.Members) Add(member.Id).Add(member.Name).Add((byte)member.Missed);
            return this;
        }

        /// <summary>Un client du guichet, ou null.</summary>
        public PacketWriter Add(DeskCustomer customer)
        {
            if (customer == null) return Add("");
            Add(customer.Name).Add((byte)(customer.IsDeposit ? 1 : 0)).Add(customer.Amount).Add((byte)(customer.Fake + 1)).Add((byte)customer.Notes.Count);
            foreach (int note in customer.Notes) Add((byte)Array.IndexOf(WaveDesk.Notes, note));
            return this;
        }

        public PacketWriter Add(Facade facade)
        {
            Add((byte)facade.Plot).Add(facade.Id);
            if (facade.Id.Length == 0) return this;
            Add(facade.BusinessId);
            if (facade.IsBusiness) return Add(facade.Name).Add(facade.CompanyId).Add(facade.OnShift).Add(facade.Look).Add(facade.Level).Add(facade.Helpers).Add(facade.Paint);
            Add(facade.BuildingId);
            if (facade.IsBuilding) return Add(facade.PropertyId).Add((byte)facade.Stage).Add(facade.Look).Add(facade.Name);
            Add((byte)facade.Stage).Add(facade.Look).Add((byte)facade.Pool);
            HouseGrid house = facade.House;
            Add(facade.Name).Add((byte)house.Width).Add((byte)house.Height).Add((byte)house.HighestLevel).Add(house.Roof).Add(house.Floors.Count);
            foreach (Cell cell in house.Floors) Add(Protocol.Encode(cell, house.IsRoom(cell) ? 0 : 1));
            Add(house.Walls.Count);
            foreach (WallEdge wall in house.Walls)
            {
                WallLook look = house.LookOf(wall);
                Add(Protocol.Encode(new Cell(wall.X, wall.Y, wall.Level), wall.Vertical ? 1 : 0)).Add((byte)((int)look.Kind | look.Style << 2)).Add(look.PaintA).Add(look.PaintB);
            }
            return this;
        }

        public PacketWriter Add(IReadOnlyList<AreaSales> sales)
        {
            Add((byte)sales.Count);
            foreach (AreaSales sale in sales)
            {
                Add(sale.AreaId).Add((short)sale.Blocks).Add((byte)sale.Free.Count);
                foreach (Lot lot in sale.Free) Add((short)lot.Block).Add((byte)lot.Number);
            }
            return this;
        }

        public byte[] ToArray() => stream.ToArray();
    }

    public sealed class PacketReader
    {
        readonly BinaryReader reader;

        public PacketReader(byte[] data, int length)
        {
            reader = new BinaryReader(new MemoryStream(data, 0, length, false), Encoding.UTF8);
        }

        /// <summary>Plus rien à lire : le message vient d'un jeu, ou d'un serveur, d'avant.</summary>
        public bool IsAtEnd => reader.BaseStream.Position >= reader.BaseStream.Length;

        public byte Byte() => reader.ReadByte();
        public short Short() => reader.ReadInt16();
        public int Int() => reader.ReadInt32();
        public long Long() => reader.ReadInt64();
        public float Float() => reader.ReadSingle();
        public string Text() => reader.ReadString();

        public PlayerLook Look()
        {
            // L'ordre est celui de PacketWriter.
            var look = new PlayerLook
            {
                Sex = Byte(), Skin = Byte(), Eyes = Byte(), Brows = Byte(), Hair = Byte(), HairColor = Byte(), Beard = Byte(),
                Top = Byte(), TopColor = Byte(), Bottom = Byte(), BottomColor = Byte(), Shoes = Byte(), ShoesColor = Byte(), Height = Byte(), Weight = Byte()
            };
            for (int i = 0; i < PlayerLook.ShapeCount; i++) look.Shape[i] = Byte();
            return look;
        }

        public Walk Walk()
        {
            long startedAt = Long();
            float speed = Byte() / 10f;
            var points = new MapPoint[Byte()];
            for (int i = 0; i < points.Length; i++) points[i] = new MapPoint(Float(), Float());
            return new Walk(points, startedAt, speed);
        }

        public RemotePlayer Player() => new RemotePlayer
        {
            Id = Text(), Name = Text(), Look = Look(), PersonaId = Text(), JobId = Text(), Walk = Walk(), Seat = Byte(), Dish = Byte(), Wanted = Byte(), Doing = Byte(), HomeId = Text(),
            CarId = Text(), CarSeat = Byte(), OnDuty = (DutyKind)Byte(), Body = (BodyState)Byte(), Uniform = (Uniform)Byte(), Carry = Byte()
        };

        /// <summary>La course en cours, ou null.</summary>
        public RemoteTrip Trip()
        {
            var phase = (TripPhase)Byte();
            if (phase == TripPhase.None) return null;
            var service = (Service)Byte();
            int flags = Byte();
            var trip = new RemoteTrip
            {
                Phase = phase, Service = service, IsDriver = (flags & 1) != 0, WithWave = (flags & 2) != 0, CanSkip = (flags & 4) != 0, PartnerName = Text(), Rating = Float(),
                CarId = Text(), ModelId = Text(), CarCommuneId = Text(), Color = Byte(), From = Text(), To = Text(), Price = Int(),
                TargetCommuneId = Text(), Target = new MapPoint(Float(), Float()), Until = Long()
            };
            if (trip.IsLine)
            {
                trip.Aboard = Byte();
                trip.Places = Byte();
                trip.Waiting = Byte();
            }
            if (!trip.IsDelivery) return trip;
            trip.Kitchen = Text();
            trip.Meal = Text();
            trip.Food = Int();
            trip.Place = new MapPoint(Float(), Float());
            return trip;
        }

        /// <summary>Une course proposée, ou null quand elle est retirée.</summary>
        public RemoteOffer Offer()
        {
            int id = Int();
            return id == 0 ? null : new RemoteOffer
            {
                Id = id, Service = (Service)Byte(), ClientName = Text(), From = Text(), To = Text(), Price = Int(), WithWave = Byte() == 1, Until = Long(), Kitchen = Text()
            };
        }

        public CarState Car() => new CarState { X = Float(), Y = Float(), Heading = Float(), Speed = Float(), Wheel = Float(), Slide = Float() };

        int[] Diplomas()
        {
            var diplomas = new int[StudyField.All.Count];
            for (int i = 0; i < diplomas.Length; i++) diplomas[i] = Byte();
            return diplomas;
        }

        SaveData.GarageState Garage()
        {
            int flags = Byte();
            return new SaveData.GarageState
            {
                hasLicence = (flags & 1) != 0, isLent = (flags & 2) != 0, isUsed = (flags & 4) != 0, hasMotor = (flags & 8) != 0, examStep = Byte(), mistakes = Byte(), examSeed = Int(),
                car = Text(), lineCommuneId = Text(), color = Byte(), fuel = Float(), wear = Float(), kilometers = Float(),
                loanLeft = Int(), loanPayment = Int(), loanMonths = Byte(), loanMissed = Byte(), rentedUntil = reader.ReadDouble(), rides = Int(), deliveries = Int(), stars = Int(), rated = Int()
            };
        }

        List<SaveData.CarState> Cars()
        {
            var cars = new List<SaveData.CarState>();
            for (int left = Byte(); left > 0; left--)
            {
                string model = Text(), line = Text();
                int flags = Byte();
                cars.Add(new SaveData.CarState
                {
                    car = model, lineCommuneId = line, isUsed = (flags & 1) != 0, isLent = (flags & 2) != 0, color = Byte(), fuel = Float(), wear = Float(), kilometers = Float(),
                    loanLeft = Int(), loanPayment = Int(), loanMonths = Byte(), loanMissed = Byte(), rentedUntil = reader.ReadDouble()
                });
            }
            return cars;
        }

        List<HomeBill> Bills()
        {
            var bills = new List<HomeBill>();
            for (int left = Byte(); left > 0; left--)
            {
                int mark = Byte();
                bills.Add(new HomeBill { kind = (BillKind)(mark / 4), state = (BillState)(mark % 4), amount = Int(), month = Int(), interest = Int() });
            }
            return bills;
        }

        public SaveData Life()
        {
            double minutes = reader.ReadDouble();
            int access = Byte();
            var data = new SaveData
            {
                totalMinutes = minutes, homeOpen = (access & 1) != 0, lendsBedAndShower = (access & 2) != 0, money = Int(), dirtyMoney = Int(), provisions = Int(), gas = Float(), studyField = Byte() - 1, lessonsDone = Byte(), lessonState = Byte(), lessonMistakes = Byte(), lessonSeed = Int(), diplomas = Diplomas(),
                rent = Int(), deposit = Int(), debt = Int(), unpaidMonths = Byte(),
                isOwner = Byte() == 1, homePrice = Int(), homeLot = Text(), homePlot = Short(), stayUntil = reader.ReadDouble(),
                siteCommuneId = Text(), siteHousing = Byte(), siteStage = Byte(), siteLot = Text(), worksUntil = reader.ReadDouble(),
                extension = Byte(), extensionUntil = reader.ReadDouble(),
                main = new SaveData.Place { communeId = Text(), housing = Byte(), bill = Int(), parts = Byte() }, bills = Bills(), jobId = Text(), jobLevel = Int(), daysWorked = Int(),
                wanted = Byte(), arrests = Byte(), recordUntilDay = Int(), clues = Float(), stolen = Int(), complaintDay = Int(), jailUntil = reader.ReadDouble(),
                tontine = new Tontine { IsActive = Byte() == 1, RoundsDone = Byte() },
                persona = Text(), pendingEventId = Text(), blackoutDay = reader.ReadInt32(), garage = Garage()
            };
            data.lessonAttended = data.lessonMistakes >= 128;
            data.lessonMistakes &= 127;
            for (int i = 0; i < data.needs.Length; i++) data.needs[i] = Byte();
            for (int i = 0; i < data.skills.Length; i++) data.skills[i] = reader.ReadInt16();
            data.hasRod = Byte() == 1;
            data.cropId = Text();
            data.cropDays = Byte();
            data.cropCare = reader.ReadInt16();
            data.wateredDay = Int();
            for (int count = Byte(); count > 0; count--)
            {
                int place = Int();
                Cell cell = Protocol.DecodeCell(place);
                data.furniture.Add(new SaveData.Item { x = cell.X, y = cell.Y, level = cell.Level, rotation = Protocol.DecodeExtra(place), broken = true });
            }
            for (int count = Byte(); count > 0; count--) data.wishes.Add(new SaveData.WishState { id = Text(), done = Int() });
            data.hasBusinesses = Byte() == 1;
            for (int count = Byte(); count > 0; count--)
                data.businesses.Add(new Business
                {
                    kindId = Text(), communeId = Text(), level = Byte(), option = Byte(), till = Int(), stock = Byte(), visitDay = Int(), optionDay = Int(),
                    trouble = Byte(), troubleDay = Int(), hasManager = Byte() == 1, lastProfit = Int(), totalProfit = Int()
                });
            data.hungryMinutes = Float();
            data.hospitalDebt = Int();
            data.hospitalPaid = Int();
            data.isWakingUp = Byte() == 1;
            ReadFeelings(data);
            ReadDreams(data);
            ReadHousehold(data.household);
            ReadFamily(data.family);
            // Ajouté avec la 0.7.3, à la fin : un jeu plus ancien ne le lit pas.
            if (!IsAtEnd) data.merits = Byte();
            if (!IsAtEnd) data.garage.others = Cars();
            return data;
        }

        void ReadFamily(SaveData.FamilyState family)
        {
            for (int count = Byte(); count > 0; count--)
            {
                var child = new SaveData.ChildState { slot = Byte(), stage = Byte(), origin = Byte() };
                int flags = Byte();
                child.isGirl = (flags & 1) != 0;
                child.isNamed = (flags & 2) != 0;
                child.isPrivate = (flags & 4) != 0;
                child.look = Byte();
                child.name = Text();
                child.traits = Text();
                child.minutes = Float();
                child.closeness = Byte();
                child.grade = Float();
                child.homework = Byte();
                child.schoolDay = Int();
                child.praiseDay = Int();
                child.scoldDay = Int();
                child.due = Int();
                for (int i = 0; i < child.needs.Length; i++) child.needs[i] = Byte();
                family.children.Add(child);
            }
            int state = Byte();
            family.isExpecting = (state & 1) != 0;
            family.hasNanny = (state & 2) != 0;
            if (family.isExpecting)
            {
                family.expectedOrigin = Byte();
                family.expectedStage = Byte();
                family.expectedMinutes = Float();
            }
            family.told = Rank();
            family.cousin = Rank();
            family.askedDay = Int();
        }

        Child Child()
        {
            int seen = Byte();
            return seen == 255 ? null : new Child
            {
                Slot = seen & 3, Stage = (ChildStage)(seen >> 2 & 3), Origin = (ChildOrigin)(seen >> 4 & 3), IsGirl = (seen & 64) != 0, LookSeed = Byte()
            };
        }

        void ReadHousehold(SaveData.HouseholdState household)
        {
            for (int count = Byte(); count > 0; count--)
            {
                var mate = new SaveData.HousemateState { who = Byte(), since = Int(), leaves = Int(), ownChoice = Byte() == 1, spirit = Byte(), missed = Byte(), choreDay = Int() };
                for (int i = 0; i < mate.needs.Length; i++) mate.needs[i] = Byte();
                household.mates.Add(mate);
            }
            household.dishes = Byte();
            household.asker = Rank();
            household.refused = Rank();
            household.refusedDay = Int();
            household.flatmateId = Text();
            household.flatmateName = Text();
        }

        void ReadDreams(SaveData data)
        {
            int dream = Byte();
            data.dream = dream > 0 ? Dream.All[dream - 1].Id : "";
            for (int i = 0; i < Dream.StepCount; i++) data.dreamSteps[i] = Int();
            for (int count = Byte(); count > 0; count--) data.dreamsLived.Add(Dream.All[Byte()].Id);
            data.joy = Int();
            data.treatDay = Int();
            for (int count = Byte(); count > 0; count--) data.perks.Add(Perk.All[Byte()].Id);
        }

        void ReadFeelings(SaveData data)
        {
            int state = Byte();
            data.isPassive = (state & 2) != 0;
            if ((state & 1) != 0)
            {
                var traits = new List<Trait>();
                for (int i = 0; i < Trait.PerPerson; i++) traits.Add(Trait.All[Byte()]);
                data.traits = Traits.Join(traits);
            }
            for (int count = Byte(); count > 0; count--) data.feelings.Add(new SaveData.FeelingState { id = Emotion.All[Byte()].Id, minutes = reader.ReadInt16() });
        }

        public SaveData Home()
        {
            var data = new SaveData { communeId = Text(), housing = Byte(), homeParts = Byte() };
            for (int count = Int(); count > 0; count--)
            {
                string id = Text();
                int place = Int(), state = Byte();
                Cell cell = Protocol.DecodeCell(place);
                data.furniture.Add(new SaveData.Item
                {
                    id = id, x = cell.X, y = cell.Y, level = cell.Level, rotation = Protocol.DecodeExtra(place) % 4, shade = Protocol.DecodeExtra(place) / 4, included = (state & 1) != 0, broken = (state & 2) != 0, on = (state & 4) != 0
                });
            }
            for (int count = Int(); count > 0; count--)
            {
                int place = Int();
                Cell cell = Protocol.DecodeCell(place);
                int opening = Byte();
                data.walls.Add(new SaveData.Wall
                {
                    x = cell.X, y = cell.Y, level = cell.Level, vertical = Protocol.DecodeExtra(place) == 1, kind = opening & 3, style = opening >> 2, paintA = Byte(), paintB = Byte()
                });
            }
            for (int count = Int(); count > 0; count--)
            {
                int place = Int();
                Cell cell = Protocol.DecodeCell(place);
                data.floors.Add(new SaveData.Floor { x = cell.X, y = cell.Y, level = cell.Level, style = Protocol.DecodeExtra(place) });
            }
            data.roof = Byte();
            data.stairs = Byte();
            data.lift = Byte();
            data.lowestLevel = -Byte();
            data.highestLevel = Byte();
            data.undoCount = Byte();
            data.redoCount = Byte();
            for (int left = IsAtEnd ? 0 : Byte(); left > 0; left--) data.garage.others.Add(new SaveData.CarState { car = Text(), color = Byte(), lineCommuneId = Text() });
            return data;
        }

        public SaveData Phone()
        {
            var data = new SaveData { handsetId = Text() };
            for (int count = Byte(); count > 0; count--)
                data.sims.Add(new SimCard
                {
                    operatorId = Text(), number = Text(), credit = Int(), messages = Int(), minutes = Int(), megabytes = Int(), validUntil = reader.ReadDouble()
                });
            data.activeSim = Byte();
            data.freeDay = Int();
            for (int i = 0; i < data.freeUsed.Length; i++) data.freeUsed[i] = Byte();
            int flags = Byte();
            data.wave = new SaveData.WaveState
            {
                isOpen = (flags & 1) != 0, getsSalary = (flags & 2) != 0, hasFront = (flags & 4) != 0, hasDesk = (flags & 8) != 0,
                deskServed = Int(), deskTrust = Byte(), deskEarned = Int(),
                balance = Long(), best = Int(), frontDay = Int(), frontAmount = Int(), middlemanDay = Int(), askedAmount = Int(), openedAt = reader.ReadDouble(), blockedUntil = reader.ReadDouble()
            };
            for (int count = Byte(); count > 0; count--)
                data.wave.history.Add(new WaveEntry
                {
                    id = Int(), kind = Byte(), label = Text(), amount = Int(), fee = Int(), friendId = Text(), isCanceled = Byte() == 1, at = reader.ReadDouble()
                });
            return data;
        }

        public SaveData Bag()
        {
            var data = new SaveData();
            foreach (List<BagItem> list in new[] { data.bag, data.trunk, data.shelf })
                for (int count = Byte(); count > 0; count--) list.Add(new BagItem { id = Text(), uses = Byte(), ticket = Int() });
            for (int count = Byte(); count > 0; count--)
            {
                var receipt = new Receipt { ticket = Int(), total = Int(), shopId = Text(), withWave = Byte() == 1, at = reader.ReadDouble() };
                for (int lines = Byte(); lines > 0; lines--) receipt.lines.Add(new ReceiptLine { id = Text(), count = Byte(), price = Int(), returned = Byte() });
                data.receipts.Add(receipt);
            }
            for (int count = Byte(); count > 0; count--) data.closet.Add(Text());
            return data;
        }

        public SaveData Arts()
        {
            var arts = new ArtsState();
            for (int count = Byte(); count > 0; count--)
            {
                var work = new Work
                {
                    id = Int(), art = (Art)Byte(), title = Text(), about = Text(), style = Byte(), size = Byte(), stage = (WorkStage)Byte(), done = Float(), quality = Float()
                };
                byte flags = Byte();
                work.isReread = (flags & 1) != 0;
                work.isByPost = (flags & 2) != 0;
                work.isKnown = (flags & 4) != 0;
                work.isShot = (flags & 8) != 0;
                work.isBought = (flags & 16) != 0;
                work.outlet = Text();
                work.word = Text();
                for (int left = Byte(); left > 0; left--) work.refusedBy.Add(Text());
                work.due = Long();
                work.outAt = Long();
                work.reception = (Reception)Byte();
                work.sold = Int();
                work.price = Int();
                work.earned = Int();
                work.day = Byte();
                work.plays = Byte();
                work.groove = Int();
                work.beat = Text();
                work.maker = Text();
                for (int left = Byte(); left > 0; left--) work.partners.Add(new Partner { name = Text() });
                arts.works.Add(work);
            }
            arts.opensAt = Long();
            arts.fame = Float();
            arts.image = Float();
            arts.best = Float();
            for (int count = Byte(); count > 0; count--) arts.notes.Add(new FameNote { at = Long(), text = Text(), change = Float() });
            arts.trade = Text();
            for (int count = Byte(); count > 0; count--) arts.rests.Add(new ShowRest { id = Text(), until = Long() });
            return new SaveData { arts = arts };
        }

        public SaveData Orders()
        {
            var data = new SaveData();
            for (int count = Byte(); count > 0; count--)
            {
                var order = new OnlineOrder { ticket = Int(), total = Int(), arrivesAt = reader.ReadDouble() };
                for (int items = Byte(); items > 0; items--) order.items.Add(Text());
                data.orders.Add(order);
            }
            for (int count = Byte(); count > 0; count--) data.boxes.Add(Text());
            data.lastOrder = Int();
            if (IsAtEnd) return data;
            for (int count = Byte(); count > 0; count--)
            {
                var order = new OnlineOrder();
                for (int items = Byte(); items > 0; items--) order.items.Add(Text());
                data.parcels.Add(order);
            }
            data.holdsParcel = Byte() == 1;
            return data;
        }

        public SaveData Neighbours()
        {
            var data = new SaveData();
            for (int count = Byte(); count > 0; count--)
            {
                string id = Text();
                float friendship = Float();
                int state = Byte();
                var bond = new SaveData.BondState { id = id, friendship = friendship, known = state & 3, hasMet = (state & 4) != 0, calmDay = Int(), invitedDay = Int(), saidDay = Int(), said = reader.ReadInt16() };
                for (int memories = Byte(); memories > 0; memories--) bond.memories.Add(Byte());
                data.bonds.Add(bond);
            }
            ReadQuarter(data.quarter);
            return data;
        }

        void ReadQuarter(SaveData.QuarterState quarter)
        {
            quarter.trades = new int[Neighbour.All.Count];
            quarter.spouses = new int[Neighbour.All.Count];
            for (int i = 0; i < quarter.trades.Length; i++) quarter.trades[i] = Byte();
            for (int i = 0; i < quarter.spouses.Length; i++) quarter.spouses[i] = Rank();
            for (int count = Byte(); count > 0; count--) quarter.feuds.Add(new SaveData.FeudState { a = Byte(), b = Byte(), reason = Byte() });
            for (int count = Byte(); count > 0; count--) quarter.news.Add(new SaveData.NewsState { day = Int(), kind = Byte(), a = Byte(), b = Byte(), detail = Byte() });
            quarter.groom = Rank();
            quarter.bride = Rank();
            quarter.weddingDay = Int();
            quarter.unread = Byte();
            quarter.askA = Rank();
            quarter.askB = Rank();
            quarter.askReason = Byte();
        }

        /// <summary>Un rang, ou -1.</summary>
        int Rank()
        {
            int rank = Byte();
            return rank == 255 ? -1 : rank;
        }

        public SaveData Love()
        {
            int count = Byte();
            var love = new SaveData.LoveState { hearts = new float[count], outings = new int[count], askedDay = new int[count], actDay = new int[count], acts = new int[count] };
            for (int i = 0; i < count; i++)
            {
                love.hearts[i] = Float();
                love.outings[i] = Int();
                love.askedDay[i] = Int();
                love.actDay[i] = Int();
                love.acts[i] = Int();
            }
            love.partner = Rank();
            love.stage = Byte();
            love.since = Int();
            love.weddingDay = Int();
            love.former = Rank();
            love.coolUntil = Int();
            love.sceneWith = Rank();
            love.quarrel = Rank();
            return new SaveData { love = love };
        }

        public PrivateMessage Message() => new PrivateMessage { IsMine = Byte() == 1, Text = Text(), At = Long(), Amount = Int() };

        public SimPose Pose()
        {
            var pose = new SimPose { Name = Text(), IsGuest = Byte() == 1, Housemate = Household.At(Rank()), Child = Child(), Id = Text() };
            if (pose.Child != null) pose.Child.Name = pose.Name;
            if (pose.Id.Length > 0) pose.Look = Look();
            pose.State = (SimState)Byte();
            pose.Level = Byte() - 1;
            pose.NextLevel = Byte() - 1;
            pose.Activity = Text();
            pose.Furniture = Int();
            pose.Seat = Int();
            pose.Use = Byte();
            pose.Since = Long();
            pose.Until = Long();
            pose.Other = Byte() - 1;
            int queued = Byte();
            pose.Facing = Protocol.DecodeCell(Int());
            pose.Walk = Walk();
            for (; queued > 0; queued--) pose.Queue.Add(new QueuedOrder { Ticket = Int(), Title = Text(), Icon = Text() });
            return pose;
        }

        public DeskCustomer Customer()
        {
            string name = Text();
            if (name.Length == 0) return null;
            var customer = new DeskCustomer { Name = name, IsDeposit = Byte() == 1, Amount = Int(), Fake = Byte() - 1 };
            for (int count = Byte(); count > 0; count--) customer.Notes.Add(WaveDesk.Notes[Byte()]);
            return customer;
        }

        public Circle Circle()
        {
            int count = Byte();
            if (count == 0) return null;
            var circle = new Circle { OrganizerId = Text(), Amount = Int(), IsRunning = Byte() == 1, RoundsDone = Byte(), NextRoundAt = Long() };
            for (; count > 0; count--) circle.Members.Add(new CircleMember { Id = Text(), Name = Text(), Missed = Byte() });
            return circle;
        }

        public Facade Facade()
        {
            var facade = new Facade { Plot = Byte(), Id = Text() };
            if (facade.Id.Length == 0) return facade;
            facade.BusinessId = Text();
            if (!facade.IsBusiness)
            {
                facade.BuildingId = Text();
                if (facade.IsBuilding)
                {
                    facade.PropertyId = Text();
                    facade.Stage = (BuildStage)Byte();
                    facade.Look = Byte();
                    facade.Name = Text();
                    return facade;
                }
                facade.Stage = (BuildStage)Byte();
                facade.Look = Byte();
                facade.Pool = (HomeParts)Byte();
            }
            facade.Name = Text();
            if (facade.IsBusiness)
            {
                facade.CompanyId = Text();
                facade.OnShift = Byte();
                facade.Look = Byte();
                facade.Level = Byte();
                facade.Helpers = Byte();
                facade.Paint = Byte();
                return facade;
            }
            var house = new HouseGrid(Byte(), Byte()) { HighestLevel = Byte(), Roof = Byte() };
            for (int count = Int(); count > 0; count--)
            {
                int floor = Int();
                house.SetFloor(Protocol.DecodeCell(floor), Protocol.DecodeExtra(floor) == 1 ? Finish.Deck : (byte)0);
            }
            for (int count = Int(); count > 0; count--)
            {
                int place = Int(), opening = Byte();
                Cell cell = Protocol.DecodeCell(place);
                house.SetWall(new WallEdge(cell.X, cell.Y, Protocol.DecodeExtra(place) == 1, cell.Level), new WallLook((WallKind)(opening & 3), (byte)(opening >> 2), Byte(), Byte()));
            }
            facade.House = house;
            return facade;
        }

        public List<AreaSales> Sales(City city)
        {
            var sales = new List<AreaSales>();
            for (int count = Byte(); count > 0; count--)
            {
                var sale = new AreaSales { AreaId = Text(), Blocks = Short() };
                var area = (Area)city.FindPlace(sale.AreaId);
                for (int free = Byte(); free > 0; free--) sale.Free.Add(new Lot(area, Short(), Byte()));
                sales.Add(sale);
            }
            return sales;
        }

        public List<SimPose> Poses()
        {
            var poses = new List<SimPose>();
            for (int count = Byte(); count > 0; count--) poses.Add(Pose());
            return poses;
        }

        public List<Plate> Plates()
        {
            var plates = new List<Plate>();
            for (int count = Byte(); count > 0; count--)
            {
                var plate = new Plate { recipe = Text(), eaten = Byte() / 100f };
                int state = Byte();
                plate.isDirty = (state & 1) != 0;
                plate.isHeld = (state & 2) != 0;
                plate.table = Int();
                plate.spot = Byte();
                plates.Add(plate);
            }
            return plates;
        }
    }
}
