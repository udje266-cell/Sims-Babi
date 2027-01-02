using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les métiers d'art faits chez soi et UriStar. Les règles sont dans Core/Arts.cs et Core/Fame.cs, les stars du jeu dans Core/Online/StarCast.cs.
    /// Le registre des joueurs connus se déduit des comptes : il n'est écrit nulle part ailleurs.
    /// </summary>
    public sealed partial class GameServer
    {
        const float MailboxMeters = 6f;
        const int StarNewsDays = 72, StarSoonDays = 30, StarSoonShown = 8;

        sealed class PlayerStar
        {
            public StarRow Row;
            public List<StarWork> Works, Soon;
            public List<BeatOffer> Beats;
        }

        readonly Dictionary<string, PlayerStar> playerStars = new Dictionary<string, PlayerStar>();

        void LoadStar(Account account)
        {
            if (account.Life != null) NoteStar(account, account.Life.arts);
        }

        void NoteStar(Account account) => NoteStar(account, account.World.Save().arts);

        void NoteStar(Account account, ArtsState arts)
        {
            List<Work> shown = arts?.works == null ? new List<Work>() : arts.works.Where(work => work.outAt >= 0 && (work.stage == WorkStage.Out || work.stage == WorkStage.Done)).ToList();
            if (arts == null || shown.Count == 0 && Fame.StarsOf(arts.fame) == 0)
            {
                playerStars.Remove(account.Id);
                return;
            }
            var star = new PlayerStar
            {
                Row = new StarRow { Id = account.Id, Name = account.Name, Trade = arts.trade is { Length: > 0 } trade ? trade : shown.Count(work => work.art == Art.Painting) * 2 > shown.Count ? "Peinture" : "Écriture", Look = account.Look, Fame = arts.fame, Image = arts.image, IsPlayer = true },
                Works = shown.OrderByDescending(work => work.outAt).Select(work => Show(account, work)).ToList(), Soon = new List<StarWork>(),
                Beats = shown.Where(work => work.art == Art.Beat && work.stage == WorkStage.Out && work.outlet == Outlet.PlayersMarket).Select(work => new BeatOffer
                {
                    MakerId = account.Id, MakerName = account.Name, Title = work.title, Style = work.Kind.StyleOf(work), Words = Arts.QualityOf(work), Id = work.id, Price = work.price, Groove = work.groove, Tempo = work.style
                }).ToList()
            };
            if (arts.opensAt >= 0)
                star.Soon.Add(new StarWork { StarId = account.Id, StarName = account.Name, Kind = "Vernissage", Title = Outlet.Find("galerie").Name, At = arts.opensAt });
            playerStars[account.Id] = star;
        }

        static StarWork Show(Account account, Work work) => new StarWork
        {
            StarId = account.Id, StarName = account.Name, Kind = work.Kind.Name, Style = work.Kind.StyleOf(work), Title = work.title, About = work.about, At = work.outAt, Reception = work.Seen,
            Count = !work.Kind.IsReleased ? work.Kind.IsStaged ? "" : work.stage == WorkStage.Done ? "Vendue" : $"En vente, {Francs.Of(work.price)}" : work.sold > 0 ? $"{Arts.Count(work.sold)} {work.Kind.Unit}" : ""
        };

        // ---------------------------------------------------------------- Demandes

        /// <summary>Traite une demande d'artiste ou d'UriStar. Faux si l'action n'en est pas une.</summary>
        bool ApplyArts(Player player, ClientAction action)
        {
            Account me = player.Account;
            Arts arts = me.World.Arts;
            string problem;
            switch (action.Kind)
            {
                case ActionKind.StartWork:
                    problem = StartArt(player, action);
                    break;
                case ActionKind.DropWork:
                    problem = arts.Drop(action.Value);
                    break;
                case ActionKind.SendWork:
                    problem = player.Instance != null && arts.Find(action.Value)?.art == Art.Book ? "Ton ordinateur est à la maison." : arts.Send(action.Value, action.Text, false);
                    break;
                case ActionKind.PostWork:
                    problem = IsAtMailbox(player) ? arts.Send(action.Value, action.Text, true) : "Va devant ta boîte aux lettres.";
                    break;
                case ActionKind.AskStars:
                case ActionKind.SeeStar:
                    problem = !me.World.Phone.IsSmart || !me.World.Phone.HasSim ? "Il faut un téléphone à applications et une puce." : null;
                    if (problem != null) break;
                    if (action.Kind == ActionKind.AskStars) SendStars(player);
                    else SendStarCard(player, action.Text);
                    break;
                case ActionKind.StartShow: problem = StartShow(player, action.Text, action.Value); break;
                case ActionKind.PlayShow: problem = PlayShow(player, action.Value); break;
                case ActionKind.JoinShoot: problem = JoinShoot(player, action.Text); break;
                case ActionKind.WatchStar: problem = WatchStar(player, action.Text); break;
                case ActionKind.BuyBeat: problem = BuyBeat(player, action.Text, action.Value); break;
                case ActionKind.SeeFilm: problem = SeeFilm(player, action.Text); break;
                default: return false;
            }
            if (problem != null) player.Notify(problem);
            return true;
        }

        string StartArt(Player player, ClientAction action)
        {
            (Art art, int style, int size) = Protocol.DecodeWork(action.Value);
            string[] words = action.Text.Split('\n', 3);
            int extra = words.Length > 1 && int.TryParse(words[1], out int told) ? told : 0;
            string title = words[0].Trim(), about = words.Length > 2 ? words[2].Replace('\n', ' ').Replace('\r', ' ').Trim() : "";
            // Celui qui n'écrit pas librement choisit un titre de la liste.
            if (!MayWrite(player.Account))
            {
                if (!ArtKind.Of(art).Titles.Contains(title)) return "Choisis un titre de la liste.";
                about = "";
            }
            if (title.Length < Arts.MinTitle || title.Length > Arts.MaxTitle) return $"Le titre compte de {Arts.MinTitle} à {Arts.MaxTitle} signes.";
            if (!title.All(c => IsNameSign(c) || ",?:«»()".Contains(c)) || !title.Any(char.IsLetterOrDigit)) return "Le titre ne prend que des lettres, des chiffres et des espaces.";
            if (IsRude(title)) return "Ce titre n'est pas permis.";
            if (about.Length > Arts.MaxAbout) about = about[..Arts.MaxAbout];
            if (about.Any(char.IsControl) || IsRude(about)) return "Cette description n'est pas permise.";
            return player.Account.World.Arts.Start(art, style, size, title, about, art == Art.Beat ? extra : 0, art == Art.Song ? extra : 0);
        }

        bool IsRude(string text) => filter.Clean(text) != text || filter.IsForbidden(text) || text.Split(' ', '\'', '’', '-', '&', '.', '!', ',', '?', ':').Any(filter.IsForbidden);

        /// <summary>Dans sa rue, à quelques pas de sa porte : là où est sa boîte aux lettres.</summary>
        bool IsAtMailbox(Player player)
        {
            World world = player.Account.World;
            if (player.Instance == null || player.Car != null || !world.HasHome || world.IsStaying || player.District.Commune.Id != world.StreetId) return false;
            MapPoint door = player.Plot >= 0 ? Plots.Of(StreetMap.Of(world.StreetId))[player.Plot].Door : Doors.HomeOf(world, player.Account.Id);
            return StreetMap.Distance(PlaceOf(player.Walk), door) <= MailboxMeters;
        }

        // ---------------------------------------------------------------- UriStar

        /// <summary>On ne montre jamais quelqu'un à celui qui l'a bloqué, ni l'inverse.</summary>
        bool MaySeeStar(Account me, string id) => id == me.Id || store.Find(id) is { } other && !me.Blocked.Contains(id) && !other.Blocked.Contains(me.Id);

        void SendStars(Player player)
        {
            Account me = player.Account;
            double now = me.World.Clock.TotalMinutes;
            List<PlayerStar> known = playerStars.Where(pair => MaySeeStar(me, pair.Key)).Select(pair => pair.Value).ToList();
            List<StarRow> rows = known.Where(star => star.Row.Stars > 0).Select(star => star.Row).Concat(StarCast.Rows(now)).OrderByDescending(row => row.Fame).ToList();
            var view = new StarsView
            {
                News = known.SelectMany(star => star.Works).Where(work => now - work.At <= StarNewsDays * GameClock.MinutesPerDay).Concat(StarCast.Since(now, StarNewsDays)).OrderByDescending(work => work.At).Take(StarsView.Shown).ToList(),
                Soon = known.SelectMany(star => star.Soon).Where(work => work.At > now).Concat(StarCast.Soon(now, StarSoonDays)).OrderBy(work => work.At).Take(StarSoonShown).ToList(),
                Ranking = rows.Take(StarsView.Ranked).ToList(), MyRank = rows.FindIndex(row => row.Id == me.Id) + 1,
                Live = LiveFor(me), Beats = known.Where(star => star.Row.Id != me.Id).SelectMany(star => star.Beats).OrderBy(beat => beat.Price).Take(StarsView.Shown).ToList(), Films = FilmsFor(me, now)
            };
            var packet = new PacketWriter(ServerMessage.Stars);
            view.Write(packet);
            player.Send(packet);
        }

        void SendStarCard(Player player, string id)
        {
            StarCard card = StarCast.CardOf(id, player.Account.World.Clock.TotalMinutes);
            if (card == null && playerStars.TryGetValue(id, out PlayerStar star) && MaySeeStar(player.Account, id))
                card = new StarCard { Star = star.Row, Words = Fame.TitleOf(star.Row.Stars), Works = star.Works.Take(StarCard.Shown).ToList() };
            if (card == null) return;
            var packet = new PacketWriter(ServerMessage.StarCard);
            card.Write(packet);
            player.Send(packet);
        }
    }
}
