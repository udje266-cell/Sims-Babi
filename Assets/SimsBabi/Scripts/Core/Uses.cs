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

        /// <summary>Il se sert un vrai repas : une provision de moins.</summary>
        public bool UsesProvision;

        /// <summary>Gain au plus, à la place de celui du meuble ; 0 pour le garder.</summary>
        public float Most;

        /// <summary>Durée la plus courte, en minutes de jeu : on ne se douche pas en un clin d'œil.</summary>
        public float Least;

        /// <summary>Il avance son livre ou sa toile (voir Arts) : ni besoin comblé, ni salaire.</summary>
        public Craft? Craft;

        /// <summary>Il mange ce qu'il vient de cuisiner (voir Meals) : proposé seulement quand un plat attend.</summary>
        public bool IsPlate;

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
                new FurnitureUse { Label = "Regarder des vidéos", Doing = "Regarde des vidéos", Icon = "tele", Need = NeedType.Fun, GainPerHour = 28f, Most = 40f, Least = 10f },
                new FurnitureUse { Label = "Écrire mon livre", Doing = "Écrit son livre", Icon = "crayon", Craft = Core.Craft.Write, Fun = 8f },
                new FurnitureUse { Label = "Relire mon livre", Doing = "Relit son livre", Icon = "lecture", Craft = Core.Craft.Reread },
                new FurnitureUse { Label = "Écrire mon scénario", Doing = "Écrit son scénario", Icon = "tele", Craft = Core.Craft.Script, Fun = 8f },
                new FurnitureUse { Label = "Monter mon film", Doing = "Monte son film", Icon = "tele", Craft = Core.Craft.Montage },
                new FurnitureUse { Label = "Écrire mon sketch", Doing = "Écrit son sketch", Icon = "humeur", Craft = Core.Craft.Joke, Fun = 10f },
                new FurnitureUse { Label = "Répéter mon sketch", Doing = "Répète son sketch", Icon = "humeur", Craft = Core.Craft.Rehearse, Fun = 6f },
                // Un son enregistré en ville se mixe ici, sans petit studio chez soi. Toujours ajouter à la fin : le jeu et le serveur se parlent par rang.
                new FurnitureUse { Label = "Mixer ma chanson", Doing = "Mixe à l'ordinateur", Icon = "reglages", Craft = Core.Craft.Mix }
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

        const string Table = "table", Admire = "décor";

        /// <summary>
        /// Ce qui ne comble aucun besoin à lui seul : tables, rangements, plantes, tableaux... Chaque usage porte son propre besoin et son gain, plus petit que ceux d'une télé.
        /// Rangé par article, sinon par rayon. Les tapis n'y sont pas : on marche dessus. Le potager a ses propres gestes (voir Garden).
        /// </summary>
        static readonly Dictionary<string, FurnitureUse[]> Extras = new Dictionary<string, FurnitureUse[]>
        {
            [Table] = new[]
            {
                new FurnitureUse { Label = "Manger à table", Doing = "Mange à table", Icon = "repas", Need = NeedType.Hunger, GainPerHour = 70f, Most = 70f, Least = 15f, Fun = 6f, UsesProvision = true },
                Enjoy("S'asseoir à table", "Est à table", "table", 18f, 12f, 10f),
                Enjoy("Boire un café", "Boit un café", "table", 20f, 10f, 10f, 4f),
                new FurnitureUse { Label = "Manger mon plat", Doing = "Mange son plat", Icon = "repas", IsPlate = true, Need = NeedType.Hunger, GainPerHour = 200f }
            },
            ["kids_table"] = new[] { Enjoy("Dessiner", "Dessine", "crayon", 24f, 16f, 15f), Enjoy("S'asseoir", "Est à table", "table", 16f, 10f, 10f) },
            ["home_bar"] = new[] { Enjoy("Boire un jus frais", "Boit un verre", "eau", 24f, 14f, 10f), Enjoy("S'accouder au bar", "Est à table", "humeur", 18f, 12f, 10f) },
            ["Tables basses"] = new[] { Enjoy("Feuilleter un magazine", "Feuillette un magazine", "lecture", 20f, 14f, 15f), Enjoy("Boire un café", "Boit un café", "table", 20f, 10f, 10f, 4f) },

            ["aquarium"] = new[] { Enjoy("Nourrir les poissons", "Nourrit les poissons", "plante", 30f, 12f, 8f), Enjoy("Regarder les poissons", "Regarde les poissons", "humeur", 22f, 18f, 15f) },
            ["indoor_fountain"] = new[] { Enjoy("Écouter l'eau couler", "Écoute l'eau", "eau", 22f, 14f, 12f), Enjoy("Se rafraîchir les mains", "Se lave les mains", "hygiene", 10f, 4f, 5f, 0f, 6f) },
            ["candle_set"] = new[] { Enjoy("Allumer et méditer", "Médite", "lune", 20f, 14f, 15f, 4f) },
            ["globe"] = new[] { Enjoy("Faire tourner la mappemonde", "Fait tourner la mappemonde", "carte", 22f, 10f, 8f) },

            ["Plantes"] = new[] { Enjoy("Arroser", "Arrose les plantes", "plante", 24f, 8f, 6f), Enjoy("Parler à la plante", "Parle à sa plante", "message", 20f, 8f, 6f) },
            ["hanging_plant"] = new[] { Enjoy("Arroser", "Arrose les plantes", "plante", 24f, 8f, 6f), Enjoy("Admirer", "Admire", "humeur", 16f, 6f, 5f) },
            [Admire] = new[] { Enjoy("Admirer", "Admire", "humeur", 18f, 8f, 6f), Enjoy("Faire la poussière", "Fait la poussière", "menage", 12f, 4f, 8f, -1f) },
            ["framed_jersey"] = new[] { Enjoy("Revivre le match", "Revit le match", "trophee", 26f, 10f, 6f), Enjoy("Faire la poussière", "Fait la poussière", "menage", 12f, 4f, 8f, -1f) },
            ["neon_sign"] = new[] { Enjoy("Danser sous le néon", "Danse sous le néon", "fete", 28f, 16f, 10f, -3f), Enjoy("Admirer", "Admire", "humeur", 18f, 8f, 6f) },
            ["wall_clock"] = new[] { Enjoy("Remettre à l'heure", "Règle l'horloge", "horloge", 12f, 3f, 4f), Enjoy("Regarder l'heure", "Admire", "horloge", 8f, 2f, 2f) },
            ["curtains"] = new[] { Enjoy("Regarder dehors", "Regarde dehors", "soleil", 18f, 8f, 8f) },
            ["wall_shelf"] = new[] { Enjoy("Ranger les bibelots", "Range", "menage", 14f, 5f, 8f, -1f), Enjoy("Prendre un livre", "Feuillette un magazine", "lecture", 20f, 14f, 15f) },

            ["miroir"] = new[] { Clean("Se coiffer", "Se coiffe", "garderobe", 40f, 8f, 8f, 4f), Enjoy("Se parler dans la glace", "Se motive devant la glace", "etoile", 24f, 10f, 6f) },
            ["Armoires"] = new[] { Enjoy("Essayer des tenues", "Essaie des tenues", "vetement", 26f, 16f, 15f), Enjoy("Ranger le linge", "Range", "menage", 12f, 5f, 10f, -1f) },
            ["Commodes"] = new[] { Enjoy("Ranger ses affaires", "Range", "menage", 14f, 5f, 8f, -1f), Enjoy("Relire de vieilles lettres", "Feuillette un magazine", "coeur", 20f, 10f, 10f) },
            ["baby_crib"] = new[] { Enjoy("Arranger le berceau", "Range", "coeur", 16f, 6f, 6f), Enjoy("Chanter une berceuse", "Chante une berceuse", "radio", 22f, 10f, 8f) },
            ["toy_chest"] = new[] { Enjoy("Jouer avec les jouets", "Joue avec les jouets", "loisirs", 28f, 18f, 15f), Enjoy("Ranger les jouets", "Range", "menage", 12f, 5f, 8f, -1f) },
            ["room_screen"] = new[] { Enjoy("Se changer derrière", "Essaie des tenues", "vetement", 20f, 8f, 6f), Enjoy("Admirer", "Admire", "humeur", 16f, 6f, 5f) },
            ["sideboard"] = new[] { Enjoy("Ranger la vaisselle", "Range", "menage", 14f, 5f, 8f, -1f), Enjoy("Faire briller", "Fait la poussière", "etoile", 12f, 4f, 8f, -1f) },
            ["whiteboard"] = new[] { Enjoy("Noter ses idées", "Écrit au tableau", "crayon", 22f, 12f, 10f), Enjoy("Dessiner une caricature", "Écrit au tableau", "humeur", 26f, 12f, 8f) },
            ["filing_cabinet"] = new[] { Enjoy("Classer ses papiers", "Range", "papier", 12f, 5f, 10f, -1f) },
            ["printer_stand"] = new[]
            {
                Enjoy("Imprimer des photos", "Imprime", "papier", 20f, 8f, 6f),
                new FurnitureUse { Label = "Imprimer mon livre", Doing = "Imprime", Icon = "lecture", Craft = Core.Craft.Print }
            },
            ["easel"] = new[]
            {
                new FurnitureUse { Label = "Peindre ma toile", Doing = "Peint", Icon = "crayon", Craft = Core.Craft.Paint, Fun = 10f },
                new FurnitureUse { Label = "Retoucher ma toile", Doing = "Peint", Icon = "etoile", Craft = Core.Craft.Retouch, Fun = 4f },
                Enjoy("Gribouiller", "Peint", "humeur", 24f, 14f, 12f)
            },
            ["home_studio"] = new[]
            {
                Enjoy("Chanter pour le plaisir", "Chante au micro", "micro", 34f, 20f, 12f),
                new FurnitureUse { Label = "Enregistrer ma chanson", Doing = "Chante au micro", Icon = "micro", Craft = Core.Craft.Sing, Fun = 10f },
                new FurnitureUse { Label = "Mixer ma chanson", Doing = "Mixe sa chanson", Icon = "reglages", Craft = Core.Craft.Mix },
                new FurnitureUse { Label = "Composer mon instru", Doing = "Compose une instru", Icon = "radio", Craft = Core.Craft.Compose, Fun = 10f },
                new FurnitureUse { Label = "Peaufiner mon instru", Doing = "Mixe sa chanson", Icon = "reglages", Craft = Core.Craft.Tune }
            },
            ["ring_light"] = new[]
            {
                Enjoy("Prendre des selfies", "Prend des selfies", "humeur", 30f, 16f, 8f),
                new FurnitureUse { Label = "Filmer ma vidéo", Doing = "Se filme", Icon = "lecture", Craft = Core.Craft.Shoot, Fun = 8f },
                new FurnitureUse { Label = "Monter ma vidéo", Doing = "Monte sa vidéo", Icon = "reglages", Craft = Core.Craft.Cut }
            },

            ["water_cooler"] = new[] { Enjoy("Boire un verre d'eau", "Boit un verre", "eau", 20f, 5f, 4f, 4f) },
            ["freezer"] = new[] { Enjoy("Prendre une glace", "Mange une glace", "frigo", 34f, 14f, 8f) },
            ["spice_shelf"] = new[] { Enjoy("Sentir les épices", "Choisit des épices", "cuisine", 20f, 6f, 5f) },
            ["kitchen_cart"] = new[] { Enjoy("Préparer un jus", "Prépare un jus", "courses", 24f, 12f, 10f) },
            ["kitchen_cabinet"] = new[] { Enjoy("Faire la vaisselle", "Fait la vaisselle", "menage", 12f, 5f, 12f, -2f), Enjoy("Préparer un jus", "Prépare un jus", "courses", 24f, 12f, 10f) },
            ["fitted_kitchen"] = new[] { Enjoy("Préparer un jus", "Prépare un jus", "courses", 24f, 12f, 10f), Enjoy("Faire la vaisselle", "Fait la vaisselle", "menage", 12f, 5f, 12f, -2f) },
            ["dishwasher"] = new[] { Enjoy("Remplir la machine", "Remplit la machine", "menage", 12f, 4f, 6f) },
            ["towel_ladder"] = new[] { Clean("Se sécher", "Se sèche", "hygiene", 40f, 6f, 5f, 2f) },
            ["water_heater"] = new[] { Enjoy("Régler l'eau chaude", "Règle l'appareil", "reglages", 10f, 3f, 4f) },
            ["Lave-linge"] = new[] { Clean("Lancer une lessive", "Remplit la machine", "menage", 30f, 6f, 8f, 2f) },
            ["laundry_basket"] = new[] { Enjoy("Trier le linge", "Range", "vetement", 12f, 5f, 8f, -1f) },
            ["ironing_board"] = new[] { Enjoy("Repasser", "Repasse", "vetement", 14f, 7f, 15f, -2f) },

            ["Lampes"] = new[] { Enjoy("Lire sous la lampe", "Lit sous la lampe", "lecture", 24f, 18f, 20f), Enjoy("Faire des ombres chinoises", "Fait des ombres chinoises", "lampe", 26f, 12f, 8f) },
            ["Plafonniers"] = new[] { Enjoy("Changer l'ampoule", "Change l'ampoule", "lampe", 12f, 4f, 6f, -1f), Enjoy("Faire des ombres chinoises", "Fait des ombres chinoises", "lampe", 24f, 10f, 8f) },
            ["Ventilateurs"] = new[] { Enjoy("Se rafraîchir", "Se rafraîchit", "ventilo", 24f, 14f, 10f, 2f), Enjoy("Faire le robot devant", "Parle dans le ventilateur", "humeur", 30f, 10f, 6f) },
            ["Climatiseurs"] = new[] { Enjoy("Prendre le frais", "Se rafraîchit", "ventilo", 26f, 18f, 12f, 4f), Enjoy("Régler la température", "Règle l'appareil", "reglages", 10f, 3f, 3f) }
        };

        /// <summary>Les articles qui partagent l'usage d'un autre.</summary>
        static readonly Dictionary<string, string> Alike = new Dictionary<string, string>
        {
            ["kitchen_island"] = Table, ["Tables"] = Table, ["vanity"] = "miroir", ["vanity_small"] = "miroir", ["wall_mirror"] = "miroir", ["sliding_wardrobe"] = "Armoires",
            ["Tableaux"] = Admire, ["Au mur"] = Admire, ["Statues"] = Admire, ["Vases et objets"] = Admire
        };

        static FurnitureUse Enjoy(string label, string doing, string icon, float perHour, float most, float least, float energy = 0f, float hygiene = 0f) =>
            new FurnitureUse { Label = label, Doing = doing, Icon = icon, Need = NeedType.Fun, GainPerHour = perHour, Most = most, Least = least, Energy = energy, Hygiene = hygiene };

        static FurnitureUse Clean(string label, string doing, string icon, float perHour, float most, float least, float fun) =>
            new FurnitureUse { Label = label, Doing = doing, Icon = icon, Need = NeedType.Hygiene, GainPerHour = perHour, Most = most, Least = least, Fun = fun };

        static FurnitureUse[] ExtraOf(FurnitureDefinition definition)
        {
            if (definition.IsFlat || definition.Id == Garden.FurnitureId) return Array.Empty<FurnitureUse>();
            foreach (string key in new[] { definition.Id, definition.Group })
            {
                if (key == null) continue;
                if (Extras.TryGetValue(key, out FurnitureUse[] uses) || Alike.TryGetValue(key, out string other) && Extras.TryGetValue(other, out uses)) return uses;
            }
            return Array.Empty<FurnitureUse>();
        }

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
            if (!definition.IsUsable) return ExtraOf(definition);
            string family = definition.Need == NeedType.Energy ? "lit" : definition.Group == "Fauteuils" && definition.ActionLabel == "Se détend" || definition.Kind == "sofa" ? "siege"
                : definition.Id == "pool" || definition.Id == "small_pool" ? "piscine" : definition.ActionLabel == "Prend un bain" ? "bain" : definition.Kind;
            if (Known.TryGetValue(family, out FurnitureUse[] uses)) return uses;
            return new[] { new FurnitureUse { Label = Verbs.TryGetValue(definition.ActionLabel, out string verb) ? verb : definition.ActionLabel, Doing = definition.ActionLabel } };
        }

        /// <summary>Un canapé, un fauteuil ou une chaise : on peut s'y installer devant la télé.</summary>
        public static bool IsSeat(FurnitureDefinition definition) => definition.Pose == UsePose.Sit && Known.TryGetValue("siege", out FurnitureUse[] seat) && ReferenceEquals(Of(definition), seat);

        /// <summary>Le rang du choix qui sert à ce geste, ou -1.</summary>
        public static int RankOf(FurnitureDefinition definition, Craft craft)
        {
            IReadOnlyList<FurnitureUse> uses = Of(definition);
            for (int i = 0; i < uses.Count; i++)
                if (uses[i].Craft == craft) return i;
            return -1;
        }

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
