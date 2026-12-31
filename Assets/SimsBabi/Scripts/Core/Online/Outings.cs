using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un ami qui propose de le retrouver tout de suite.</summary>
    public sealed class Invite
    {
        /// <summary>Le temps de répondre, puis celui de venir.</summary>
        public const int Minutes = 10, TravelMinutes = 30;

        /// <summary>Assez près de l'ami, ou de sa porte, pour être arrivé.</summary>
        public const float ArriveMeters = 5f;

        public string Id, Name, Place;
        public PlayerLook Look;

        /// <summary>Heure du serveur où l'invitation tombe, en millisecondes.</summary>
        public long Until;

        /// <summary>Acceptée : le chemin est tracé, et l'invité vient comme il veut.</summary>
        public bool IsAccepted;

        /// <summary>L'ami attend chez lui : on frappe à sa porte.</summary>
        public bool IsHome;

        /// <summary>Où aller, une fois l'invitation acceptée : la commune, vide si aucun chemin n'y mène, et l'endroit.</summary>
        public string CommuneId = "";
        public MapPoint Spot;

        /// <summary>Le prix du taxi qui y dépose tout de suite.</summary>
        public int TaxiPrice;

        public void Write(PacketWriter packet) => packet.Add(Id).Add(Name).Add(Look).Add(Place).Add(Until).Add((byte)((IsAccepted ? 1 : 0) + (IsHome ? 2 : 0))).Add(CommuneId).Add(Spot.X).Add(Spot.Y).Add(TaxiPrice);

        public static Invite Read(PacketReader packet)
        {
            var invite = new Invite { Id = packet.Text(), Name = packet.Text(), Look = packet.Look(), Place = packet.Text(), Until = packet.Long() };
            int state = packet.Byte();
            invite.IsAccepted = (state & 1) != 0;
            invite.IsHome = (state & 2) != 0;
            invite.CommuneId = packet.Text();
            invite.Spot = new MapPoint(packet.Float(), packet.Float());
            invite.TaxiPrice = packet.Int();
            return invite;
        }
    }

    /// <summary>Ce que l'invité répond : non, oui, puis comment il finit d'arriver.</summary>
    public enum InviteAnswer { No, Yes, Taxi, Enter }

    public enum MeetupAnswer : byte { Waiting, Yes, No }

    public sealed class MeetupGuest
    {
        public string Id, Name;
        public MeetupAnswer Answer;
    }

    /// <summary>Un rendez-vous dans un lieu de la ville, tel que ce joueur le voit. L'heure est une vraie heure, pas celle du jeu.</summary>
    public sealed class Meetup
    {
        public const int MaxGuests = 10, MaxHosted = 3, ReminderMinutes = 5, OpenMinutes = 30;

        /// <summary>Quand se retrouver, en minutes réelles.</summary>
        public static readonly int[] Delays = { 15, 30, 60, 120, 180, 1440 };

        /// <summary>On y passe en voiture, on ne s'y retrouve pas.</summary>
        static readonly HashSet<string> Crossings = new HashSet<string> { "Tunnel", "Pont de l'autoroute", "Péage du 3e pont", "Les deux ponts", "Sous le viaduc" };

        public string Id = "", HostId = "", HostName = "", CommuneId = "", Place = "";
        public PlayerLook HostLook;
        public long At;
        public MeetupAnswer Mine;
        public List<MeetupGuest> Guests = new List<MeetupGuest>();

        /// <summary>Quelqu'un d'autre vient : sans cela, on ne s'y rend pas gratuitement.</summary>
        public bool IsOn;

        public bool IsOpen(long now) => IsOpen(At, now);
        public static bool IsOpen(long at, long now) => now >= at - ReminderMinutes * 60000L && now < at + OpenMinutes * 60000L;

        /// <summary>Les lieux d'une commune où l'on peut se retrouver : ni commissariat, ni prison.</summary>
        public static List<StreetPlace> PlacesOf(string communeId)
        {
            var places = new List<StreetPlace>();
            foreach (StreetPlace place in StreetMap.Of(communeId).Places)
                if ((place.Use == PlaceUse.None || place.Use == PlaceUse.EnterShop || place.Use == PlaceUse.EnterWork) && !Crossings.Contains(place.Name)) places.Add(place);
            return places;
        }

        public void Write(PacketWriter packet)
        {
            packet.Add(Id).Add(HostId).Add(HostName).Add(HostLook).Add(CommuneId).Add(Place).Add(At).Add((byte)Mine).Add((byte)(IsOn ? 1 : 0)).Add((byte)Guests.Count);
            foreach (MeetupGuest guest in Guests) packet.Add(guest.Id).Add(guest.Name).Add((byte)guest.Answer);
        }

        public static Meetup Read(PacketReader packet)
        {
            var meetup = new Meetup
            {
                Id = packet.Text(), HostId = packet.Text(), HostName = packet.Text(), HostLook = packet.Look(), CommuneId = packet.Text(), Place = packet.Text(), At = packet.Long(),
                Mine = (MeetupAnswer)packet.Byte(), IsOn = packet.Byte() == 1
            };
            for (int count = packet.Byte(); count > 0; count--) meetup.Guests.Add(new MeetupGuest { Id = packet.Text(), Name = packet.Text(), Answer = (MeetupAnswer)packet.Byte() });
            return meetup;
        }
    }
}
