using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Une maison ordinaire de la rue : celui ou celle qui y habite, ou le panneau « À vendre » ou « À louer ».</summary>
    public sealed class Dwelling
    {
        public MapPoint Door;

        /// <summary>Rang dans Plots.Of, ou -1 pour une porte sans parcelle.</summary>
        public int Plot = -1;
        public HousingType Type;

        /// <summary>Vide : à vendre ou à louer. Personne n'y habite.</summary>
        public bool IsForSale, IsForRent;
        public bool IsVacant => IsForSale || IsForRent;

        /// <summary>Ceux qui habitent là. Le premier ouvre la porte.</summary>
        public readonly List<Citizen> People = new List<Citizen>();
    }

    /// <summary>Un habitant du jeu que l'on peut rencontrer : dans la rue s'il s'y promène, sinon chez lui.</summary>
    public sealed class Citizen
    {
        public Neighbour Person;
        public int Seed;

        /// <summary>Sa promenade dans la rue, ou null s'il reste chez lui.</summary>
        public Passer Walk;
        /// <summary>Sa maison, ou null s'il n'habite pas cette rue : on lui parle, mais on n'entre pas chez lui.</summary>
        public Dwelling Home;

        /// <summary>Où il se tient, debout ou assis, s'il ne marche pas dans la rue ; sinon null.</summary>
        public MapPoint? Post;

        /// <summary>Vrai s'il est en promenade à cette heure.</summary>
        public bool IsOut(Commune commune, float hour) => Walk != null && commune != null && Walk.Rank < Passers.ShareAt(commune, hour);
    }

    /// <summary>
    /// Les habitants ordinaires de chaque rue. Tout se calcule à partir du plan : le serveur et les téléphones trouvent les mêmes, sans rien s'envoyer.
    /// Des adultes seulement. On devient ami avec eux, jamais plus : les histoires d'amour restent aux huit voisins (voir Love).
    /// </summary>
    public static class Citizens
    {
        const string Prefix = "hab-";

        /// <summary>Une maison sur cinq cherche preneur ; une fois sur deux, à louer.</summary>
        const int VacantOdds = 5;
        public const float OpensAt = 6f, ClosesAt = 23f, DoorMeters = 5f, TalkMeters = 12f;

        static readonly string[] Women =
        {
            "Awa", "Mariam", "Affoué", "Akissi", "Amenan", "Ahou", "Bintou", "Djénéba", "Estelle", "Grâce", "Habiba", "Inès", "Josiane", "Kady", "Lou", "Maïmouna", "Nadège", "Oumou", "Prisca", "Rokia",
            "Salimata", "Solange", "Tatiana", "Viviane", "Yasmine", "Ariane", "Christelle", "Edwige", "Flore", "Hortense", "Mireille", "N'Dri", "Rebecca", "Sandrine", "Nafissatou", "Brigitte"
        };
        static readonly string[] Men =
        {
            "Abdoulaye", "Adama", "Arsène", "Bakary", "Brice", "Cédric", "Daouda", "Désiré", "Eugène", "Fabrice", "Gédéon", "Hervé", "Ibrahim", "Issouf", "Jean-Marc", "Kouadio", "Kouamé", "Lacina", "Mamadou", "Marius",
            "N'Guessan", "Ousmane", "Patrice", "Roland", "Siaka", "Souleymane", "Thierry", "Vincent", "Wilfried", "Zoumana", "Konan", "Ange", "Didier", "Franck", "Honoré", "Seydou"
        };
        static readonly string[] Families = { "Koné", "Traoré", "Kouassi", "Bamba", "Ouattara", "Yapo", "Diallo", "Gnagne", "Touré", "Zadi", "Coulibaly", "Aka", "Dosso", "Séry", "Fofana", "Ehui", "Cissé", "Tanoh", "Kéita", "Gbané", "Soro", "Assi" };

        /// <summary>Le métier au masculin puis au féminin, et ce qu'il ou elle en raconte.</summary>
        static readonly string[][] Trades =
        {
            new[] { "vendeur de fruits", "vendeuse de fruits", "Les mangues sont parties avant midi !" },
            new[] { "électricien", "électricienne", "Avec les délestages, mon téléphone sonne sans arrêt." },
            new[] { "comptable", "comptable", "La fin du mois, c'est mon marathon." },
            new[] { "coiffeur", "coiffeuse", "Une cliente a changé trois fois d'avis sur la coupe." },
            new[] { "instituteur", "institutrice", "Mes élèves ont écrit une chanson sur la table de sept." },
            new[] { "plombier", "plombière", "J'ai réparé une fuite, et trouvé une bague dans le tuyau." },
            new[] { "cuisinier", "cuisinière", "Ce soir je fais un foutou, la voisine l'a déjà senti." },
            new[] { "gardien", "gardienne", "La nuit a été calme. Même le chat dormait." },
            new[] { "étudiant", "étudiante", "J'ai un examen lundi, et déjà trois excuses." },
            new[] { "tailleur", "couturière", "Tout le monde veut sa tenue pour le même mariage." },
            new[] { "photographe", "photographe", "J'ai photographié la lagune au lever du soleil." },
            new[] { "pharmacien", "pharmacienne", "On me demande surtout des conseils, rarement des médicaments." },
            new[] { "peintre", "peintre", "J'ai repeint une façade en jaune, la rue a changé d'humeur." },
            new[] { "footballeur du dimanche", "footballeuse du dimanche", "On a perdu, mais avec beaucoup de style." },
            new[] { "libraire", "libraire", "Un petit m'a acheté son premier livre aujourd'hui." },
            new[] { "informaticien", "informaticienne", "J'ai éteint, rallumé, et ils m'ont pris pour un génie." },
            new[] { "retraité", "retraitée", "Je connais cette rue depuis le premier goudron." },
            new[] { "boulanger", "boulangère", "À quatre heures du matin, la ville sent déjà le pain." }
        };
        static readonly string[] Tales =
        {
            "On prépare une fête dans la cour samedi.", "Le bouchon de ce matin, il a presque fini son anniversaire.", "Ma tante arrive de Bouaké avec trois valises d'igname.",
            "J'ai gagné au awalé contre mon oncle, il ne me parle plus.", "Il paraît que le maquis du coin a une nouvelle sauce.", "J'ai marché jusqu'à la commune d'à côté, ça fait du bien."
        };

        /// <summary>Les maisons d'une rue, et tous ceux que l'on y croise.</summary>
        sealed class Street
        {
            public readonly List<Dwelling> Dwellings = new List<Dwelling>();
            public readonly Dictionary<string, Citizen> ById = new Dictionary<string, Citizen>();
            public readonly Dictionary<Passer, Citizen> ByWalk = new Dictionary<Passer, Citizen>();

            public void Add(Citizen citizen)
            {
                ById[citizen.Person.Id] = citizen;
                if (citizen.Walk != null) ByWalk[citizen.Walk] = citizen;
            }
        }

        static readonly ConcurrentDictionary<string, Street> Known = new ConcurrentDictionary<string, Street>();
        static readonly ConcurrentDictionary<string, Neighbour> People = new ConcurrentDictionary<string, Neighbour>();

        public static bool Is(string id) => id != null && id.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>Le tirage d'où viennent son visage, son nom et son caractère.</summary>
        public static int SeedOf(string id) => Is(id) && int.TryParse(id.Substring(Prefix.Length), out int seed) && seed >= 0 ? seed : -1;

        /// <summary>L'habitant qui porte cet identifiant, ou null. Son identité ne dépend pas de la rue : un ami le reste si le plan change.</summary>
        public static Neighbour Person(string id)
        {
            int seed = SeedOf(id);
            return seed < 0 ? null : People.GetOrAdd(Prefix + seed, _ => Draw(seed, WorkPeople.RoleOf(seed)));
        }

        public static bool IsWoman(int seed) => seed % 2 == 0;

        /// <param name="role">Ce qu'il fait là s'il est posé dans un lieu de travail (WorkPeople), ou null.</param>
        static Neighbour Draw(int seed, string[] role)
        {
            // Un autre tirage que celui du visage, pour que nom et métier n'en dépendent pas.
            var dice = new Random(seed ^ 0x5A17);
            bool isWoman = IsWoman(seed);
            string[] drawn = Trades[dice.Next(Trades.Length)], trade = role ?? drawn, names = isWoman ? Women : Men;
            var traits = new List<Trait>();
            while (traits.Count < Trait.PerPerson)
            {
                Trait next = Trait.All[dice.Next(Trait.All.Count)];
                if (!traits.Exists(known => known == next || known.IsOpposite(next))) traits.Add(next);
            }
            int tale = dice.Next(Tales.Length);
            return new Neighbour
            {
                Id = Prefix + seed, Name = names[dice.Next(names.Length)], FamilyName = Families[dice.Next(Families.Length)], Trade = isWoman ? trade[1] : trade[0], IsWoman = isWoman, IsAdult = true, IsCitizen = true,
                Character = traits.ConvertAll(trait => trait.Id).ToArray(), News = new[] { trade[2], Tales[tale], Tales[(tale + 1) % Tales.Length] }
            };
        }

        /// <summary>Les maisons ordinaires de cette rue. Vide dans un magasin ou en prison.</summary>
        public static IReadOnlyList<Dwelling> Of(string streetId) => At(streetId).Dwellings;

        static Street At(string streetId) => Known.GetOrAdd(streetId, Find);

        /// <summary>L'habitant de cette rue qui porte cet identifiant, ou null.</summary>
        public static Citizen Find(string streetId, string id) => id != null && At(streetId).ById.TryGetValue(id, out Citizen citizen) ? citizen : null;

        /// <summary>Le tirage de quelqu'un posé dans le décor : toujours le même au même endroit, et du bon sexe.</summary>
        public static int SeedAt(string streetId, StreetProp prop)
        {
            uint hash = 17;
            foreach (char letter in streetId) hash = hash * 31 + letter;
            hash = hash * 31 + (uint)Tenths(prop.X);
            hash = hash * 31 + (uint)Tenths(prop.Y);
            // Bien mélangé : deux voisins de banc n'ont pas le même nom.
            hash = (hash ^ (hash >> 15)) * 2246822519u;
            hash ^= hash >> 13;
            return (int)(hash & 0x7FFFFFFE) + (StreetModels.IsWoman(prop.Model) ? 0 : 1);
        }

        /// <summary>
        /// Au décimètre. Le téléphone et le serveur n'arrondissent pas pareil 31,85 : le seuil est décalé, loin des places du plan.
        /// </summary>
        static int Tenths(float meters) => (int)Math.Floor((double)meters * 10.0 + 0.35);

        /// <summary>L'habitant posé là dans le décor.</summary>
        public static Neighbour Of(string streetId, StreetProp prop) => Person(Prefix + SeedAt(streetId, prop));

        /// <summary>Celui qui se promène sur ce chemin.</summary>
        public static Citizen Of(string streetId, Passer walk) => At(streetId).ByWalk.TryGetValue(walk, out Citizen citizen) ? citizen : null;

        /// <summary>La maison libre de cette parcelle, ou null.</summary>
        public static Dwelling VacantAt(string streetId, int plot)
        {
            foreach (Dwelling dwelling in Of(streetId))
                if (dwelling.IsVacant && dwelling.Plot == plot) return dwelling;
            return null;
        }

        /// <summary>Assez près pour lui parler, ou il y a moins de deux minutes : menu ouvert, il s'arrête sur l'écran mais sa promenade continue ici.</summary>
        public static bool CanTalk(Commune commune, Citizen citizen, long now, float hour, MapPoint player)
        {
            const long leeway = 120000, step = 3000;
            if (citizen.Post is MapPoint post && StreetMap.Distance(player, post) <= TalkMeters) return true;
            if (citizen.Home != null && StreetMap.Distance(player, citizen.Home.Door) <= DoorMeters) return hour >= OpensAt && hour < ClosesAt;
            if (citizen.Walk == null) return false;
            for (long ago = 0; ago <= leeway; ago += step)
            {
                citizen.Walk.At(now - ago, out MapPoint place, out _);
                if (StreetMap.Distance(player, place) <= TalkMeters) return true;
            }
            return false;
        }

        static Street Find(string streetId)
        {
            var found = new Street();
            Commune commune = Abidjan.City.FindPlace(streetId);
            Settle(streetId, commune, found.Dwellings);
            var homes = new List<Dwelling>();
            foreach (Dwelling dwelling in found.Dwellings)
            {
                if (!dwelling.IsVacant) homes.Add(dwelling);
                foreach (Citizen citizen in dwelling.People) found.Add(citizen);
            }
            // Dans une cité, les maisons sont toutes à vendre : ceux qui s'y promènent habitent ailleurs.
            if (commune != null)
                foreach (Passer walk in Passers.Of(commune))
                    if (!found.ByWalk.ContainsKey(walk)) found.Add(new Citizen { Person = Person(Prefix + walk.Seed), Seed = walk.Seed, Walk = walk });
            // Et tous ceux qui attendent, vendent ou discutent, dans la rue comme dans les magasins.
            foreach (StreetProp prop in StreetMap.Of(streetId).Props)
            {
                if (!StreetModels.IsPerson(prop.Model)) continue;
                int seed = SeedAt(streetId, prop);
                // L'hôtel d'un joueur n'est connu qu'ici.
                if (Workplace.Inside(streetId) is { IsHotel: true } && WorkPeople.RoleOf(streetId, prop) is { } role) People[Prefix + seed] = Draw(seed, role);
                found.Add(new Citizen { Person = Person(Prefix + seed), Seed = seed, Post = new MapPoint(prop.X, prop.Y), Home = homes.Count > 0 ? homes[seed / 2 % homes.Count] : null });
            }
            return found;
        }

        static void Settle(string streetId, Commune commune, List<Dwelling> dwellings)
        {
            if (commune == null) return;
            StreetMap street = StreetMap.Of(streetId);
            bool isArea = Area.IsArea(streetId);
            Commune parent = Abidjan.City.Find(Area.ParentId(streetId)) ?? commune;
            var types = new List<HousingType>();
            for (int i = 0; i < Housing.Count; i++)
                if (parent.Offers((HousingType)i) && !Mansions.IsMansion((HousingType)i)) types.Add((HousingType)i);
            if (types.Count == 0) return;
            IReadOnlyList<Plot> plots = Plots.Of(street);
            int common = Plots.CommonCount(street);
            // Calcul maison : GetHashCode change d'un appareil à l'autre.
            uint hash = 17;
            foreach (char letter in streetId) hash = hash * 31 + letter;
            var dice = new Random((int)(hash & 0x7FFFFFFF));
            foreach (MapPoint door in Doors.Of(street))
            {
                int plot = -1;
                bool isBusy = false;
                for (int i = 0; i < plots.Count; i++)
                {
                    if (StreetMap.Distance(plots[i].Door, door) > 0.6f) continue;
                    // Dans une cité, chaque adresse est à vendre et a déjà son panneau (voir Lots). Une grande parcelle n'est pas une porte de plus.
                    if (isArea || i >= common) isBusy = isBusy || isArea;
                    else if (plot < 0) plot = i;
                }
                if (isBusy || dwellings.Exists(known => StreetMap.Distance(known.Door, door) < 0.6f)) continue;
                var dwelling = new Dwelling { Door = door, Plot = plot, Type = types[dice.Next(types.Count)] };
                bool isVacant = dice.Next(VacantOdds) == 0, isRent = dice.Next(2) == 0;
                if (isVacant && plot >= 0)
                {
                    List<HousingType> sold = types.FindAll(type => Estate.Sells(parent, type));
                    dwelling.IsForRent = isRent || sold.Count == 0;
                    dwelling.IsForSale = !dwelling.IsForRent;
                    if (dwelling.IsForSale) dwelling.Type = sold[dice.Next(sold.Count)];
                }
                dwellings.Add(dwelling);
            }
            List<Dwelling> homes = dwellings.FindAll(dwelling => !dwelling.IsVacant);
            if (homes.Count == 0) return;
            // Les passants d'abord, chacun dans une maison différente tant qu'il en reste.
            int next = dice.Next(homes.Count);
            foreach (Passer walk in Passers.Of(commune)) Settle(homes[next++ % homes.Count], walk.Seed, walk);
            foreach (Dwelling home in homes)
                if (home.People.Count == 0) Settle(home, dice.Next(), null);
        }

        static void Settle(Dwelling home, int seed, Passer walk) => home.People.Add(new Citizen { Person = Person(Prefix + seed), Seed = seed, Walk = walk, Home = home });
    }
}
