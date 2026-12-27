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
