using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public sealed class EventChoice
    {
        public string Label;
        public string Result;
        public int Cost;
        public float Hunger, Energy, Hygiene, Fun, Social;
        public int Provisions;

        /// <summary>Effet particulier, en plus des besoins et de l'argent.</summary>
        public Action<World> Effect;
    }

    public sealed class LifeEvent
    {
        public string Id;
        public string Title;
        public string Text;
        public int Weight = 10;

        /// <summary>Condition d'apparition ; null = toujours possible.</summary>
        public Func<World, bool> Condition;
        public Action<World> OnStart;
        public EventChoice[] Choices;
    }

    /// <summary>
    /// Ce qui arrive dans une vie abidjanaise. Chaque événement garde au moins un choix gratuit,
    /// pour ne jamais bloquer un joueur sans argent.
    /// </summary>
    public static class LifeEvents
    {
        /// <summary>Le mariage et la dispute de deux voisins : le quartier les ouvre (voir Quarter), et y met leurs prénoms.</summary>
        public const string Wedding = "noces", Dispute = "brouille";

        /// <summary>Un parent ou un voisin demande à venir habiter ici (voir Household).</summary>
        public const string MovingIn = "installation";

        /// <summary>Un rendez-vous, une dispute à deux ou le mariage du joueur : Love les ouvre, seulement pour un adulte.</summary>
        internal const string LovePrefix = "coeur_";
        internal const string LoveQuarrel = LovePrefix + "orage", LoveWedding = LovePrefix + "mairie";
        internal static bool IsLove(LifeEvent lifeEvent) => lifeEvent.Id.StartsWith(LovePrefix, StringComparison.Ordinal);

        /// <summary>Une scène de rendez-vous : trois façons de répondre, et l'autre réagit selon son caractère.</summary>
        static LifeEvent Scene(string id, string title, string text, string first, LoveTone firstTone, string second, LoveTone secondTone, string third, LoveTone thirdTone) => new LifeEvent
        {
            Id = LovePrefix + id, Title = title, Text = text, Condition = world => false,
            Choices = new[] { Answer(first, firstTone), Answer(second, secondTone), Answer(third, thirdTone) }
        };

        static EventChoice Answer(string label, LoveTone tone) => new EventChoice { Label = label, Result = "", Effect = world => world.Love.Reply(tone) };

        public static readonly IReadOnlyList<LifeEvent> All = new[]
        {
            new LifeEvent
            {
                // Jamais tiré au hasard : il s'ouvre quand PowerGrid coupe la commune.
                Id = "delestage", Title = "Coupure de courant", Condition = world => false,
                Text = "Le ventilo s'arrête, la télé s'éteint, tout le quartier crie en même temps. Délestage !",
                Choices = new[]
                {
                    new EventChoice { Label = "S'asseoir dehors avec les voisins", Social = 25, Fun = 5,
                        Result = "On a parlé de tout, surtout du compteur." },
                    new EventChoice { Label = "Chercher un maquis avec groupe électrogène", Cost = 2500, Fun = 25, Social = 15, Hunger = 30,
                        Result = "Là-bas, la musique n'a jamais coupé." },
                }
            },
            new LifeEvent
            {
                Id = "pluie", Title = "Grosse pluie", Weight = 26,
                Text = "Il pleut depuis cette nuit et les caniveaux débordent. L'eau arrive devant la porte.",
                Condition = world => world.Clock.IsRainySeason && world.Commune.FloodRisk > 0,
                Choices = new[]
                {
                    new EventChoice { Label = "Surélever les affaires et nettoyer", Energy = -25, Hygiene = -25,
                        Result = "Tout est sauvé, mais quelle fatigue." },
                    new EventChoice { Label = "Payer des jeunes du quartier pour aider", Cost = 5000, Energy = -8, Social = 10,
                        Result = "À plusieurs, une heure a suffi." },
                }
            },
            new LifeEvent
            {
                Id = "eau", Title = "Robinet à sec", Weight = 10,
                Text = "Plus une goutte depuis ce matin, et personne ne sait quand ça revient.",
                Choices = new[]
                {
                    new EventChoice { Label = "Acheter des bidons", Cost = 1000, Result = "De quoi tenir jusqu'à demain." },
                    new EventChoice { Label = "Se débrouiller sans", Hygiene = -35, Result = "Vivement que ça coule." },
                }
            },
            new LifeEvent
            {
                Id = "ecolage", Title = "La rentrée au village", Weight = 22,
                Text = "Ta tante appelle : la rentrée approche et il manque l'écolage du petit cousin.",
                Condition = world => world.Clock.Month == 9 || world.Clock.Month == 10,
                Choices = new[]
                {
                    new EventChoice { Label = "Envoyer 25 000 F", Cost = 25000, Social = 40, Fun = 10,
                        Result = "Toute la famille te bénit au téléphone." },
                    new EventChoice { Label = "Envoyer 10 000 F", Cost = 10000, Social = 20, Result = "C'est déjà un bon geste." },
                    new EventChoice { Label = "Dire que ce mois est serré", Social = -15, Result = "Elle comprend. Enfin, elle dit qu'elle comprend." },
                }
            },
            new LifeEvent
            {
                Id = "funerailles", Title = "Funérailles dans la famille", Weight = 8,
                Text = "Un oncle est décédé. La famille se réunit samedi et un pagne a été choisi.",
                Choices = new[]
                {
                    new EventChoice { Label = "Y aller avec le pagne et la cotisation", Cost = 20000, Energy = -20, Social = 45,
                        Result = "Être là, ensemble, c'est ce qui comptait." },
                    new EventChoice { Label = "Envoyer une participation", Cost = 5000, Social = 10, Result = "Ton nom est dans le cahier." },
                    new EventChoice { Label = "Présenter ses condoléances au téléphone", Social = -5, Result = "On t'a remercié d'avoir appelé." },
                }
            },
            new LifeEvent
            {
                Id = "mariage", Title = "Invitation à un mariage", Weight = 9,
                Text = "Ton ami d'enfance se marie dimanche. Ambiance garantie.",
                Choices = new[]
                {
                    new EventChoice { Label = "Y aller avec une enveloppe", Cost = 10000, Hunger = 60, Fun = 45, Social = 45, Energy = -20,
                        Result = "Tu as dansé jusqu'à la fermeture de la salle." },
                    new EventChoice { Label = "Féliciter les mariés par message", Social = 5, Result = "Tu verras les photos dans le groupe." },
                }
            },
            new LifeEvent
            {
                Id = "tontine", Title = "La tontine du quartier", Weight = 25,
                Text = "La voisine cherche un cinquième membre : 25 000 F à chaque fin de mois, et 125 000 F quand vient ton tour.",
                Condition = world => !world.Tontine.IsActive && world.Clock.Day > 4,
                Choices = new[]
                {
                    new EventChoice { Label = "Rejoindre la tontine", Social = 15, Effect = world => world.JoinTontine(),
                        Result = "Ton nom est inscrit. Première cotisation à la fin du mois." },
                    new EventChoice { Label = "Pas maintenant", Result = "Une prochaine fois, peut-être." },
                }
            },
            new LifeEvent
            {
                Id = "match", Title = "Les Éléphants jouent ce soir", Weight = 10,
                Text = "Match de la sélection. Les klaxons ont déjà commencé.",
                Choices = new[]
                {
                    new EventChoice { Label = "Regarder au maquis", Cost = 3000, Fun = 45, Social = 35, Hunger = 30, Energy = -10,
                        Result = "Au but, tu as serré un inconnu dans tes bras." },
                    new EventChoice { Label = "Suivre à la radio du voisin", Fun = 20, Social = 10, Result = "Tu as tout vécu sans rien voir." },
                }
            },
            new LifeEvent
            {
                Id = "arnaque", Title = "Un message trop beau", Weight = 8,
                Text = "« Félicitations ! Vous avez gagné 2 000 000 F. Envoyez 20 000 F de frais de dossier. »",
                Choices = new[]
                {
                    new EventChoice { Label = "Bloquer le numéro", Result = "Bien vu : personne ne paie pour recevoir un gain." },
                    new EventChoice { Label = "Envoyer les 20 000 F", Cost = 20000, Fun = -25, Effect = world => world.Law.Robbed(20000),
                        Result = "C'était une arnaque. Tu peux porter plainte au commissariat." },
                }
            },
            new LifeEvent
            {
                Id = "sac", Title = "Au voleur !", Weight = 6, Condition = world => world.Money >= 15000,
                Text = "Dans la bousculade du gbaka, une main est passée dans ta poche. 15 000 F ont disparu.",
                OnStart = world =>
                {
                    if (world.TrySpend(15000)) world.Law.Robbed(15000);
                },
                Choices = new[]
                {
                    new EventChoice { Label = "Garder son calme", Fun = -10, Result = "Tu peux porter plainte au commissariat, c'est gratuit." },
                    new EventChoice { Label = "Tout raconter à la voisine", Fun = -5, Social = 10, Result = "Elle te conseille d'aller au commissariat." },
                }
            },
            new LifeEvent
            {
                Id = "riz", Title = "Promotion sur le riz", Weight = 10,
                Text = "La boutique du coin liquide ses sacs de 25 kg.",
                Choices = new[]
                {
                    new EventChoice { Label = "Prendre un sac", Cost = 12500, Provisions = 24, Energy = -5, Result = "Porté sur l'épaule jusqu'à la maison." },
                    new EventChoice { Label = "Laisser passer", Result = "Ce sera pour une autre fois." },
                }
            },
            new LifeEvent
            {
                Id = "plat", Title = "Le voisin partage", Weight = 9,
                Text = "On frappe : la voisine a préparé trop de foutou sauce graine.",
                Choices = new[]
                {
                    new EventChoice { Label = "Manger ensemble", Hunger = 60, Social = 25, Fun = 10, Result = "Tu lui as rendu l'assiette bien propre." },
                    new EventChoice { Label = "Garder pour plus tard", Provisions = 2, Social = 5, Result = "Deux repas d'avance." },
                }
            },
            new LifeEvent
            {
                Id = "proprietaire", Title = "Le propriétaire passe", Weight = 7,
                Text = "Il réclame un troisième mois de caution, « comme tout le monde fait ».",
                Condition = world => world.Rent > 0,
                Choices = new[]
                {
                    new EventChoice { Label = "Rappeler la loi : deux mois maximum", Social = -5, Result = "Il a marmonné, puis il est parti." },
                    new EventChoice { Label = "Discuter autour d'une boisson", Cost = 1000, Social = 10, Result = "Il a ri, et n'en a plus parlé." },
                }
            },
            new LifeEvent
            {
                Id = "salubrite", Title = "Grand ménage du quartier", Weight = 8,
                Text = "Les jeunes s'organisent pour curer les caniveaux ce matin.",
                Choices = new[]
                {
                    new EventChoice { Label = "Prendre une pelle", Energy = -20, Hygiene = -20, Social = 40, Fun = 5, Result = "Maintenant, tout le monde connaît ton nom." },
                    new EventChoice { Label = "Offrir l'eau en sachet", Cost = 1000, Social = 20, Result = "Très apprécié sous ce soleil." },
                    new EventChoice { Label = "Rester à la maison", Social = -5, Result = "On a remarqué ton absence." },
                }
            },
            new LifeEvent
            {
                Id = "independance", Title = "Fête de l'Indépendance", Weight = 40,
                Text = "7 août : défilé, drapeaux orange, blanc et vert, et grillades dans la cour.",
                Condition = world => world.Clock.Month == 8,
                Choices = new[]
                {
                    new EventChoice { Label = "Participer aux grillades", Cost = 5000, Hunger = 70, Fun = 45, Social = 40, Result = "Bonne fête à toute la Côte d'Ivoire !" },
                    new EventChoice { Label = "Aller voir le défilé", Fun = 25, Social = 15, Energy = -10, Result = "Debout deux heures, mais bien placé." },
                }
            },
            new LifeEvent
            {
                Id = "fin_annee", Title = "Fêtes de fin d'année", Weight = 40,
                Text = "Les guirlandes sont sorties et les enfants du quartier attendent leur petit cadeau.",
                Condition = world => world.Clock.Month == 12,
                Choices = new[]
                {
                    new EventChoice { Label = "Offrir des cadeaux et cuisiner", Cost = 15000, Hunger = 70, Fun = 50, Social = 50, Result = "La cour n'avait jamais été aussi pleine." },
                    new EventChoice { Label = "Fêter simplement avec les voisins", Fun = 25, Social = 30, Result = "Pas besoin de plus." },
                }
            },
            new LifeEvent
            {
                Id = Wedding, Title = "Le mariage de {a} et {b}", Condition = world => false,
                Text = "La cour est décorée, la musique a commencé. {a} et {b} se marient aujourd'hui, et ta place est gardée.",
                Choices = new[]
                {
                    new EventChoice { Label = "Y aller avec une enveloppe", Cost = 10000, Hunger = 60, Fun = 45, Social = 45, Energy = -20,
                        Effect = world => world.Quarter.Celebrate(12f), Result = "Tu as dansé avec tout le quartier. {a} et {b} s'en souviendront." },
                    new EventChoice { Label = "Féliciter les mariés par message", Social = 5, Effect = world => world.Quarter.Celebrate(2f),
                        Result = "{a} et {b} te remercient. Tu verras les photos." },
                    new EventChoice { Label = "Y aller et aider à servir", Hunger = 40, Fun = 25, Social = 35, Energy = -35,
                        Effect = world => world.Quarter.Celebrate(8f), Result = "Tu as porté des plats toute la soirée, et bien ri en cuisine." },
                }
            },
            new LifeEvent
            {
                Id = Dispute, Title = "Dispute entre {a} et {b}", Condition = world => false,
                Text = "{a} vient te raconter sa version : {cause}. {b} en a une autre, et chacun boude de son côté.",
                Choices = new[]
                {
                    new EventChoice { Label = "Les réunir autour d'un repas", Cost = 3000, Hunger = 40, Social = 20, Fun = 5,
                        Effect = world => world.Quarter.MakePeace(6f), Result = "Au dessert, {a} et {b} riaient déjà." },
                    new EventChoice { Label = "Ne pas s'en mêler", Effect = world => world.Quarter.Forget(), Result = "Le temps fera son travail." },
                    new EventChoice { Label = "Aller leur parler", Energy = -5, Social = 10, Effect = world => world.Quarter.TryPeace(4f), Result = "" },
                    new EventChoice { Label = "Donner raison à {a}", Social = 5, Effect = world => world.Quarter.TakeSide(7f),
                        Result = "{a} te remercie. {b} l'a su dans l'heure." },
                }
            },
            new LifeEvent
            {
                Id = MovingIn, Title = "Une valise à la porte", Condition = world => false,
                Text = "{qui} cherche où loger et te demande de l'héberger. Sa part des charges : {part} par mois.",
                Choices = new[]
                {
                    // Le premier choix gratuit s'applique sans réponse : on ne s'installe jamais sans l'accord du joueur.
                    new EventChoice { Label = "Dire que ce n'est pas possible", Effect = world => world.Household.DeclineAsker(), Result = "" },
                    new EventChoice { Label = "Accepter", Social = 10, Effect = world => world.Household.AcceptAsker(), Result = "" },
                }
            },
            Scene("maquis", "Au maquis avec {qui}", "Le poulet arrive avec un seul piment. {qui} le regarde. Toi aussi.",
                "Le lui laisser sans hésiter", LoveTone.Caring, "Proposer un duel de fourchettes", LoveTone.Funny, "Dire que tu passes une belle soirée", LoveTone.Sincere),
            Scene("danse", "Une chanson pour {qui}", "Le DJ lance un vieux zouglou. {qui} tape du pied sous la table.",
                "L'inviter à danser", LoveTone.Bold, "Imiter ton oncle aux mariages", LoveTone.Funny, "Lui garder la meilleure chaise", LoveTone.Caring),
            Scene("plage", "La plage avec {qui}", "Vous marchez pieds nus, les chaussures à la main. {qui} ne dit rien depuis un moment.",
                "Demander : « Tu penses à quoi ? »", LoveTone.Sincere, "Courir jusqu'aux pirogues", LoveTone.Bold, "Offrir ton chapeau contre le soleil", LoveTone.Caring),
            Scene("vague", "Une vague de trop", "Une vague vient de tremper ta tenue du dimanche. {qui} se retient de rire.",
                "Saluer la mer, très digne", LoveTone.Funny, "L'inviter à te rejoindre dans l'eau", LoveTone.Bold, "Avouer que tu voulais faire bonne impression", LoveTone.Sincere),
            Scene("marche", "Au marché avec {qui}", "{qui} négocie un pagne depuis dix minutes. La vendeuse ne lâche pas 500 F.",
                "Entrer dans la négociation", LoveTone.Bold, "Porter tous les sacs", LoveTone.Caring, "Prendre l'accent d'un grand commerçant", LoveTone.Funny),
            Scene("mangue", "La dernière mangue", "Il reste une seule belle mangue sur l'étal. {qui} l'a vue en même temps que toi.",
                "La partager sur un banc", LoveTone.Sincere, "La choisir bien mûre pour {qui}", LoveTone.Caring, "Demander l'avis de la mangue", LoveTone.Funny),
            Scene("cinema", "Au cinéma avec {qui}", "Le film fait peur. {qui} affirme que non, mais tient ton bras depuis le générique.",
                "Dire que toi aussi, tu as eu peur", LoveTone.Sincere, "Crier avant tout le monde", LoveTone.Funny, "Lui passer le reste du pop-corn", LoveTone.Caring),
            Scene("film", "Après la séance", "Dehors, {qui} refait toute la fin du film avec les mains.",
                "Rejouer la scène en pleine rue", LoveTone.Bold, "Écouter jusqu'au bout", LoveTone.Sincere, "Avouer que tu as dormi au milieu", LoveTone.Funny),
            new LifeEvent
            {
                Id = LoveQuarrel, Title = "{qui} boude", Condition = world => false,
                Text = "Il y a de l'orage : {cause}. {qui} range des affaires déjà rangées.",
                Choices = new[]
                {
                    new EventChoice { Label = "Laisser passer l'orage", Effect = world => world.Love.MakeUp(0), Result = "" },
                    new EventChoice { Label = "T'excuser, tout simplement", Effect = world => world.Love.MakeUp(0.65), Result = "" },
                    new EventChoice { Label = "Revenir avec son plat préféré", Cost = 3000, Hunger = 25, Effect = world => world.Love.MakeUp(0.85), Result = "" },
                }
            },
            new LifeEvent
            {
                Id = LoveWedding, Title = "Le grand jour avec {qui}", Condition = world => false,
                Text = "{invites} t'attendent devant la mairie. {qui} vérifie sa tenue pour la dixième fois.",
                Choices = new[]
                {
                    // Le premier choix gratuit s'applique sans réponse : on ne se marie jamais sans l'avoir dit.
                    new EventChoice { Label = "Reporter à samedi prochain", Effect = world => world.Love.Postpone(), Result = "{qui} comprend. Le gâteau, un peu moins." },
                    new EventChoice { Label = "Dire oui, puis un verre entre amis", Fun = 40, Social = 40, Effect = world => world.Love.Marry(),
                        Result = "Vous avez dit oui. {qui} a pleuré, puis a accusé la poussière." },
                    new EventChoice { Label = "Dire oui, et fêter dans la cour", Cost = Love.PartyCost, Hunger = 60, Fun = 70, Social = 70, Energy = -20, Effect = world => world.Love.Marry(),
                        Result = "Vous avez dit oui. On a dansé si tard que le coq a raté son heure." },
                }
            },
            // Les enfants : Family les ouvre. Le premier choix gratuit ne décide jamais rien à la place du joueur.
            new LifeEvent
            {
                Id = "enfant_cousin", Title = "Un coup de fil de ta tante", Condition = world => false,
                Text = "{enfant}, {lien}, change d'école et cherche une maison pour quelque temps. Chez toi, ce serait parfait.",
                Choices = new[]
                {
                    new EventChoice { Label = "Dire que ce n'est pas possible", Effect = world => world.Family.DeclineCousin(), Result = "Ta tante comprend. {enfant} ira chez un autre parent." },
                    new EventChoice { Label = "Accueillir {enfant}", Social = 15, Effect = world => world.Family.AcceptCousin(), Result = "" },
                }
            },
            new LifeEvent
            {
                Id = "enfant_arrivee", Title = "Bienvenue {enfant} !", Condition = world => false,
                Text = "{accueil} Tu peux encore choisir son prénom dans « Ma maisonnée ».",
                Choices = new[]
                {
                    new EventChoice { Label = "Lui faire visiter la maison", Social = 25, Fun = 15, Effect = world => world.Family.React(CareKind.Tender, 5f), Result = "{enfant} a tout regardé, surtout le ventilo." },
                    new EventChoice { Label = "Fêter ça avec le quartier", Cost = 10000, Social = 50, Fun = 40, Hunger = 30, Effect = world => world.Family.React(CareKind.Tender, 8f, 20f),
                        Result = "Tout le monde a trouvé que {enfant} te ressemble. Même le boutiquier." },
                }
            },
            new LifeEvent
            {
                Id = "enfant_anniversaire", Title = "{enfant} a grandi", Condition = world => false,
                Text = "Les vêtements d'hier sont déjà trop courts. {enfant} est maintenant {age}.",
                Choices = new[]
                {
                    new EventChoice { Label = "Un gros câlin et une chanson", Social = 20, Fun = 10, Effect = world => world.Family.React(CareKind.Tender, 5f, 20f), Result = "Tu as chanté faux. {enfant} a adoré." },
                    new EventChoice { Label = "Un gâteau à la maison", Cost = 5000, Hunger = 25, Fun = 20, Effect = world => world.Family.React(CareKind.Play, 7f, 40f), Result = "Il ne reste que les bougies." },
                    new EventChoice { Label = "Une fête avec les copains", Cost = 20000, Energy = -10, Fun = 40, Social = 30, Effect = world => world.Family.React(CareKind.Play, 10f, 100f), Result = "Quinze enfants, un seul ballon. Un souvenir pour la vie." },
                }
            },
            new LifeEvent
            {
                Id = "enfant_rentree", Title = "La rentrée de {enfant}", Condition = world => false,
                Text = "La liste fait deux pages : cahiers, livres, uniforme, et une équerre que personne n'utilisera.",
                Choices = new[]
                {
                    new EventChoice { Label = "Reprendre ce que les cousins ont laissé", Effect = world => world.Family.React(CareKind.Rules, 0f), Result = "L'uniforme est un peu grand. {enfant} aussi le sera bientôt." },
                    new EventChoice { Label = "Tout acheter neuf", Cost = Family.SuppliesCost, Effect = world => world.Family.React(CareKind.Mind, 5f, 15f, 1f), Result = "{enfant} a rangé ses crayons trois fois." },
                }
            },
            new LifeEvent
            {
                Id = "enfant_bulletin", Title = "Le bulletin de {enfant}", Condition = world => false,
                Text = "Moyenne : {note} sur 20. {avis}", OnStart = world => world.Family.OnReport(),
                Choices = new[]
                {
                    new EventChoice { Label = "L'encourager pour la suite", Social = 10, Effect = world => world.Family.React(CareKind.Tender, 4f, 10f), Result = "{enfant} a accroché ton mot au-dessus de son lit." },
                    new EventChoice { Label = "Revoir ses cahiers ensemble", Energy = -8, Effect = world => world.Family.React(CareKind.Mind, 3f, 0f, 0.5f), Result = "Vous avez enfin compris les fractions. Tous les deux." },
                    new EventChoice { Label = "Offrir un livre d'aventures", Cost = 5000, Effect = world => world.Family.React(CareKind.Mind, 7f, 30f), Result = "La lampe est restée allumée tard." },
                }
            },
            new LifeEvent
            {
                Id = "enfant_betise", Title = "Une œuvre d'art de {enfant}", Condition = world => false,
                Text = "Un grand soleil au feutre couvre le mur du salon. {enfant} attend ton avis.",
                Choices = new[]
                {
                    new EventChoice { Label = "Nettoyer ensemble en bavardant", Energy = -5, Social = 10, Effect = world => world.Family.React(CareKind.Tender, 3f), Result = "Le mur est propre. Presque." },
                    new EventChoice { Label = "Expliquer calmement où l'on dessine", Effect = world => world.Family.React(CareKind.Rules, 1f), Result = "{enfant} promet : seulement sur les feuilles." },
                    new EventChoice { Label = "Dessiner un palmier à côté", Fun = 25, Effect = world => world.Family.React(CareKind.Play, 5f, 25f), Result = "Le salon a maintenant une plage." },
                }
            },
            new LifeEvent
            {
                Id = "enfant_dispute", Title = "Porte fermée", Condition = world => false, OnStart = world => world.Feelings.Fail("porte"),
                Text = "{enfant} veut rentrer plus tard samedi. Tu as dit non. La porte de la chambre a donné son avis.",
                Choices = new[]
                {
                    new EventChoice { Label = "Laisser passer un peu de temps", Effect = world => world.Family.React(CareKind.Alone, -3f), Result = "Au dîner, {enfant} a demandé le sel. C'est un début." },
                    new EventChoice { Label = "Frapper à la porte et écouter", Social = 15, Effect = world => world.Family.React(CareKind.Tender, 6f), Result = "Vous avez parlé une heure. Pas du tout de samedi." },
                    new EventChoice { Label = "Garder la règle, sans crier", Effect = world => world.Family.React(CareKind.Rules, 1f), Result = "{enfant} n'est pas d'accord, mais a compris pourquoi." },
                }
            },
        };

        public static LifeEvent Find(string id)
        {
            foreach (LifeEvent e in All)
                if (e.Id == id) return e;
            return null;
        }

        /// <summary>Tire un événement possible, différent du précédent.</summary>
        public static LifeEvent Pick(World world, string previousId)
        {
            var possible = new List<LifeEvent>();
            int total = 0;
            foreach (LifeEvent e in All)
            {
                if (e.Id == previousId || (e.Condition != null && !e.Condition(world))) continue;
                possible.Add(e);
                total += e.Weight;
            }
            int roll = world.Random.Next(total);
            foreach (LifeEvent e in possible)
            {
                roll -= e.Weight;
                if (roll < 0) return e;
            }
            return null;
        }
    }
}
