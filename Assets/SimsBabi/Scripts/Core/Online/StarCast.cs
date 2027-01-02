using System;
using System.Collections.Generic;
using System.Globalization;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les stars du jeu : douze personnages inventés qui sortent des œuvres tout seuls, pour qu'il y ait toujours quelque chose à voir.
    /// Tout se calcule d'après l'heure commune du jeu : rien à sauvegarder, et la même histoire pour tout le monde. Aucun vrai artiste, aucun vrai titre.
    /// </summary>
    public static class StarCast
    {
        const string Prefix = "star-";
        const double Day = GameClock.MinutesPerDay;

        /// <summary>Ce qu'une star fait : son métier, le nom de ce qu'elle sort, l'unité que l'on compte, et combien en fait un bon accueil.</summary>
        sealed class Craft
        {
            public string Kind, Unit;
            public int Usual;
        }

        sealed class Star
        {
            public string Name, Trade, Words;
            public Craft Craft;

            /// <summary>Ses genres, et ses titres à lui : personne d'autre ne les reprend.</summary>
            public string[] Styles, Titles;
            public byte Sex, Skin, Hair, Top, Color;

            /// <summary>Notoriété et image de tous les jours, puis journées de jeu entre deux sorties.</summary>
            public float Fame, Image;
            public int Every;
        }

        static readonly Craft Book = new Craft { Kind = "Livre", Unit = "exemplaires", Usual = 1600 };
        static readonly Craft Canvas = new Craft { Kind = "Toile", Unit = "", Usual = 0 };
        static readonly Craft Song = new Craft { Kind = "Single", Unit = "écoutes", Usual = 180000 };
        static readonly Craft Film = new Craft { Kind = "Film", Unit = "entrées", Usual = 9000 };
        static readonly Craft Show = new Craft { Kind = "Spectacle", Unit = "spectateurs", Usual = 2200 };
        static readonly Craft Video = new Craft { Kind = "Vidéo", Unit = "vues", Usual = 240000 };

        static readonly Star[] Cast =
        {
            new Star { Name = "Kpango Flow", Trade = "Rappeur", Craft = Song, Sex = 1, Skin = 3, Hair = 1, Top = 3, Color = 0, Fame = 84f, Image = 18f, Every = 41, Words = "Né à Abobo, il rappe plus vite que les gbakas ne roulent.",
                Styles = new[] { "Rap ivoire" }, Titles = new[] { "Monnaie dehors", "Zéro délestage", "Mon gbaka est plein", "Appelle-moi patron", "Dernier arrêt", "Je viens d'en bas", "Pas de crédit", "Le quartier chauffe" } },
            new Star { Name = "Lunaya Zo", Trade = "Chanteuse", Craft = Song, Sex = 0, Skin = 2, Hair = 3, Top = 2, Color = 1, Fame = 91f, Image = 55f, Every = 47, Words = "Sa voix a commencé dans la chorale du quartier.",
                Styles = new[] { "Afro", "Zouglou" }, Titles = new[] { "Dimanche à Bassam", "On est ensemble", "Maman a prié", "Reste encore", "La lagune écoute", "Mes tresses au vent", "Si tu m'aimes, viens", "Une chanson pour Tantie" } },
            new Star { Name = "Tonton Bissap", Trade = "Humoriste", Craft = Show, Sex = 1, Skin = 2, Hair = 0, Top = 4, Color = 4, Fame = 66f, Image = 48f, Every = 53, Words = "Il raconte sa belle-famille. Elle ne lui parle plus.",
                Styles = new[] { "Humour" }, Titles = new[] { "Je suis en route", "Le réseau est parti", "Parle-moi bien", "Monnaie, patron ?", "C'est le chauffeur qui a dit", "On dit quoi ?", "Ma belle-famille, tome 1", "Le mouton de trop" } },
            new Star { Name = "Ayoka Silué-Brou", Trade = "Romancière", Craft = Book, Sex = 0, Skin = 3, Hair = 5, Top = 1, Color = 6, Fame = 57f, Image = 40f, Every = 61, Words = "Elle écrit la nuit, pendant que la ville dort.",
                Styles = new[] { "Roman", "Conte" }, Titles = new[] { "La pluie connaît mon nom", "Une chaise pour deux", "Ma grand-mère et le satellite", "L'été des coupures", "Trop de sel", "La fille du passeur", "Ce que dit le baobab", "Deux rues plus loin" } },
            new Star { Name = "Grégoire Tapé-Loba", Trade = "Réalisateur", Craft = Film, Sex = 1, Skin = 1, Hair = 2, Top = 1, Color = 3, Fame = 63f, Image = 8f, Every = 67, Words = "Il crie « Action ! » même au restaurant.",
                Styles = new[] { "Drame", "Policier" }, Titles = new[] { "Commissariat du 42e", "Embouteillage", "Le fils du transporteur", "La nuit du port", "Silence, on loue", "Le dernier wagon", "Témoin numéro 3", "Sous le troisième pont" } },
            new Star { Name = "Mahi Koulango", Trade = "Actrice", Craft = Film, Sex = 0, Skin = 1, Hair = 1, Top = 5, Color = 2, Fame = 78f, Image = 32f, Every = 71, Words = "Elle pleure sur commande, et rit sans prévenir.",
                Styles = new[] { "Comédie", "Drame" }, Titles = new[] { "Le mariage de trop", "La dot", "Ma belle-mère est là", "Tout Yopougon le sait", "Un patron à marier", "La coiffeuse", "Trois sœurs et un taxi", "Demain, je démissionne" } },
            new Star { Name = "Zagba Couleur", Trade = "Peintre", Craft = Canvas, Sex = 1, Skin = 3, Hair = 4, Top = 2, Color = 5, Fame = 41f, Image = 25f, Every = 43, Words = "Il peint sur tout, même sur ses chaussures.",
                Styles = new[] { "Abstrait", "Ville" }, Titles = new[] { "Tôle ondulée", "Gbaka jaune", "Le rire bleu", "Chaussures neuves", "Feu rouge, feu vert", "Mur qui parle", "Vingt-sept klaxons", "Sans titre, mais avec amour" } },
            new Star { Name = "Nanan Bogolo", Trade = "Peintre", Craft = Canvas, Sex = 0, Skin = 2, Hair = 6, Top = 3, Color = 7, Fame = 69f, Image = 30f, Every = 59, Words = "Ses toiles sont parties jusqu'à l'autre bout du monde.",
                Styles = new[] { "Marché", "Portrait" }, Titles = new[] { "La reine du piment", "Le poids du pagne", "Trois heures du matin", "Pluie sur Adjamé", "Celle qui attend", "Le silence des balances", "Mains de ma mère", "Poussière d'or" } },
            new Star { Name = "Fifi Vlop", Trade = "Influenceuse", Craft = Video, Sex = 0, Skin = 1, Hair = 2, Top = 5, Color = 1, Fame = 52f, Image = -14f, Every = 29, Words = "Elle filme son petit déjeuner avant de le manger.",
                Styles = new[] { "Vie de tous les jours", "Mode" }, Titles = new[] { "24 heures avec 1 000 F", "J'ai cuisiné pour tout l'immeuble", "Ma garde-robe en pagne", "Je prends le bateau-bus", "Je réponds à vos questions", "Visite de mon studio", "Mon petit déjeuner, partie 48", "J'ai dit oui à tout le monde" } },
            new Star { Name = "Yacé Deux-Pas", Trade = "Danseur", Craft = Video, Sex = 1, Skin = 2, Hair = 3, Top = 0, Color = 6, Fame = 36f, Image = 42f, Every = 37, Words = "Il a appris à danser en attendant le bus.",
                Styles = new[] { "Danse" }, Titles = new[] { "Le pas que tout le monde rate", "Danse à la gare", "Battle au marché", "Apprends ça en une minute", "Même ma grand-mère danse", "Dix quartiers, dix pas", "La chorégraphie du bus", "Pieds nus sur le sable" } },
            new Star { Name = "Beat Alloco", Trade = "Beatmaker", Craft = Song, Sex = 1, Skin = 1, Hair = 0, Top = 4, Color = 2, Fame = 29f, Image = 15f, Every = 31, Words = "Il fait des rythmes avec le bruit de l'huile chaude.",
                Styles = new[] { "Coupé-décalé", "Afro" }, Titles = new[] { "Décale encore", "Attiéké caviar", "Faut pas bouder", "Climatisé", "Tantie a validé", "Huile chaude", "Basse de minuit", "Ça frit" } },
            new Star { Name = "Ettia Gnamba", Trade = "Écrivain", Craft = Book, Sex = 1, Skin = 2, Hair = 4, Top = 1, Color = 0, Fame = 24f, Image = -22f, Every = 49, Words = "Il répond à toutes les critiques. Toutes.",
                Styles = new[] { "Policier", "Roman" }, Titles = new[] { "Le taxi de 3 heures", "Les griots du béton", "Le voisin du douzième", "Personne n'a rien vu", "J'avais raison", "La valise du gardien", "Réponse à mes critiques", "L'ascenseur ne répond plus" } }
        };

        public static int Count => Cast.Length;
        public static string IdOf(int rank) => Prefix + rank;
        public static bool Is(string id) => RankOf(id) >= 0;

        static int RankOf(string id) => id != null && id.StartsWith(Prefix, StringComparison.Ordinal) && int.TryParse(id.Substring(Prefix.Length), out int rank) && rank >= 0 && rank < Cast.Length ? rank : -1;

        /// <summary>Un tirage de 0 à 1 qui ne change jamais pour la même sortie.</summary>
        static double Roll(int star, long release, int salt)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (long part in new[] { star, release, salt })
                {
                    hash = (hash ^ (uint)part) * 16777619;
                    hash ^= hash >> 13;
                    hash *= 0x5bd1e995;
                    hash ^= hash >> 15;
                }
                return hash / (double)uint.MaxValue;
            }
        }

        static double OutAt(int star, long release) => (release * Cast[star].Every + star * 7 % Cast[star].Every) * Day + (9 + star % 4 * 3) * 60.0;
        static long LastBefore(int star, double now) => (long)Math.Floor((now - OutAt(star, 0)) / (Cast[star].Every * Day));
        static Reception DrawOf(int star, long release) => Arts.Draw(0.35f + Cast[star].Fame / 200f, Math.Min(0.9999, Roll(star, release, 1)));

        static StarWork WorkOf(int star, long release, double now)
        {
            Star one = Cast[star];
            double at = OutAt(star, release), days = (now - at) / Day;
            Reception reception = DrawOf(star, release);
            bool isKnown = days >= Arts.VerdictDay;
            string count = "";
            if (days >= 1 && one.Craft.Usual > 0)
            {
                double[] factors = { 0, 0.2, 0.6, 1, 2.6, 6 };
                double all = one.Craft.Usual * factors[(int)reception] * (0.5 + one.Fame / 100) * (0.8 + 0.4 * Roll(star, release, 2)), share = Math.Min(1, days / Arts.SellDays);
                count = $"{Round(all * share).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ')} {one.Craft.Unit}";
            }
            int titles = one.Titles.Length;
            return new StarWork
            {
                StarId = IdOf(star), StarName = one.Name, Kind = one.Craft.Kind, Style = one.Styles[(int)(Roll(star, release, 3) * one.Styles.Length) % one.Styles.Length],
                Title = one.Titles[(int)(release % titles + titles) % titles], At = at, Count = count, Reception = isKnown ? reception : Reception.Unknown
            };
        }

        static long Round(double count) => count < 100 ? (long)count : (long)(count / 10) * 10;

        /// <summary>Sa notoriété du moment : celle de tous les jours, et l'effet de ses quatre dernières sorties.</summary>
        static StarRow RowOf(int star, double now)
        {
            Star one = Cast[star];
            float[] gains = { 0f, -4f, -1f, 1f, 4f, 7f }, likings = { 0f, -14f, -2f, 4f, 10f, 16f };
            float fame = one.Fame, image = one.Image;
            long last = LastBefore(star, now - Arts.VerdictDay * Day);
            for (long release = last; release > last - 4; release--)
            {
                int kind = (int)DrawOf(star, release);
                fame += gains[kind];
                image += likings[kind];
            }
            return new StarRow
            {
                Id = IdOf(star), Name = one.Name, Trade = one.Trade, Fame = Math.Max(2f, Math.Min(Fame.Most, fame)), Image = Math.Max(-Fame.MostImage, Math.Min(Fame.MostImage, image)),
                Look = new PlayerLook
                {
                    Sex = one.Sex, Skin = one.Skin, Hair = one.Hair, HairColor = (byte)(star % 3), Top = one.Top, TopColor = one.Color, Bottom = (byte)(star % 4), BottomColor = (byte)(star % 6),
                    Height = (byte)(162 + star * 5 % 22), Weight = (byte)(58 + star * 7 % 24)
                }
            };
        }

        public static IEnumerable<StarRow> Rows(double now)
        {
            for (int star = 0; star < Cast.Length; star++) yield return RowOf(star, now);
        }

        /// <summary>Tout ce qui est sorti depuis ce nombre de journées de jeu.</summary>
        public static IEnumerable<StarWork> Since(double now, int days)
        {
            for (int star = 0; star < Cast.Length; star++)
                for (long release = LastBefore(star, now); OutAt(star, release) >= now - days * Day; release--) yield return WorkOf(star, release, now);
        }

        /// <summary>La prochaine sortie de chacun, si elle est assez proche.</summary>
        public static IEnumerable<StarWork> Soon(double now, int days)
        {
            for (int star = 0; star < Cast.Length; star++)
            {
                long next = LastBefore(star, now) + 1;
                if (OutAt(star, next) <= now + days * Day) yield return WorkOf(star, next, now);
            }
        }

        /// <summary>Sa fiche, ou null si ce n'est pas une star du jeu.</summary>
        public static StarCard CardOf(string id, double now)
        {
            int star = RankOf(id);
            if (star < 0) return null;
            var card = new StarCard { Star = RowOf(star, now), Words = Cast[star].Words };
            long last = LastBefore(star, now);
            for (long release = last; release > last - StarCard.Shown; release--) card.Works.Add(WorkOf(star, release, now));
            return card;
        }
    }
}
