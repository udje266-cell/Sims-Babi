using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les voisins du joueur, vus dans la rue de sa commune : devant les étals quand ils sont au marché, devant un maquis le soir, en promenade quand ils sont libres.
    /// Leur place ne dépend que de l'heure et de leurs habitudes (voir Quarter.WhereIs) : le téléphone la calcule comme le serveur, sans rien s'envoyer.
    /// </summary>
    public static class Strolls
    {
        /// <summary>De quoi se parler, avec un peu de marge pour la connexion.</summary>
        public const float TalkMeters = 12f;
        /// <summary>Menu ouvert, le voisin s'arrête sur l'écran du joueur, mais sa promenade continue ici.</summary>
        const long TalkMilliseconds = 120000, TalkStep = 3000;
        const float WalkHours = 1.5f, Doorstep = 1.2f, Spacing = 1.4f;
        const long Shift = 91000, Pause = 9000;
        static readonly string[] Stalls = { "etals_vivres", "etals_pagnes", "etals_telephones", "etal_friperie", "halle" };
        static readonly string[] Tables = { "maquis", "garbadrome" };

        sealed class Stand
        {
            public MapPoint Place, Facing;
        }

        sealed class Places
        {
            public List<Stand> Market, Maquis;
            public readonly List<Passer> Walks = new List<Passer>();
        }

        static readonly ConcurrentDictionary<string, Places> Known = new ConcurrentDictionary<string, Places>();

        /// <summary>Où se tient ce voisin dans la rue où habite le joueur. Faux s'il est chez lui, à son travail ou chez le joueur.</summary>
        public static bool At(World world, Neighbour neighbour, long now, out MapPoint position, out MapPoint direction, out bool isWalking)
        {
            position = direction = default;
            isWalking = false;
            int rank = Quarter.RankOf(neighbour);
            if (rank < 0 || !world.HasHome || world.Guest != null && world.Neighbours.Of(world.Guest)?.Neighbour == neighbour) return false;
            Places places = Known.GetOrAdd(world.StreetId, Find);
            switch (world.Quarter.WhereIs(neighbour))
            {
                case Core.Spot.Market: return Stands(places.Market, rank, out position, out direction);
                case Core.Spot.Maquis: return Stands(places.Maquis, rank, out position, out direction);
                case Core.Spot.Home:
                    if (places.Walks.Count == 0 || !IsOut(world, neighbour, rank)) return false;
                    isWalking = places.Walks[(rank * 5 + world.Clock.Day) % places.Walks.Count].At(now + rank * Shift, out position, out direction);
                    return true;
                default: return false;
            }
        }

        /// <summary>Vrai s'il est assez près pour lui parler, ou s'il l'était il y a moins de deux minutes.</summary>
        public static bool CanTalk(World world, Neighbour neighbour, long now, MapPoint player)
        {
            for (long ago = 0; ago <= TalkMilliseconds; ago += TalkStep)
            {
                if (!At(world, neighbour, now - ago, out MapPoint place, out _, out bool isWalking)) return false;
                if (StreetMap.Distance(player, place) <= TalkMeters) return true;
            }
            return false;
        }

        /// <summary>Libre et réveillé, il fait un tour une fois sur trois ; un solitaire, une fois sur cinq.</summary>
        static bool IsOut(World world, Neighbour neighbour, int rank)
        {
            float hour = world.Clock.HourOfDay;
            if (hour < 6.5f || hour >= 21f || world.Quarter.IsAsleep(neighbour) || world.Quarter.LivesWithPlayer(neighbour)) return false;
            return ((int)(hour / WalkHours) + world.Clock.Day + rank) % (neighbour.Is("solitaire") ? 5 : 3) == 0;
        }

        static bool Stands(List<Stand> stands, int rank, out MapPoint position, out MapPoint direction)
        {
            position = direction = default;
            if (stands.Count == 0) return false;
            Stand stand = stands[rank * 3 % stands.Count];
            // Deux voisins au même étal se tiennent côte à côte.
            for (int i = 0; i < rank; i++)
                if (stands[i * 3 % stands.Count] == stand) stand = stands[(rank * 3 + i + 1) % stands.Count];
            position = stand.Place;
            direction = stand.Facing;
            return true;
        }

        static Places Find(string communeId)
        {
            StreetMap street = StreetMap.Of(communeId);
            var places = new Places { Market = Before(street, Stalls), Maquis = Before(street, Tables) };
            Commune commune = Abidjan.City.FindPlace(communeId);
            // Ils suivent les mêmes chemins que les passants, donc jamais la chaussée.
            if (commune != null)
                foreach (Passer passer in Passers.Of(commune)) places.Walks.Add(new Passer(passer.Path, 0, Pause));
            return places;
        }

        /// <summary>Les places libres le long de la façade de ces modèles, tournées vers eux.</summary>
        static List<Stand> Before(StreetMap street, string[] models)
        {
            var stands = new List<Stand>();
            foreach (StreetProp prop in street.Props)
            {
                if (Array.IndexOf(models, prop.Model) < 0) continue;
                for (float side = -prop.Size.X / 2f + 0.7f; side < prop.Size.X / 2f; side += Spacing)
                {
                    MapPoint way = prop.ToWorld(new MapPoint(side, -prop.Size.Y / 2f - Doorstep)), back = prop.ToWorld(new MapPoint(0f, 1f));
                    var place = new MapPoint(prop.X + way.X, prop.Y + way.Y);
                    if (street.IsFree(place) && street.GroundAt(place.X, place.Y) != Ground.Tarmac && street.FindPath(street.Spawn, place) != null)
                        stands.Add(new Stand { Place = place, Facing = back });
                }
            }
            return stands;
        }
    }
}
