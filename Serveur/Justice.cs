using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Détenu géré par le serveur : il passe d'une occupation à l'autre dans la cour.</summary>
    public sealed class Inmate
    {
        public string Id;
        public PlayerLook Look;
        public Walk Walk;

        /// <summary>Occupation choisie, et PrisonActivity.Number une fois sur place.</summary>
        public PrisonActivity Plan;
        public byte Doing;
        public long NextMove;
    }

    /// <summary>Le commissariat où l'on porte plainte, la vie de la cour et les visites. Les règles sont dans Law.</summary>
    public sealed partial class GameServer
    {
        const float PlaceMeters = 3.5f, VisitHunger = 40f, VisitSocial = 25f;
        const int InmateCount = 9, DoingMilliseconds = 6000, VisitPauseMilliseconds = 60000;
        public const int VisitPrice = 2000;

        /// <summary>Derrière le guichet (voir StreetPlans.Station).</summary>
        static readonly MapPoint DeskPost = new MapPoint(11f, 15.5f);

        static Commune StationOf(string id) => new Commune { Id = id, Name = "Commissariat", Rents = new int[Housing.Count] };

        // ---------------------------------------------------------------- Lieux

        StreetPlace PlaceOf(Player player, Predicate<StreetPlace> match)
        {
            if (player.Instance == null) return null;
            player.Walk.At(Now, out MapPoint position, out _);
            return StreetMap.Of(player.District.Commune.Id).NearestUse(position, PlaceMeters, match);
        }

        bool IsAt(Player player, PlaceUse use) => PlaceOf(player, place => place.Use == use) != null;

        void EnterStation(Player player)
        {
            if (!IsAt(player, PlaceUse.EnterStation)) return;
            if (player.IsChased)
            {
                player.Notify("La police te suit : rends-toi, ou sème-la.");
                return;
            }
            GoTo(player, StreetMap.StationOf(player.District.Commune.Id), null);
        }

        void LeaveStation(Player player)
        {
            if (!IsAt(player, PlaceUse.LeaveStation)) return;
            if (player.IsChased)
            {
                player.Notify("La porte est gardée : la police t'a reconnu.");
                return;
            }
            string commune = StreetMap.CommuneOfStation(player.District.Commune.Id);
            GoTo(player, commune, StreetMap.Of(commune).Places.First(place => place.Use == PlaceUse.EnterStation).Entrance);
        }

        /// <summary>Dans une rue, et non dans un magasin, un commissariat ou en prison. Prévient le joueur sinon.</summary>
        static bool IsOutside(Player player)
        {
            if (Abidjan.City.FindPlace(player.District.Commune.Id) != null) return true;
            player.Notify("Sors d'abord dans la rue.");
            return false;
        }

        void GoTo(Player player, string districtId, MapPoint? at)
        {
            District district = DistrictOf(districtId);
            Leave(player);
            Enter(player, district, district.Choose(player.Account), at);
            SendPlace(player);
        }

        // ---------------------------------------------------------------- Plaintes et visites

        void Accuse(Player player, string id)
        {
            if (!IsAt(player, PlaceUse.Complain)) return;
            Player target = players.GetValueOrDefault(id);
            if (target == player) return;
            if (target == null) player.Notify("Cette personne a quitté la ville. Reviens plus tard.");
            else if (player.Account.World.Law.Accuse())
            {
                target.Account.World.Law.Accused();
                SendLife(target);
            }
        }

        void VisitPrisoner(Player player, string id)
        {
            if (!IsAt(player, PlaceUse.VisitPrison) || !player.Account.Friends.Contains(id)) return;
            Player friend = players.GetValueOrDefault(id);
            if (friend == null || !friend.Account.World.Law.IsJailed) player.Notify("Cette personne n'est pas ici.");
            else if (Now < player.NextVisit) player.Notify("Une visite à la fois. Reviens dans une minute.");
            else if (!player.Account.World.TrySpend(VisitPrice)) player.Notify("Pas assez d'argent pour le repas.");
            else
            {
                player.NextVisit = Now + VisitPauseMilliseconds;
                Needs mine = player.Account.World.Player.Needs, theirs = friend.Account.World.Player.Needs;
                mine[NeedType.Social] += VisitSocial;
                theirs[NeedType.Social] += VisitSocial;
                theirs[NeedType.Hunger] += VisitHunger;
                player.Notify($"{friend.Account.Name} a dévoré ton repas. Ça lui a fait du bien.");
                friend.Notify($"{player.Account.Name} t'a rendu visite avec un bon repas !");
                SendLife(friend);
            }
        }

        FriendState StateOf(string id) => !players.TryGetValue(id, out Player friend) ? FriendState.Offline
            : friend.Account.World.Law.IsJailed ? FriendState.Jailed : IsAway(friend) ? FriendState.Away : FriendState.Online;

        // ---------------------------------------------------------------- La cour

        void DoInPrison(Player player, PrisonActivity activity)
        {
            if (activity == null || player.Doing != 0 || PlaceOf(player, place => place.Activity == activity) == null) return;
            if (!player.Account.World.Law.DoInPrison(activity)) return;
            player.Doing = activity.Number;
            player.DoingUntil = Now + DoingMilliseconds;
            player.Walk.At(Now, out MapPoint position, out _);
            player.Walk = Walk.Standing(position, Now);
            ShowToAll(player);
        }

        static PacketWriter Here(Inmate inmate) => new PacketWriter(ServerMessage.PlayerHere).Add(new RemotePlayer
        {
            Id = inmate.Id, Name = "Détenu", Look = inmate.Look, Walk = inmate.Walk, Doing = inmate.Doing
        });

        /// <summary>Haut orange, comme les gilets des détenus de confiance décrits dans la presse.</summary>
        static PlayerLook InmateLook(int number) => new PlayerLook
        {
            Sex = 1, Skin = (byte)(number % 4), Hair = (byte)(number % 3), Top = 0, TopColor = 4, Bottom = 1, BottomColor = (byte)(number % 2 == 0 ? 2 : 9),
            Shoes = 0, ShoesColor = 1, Height = (byte)(168 + number * 5 % 17), Weight = (byte)(62 + number * 7 % 23)
        };

        void KeepInmates(Instance instance, StreetMap yard, long now)
        {
            for (int number = instance.Inmates.Count + 1; number <= InmateCount; number++)
            {
                var added = new Inmate { Id = RemotePlayer.InmatePrefix + number, Look = InmateLook(number), Walk = Walk.Standing(yard.FreeSpot(dice.Next()), now) };
                instance.Inmates.Add(added);
                SendAll(instance, Here(added));
            }
            foreach (Inmate inmate in instance.Inmates)
            {
                if (inmate.Walk.At(now, out MapPoint position, out _)) continue;
                if (inmate.Plan != null && inmate.Doing == 0)
                {
                    // Arrivé : il s'y met pour un moment.
                    inmate.Doing = inmate.Plan.Number;
                    inmate.NextMove = now + 12000 + dice.Next(20000);
                    SendAll(instance, Here(inmate));
                }
                if (now < inmate.NextMove) continue;
                StreetPlace[] free = yard.Places.Where(place => place.Activity != null && StreetMap.Distance(place.Entrance, position) > 1.5f
                    && !instance.Inmates.Exists(other => other != inmate && StreetMap.Distance(other.Walk.End, place.Entrance) < 0.9f)
                    && !instance.Players.Exists(player => StreetMap.Distance(player.Walk.End, place.Entrance) < 0.9f)).ToArray();
                if (free.Length == 0) continue;
                StreetPlace goal = free[dice.Next(free.Length)];
                MapPoint[] path = yard.FindPath(position, goal.Entrance);
                if (path == null || path.Length > byte.MaxValue) continue;
                inmate.Plan = goal.Activity;
                inmate.Doing = 0;
                inmate.Walk = new Walk(path, now);
                SendAll(instance, Here(inmate));
            }
        }
    }
}
