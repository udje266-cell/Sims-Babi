using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using Spot = SimsBabi.Core.Online.Spot;

namespace SimsBabi.Game
{
    /// <summary>« Y aller » : le GPS de la rue mène à un point qui n'est pas un lieu connu, une planque, un poste ou une fête.</summary>
    internal static class RouteTo
    {
        /// <summary>Le GPS de la rue, le même que pour l'ami qui attend.</summary>
        static Gps Route => Overlay.Current?.Outing.Route;

        /// <summary>Trace le chemin, et sort de chez soi s'il le faut. Renvoie le but, pour savoir plus tard s'il est toujours le nôtre.</summary>
        public static Spot Go(OnlineClient client, string name, string communeId, MapPoint place)
        {
            if (Route == null || communeId.Length == 0) return null;
            var goal = new Spot { Kind = SpotKind.Place, Name = name, Mark = place, Front = place };
            Route.Choose(communeId, goal);
            if (!client.IsInStreet && !client.IsVisiting) client.Do(ActionKind.GoOut);
            return goal;
        }

        /// <summary>Efface ce but, sauf si le joueur en a choisi un autre entre-temps.</summary>
        public static void Forget(Spot goal)
        {
            if (goal != null && Route != null && Route.ChosenSpot == goal) Route.Choose("", null);
        }

        /// <summary>« À 40 m », ou « À Cocody ».</summary>
        public static string Where(OnlineClient client, MapPoint from, string communeId, MapPoint place) =>
            communeId == client.StreetCommuneId ? $"À {Mathf.RoundToInt(StreetMap.Distance(from, place))} m" : $"À {NameOf(client, communeId)}";

        public static string NameOf(OnlineClient client, string communeId) => client.World.City.FindPlace(communeId)?.Name ?? "Abidjan";
    }

    /// <summary>Les heures et les durées réelles, en mots courts. L'heure d'Abidjan est celle du serveur.</summary>
    internal static class RealTime
    {
        const long Minute = 60000, Hour = 60 * Minute, Day = 24 * Hour;
        static readonly string[] Months = { "janv.", "févr.", "mars", "avril", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc." };

        /// <summary>« 3 j 4 h », « 2 h 05 », « 12 min ».</summary>
        public static string Left(long until, long now)
        {
            long left = Math.Max(0, until - now);
            if (left >= Day) return $"{left / Day} j {left % Day / Hour} h";
            return left >= Hour ? $"{left / Hour} h {left % Hour / Minute:00}" : $"{Math.Max(1, (left + Minute - 1) / Minute)} min";
        }

        /// <summary>« 1 min 20 » ou « 14 s », pour ce qui presse.</summary>
        public static string Short(long until, long now)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt((until - now) / 1000f));
            return seconds >= 60 ? $"{seconds / 60} min {seconds % 60:00}" : $"{seconds} s";
        }

        /// <summary>« 18 h 30 », « Demain, 9 h 05 », « 3 janv., 20 h 00 ».</summary>
        public static string When(long at, long now)
        {
            DateTime time = DateTimeOffset.FromUnixTimeMilliseconds(at).UtcDateTime, today = DateTimeOffset.FromUnixTimeMilliseconds(now).UtcDateTime.Date;
            string hour = $"{time.Hour} h {time.Minute:00}";
            int days = (time.Date - today).Days;
            return days == 0 ? hour : days == 1 ? $"Demain, {hour}" : $"{(time.Day == 1 ? "1er" : time.Day.ToString())} {Months[time.Month - 1]}, {hour}";
        }
    }
}
