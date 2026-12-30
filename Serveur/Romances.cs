using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>L'histoire de deux joueurs, commune aux deux. « First » est celui chez qui elle est rangée.</summary>
    public sealed class Romance
    {
        public float Heart { get; set; }
        public LoveStage Stage { get; set; }
        public bool IsStarted { get; set; }
        public int Dates { get; set; }
        public int Since { get; set; }
        public int WeddingDay { get; set; }
        public int CoolUntil { get; set; }

        /// <summary>Ce qui a déjà donné des points ce jour de jeu, un bit chacun.</summary>
        public int DoneDay { get; set; }
        public int Done { get; set; }

        /// <summary>Ce que chacun a tenté ce jour-là : une demande sans réponse ou refusée attend le lendemain.</summary>
        public int FirstDay { get; set; }
        public int FirstTried { get; set; }
        public int SecondDay { get; set; }
        public int SecondTried { get; set; }

        /// <summary>Dernier jour compté, et jours de suite passés en ville tous les deux sans un mot doux.</summary>
        public int LastDay { get; set; }
        public int Silent { get; set; }
    }

    /// <summary>
    /// L'amour entre deux joueurs. Le niveau monte ensemble, et chaque pas se demande et s'accepte ; rompre ne demande l'accord de personne.
    /// L'argent et les biens restent à chacun. Un refus ne se dit qu'à celui qui a demandé.
    /// </summary>
    public sealed partial class GameServer
    {
        const int AskMilliseconds = 30000, RomanceMilliseconds = 1000, LostDateMilliseconds = 20000, NeglectedDays = 4, QuarrelBit = 1 << 15, MaxRomances = 200;
        const float NeglectLoss = 3f, QuarrelLoss = 5f;

        /// <summary>Même phrase si l'autre n'est pas libre ou ne veut plus de questions : on ne dit pas laquelle.</summary>
        const string NotNow = "ne répond pas à ce genre de question pour le moment.";

        static readonly string[] Compliments = { "Cette tenue te va trop bien.", "Avec toi, même les bouchons passent vite.", "Ton sourire vaut mieux que la clim." };
        static readonly string[] Jokes = { "J'ai demandé la monnaie au gbaka. Il m'a rendu un conseil.", "Mon réseau est comme moi quand tu arrives : il perd ses moyens.", "J'ai mis mon réveil à 6 h. Il dort encore." };
        static readonly string[] Secrets = { "Ça me fait du bien quand tu es là.", "Il y a des jours où la ville me fatigue. Pas toi.", "J'ai gardé ton premier message." };

        /// <summary>Un tête-à-tête en cours : le temps passé côte à côte, et depuis quand on s'est éloigné.</summary>
        sealed class PlayerDate
        {
            public Account One, Other;
            public long EndsAt, AwaySince;
        }

        readonly List<PlayerDate> dates = new List<PlayerDate>();
        readonly Random wordDice = new Random();
        long nextRomances;

        // ---------------------------------------------------------------- Qui avec qui

        double SharedNow => SharedTime.At(utcNow());
        int LoveDay => (int)(SharedNow / GameClock.MinutesPerDay) + 1;
        float LoveHour => (float)(SharedNow % GameClock.MinutesPerDay / 60.0);

        static bool IsFirst(Account me, Account other) => string.CompareOrdinal(me.Id, other.Id) < 0;

        /// <summary>L'histoire entre ces deux comptes, ou null.</summary>
        static Romance RomanceOf(Account me, Account other) =>
            IsFirst(me, other) ? me.Romances.GetValueOrDefault(other.Id) : other.Romances.GetValueOrDefault(me.Id);

        static Romance OpenRomance(Account me, Account other)
        {
            if (RomanceOf(me, other) is { } known) return known;
            var romance = new Romance();
            if (IsFirst(me, other)) me.Romances[other.Id] = romance;
            else other.Romances[me.Id] = romance;
            return romance;
        }

        void SaveRomance(Account me, Account other) => Save(IsFirst(me, other) ? me : other);

        /// <summary>L'autre joueur avec qui ce compte est en couple, ou null.</summary>
        Account CoupleOf(Account me)
        {
            foreach (string id in me.Friends)
                if (store.Find(id) is { } other && RomanceOf(me, other) is { } romance && romance.Stage != LoveStage.None) return other;
            return null;
        }

        /// <summary>Déjà en couple avec quelqu'un d'autre, joueur ou habitant du jeu.</summary>
        bool IsTakenFor(Account me, Account other)
        {
            Account partner = CoupleOf(me);
            return partner != null && partner != other || me.World?.Love.Partner != null;
        }

        /// <summary>Assez près pour se parler : dans la même rue ou la même maison.</summary>
        bool AreClose(Player a, Player b)
        {
            if (!CanSee(a, b)) return false;
            if (a.Instance != null) return a.Instance == b.Instance && DistanceBetween(a.Walk, b.Walk) <= RomanceView.NearMeters;
            return b.Instance == null && (a.Host ?? a) == (b.Host ?? b);
        }

        RomanceView ViewOf(Account me, Account other, Romance romance)
        {
            bool isFirst = IsFirst(me, other);
            return new RomanceView
            {
                OtherId = other.Id, OtherName = other.Name, Heart = romance.Heart, Stage = romance.Stage, IsStarted = romance.IsStarted, IsClosed = me.ClosedTo.Contains(other.Id),
                IsHome = HostOfFlat(me) is { } host && host == HostOfFlat(other), Dates = romance.Dates, Since = romance.Since, WeddingDay = romance.WeddingDay, CoolUntil = romance.CoolUntil,
                TriedDay = isFirst ? romance.FirstDay : romance.SecondDay, Tried = isFirst ? romance.FirstTried : romance.SecondTried,
                DateEndsAt = DateOf(me, other)?.EndsAt ?? 0
            };
        }

        PlayerDate DateOf(Account me, Account other) => dates.Find(date => date.One == me && date.Other == other || date.One == other && date.Other == me);

        void SendRomances(Player player)
        {
            if (player == null || !player.IsConnected || !MayLove(player.Account)) return;
            Account me = player.Account;
            var views = new List<RomanceView>();
            foreach (string id in me.Friends)
            {
                if (store.Find(id) is not { } other) continue;
                Romance romance = RomanceOf(me, other);
                if (romance != null || me.ClosedTo.Contains(id)) views.Add(ViewOf(me, other, romance ?? new Romance()));
            }
            // Le couple d'abord : il ne doit jamais manquer.
            views = views.OrderByDescending(view => view.IsCouple).ThenByDescending(view => view.IsStarted).Take(MaxRomances).ToList();
            var packet = new PacketWriter(ServerMessage.Romances).Add((byte)views.Count);
            foreach (RomanceView view in views) view.Write(packet);
            player.Send(packet);
        }

        void ShowRomance(Account me, Account other)
        {
            SaveRomance(me, other);
            SendRomances(players.GetValueOrDefault(me.Id));
            SendRomances(players.GetValueOrDefault(other.Id));
        }

        // ---------------------------------------------------------------- Dire et demander

        /// <summary>Vrai si l'action concerne deux joueurs. Un joueur qui n'est pas adulte n'en apprend rien, pas même un refus.</summary>
        bool ApplyRomance(Player player, ClientAction action)
        {
            if (action.Kind != ActionKind.Court && action.Kind != ActionKind.AnswerCourt && action.Kind != ActionKind.LeaveLove && action.Kind != ActionKind.CloseCourt) return false;
            Account me = player.Account;
            if (store.Find(action.Text) is not { } other) return true;
            if (!MayCourt(me, other))
            {
                // Un ami qui n'est pas adulte : même chemin et mêmes réponses que pour quelqu'un qui n'est pas libre, sinon l'écart dirait son âge.
                if (action.Kind == ActionKind.Court && MayLove(me) && me.Friends.Contains(other.Id) && other.Friends.Contains(me.Id)) Court(player, other, CourtAct.At(action.Value), false);
                return true;
            }
            switch (action.Kind)
            {
                case ActionKind.Court: Court(player, other, CourtAct.At(action.Value), true); break;
                case ActionKind.AnswerCourt: AnswerCourt(player, other, action.Value); break;
                case ActionKind.LeaveLove: LeaveLove(me, other); break;
                default: CloseCourt(player, other, action.Value == 1); break;
            }
            return true;
        }

        /// <param name="isFree">Faux si l'autre ne peut pas être courtisé : celui qui demande n'en saura rien, et l'autre non plus.</param>
        void Court(Player player, Account other, CourtAct act, bool isFree)
        {
            if (act == null) return;
            Account me = player.Account;
            Player target = players.GetValueOrDefault(other.Id);
            string name = Protocol.FirstName(other.Name);
            string problem = target == null || !target.IsConnected || !AreClose(player, target) ? $"Approche-toi d'abord de {name}"
                : player.Car != null || target.Car != null ? "Descendez d'abord de voiture"
                : ViewOf(me, other, RomanceOf(me, other) ?? new Romance()).WhyCannot(act.Kind, LoveDay, LoveHour, IsTakenFor(me, other)) ?? WhyNotHere(player, target, act);
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (!IsCalm(player)) return;
            // Ses propres questions rouvrent les siennes : on ne courtise pas quelqu'un que l'on a fermé.
            if (act.IsAsked && me.ClosedTo.Remove(other.Id)) Save(me);
            bool isCouple = RomanceOf(me, other) is { } story && story.Stage != LoveStage.None;
            if (!isFree || other.ClosedTo.Contains(me.Id) || act.Kind <= CourtKind.Couple && IsTakenFor(other, me) || act.IsAsked && target.Courted != null && !isCouple)
            {
                Mark(OpenRomance(me, other), me, other, act.Kind);
                SaveRomance(me, other);
                SendRomances(player);
                player.Notify($"{name} {NotNow}");
                return;
            }
            if (!act.IsAsked)
            {
                Romance spoken = OpenRomance(me, other);
                Mark(spoken, me, other, act.Kind);
                Gain(spoken, act);
                string[] words = act.Kind == CourtKind.Compliment ? Compliments : act.Kind == CourtKind.Joke ? Jokes : Secrets;
                string said = words[wordDice.Next(words.Length)];
                target.Notify($"{Protocol.FirstName(me.Name)} {act.Told} : « {said} »");
                player.Notify($"À {name} : « {said} »");
                other.World.Love.Live("attention");
                ShowRomance(me, other);
                return;
            }
            if (target.Courted != null)
            {
                player.Notify($"{name} répond déjà à une question.");
                return;
            }
            Mark(OpenRomance(me, other), me, other, act.Kind);
            target.Courted = new CourtAsked
            {
                FromId = me.Id, FromName = me.Name, Kind = act.Kind, Until = Now + AskMilliseconds, Share = act.Kind == CourtKind.Home ? me.World.Household.FlatmateShare : 0
            };
            SendCourted(target);
            ShowRomance(me, other);
            player.Notify($"Tu as posé ta question à {name}.");
        }

        /// <summary>Ce qui dépend du lieu, de la posture et du logement.</summary>
        string WhyNotHere(Player player, Player target, CourtAct act)
        {
            Account me = player.Account, other = target.Account;
            if (act.Kind == CourtKind.Date && player.Instance == null) return "Sortez d'abord en ville";
            if (act.Gesture != null && player.Instance == null) return "Ce geste se fait dehors pour l'instant";
            if (act.Gesture != null && (player.Seat != RemotePlayer.NoSeat || target.Seat != RemotePlayer.NoSeat || player.Body != BodyState.Standing || target.Body != BodyState.Standing)) return "Levez-vous d'abord";
            if (act.Kind == CourtKind.Home) return !me.World.Wave.IsOpen ? "Il te faut un compte La Vague" : WhyCannotReceive(me) ?? WhyCannotShare(other, other.World);
            return null;
        }

        static void SendCourted(Player player)
        {
            var packet = new PacketWriter(ServerMessage.Courted);
            player.Courted.Write(packet);
            player.Send(packet);
        }

        /// <param name="value">Le rang de la question fois 4, plus la réponse : une réponse en retard ne vaut pas pour la question suivante.</param>
        void AnswerCourt(Player player, Account asker, int value)
        {
            CourtAsked asked = player.Courted;
            if (asked == null || asked.FromId != asker.Id || value < 0 || value / 4 != (int)asked.Kind) return;
            player.Courted = null;
            Account me = player.Account;
            CourtAct act = CourtAct.At((int)asked.Kind);
            Player other = players.GetValueOrDefault(asker.Id);
            string name = Protocol.FirstName(me.Name);
            if (value % 4 != 1)
            {
                if (value % 4 == 2)
                {
                    CloseCourt(player, asker, true);
                    other?.Notify($"{name} {NotNow}");
                }
                else Decline(other, name, act);
                return;
            }
            // Tout se vérifie de nouveau : l'un des deux a pu partir, ou se mettre en couple ailleurs.
            Romance romance = RomanceOf(me, asker);
            string problem = romance == null || other == null || !other.IsConnected || !AreClose(player, other) ? "Vous n'êtes plus l'un près de l'autre"
                : act.Kind <= CourtKind.Couple && (IsTakenFor(me, asker) || IsTakenFor(asker, me)) ? "Ce n'est plus possible pour le moment"
                : player.Car != null || other.Car != null ? "Descendez d'abord de voiture" : WhyNotHere(other, player, act);
            // Le jour, le niveau et l'étape ont pu changer pendant que la question attendait ; la demande elle-même est déjà comptée.
            if (problem == null)
            {
                RomanceView view = ViewOf(asker, me, romance);
                view.Tried = 0;
                problem = view.WhyCannot(act.Kind, LoveDay, LoveHour, false);
            }
            if (problem != null)
            {
                player.Notify(problem + ".");
                other?.Notify(problem + ".");
                return;
            }
            Accept(other, player, romance, act, asked.Share);
        }

        static void Decline(Player asker, string name, CourtAct act) =>
            asker?.Notify(act.Gesture != null ? $"{name} préfère pas maintenant." : $"{name} préfère en rester là pour aujourd'hui. Rien n'est cassé.");

        /// <summary>Les deux sont d'accord.</summary>
        void Accept(Player asker, Player player, Romance romance, CourtAct act, int share)
        {
            Account one = asker.Account, other = player.Account;
            string first = Protocol.FirstName(one.Name), second = Protocol.FirstName(other.Name);
            void Both(string emotion, string text, bool isOuting = false)
            {
                foreach (Player each in new[] { asker, player })
                {
                    if (emotion != null) each.Account.World.Love.Live(emotion, isOuting);
                    if (text != null) each.Notify(text);
                }
            }
            switch (act.Kind)
            {
                case CourtKind.Confess:
                    romance.IsStarted = true;
                    romance.Heart = act.Points;
                    Both("papillons", null);
                    asker.Notify($"{second} sourit : c'est réciproque !");
                    player.Notify($"C'est dit : {first} et toi, vous vous plaisez.");
                    break;
                case CourtKind.Date:
                    dates.Add(new PlayerDate { One = one, Other = other, EndsAt = Now + RomanceView.DateSeconds * 1000L });
                    Both(null, "Le tête-à-tête commence. Restez ensemble une minute et demie, en marchant ou au maquis.");
                    break;
                case CourtKind.Couple:
                    romance.Stage = LoveStage.Couple;
                    romance.Since = LoveDay;
                    romance.Silent = 0;
                    Gain(romance, act);
                    ForgetOthers(one, other);
                    ForgetOthers(other, one);
                    one.World.Love.SetTaken(true);
                    other.World.Love.SetTaken(true);
                    Both("couple", $"{first} et {second}, vous êtes ensemble !");
                    break;
                case CourtKind.Home:
                    Gain(romance, act);
                    StartFlat(player, asker, share);
                    break;
                case CourtKind.Engage:
                    romance.Stage = LoveStage.Engaged;
                    romance.WeddingDay = NextWeddingDay(LoveDay + RomanceView.MinEngagedDays);
                    Gain(romance, act);
                    Both("fiance", "C'est oui ! Le mariage se fait un samedi du jeu, de 9 h à 20 h, tous les deux au même endroit.");
                    break;
                case CourtKind.Marry:
                    romance.Stage = LoveStage.Married;
                    romance.Since = LoveDay;
                    romance.Heart = Love.Max;
                    Both("marie", "Vous voilà mariés. Félicitations !");
                    Announce(asker, player, $"{first} et {second} viennent de se marier. Félicitez-les !");
                    break;
                default:
                    Gain(romance, act);
                    Both("tendre", null);
                    Embrace(asker, player, act.Gesture.Value);
                    break;
            }
            Save(one);
            Save(other);
            ShowRomance(one, other);
        }

        static int NextWeddingDay(int day)
        {
            while ((day - 1) % GameClock.DaysPerMonth != RomanceView.WeddingDayOfWeek) day++;
            return day;
        }

        /// <summary>Les adultes du même endroit apprennent la nouvelle.</summary>
        void Announce(Player one, Player other, string text)
        {
            foreach (Player witness in one.Instance?.Players ?? Housemates(one))
                if (witness != one && witness != other && MayLove(witness.Account) && CanSee(one, witness) && CanSee(other, witness)) witness.Notify(text);
        }

        /// <summary>Celui qui a demandé s'approche, puis les deux font le geste. Un joueur qui n'est pas adulte n'en voit rien.</summary>
        void Embrace(Player asker, Player player, Gesture gesture)
        {
            player.Walk = new Walk(new[] { PlaceOf(player.Walk) }, Now);
            ShowToAll(player);
            MapPoint to = PlaceOf(player.Walk), from = PlaceOf(asker.Walk);
            float far = StreetMap.Distance(from, to);
            StreetMap street = StreetMap.Of(asker.District.Commune.Id);
            if (far > ArmMeters)
            {
                float share = ArmMeters / far;
                var beside = new MapPoint(to.X + (from.X - to.X) * share, to.Y + (from.Y - to.Y) * share);
                Move(asker, street.IsFree(beside) ? beside : to);
            }
            PacketWriter packet = new PacketWriter(ServerMessage.Gesture).Add(asker.Account.Id).Add((byte)gesture).Add(player.Account.Id);
            foreach (Player witness in asker.Instance.Players)
                if (MayLove(witness.Account) && CanSee(asker, witness) && CanSee(player, witness)) witness.Send(packet);
        }

        const float ArmMeters = 0.8f;

        // ---------------------------------------------------------------- Le niveau d'amour

        void Mark(Romance romance, Account me, Account other, CourtKind kind)
        {
            int day = LoveDay, bit = 1 << (int)kind;
            if (IsFirst(me, other))
            {
                romance.FirstTried = (romance.FirstDay == day ? romance.FirstTried : 0) | bit;
                romance.FirstDay = day;
            }
            else
            {
                romance.SecondTried = (romance.SecondDay == day ? romance.SecondTried : 0) | bit;
                romance.SecondDay = day;
            }
        }

        /// <summary>Vrai la première fois de la journée, pour les deux ensemble.</summary>
        bool IsFirstToday(Romance romance, int bit)
        {
            int day = LoveDay;
            if (romance.DoneDay != day) romance.Done = 0;
            romance.DoneDay = day;
            if ((romance.Done & bit) != 0) return false;
            romance.Done |= bit;
            return true;
        }

        void Gain(Romance romance, CourtAct act)
        {
            romance.Silent = 0;
            if (IsFirstToday(romance, 1 << (int)act.Kind)) romance.Heart = Math.Min(Love.Max, romance.Heart + act.Points);
        }

        /// <summary>Se fâcher contre l'autre refroidit un peu, une fois par jour. Jamais de rupture toute seule.</summary>
        void Quarrel(Account me, Account other)
        {
            if (!MayCourt(me, other) || RomanceOf(me, other) is not { IsStarted: true } romance || !IsFirstToday(romance, QuarrelBit)) return;
            romance.Heart = Math.Max(0f, romance.Heart - QuarrelLoss);
            ShowRomance(me, other);
        }

        void TickRomances(long now)
        {
            if (now < nextRomances) return;
            nextRomances = now + RomanceMilliseconds;
            foreach (PlayerDate date in dates.ToArray()) KeepDate(date, now);
            int day = LoveDay;
            foreach (Player player in players.Values.ToArray())
            {
                if (player.Courted != null && now >= player.Courted.Until)
                {
                    CourtAsked asked = player.Courted;
                    player.Courted = null;
                    Decline(players.GetValueOrDefault(asked.FromId), Protocol.FirstName(player.Account.Name), CourtAct.At((int)asked.Kind));
                }
                if (!player.IsConnected || !MayLove(player.Account)) continue;
                // Une absence ne compte jamais : le jour n'est regardé que si les deux jouent.
                foreach ((string id, Romance romance) in player.Account.Romances)
                {
                    if (romance.Stage == LoveStage.None || romance.LastDay == day || !(players.GetValueOrDefault(id) is { IsConnected: true } other)) continue;
                    bool wasTogether = romance.LastDay > 0;
                    romance.LastDay = day;
                    if (wasTogether && ++romance.Silent >= NeglectedDays) romance.Heart = Math.Max(0f, romance.Heart - NeglectLoss);
                    ShowRomance(player.Account, other.Account);
                }
            }
        }

        void KeepDate(PlayerDate date, long now)
        {
            Player one = players.GetValueOrDefault(date.One.Id), other = players.GetValueOrDefault(date.Other.Id);
            bool isClose = one != null && other != null && one.IsConnected && other.IsConnected && one.Instance != null && AreClose(one, other);
            if (!isClose)
            {
                if (date.AwaySince == 0) date.AwaySince = now;
                if (now - date.AwaySince < LostDateMilliseconds) return;
                dates.Remove(date);
                foreach (Player each in new[] { one, other }) each?.Notify("Le tête-à-tête est coupé court. Ce sera pour demain.");
                SendRomances(one);
                SendRomances(other);
                return;
            }
            if (date.AwaySince > 0)
            {
                // Le temps passé loin l'un de l'autre ne compte pas.
                date.EndsAt += now - date.AwaySince;
                date.AwaySince = 0;
                SendRomances(one);
                SendRomances(other);
            }
            if (now < date.EndsAt) return;
            dates.Remove(date);
            if (RomanceOf(date.One, date.Other) is not { IsStarted: true } romance || !MayCourt(date.One, date.Other)) return;
            romance.Dates++;
            Gain(romance, CourtAct.All[(int)CourtKind.Date]);
            foreach (Player each in new[] { one, other })
            {
                each.Account.World.Love.Live("tete_a_tete", true);
                each.Notify("Un beau tête-à-tête. Vous vous plaisez un peu plus.");
            }
            ShowRomance(date.One, date.Other);
        }

        // ---------------------------------------------------------------- Finir

        /// <summary>Ne plus recevoir ses questions, ou les rouvrir. L'autre ne l'apprend pas.</summary>
        void CloseCourt(Player player, Account other, bool isClosed)
        {
            if (isClosed) player.Account.ClosedTo.Add(other.Id);
            else player.Account.ClosedTo.Remove(other.Id);
            Save(player.Account);
            SendRomances(player);
        }

        /// <summary>À tout moment, et sans l'accord de l'autre.</summary>
        void LeaveLove(Account me, Account other)
        {
            if (RomanceOf(me, other) is not { IsStarted: true } romance) return;
            EndRomance(me, other, romance);
            romance.CoolUntil = LoveDay + Love.CoolDays;
            ShowRomance(me, other);
        }

        void EndRomance(Account me, Account other, Romance romance)
        {
            bool wasCouple = romance.Stage != LoveStage.None;
            romance.Heart = 0f;
            romance.Stage = LoveStage.None;
            romance.IsStarted = false;
            romance.Dates = romance.WeddingDay = romance.Silent = 0;
            dates.Remove(DateOf(me, other));
            foreach ((Account one, Account two) in new[] { (me, other), (other, me) })
            {
                if (players.GetValueOrDefault(one.Id) is { Courted: { } asked } asking && asked.FromId == two.Id) DropCourted(asking);
                if (!wasCouple) continue;
                With(one, world =>
                {
                    world.Love.SetTaken(false);
                    world.Love.Live("peine");
                    return true;
                });
                Tell(one, $"{Protocol.FirstName(two.Name)} et toi, c'est fini. Ça passera.");
            }
            if (!wasCouple) return;
            foreach (Account host in new[] { me, other })
                if (host.Flat != null && (host.Flat.TenantId == me.Id || host.Flat.TenantId == other.Id)) EndFlat(host, "Vous n'habitez plus ensemble.");
        }

        /// <summary>La question n'a plus de sens : la carte se range.</summary>
        static void DropCourted(Player player)
        {
            player.Courted.Until = 0;
            SendCourted(player);
            player.Courted = null;
        }

        /// <summary>Plus amis, ou bloqués : tout s'arrête avec l'amitié, et rien n'en reste.</summary>
        void ForgetRomance(Account me, Account other)
        {
            me.ClosedTo.Remove(other.Id);
            other.ClosedTo.Remove(me.Id);
            if (RomanceOf(me, other) is not { } romance) return;
            EndRomance(me, other, romance);
            me.Romances.Remove(other.Id);
            other.Romances.Remove(me.Id);
            ShowRomance(me, other);
        }

        /// <summary>En couple avec l'un : les autres histoires à peine commencées s'effacent.</summary>
        void ForgetOthers(Account me, Account partner)
        {
            foreach (string id in me.Friends)
            {
                if (id == partner.Id || store.Find(id) is not { } other || RomanceOf(me, other) is not { IsStarted: true } romance) continue;
                romance.IsStarted = false;
                romance.Heart = 0f;
                romance.Dates = 0;
                dates.Remove(DateOf(me, other));
                ShowRomance(me, other);
            }
        }
    }
}
