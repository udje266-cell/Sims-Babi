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
            public string[] Styles, Titles;
        }

        sealed class Star
        {
            public string Name, Trade, Words;
            public Craft Craft;
            public byte Sex, Skin, Hair, Top, Color;

            /// <summary>Notoriété et image de tous les jours, puis journées de jeu entre deux sorties.</summary>
            public float Fame, Image;
            public int Every;
        }

        static readonly Craft Book = new Craft
        {
            Kind = "Livre", Unit = "exemplaires", Usual = 1600, Styles = new[] { "Roman", "Policier", "Conte" },
            Titles = new[] { "La pluie connaît mon nom", "Le taxi de minuit", "Une chaise pour deux", "Les griots du béton", "Trop de sel", "Le voisin du douzième", "L'été des coupures", "Ma grand-mère et le satellite" }
        };
        static readonly Craft Canvas = new Craft
        {
            Kind = "Toile", Unit = "", Usual = 0, Styles = new[] { "Abstrait", "Marché", "Portrait" },
            Titles = new[] { "Trois heures du matin", "La reine du piment", "Tôle ondulée", "Le poids du pagne", "Gbaka jaune", "Sans titre, mais avec amour", "Pluie sur Adjamé", "Le rire bleu" }
        };
        static readonly Craft Song = new Craft
        {
            Kind = "Single", Unit = "écoutes", Usual = 180000, Styles = new[] { "Rap ivoire", "Coupé-décalé", "Zouglou", "Afro" },
            Titles = new[] { "Monnaie dehors", "Faut pas bouder", "Décale encore", "Climatisé", "Tantie a validé", "Zéro délestage", "Mon gbaka est plein", "Dimanche à Bassam", "On est ensemble", "Attiéké caviar" }
        };
        static readonly Craft Film = new Craft
        {
            Kind = "Film", Unit = "entrées", Usual = 9000, Styles = new[] { "Comédie", "Drame", "Policier" },
            Titles = new[] { "Le mariage de trop", "Commissariat du 42e", "La dot", "Embouteillage", "Le fils du transporteur", "Tout Yopougon le sait", "Ma belle-mère est là", "Silence, on loue" }
        };
        static readonly Craft Show = new Craft
        {
            Kind = "Spectacle", Unit = "spectateurs", Usual = 2200, Styles = new[] { "Humour" },
            Titles = new[] { "Je suis en route", "Le réseau est parti", "Parle-moi bien", "Monnaie, patron ?", "C'est le chauffeur qui a dit", "On dit quoi ?" }
        };
        static readonly Craft Video = new Craft
        {
            Kind = "Vidéo", Unit = "vues", Usual = 240000, Styles = new[] { "Danse", "Vie de tous les jours", "Mode" },
            Titles = new[] { "24 heures avec 1 000 F", "J'ai cuisiné pour tout l'immeuble", "Le pas que tout le monde rate", "Ma garde-robe en pagne", "Je prends le bateau-bus", "Danse à la gare" }
        };

        static readonly Star[] Cast =
        {
            new Star { Name = "Kpango Flow", Trade = "Rappeur", Craft = Song, Sex = 1, Skin = 3, Hair = 1, Top = 3, Color = 0, Fame = 84f, Image = 18f, Every = 41, Words = "Né à Abobo, il rappe plus vite que les gbakas ne roulent." },
            new Star { Name = "Lunaya Zo", Trade = "Chanteuse", Craft = Song, Sex = 0, Skin = 2, Hair = 3, Top = 2, Color = 1, Fame = 91f, Image = 55f, Every = 47, Words = "Sa voix a commencé dans la chorale du quartier." },
            new Star { Name = "Tonton Bissap", Trade = "Humoriste", Craft = Show, Sex = 1, Skin = 2, Hair = 0, Top = 4, Color = 4, Fame = 66f, Image = 48f, Every = 53, Words = "Il raconte sa belle-famille. Elle ne lui parle plus." },
            new Star { Name = "Ayoka Silué-Brou", Trade = "Romancière", Craft = Book, Sex = 0, Skin = 3, Hair = 5, Top = 1, Color = 6, Fame = 57f, Image = 40f, Every = 61, Words = "Elle écrit la nuit, pendant que la ville dort." },
            new Star { Name = "Grégoire Tapé-Loba", Trade = "Réalisateur", Craft = Film, Sex = 1, Skin = 1, Hair = 2, Top = 1, Color = 3, Fame = 63f, Image = 8f, Every = 67, Words = "Il crie « Action ! » même au restaurant." },
            new Star { Name = "Mahi Koulango", Trade = "Actrice", Craft = Film, Sex = 0, Skin = 1, Hair = 1, Top = 5, Color = 2, Fame = 78f, Image = 32f, Every = 71, Words = "Elle pleure sur commande, et rit sans prévenir." },
            new Star { Name = "Zagba Couleur", Trade = "Peintre", Craft = Canvas, Sex = 1, Skin = 3, Hair = 4, Top = 2, Color = 5, Fame = 41f, Image = 25f, Every = 43, Words = "Il peint sur tout, même sur ses chaussures." },
            new Star { Name = "Nanan Bogolo", Trade = "Peintre", Craft = Canvas, Sex = 0, Skin = 2, Hair = 6, Top = 3, Color = 7, Fame = 69f, Image = 30f, Every = 59, Words = "Ses toiles sont parties jusqu'à l'autre bout du monde." },
            new Star { Name = "Fifi Vlop", Trade = "Influenceuse", Craft = Video, Sex = 0, Skin = 1, Hair = 2, Top = 5, Color = 1, Fame = 52f, Image = -14f, Every = 29, Words = "Elle filme son petit déjeuner avant de le manger." },
            new Star { Name = "Yacé Deux-Pas", Trade = "Danseur", Craft = Video, Sex = 1, Skin = 2, Hair = 3, Top = 0, Color = 6, Fame = 36f, Image = 42f, Every = 37, Words = "Il a appris à danser en attendant le bus." },
            new Star { Name = "Beat Alloco", Trade = "Beatmaker", Craft = Song, Sex = 1, Skin = 1, Hair = 0, Top = 4, Color = 2, Fame = 29f, Image = 15f, Every = 31, Words = "Il fait des rythmes avec le bruit de l'huile chaude." },
            new Star { Name = "Ettia Gnamba", Trade = "Écrivain", Craft = Book, Sex = 1, Skin = 2, Hair = 4, Top = 1, Color = 0, Fame = 24f, Image = -22f, Every = 49, Words = "Il répond à toutes les critiques. Toutes." }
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
            int titles = one.Craft.Titles.Length, first = star * 3;
            return new StarWork
            {
                StarId = IdOf(star), StarName = one.Name, Kind = one.Craft.Kind, Style = one.Craft.Styles[(int)(Roll(star, release, 3) * one.Craft.Styles.Length) % one.Craft.Styles.Length],
                Title = one.Craft.Titles[(int)((first + release) % titles + titles) % titles], At = at, Count = count, Reception = isKnown ? reception : Reception.Unknown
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
