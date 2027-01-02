using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Une prestation en cours chez un joueur. Elle ne s'enregistre pas : s'il part, elle se termine.</summary>
    public sealed class StageRun
    {
        public ShowKind Kind;
        public ShowRun Run;
        public int WorkId;
        public string Title = "";

        /// <summary>Fin du moment, en vraie heure.</summary>
        public long Until;

        /// <summary>Ses amis qui jouent dans le film.</summary>
        public readonly List<Partner> Partners = new List<Partner>();

        /// <summary>Au cinéma : à qui est le film que l'on regarde.</summary>
        public string FilmOwner = "";
    }

    /// <summary>
    /// Les prestations en personne : concerts, sketchs, tournages, matchs… Les règles et les textes sont dans Core/Shows.cs et Core/ShowMoments.cs.
    /// On y va d'un geste depuis UriStar ; les autres peuvent venir regarder, et un ami peut jouer dans un film.
    /// </summary>
    public sealed partial class GameServer
    {
        const int FilmDays = 24, FilmsShown = 6;
        const float WatchFun = 12f;

        /// <summary>Les parts à verser : on n'ouvre pas la partie d'un autre pendant que l'on écrit la sienne.</summary>
        readonly Queue<(string Id, int Amount, float Fame, string Text)> shares = new Queue<(string, int, float, string)>();

        void ListenArts(Account account) => account.World.Arts.OnShare = (id, amount, fame, text) => shares.Enqueue((id, amount, fame, text));

        string WhyCannotGoPlay(Player player)
        {
            World world = player.Account.World;
            if (!world.Phone.IsSmart || !world.Phone.HasSim) return "Il faut un téléphone à applications et une puce.";
            return world.Law.IsJailed || world.Hospital.IsWakingUp ? "Pas maintenant." : player.IsChased ? "Pas maintenant : la police te suit." : player.Car != null ? "Descends d'abord de voiture."
                : TripOf(player) != null ? "Termine d'abord ta course ou ta commande en cours." : player.Shift != null || player.HasPost ? "Finis d'abord ton service." : player.Stage != null ? "Finis d'abord ta prestation." : null;
        }

        string StartShow(Player player, string id, int workId)
        {
            ShowKind kind = ShowKind.All.FirstOrDefault(one => one.Id == id);
            Arts arts = player.Account.World.Arts;
            Work work = arts.Find(workId);
            string problem = WhyCannotGoPlay(player) ?? arts.BeginShow(kind, work);
            if (problem != null) return problem;
            Perform(player, kind, kind.Art != null ? work : null);
            NoteStar(player.Account);
            return null;
        }

        /// <summary>Il arrive sur sa marque, et le premier moment s'affiche.</summary>
        StageRun Perform(Player player, ShowKind kind, Work work, string title = "")
        {
            StreetMap plan = StreetMap.Of(kind.Plan);
            List<StreetPlace> marks = plan.Places.Where(place => place.Task?.Id == kind.Mark).ToList();
            District district = DistrictOf(kind.Plan);
            // La première place libre ; à défaut, on se serre.
            StreetPlace mark = marks.FirstOrDefault(place => !district.Instances.SelectMany(instance => instance.Players).Any(other => other != player && other.Stage != null && StreetMap.Distance(PlaceOf(other.Walk), place.Entrance) < 1f)) ?? marks[0];
            GoTo(player, kind.Plan, mark.Entrance);
            var stage = new StageRun { Kind = kind, Run = new ShowRun(kind, new Random(NewSeed())), WorkId = work?.id ?? 0, Title = work?.title ?? title };
            player.Stage = stage;
            StandOnMark(player);
            NextMoment(player);
            return stage;
        }

        void StandOnMark(Player player)
        {
            player.Doing = WorkTask.Find(player.Stage.Kind.Mark).Number;
            player.DoingUntil = long.MaxValue;
            ShowToAll(player);
        }

        void NextMoment(Player player)
        {
            StageRun stage = player.Stage;
            stage.Until = Now + ShowRun.Seconds * 1000L;
            SendShow(player, stage, "");
        }

        static void SendShow(Player player, StageRun stage, string result)
        {
            ShowRun run = stage.Run;
            var packet = new PacketWriter(ServerMessage.Show);
            new ShowState
            {
                KindId = stage.Kind.Id, Title = stage.Title, Text = run.Text, Result = result, Answers = new[] { run.AnswerAt(0), run.AnswerAt(1), run.AnswerAt(2) },
                Step = run.Step, Count = run.Count, Seconds = ShowRun.Seconds, Mood = (int)(run.Score * 100f), Last = run.Last < 0 ? 3 : run.Last
            }.Write(packet);
            player.Send(packet);
        }

        string PlayShow(Player player, int answer)
        {
            StageRun stage = player.Stage;
            if (stage == null) return null;
            if (answer < 0)
            {
                EndStage(player);
                return null;
            }
            stage.Run.Play(answer);
            if (stage.Run.IsOver) EndStage(player);
            else NextMoment(player);
            return null;
        }

        /// <summary>Le rideau tombe : ce qui a été joué compte, et ceux qui regardaient ont passé un bon moment.</summary>
        void EndStage(Player player)
        {
            StageRun stage = player.Stage;
            if (stage == null) return;
            player.Stage = null;
            Account me = player.Account;
            float played = stage.Run.FinalScore;
            string text;
            if (stage.Kind == ShowKind.Cinema) text = EndFilm(me, stage, played);
            else
            {
                text = me.World.Arts.EndShow(stage.Kind, me.World.Arts.Find(stage.WorkId), played, stage.Partners).Text;
                if (player.Instance != null)
                    foreach (Player other in player.Instance.Players)
                        if (other != player && other.Stage == null && CanSee(player, other)) other.Account.World.Player.Needs[NeedType.Fun] += WatchFun;
            }
            SendShow(player, stage, text);
            player.Doing = 0;
            if (player.Instance != null) ShowToAll(player);
            NoteStar(me);
            Save(me);
        }

        void TickStages(long now)
        {
            foreach (Player player in players.Values.Where(player => player.Stage != null && now >= player.Stage.Until).ToList()) PlayShow(player, ShowRun.Answers);
            while (shares.Count > 0)
            {
                (string id, int amount, float fame, string text) = shares.Dequeue();
                if (store.Find(id) is not { } account) continue;
                TryWith(account, world => world.Arts.Receive(amount, fame, text));
                NoteStar(account, account.World != null ? account.World.Save().arts : account.Life?.arts);
            }
        }

        // ---------------------------------------------------------------- À plusieurs

        List<LiveShow> LiveFor(Account me) => players.Values.Where(player => player.Stage != null && player.Stage.Kind != ShowKind.Cinema && player.Account.Id != me.Id && MaySeeStar(me, player.Account.Id)).Take(StarsView.Shown)
            .Select(player => new LiveShow { StarId = player.Account.Id, StarName = player.Account.Name, Show = player.Stage.Kind.Name, Title = player.Stage.Title, CanJoin = CanJoin(me, player) }).ToList();

        static bool CanJoin(Account me, Player director) => director.Stage is { } stage && stage.Kind.Genre == ShowGenre.Shoot && stage.Partners.Count < Arts.MostPartners && director.Account.Friends.Contains(me.Id) && !stage.Partners.Exists(one => one.id == me.Id);

        string JoinShoot(Player player, string id)
        {
            Player director = players.GetValueOrDefault(id);
            if (director == null || director == player || !CanJoin(player.Account, director)) return "Ce tournage est complet ou terminé.";
            if (WhyCannotGoPlay(player) is { } problem) return problem;
            if (player.Account.World.Player.Needs[NeedType.Energy] < 15f) return "Tu es trop fatigué. Repose-toi d'abord.";
            StageRun film = director.Stage;
            film.Partners.Add(new Partner { id = player.Account.Id, name = player.Account.Name, percent = Arts.CastPercent });
            Perform(player, ShowKind.Friend, null, film.Title);
            director.Notify($"{player.Account.Name} joue dans ton film.");
            player.Notify($"Tu joues dans « {film.Title} » : {Arts.CastPercent} % des entrées seront pour toi.");
            return null;
        }

        string WatchStar(Player player, string id)
        {
            Player star = players.GetValueOrDefault(id);
            if (star?.Stage == null || star.Instance == null || star == player || !MaySeeStar(player.Account, id)) return "C'est déjà fini.";
            if (WhyCannotGoPlay(player) is { } problem) return problem;
            District district = star.District;
            Instance instance = star.Instance;
            Leave(player);
            Enter(player, district, instance);
            SendPlace(player);
            player.Notify($"Tu regardes {star.Account.Name}.");
            return null;
        }

        string BuyBeat(Player player, string makerId, int id)
        {
            Account me = player.Account;
            if (makerId == me.Id || store.Find(makerId) is not { } maker || !MaySeeStar(me, makerId) || !playerStars.TryGetValue(makerId, out PlayerStar star) || star.Beats.Find(beat => beat.Id == id) is not { } offer) return "Cette instru n'est plus en vente.";
            if (me.World.Funds < offer.Price) return $"Il te manque {Francs.Of(offer.Price - me.World.Funds)}.";
            Work sold = null;
            if (!TryWith(maker, world => sold = world.Arts.SellBeat(id, me.Name)) || sold == null) return "Cette instru n'est plus en vente.";
            me.World.TryPay(offer.Price, "Instru");
            me.World.Arts.TakeBought(sold, makerId, maker.Name);
            NoteStar(maker, maker.World != null ? maker.World.Save().arts : maker.Life?.arts);
            player.Notify($"« {sold.title} » est à toi. Choisis-la en commençant une chanson.");
            SendStars(player);
            return null;
        }

        // ---------------------------------------------------------------- Cinéma

        /// <summary>Les films à l'affiche : ceux des joueurs d'abord, puis ceux des stars du jeu.</summary>
        List<StarWork> FilmsFor(Account me, double now)
        {
            string film = ArtKind.Of(Art.Film).Name;
            return playerStars.Where(pair => MaySeeStar(me, pair.Key)).SelectMany(pair => pair.Value.Works).Concat(StarCast.Since(now, StarNewsDays)).Where(work => work.Kind == film && now - work.At <= FilmDays * GameClock.MinutesPerDay * (StarCast.Is(work.StarId) ? 3 : 1))
                .Take(FilmsShown).ToList();
        }

        string SeeFilm(Player player, string text)
        {
            string[] words = text.Split('\n', 2);
            World world = player.Account.World;
            StarWork film = FilmsFor(player.Account, world.Clock.TotalMinutes).Find(work => words.Length == 2 && work.StarId == words[0] && work.Title == words[1]);
            if (film == null) return "Ce film n'est plus à l'affiche.";
            if (WhyCannotGoPlay(player) is { } problem) return problem;
            if (!world.TryPay(ShowKind.CinemaTicket, "Cinéma")) return $"Le billet coûte {Francs.Of(ShowKind.CinemaTicket)}.";
            Perform(player, ShowKind.Cinema, null, film.Title).FilmOwner = StarCast.Is(film.StarId) ? "" : film.StarId;
            return null;
        }

        string EndFilm(Account me, StageRun stage, float played)
        {
            Needs needs = me.World.Player.Needs;
            needs[NeedType.Fun] += 20f + 25f * played;
            needs[NeedType.Social] += 10f;
            if (stage.FilmOwner.Length > 0 && stage.FilmOwner != me.Id && store.Find(stage.FilmOwner) is { } author)
                TryWith(author, world => world.Arts.AddVisitor(world.Arts.Works.FirstOrDefault(work => work.art == Art.Film && work.title == stage.Title)?.id ?? 0));
            return played > 0.6f ? $"« {stage.Title} » : tu en parleras demain." : $"« {stage.Title} » : tu as surtout aimé le fauteuil.";
        }
    }
}
