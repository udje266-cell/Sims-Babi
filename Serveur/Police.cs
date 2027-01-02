using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Policier géré par le serveur : il patrouille, repère, poursuit et arrête.</summary>
    public sealed class Officer
    {
        public string Id, Name = "Police";
        public PlayerLook Look;
        public Walk Walk;

        /// <summary>Prochaine décision : nouvelle ronde, ou trajet corrigé pendant une poursuite.</summary>
        public long NextMove;

        /// <summary>L'agent d'accueil ne quitte son guichet que pour arrêter quelqu'un.</summary>
        public bool IsAtDesk;

        /// <summary>Joueur poursuivi, et depuis quand il est à portée de main (0 s'il ne l'est pas).</summary>
        public Player Target;
        public long CloseSince;
    }

    /// <summary>La police et la prison. Les règles du casier et des peines sont dans Law.</summary>
    public sealed partial class GameServer
    {
        const float SightMeters = 20f, ArrestMeters = 1.8f, CuffMeters = 3f, SearchMeters = 6f, HideMeters = 5f;
        const int PoliceMilliseconds = 500, PathMilliseconds = 1000, HoldMilliseconds = 3000, LoseMilliseconds = 30000;
        const int SearchPauseMilliseconds = 180000, CallPauseMilliseconds = 60000;
        const int MaxOfficers = 4, PrisonGuards = 2, StationOfficers = 2;

        /// <summary>On court plus vite qu'eux, mais ils tiennent plus longtemps.</summary>
        const float RunSpeed = Walk.RunSpeed, OfficerSpeed = 2.6f;
        const float TiredEnergy = Walk.TiredEnergy, EnergyPerRunSecond = 1.2f;

        static readonly Commune Prison = new Commune { Id = StreetMap.PrisonId, Name = "Prison", Rents = new int[Housing.Count] };

        readonly Random dice = new Random();

        // ---------------------------------------------------------------- Prison

        /// <summary>Met le joueur en prison, ou l'en fait sortir, d'après sa peine.</summary>
        /// <param name="isArriving">Vrai pendant la connexion : l'accueil enverra le lieu et la vie.</param>
        void SyncPrison(Player player, bool isArriving = false)
        {
            bool isJailed = player.Account.World.Law.IsJailed, isInside = player.Instance != null && player.District.Commune == Prison;
            if (isJailed == isInside) return;
            player.ChasedUntil = 0;
            Leave(player);
            foreach (string friend in player.Account.Friends) SendFriends(players.GetValueOrDefault(friend));
            if (isJailed)
            {
                EndCall(player, "Appel coupé.");
                District prison = DistrictOf(StreetMap.PrisonId);
                Enter(player, prison, prison.Choose(player.Account));
            }
            else player.Account.World.SetOutside(false);
            if (isArriving) return;
            SendPlace(player);
            SendLife(player);
            Save(player.Account);
        }

        static bool IsAllowedInPrison(ActionKind kind) => kind == ActionKind.Say || kind == ActionKind.DoAct || kind == ActionKind.SayPhrase || kind == ActionKind.SayToTown || kind == ActionKind.AskTownTalk || kind == ActionKind.SetStory || kind == ActionKind.AskFriend || kind == ActionKind.AcceptFriend
            || kind == ActionKind.RemoveFriend || kind == ActionKind.Block || kind == ActionKind.Unblock || kind == ActionKind.Report
            || kind == ActionKind.DropWish || kind == ActionKind.Sit || kind == ActionKind.StandUp || kind == ActionKind.DoInPrison
            || kind == ActionKind.PayBail || kind == ActionKind.LeaveHospital || kind == ActionKind.OpenTalk || kind == ActionKind.AskVoice
            || kind == ActionKind.EndFlat || kind == ActionKind.ChooseTraits || kind == ActionKind.SetAutonomy || kind == ActionKind.ChooseDream || kind == ActionKind.TakePerk
            || kind == ActionKind.TellBirth || kind == ActionKind.BreakUp || kind == ActionKind.LeaveLove || kind == ActionKind.CloseCourt
            || kind == ActionKind.SearchPlayers || kind == ActionKind.SetFindable
            || kind == ActionKind.SetPrivacy || kind == ActionKind.SeePlayer || kind == ActionKind.SeeFriends || kind == ActionKind.AskProperties || kind == ActionKind.LeaveUnit || kind == ActionKind.AskCompany
            || kind == ActionKind.AnswerInvite || kind == ActionKind.AnswerMeetup || kind == ActionKind.CancelMeetup
            || kind == ActionKind.AskGang || kind == ActionKind.LeaveGang || kind == ActionKind.TalkToPolice || kind == ActionKind.AskFestivals || kind == ActionKind.AskTownHall || kind == ActionKind.AskStars || kind == ActionKind.SeeStar || kind == ActionKind.ReadTownNotes || kind == ActionKind.CancelFestival || kind == ActionKind.ReturnTicket
            || kind == ActionKind.RateHelp || kind == ActionKind.CallHelp || kind == ActionKind.CancelHelp || kind == ActionKind.AnswerAsked;

        void Imprison(Player player, string reason, bool isSurrender = false)
        {
            player.Account.World.Law.Arrest(reason, isSurrender);
            SyncPrison(player);
        }

        void Surrender(Player player)
        {
            if (player.Account.World.Law.Wanted > 0) Imprison(player, "Tu t'es rendu.", true);
        }

        /// <summary>Un joueur policier arrête quelqu'un que le serveur a déclaré recherché, et personne d'autre.</summary>
        void ArrestPlayer(Player player, string id)
        {
            World world = player.Account.World;
            Player target = players.GetValueOrDefault(id);
            if (world.Job == null || !world.Job.IsPolice || target == null || target == player || player.Instance == null || target.Instance != player.Instance) return;
            if (!CanSee(player, target)) return;
            if (!world.Law.IsOpen) player.Notify(NotInThisTown);
            else if (target.Escort != null && target.Escort != player) player.Notify("Un collègue s'en occupe déjà.");
            else if (target.Account.World.Law.Wanted == 0) player.Notify($"{target.Account.Name} n'est pas recherché.");
            else if (DistanceBetween(player.Walk, target.Walk) > CuffMeters) player.Notify("Rapproche-toi pour l'arrêter.");
            else
            {
                string name = target.Account.Name;
                Uncuff(target);
                Imprison(target, $"{player.Account.Name} t'a arrêté.");
                // Jamais de prime pour une arrestation : elle compte seulement dans le bilan de celui qui est en service.
                if (player.OnDuty == DutyKind.Police) CountDone(player);
                player.Notify($"{name} est en prison.");
            }
        }

        void CallPolice(Player player, string id)
        {
            Player target = players.GetValueOrDefault(id);
            if (target == null || target == player || player.Instance == null || target.Instance != player.Instance) return;
            if (target.Account.World.Law.Wanted == 0)
            {
                player.Notify($"{target.Account.Name} n'est pas recherché.");
                return;
            }
            if (Now < player.NextCall)
            {
                player.Notify("La police est déjà prévenue.");
                return;
            }
            player.NextCall = Now + CallPauseMilliseconds;
            target.Walk.At(Now, out MapPoint seen, out _);
            foreach (Officer officer in player.Instance.Officers)
                if (officer.Target == null)
                {
                    TakeSameLift(player.Instance, officer, seen);
                    Send(player.Instance, officer, seen, OfficerSpeed);
                }
            player.Notify("La police arrive.");
        }

        /// <summary>Appelé à un autre étage d'un centre commercial, le policier y arrive par l'escalator ou l'ascenseur.</summary>
        void TakeSameLift(Instance instance, Officer officer, MapPoint goal)
        {
            StreetMap plan = StreetMap.Of(instance.Players[0].District.Commune.Id);
            officer.Walk.At(Now, out MapPoint position, out _);
            int level = plan.LevelOf(goal.Y);
            if (plan.Levels < 2 || plan.LevelOf(position.Y) == level) return;
            StreetPlace landing = plan.Places.FirstOrDefault(place => place.Use == PlaceUse.Lift && plan.LevelOf(place.Entrance.Y) == level);
            if (landing == null) return;
            officer.Walk = Walk.Standing(landing.Entrance, Now);
            SendAll(instance, Here(officer));
        }

        // ---------------------------------------------------------------- Rondes et poursuites

        float DistanceBetween(Walk a, Walk b)
        {
            a.At(Now, out MapPoint here, out _);
            b.At(Now, out MapPoint there, out _);
            return StreetMap.Distance(here, there);
        }

        /// <summary>Allure du joueur : il court s'il fuit, ou s'il est policier pendant une poursuite, tant qu'il a de l'énergie.</summary>
        float SpeedOf(Player player)
        {
            World world = player.Account.World;
            bool isRunning = player.IsRunning || player.IsChased || world.Job != null && world.Job.IsPolice && player.Instance.Players.Exists(other => other.IsChased);
            return isRunning && world.Player.Needs[NeedType.Energy] > TiredEnergy ? RunSpeed : Walk.MetersPerSecond;
        }

        void SendChase(Player player) => player.Send(new PacketWriter(ServerMessage.Chase).Add((byte)(player.IsChased ? 1 : 0)));

        static PacketWriter Here(Officer officer) => new PacketWriter(ServerMessage.PlayerHere).Add(new RemotePlayer
        {
            Id = officer.Id, Name = officer.Name, Look = officer.Look, Walk = officer.Walk, JobId = Job.PoliceId, Uniform = Uniform.Police
        });

        static void SendAll(Instance instance, PacketWriter packet)
        {
            foreach (Player player in instance.Players) player.Send(packet);
        }

        void TickPolice(long now)
        {
            foreach (District district in districts.Values.ToArray())
            {
                StreetMap street = StreetMap.Of(district.Commune.Id);
                foreach (Instance instance in district.Instances.ToArray())
                {
                    if (now < instance.NextPolice) continue;
                    instance.NextPolice = now + PoliceMilliseconds;
                    foreach (Player player in instance.Players) ShowWanted(player);
                    bool isPrison = district.Commune == Prison;
                    KeepOfficers(instance, street, isPrison, StreetMap.IsStation(district.Commune.Id));
                    if (isPrison) KeepInmates(instance, street, now);
                    foreach (Player player in instance.Players)
                        if (player.Doing != 0 && now >= player.DoingUntil)
                        {
                            player.Doing = 0;
                            ShowToAll(player);
                        }
                    foreach (Officer officer in instance.Officers.ToArray()) Patrol(instance, street, officer, now);
                    TickPatrols(instance, now);
                    foreach (Player player in instance.Players) KeepRunning(player, now);
                }
            }
        }

        void ShowWanted(Player player)
        {
            var wanted = (byte)player.Account.World.Law.Wanted;
            if (wanted == player.ShownWanted) return;
            player.ShownWanted = wanted;
            ShowToAll(player);
        }

        /// <summary>Un policier en ronde, et un de plus par étoile du joueur le plus recherché du quartier.</summary>
        void KeepOfficers(Instance instance, StreetMap street, bool isPrison, bool isStation)
        {
            int worst = instance.Players.Count > 0 ? instance.Players.Max(player => player.ShownWanted) : 0;
            int needed = isPrison ? PrisonGuards : isStation ? StationOfficers : Shop.InPlan(street.CommuneId) != null || street.IsWorkplace ? Math.Min(MaxOfficers, worst) : Math.Min(MaxOfficers, 1 + worst);
            while (instance.Officers.Count < needed)
            {
                int number = 1;
                while (instance.Officers.Exists(other => other.Id == RemotePlayer.OfficerPrefix + number)) number++;
                var officer = new Officer { Id = RemotePlayer.OfficerPrefix + number, Look = OfficerLook(number), Walk = Walk.Standing(PatrolPoint(street), Now) };
                if (isPrison) officer.Name = "Garde";
                if (isStation && number == 1)
                {
                    officer.IsAtDesk = true;
                    // Un pas vers le guichet, pour faire face au public.
                    officer.Walk = new Walk(new[] { new MapPoint(DeskPost.X, DeskPost.Y + 0.4f), DeskPost }, Now);
                }
                instance.Officers.Add(officer);
                SendAll(instance, Here(officer));
            }
            if (instance.Officers.Count <= needed) return;
            Officer spare = instance.Officers.Find(officer => officer.Target == null);
            if (spare == null) return;
            instance.Officers.Remove(spare);
            SendAll(instance, new PacketWriter(ServerMessage.PlayerGone).Add(spare.Id));
        }

        /// <summary>Haut bleu nuit, pantalon et chaussures noirs (numéros de Personnage/catalogue.txt).</summary>
        static PlayerLook OfficerLook(int number)
        {
            bool isMan = number % 2 == 1;
            return new PlayerLook
            {
                Sex = (byte)(isMan ? 1 : 0), Skin = (byte)(1 + number % 3), Hair = 2, Top = (byte)(isMan ? 0 : 1), TopColor = 9, Bottom = 1, BottomColor = 1,
                Shoes = 2, ShoesColor = 1, Height = (byte)((isMan ? 178 : 168) + number), Weight = (byte)(isMan ? 78 : 64)
            };
        }

        MapPoint PatrolPoint(StreetMap street) =>
            dice.Next(2) == 0 && street.Places.Count > 0 ? street.Places[dice.Next(street.Places.Count)].Entrance : street.FreeSpot(dice.Next());

        void Send(Instance instance, Officer officer, MapPoint goal, float speed)
        {
            StreetMap street = StreetMap.Of(instance.Players[0].District.Commune.Id);
            officer.Walk.At(Now, out MapPoint position, out _);
            MapPoint[] path = street.FindPath(position, goal);
            if (path == null || path.Length > byte.MaxValue) return;
            officer.Walk = new Walk(path, Now, speed);
            SendAll(instance, new PacketWriter(ServerMessage.PlayerWalks).Add(officer.Id).Add(officer.Walk));
        }

        void Patrol(Instance instance, StreetMap street, Officer officer, long now)
        {
            if (instance.Players.Count == 0) return;
            bool isWalking = officer.Walk.At(now, out MapPoint position, out _);
            Player suspect = Nearest(instance, position, SightMeters, player => player.ShownWanted > 0 && !IsHidden(player, street, position, now));
            officer.Target = suspect;
            if (suspect != null)
            {
                Chase(instance, officer, suspect, now);
                return;
            }
            officer.CloseSince = 0;

            Player searched = Nearest(instance, position, SearchMeters, player => now >= player.NextSearch && player.Account.World.Law.IsSuspect);
            if (searched != null)
            {
                searched.NextSearch = now + SearchPauseMilliseconds;
                searched.Account.World.Law.Search();
                SendLife(searched);
            }
            if (isWalking || now < officer.NextMove) return;
            officer.NextMove = now + 4000 + dice.Next(8000);
            if (!officer.IsAtDesk) Send(instance, officer, PatrolPoint(street), Walk.MetersPerSecond);
            else if (StreetMap.Distance(position, DeskPost) > 0.5f) Send(instance, officer, DeskPost, Walk.MetersPerSecond);
        }

        Player Nearest(Instance instance, MapPoint from, float reach, Predicate<Player> match)
        {
            Player best = null;
            foreach (Player player in instance.Players)
            {
                player.Walk.At(Now, out MapPoint there, out _);
                float distance = StreetMap.Distance(from, there);
                if (distance >= reach || player.Account.World.Law.IsJailed || player.Escort != null || !match(player)) continue;
                best = player;
                reach = distance;
            }
            return best;
        }

        /// <summary>Immobile dans un maquis, une cour ou un marché, et pas sous le nez du policier.</summary>
        static bool IsHidden(Player player, StreetMap street, MapPoint officer, long now) =>
            player.Car == null && !player.Walk.At(now, out MapPoint place, out _) && StreetMap.Distance(place, officer) > HideMeters && street.IsShelter(place);

        /// <summary>La poursuite commence, ou continue.</summary>
        void KeepChasing(Instance instance, Player suspect, long now, string warning)
        {
            bool isNew = !suspect.IsChased;
            suspect.ChasedUntil = now + LoseMilliseconds;
            if (!isNew) return;
            suspect.PatrolAt = 0;
            SendChase(suspect);
            suspect.Notify(warning);
            foreach (Player other in instance.Players)
                if (other != suspect && CanSee(other, suspect) && other.Account.World.Job != null && other.Account.World.Job.IsPolice)
                    other.Notify($"{suspect.Account.Name} est en fuite. Aide tes collègues !");
        }

        void Chase(Instance instance, Officer officer, Player suspect, long now)
        {
            KeepChasing(instance, suspect, now, "La police t'a vu ! Cours, cache-toi, ou rends-toi.");

            suspect.Walk.At(now, out MapPoint place, out _);
            if (DistanceBetween(officer.Walk, suspect.Walk) <= ArrestMeters)
            {
                if (officer.CloseSince == 0) officer.CloseSince = now;
                if (now - officer.CloseSince >= HoldMilliseconds)
                {
                    officer.Target = null;
                    officer.CloseSince = 0;
                    Imprison(suspect, "La police t'a attrapé.");
                }
                return;
            }
            officer.CloseSince = 0;
            if (now < officer.NextMove && officer.Walk.At(now, out _, out _)) return;
            officer.NextMove = now + PathMilliseconds;
            Send(instance, officer, place, OfficerSpeed);
        }

        /// <summary>Fin de la poursuite, et fatigue de celui qui court.</summary>
        void KeepRunning(Player player, long now)
        {
            if (player.IsChased && now >= player.ChasedUntil)
            {
                player.ChasedUntil = 0;
                SendChase(player);
                player.Notify("Tu les as semés. Reste discret : tu es toujours recherché.");
            }
            if (player.Walk.Speed <= Walk.MetersPerSecond || !player.Walk.At(now, out _, out _)) return;
            Needs needs = player.Account.World.Player.Needs;
            // Courir pour le plaisir ne fatigue pas : seule une poursuite épuise.
            bool isFree = player.IsRunning && !player.IsChased;
            if (!isFree) needs[NeedType.Energy] -= EnergyPerRunSecond * PoliceMilliseconds / 1000f;
            // À bout de souffle, ou plus personne à ses trousses : le trajet reprend au pas.
            if (SpeedOf(player) < player.Walk.Speed) Move(player, player.Walk.End);
        }
    }
}
