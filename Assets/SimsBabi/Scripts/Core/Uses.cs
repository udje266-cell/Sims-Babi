using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Une façon de se servir d'un meuble, au choix du joueur : le même lit sert à dormir ou à faire une sieste.</summary>
    public sealed class FurnitureUse
    {
        /// <summary>Sur le bouton, puis ce que fait le personnage.</summary>
        public string Label, Doing, Icon = "ok";

        /// <summary>Plus vite ou plus lentement que d'habitude.</summary>
        public float Pace = 1f;

        /// <summary>Besoin comblé et gain par heure, à la place de ceux du meuble ; null pour les garder.</summary>
        public NeedType? Need;
        public float GainPerHour;

        /// <summary>Gain au plus, à la place de celui du meuble ; 0 pour le garder.</summary>
        public float Most;

        /// <summary>Durée la plus courte, en minutes de jeu : on ne se douche pas en un clin d'œil.</summary>
        public float Least;

        /// <summary>Ce que l'on y gagne ou perd en plus, une fois fini.</summary>
        public float Fun, Hygiene, Energy;

        static readonly Dictionary<string, FurnitureUse[]> Known = new Dictionary<string, FurnitureUse[]>
        {
            ["toilet"] = new[]
            {
                new FurnitureUse { Label = "Faire pipi", Doing = "Fait pipi", Icon = "vessie", Least = 5f },
                new FurnitureUse { Label = "Faire caca", Doing = "Fait caca", Icon = "papier", Pace = 0.5f, Least = 14f, Hygiene = -4f, Fun = 6f }
            },
            ["shower"] = new[]
            {
                new FurnitureUse { Label = "Se doucher", Doing = "Se douche", Icon = "douche", Least = 8f },
                new FurnitureUse { Label = "Chanter sous la douche", Doing = "Chante sous la douche", Icon = "radio", Pace = 0.6f, Least = 16f, Fun = 12f }
            },
            ["bain"] = new[]
            {
                new FurnitureUse { Label = "Prendre un bain", Doing = "Prend un bain", Icon = "douche", Least = 12f },
                new FurnitureUse { Label = "Bain moussant", Doing = "Se détend dans la mousse", Icon = "piscine", Pace = 0.5f, Least = 30f, Fun = 18f }
            },
            ["lit"] = new[]
            {
                new FurnitureUse { Label = "Dormir", Doing = "Dort", Icon = "lit" },
                new FurnitureUse { Label = "Faire une sieste", Doing = "Fait la sieste", Icon = "lune", Most = 25f, Least = 20f, Fun = 4f }
            },
            ["siege"] = new[]
            {
                new FurnitureUse { Label = "S'asseoir et se détendre", Doing = "Se détend", Icon = "humeur", Least = 10f },
                new FurnitureUse { Label = "Piquer un somme", Doing = "Pique un somme", Icon = "lune", Need = NeedType.Energy, GainPerHour = 9f, Most = 12f }
            },
            ["tv"] = new[]
            {
                new FurnitureUse { Label = "Regarder la télé", Doing = "Regarde la télé", Icon = "tele", Least = 15f },
                new FurnitureUse { Label = "Regarder un match", Doing = "Regarde un match", Icon = "trophee", Pace = 1.3f, Least = 60f, Energy = -4f },
                new FurnitureUse { Label = "Regarder un film", Doing = "Regarde un film", Icon = "loisirs", Pace = 0.8f, Least = 90f, Fun = 10f },
                new FurnitureUse { Label = "Écouter les nouvelles", Doing = "Suit les nouvelles", Icon = "papier", Pace = 0.6f, Most = 15f, Least = 15f }
            },
            ["radio"] = new[]
            {
                new FurnitureUse { Label = "Danser", Doing = "Danse le coupé-décalé", Icon = "fete", Least = 10f, Energy = -3f },
                new FurnitureUse { Label = "Écouter tranquillement", Doing = "Écoute de la musique", Icon = "radio", Pace = 0.7f, Least = 15f }
            },
            ["desk"] = new[]
            {
                new FurnitureUse { Label = "Travailler en ligne", Doing = "Travaille en ligne", Icon = "travail" },
                new FurnitureUse { Label = "Jouer", Doing = "Joue en ligne", Icon = "loisirs", Need = NeedType.Fun, GainPerHour = 38f, Least = 15f },
                new FurnitureUse { Label = "Regarder des vidéos", Doing = "Regarde des vidéos", Icon = "tele", Need = NeedType.Fun, GainPerHour = 28f, Most = 40f, Least = 10f }
            },
            ["fridge"] = new[]
            {
                new FurnitureUse { Label = "Grignoter", Doing = "Grignote", Icon = "faim", Least = 5f },
                new FurnitureUse { Label = "Prendre un vrai casse-croûte", Doing = "Mange un casse-croûte", Icon = "repas", Pace = 0.6f, Least = 15f, Fun = 4f }
            },
            ["piscine"] = new[]
            {
                new FurnitureUse { Label = "Se baigner", Doing = "Se baigne", Icon = "piscine", Least = 15f },
                new FurnitureUse { Label = "Faire des longueurs", Doing = "Nage", Icon = "rapide", Pace = 1.3f, Least = 30f, Energy = -8f }
            }
        };

        /// <summary>Un meuble qui ne sert qu'à une chose garde son propre verbe.</summary>
        static readonly Dictionary<string, string> Verbs = new Dictionary<string, string>
        {
            ["Se balance"] = "Se balancer", ["Joue à la console"] = "Jouer à la console", ["Lit un livre"] = "Lire un livre", ["Fait un câlin"] = "Faire un câlin", ["Cuisine et mange"] = "Cuisiner",
            ["Réchauffe un plat"] = "Réchauffer un plat", ["Se lave les mains"] = "Se laver les mains", ["Joue en ligne"] = "Jouer en ligne", ["Joue à l'awalé"] = "Jouer à l'awalé",
            ["Joue au baby-foot"] = "Jouer au baby-foot", ["Joue au ping-pong"] = "Jouer au ping-pong", ["Fait du sport"] = "Faire du sport", ["Pédale"] = "Pédaler", ["Court"] = "Courir",
            ["Joue du djembé"] = "Jouer du djembé", ["Joue de la guitare"] = "Jouer de la guitare", ["Fait la sieste"] = "Faire la sieste", ["Fait un barbecue"] = "Faire un barbecue",
            ["Joue du piano"] = "Jouer du piano", ["Joue au billard"] = "Jouer au billard", ["Bronze"] = "Bronzer", ["Se détend"] = "Se détendre", ["Se baigne"] = "Se baigner"
        };

        static readonly Dictionary<FurnitureDefinition, FurnitureUse[]> Listed = new Dictionary<FurnitureDefinition, FurnitureUse[]>();

        /// <summary>Ce que l'on peut faire de ce meuble, le plus courant d'abord ; vide s'il ne sert qu'au décor. Le rang voyage dans les paquets.</summary>
        public static IReadOnlyList<FurnitureUse> Of(FurnitureDefinition definition)
        {
            // Le serveur a plusieurs villes : les listes sont partagées.
            lock (Listed)
            {
                if (!Listed.TryGetValue(definition, out FurnitureUse[] uses)) Listed.Add(definition, uses = Find(definition));
                return uses;
            }
        }

        static FurnitureUse[] Find(FurnitureDefinition definition)
        {
            if (!definition.IsUsable) return Array.Empty<FurnitureUse>();
            string family = definition.Need == NeedType.Energy ? "lit" : definition.Group == "Fauteuils" && definition.ActionLabel == "Se détend" || definition.Kind == "sofa" ? "siege"
                : definition.Id == "pool" || definition.Id == "small_pool" ? "piscine" : definition.ActionLabel == "Prend un bain" ? "bain" : definition.Kind;
            if (Known.TryGetValue(family, out FurnitureUse[] uses)) return uses;
            return new[] { new FurnitureUse { Label = Verbs.TryGetValue(definition.ActionLabel, out string verb) ? verb : definition.ActionLabel, Doing = definition.ActionLabel } };
        }

        /// <summary>Un canapé, un fauteuil ou une chaise : on peut s'y installer devant la télé.</summary>
        public static bool IsSeat(FurnitureDefinition definition) => definition.Pose == UsePose.Sit && Known.TryGetValue("siege", out FurnitureUse[] seat) && ReferenceEquals(Of(definition), seat);

        /// <summary>Le choix de ce rang, ou le premier s'il n'existe pas.</summary>
        public static FurnitureUse At(FurnitureDefinition definition, int rank)
        {
            IReadOnlyList<FurnitureUse> uses = Of(definition);
            return uses.Count == 0 ? null : uses[rank >= 0 && rank < uses.Count ? rank : 0];
        }

        public NeedType? NeedOf(FurnitureDefinition definition) => Need ?? definition.Need;
        public float RateOf(FurnitureDefinition definition) => (Need.HasValue ? GainPerHour : definition.GainPerHour) * Pace;
        public float MostOf(FurnitureDefinition definition) => Most > 0f ? Most : definition.MaxGain;

        internal void Finish(Needs needs)
        {
            if (Fun != 0f) needs[NeedType.Fun] += Fun;
            if (Hygiene != 0f) needs[NeedType.Hygiene] += Hygiene;
            if (Energy != 0f) needs[NeedType.Energy] += Energy;
        }
    }
}
