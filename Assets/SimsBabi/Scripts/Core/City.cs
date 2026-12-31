using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    public enum HousingType
    {
        Studio, TwoRooms, ThreeRooms, Villa,
        /// <summary>Maisons de luxe : à vendre seulement (voir Mansions).</summary>
        LowVilla, LowVillaPool, Duplex, DuplexPool, Triplex, TriplexPool,
        /// <summary>Un plan à elle, dans le même ordre que HomePlan.All.</summary>
        VillaPatio, VillaPavilions, DuplexCorner, DuplexStilts, TriplexTower, TriplexSteps, TriplexCourt, TriplexBridge, TriplexShifted
    }

    public static class Housing
    {
        /// <summary>Logements qui se louent, dans l'ordre de HousingType.</summary>
        public const int Count = 4;

        /// <summary>Avec les maisons de luxe.</summary>
        public const int TotalCount = 19;

        // Entrée dans le logement : 2 mois de caution et 2 mois d'avance (plafond légal), 1 mois d'agence.
        public const int DepositMonths = 2;
        public const int AdvanceMonths = 2;
        public const int AgencyMonths = 1;
        public const int EntryMonths = DepositMonths + AdvanceMonths + AgencyMonths;

        public static string Label(HousingType type)
        {
            switch (type)
            {
                case HousingType.Studio: return "Studio (entrer-coucher)";
                case HousingType.TwoRooms: return "2 pièces";
                case HousingType.ThreeRooms: return "3 pièces";
                case HousingType.Villa: return "Villa 4 pièces";
                case HousingType.LowVilla: return "Villa basse";
                case HousingType.LowVillaPool: return "Villa basse, piscine";
                case HousingType.Duplex: return "Duplex";
                case HousingType.DuplexPool: return "Duplex, piscine";
                case HousingType.Triplex: return "Triplex";
                case HousingType.TriplexPool: return "Triplex, piscine";
                default: return HomePlan.Of(type)?.Name ?? throw new ArgumentOutOfRangeException(nameof(type));
            }
        }
    }

    /// <summary>Une commune et ses prix. Les loyers sont mensuels, en francs CFA.</summary>
    public class Commune
    {
        public string Id;
        public string Name;
        public string Description;

        /// <summary>Loyers dans l'ordre de HousingType ; 0 si ce logement n'y existe pas.</summary>
        public int[] Rents;

        /// <summary>De 0 (épargnée) à 3 (très exposée).</summary>
        public int FloodRisk;

        /// <summary>Délestages, de 0 (jamais) à 3 (souvent). Voir PowerGrid.</summary>
        public int PowerCuts;

        /// <summary>Passants dans la rue en pleine journée, et la part qui reste dehors le soir. Voir Passers.</summary>
        public int Crowd;
        public float NightLife;

        /// <summary>Position réelle, en kilomètres.</summary>
        public float X, Y;

        public int Rent(HousingType type) => (int)type < Rents.Length ? Rents[(int)type] : 0;
        public bool Offers(HousingType type) => Rent(type) > 0;
        public int EntryCost(HousingType type) => Rent(type) * Housing.EntryMonths;
    }

    /// <summary>Une ville jouable. Ajouter Bouaké ou Dakar revient à créer une autre City et sa carte.</summary>
    public sealed class City
    {
        public string Id;
        public string Name;
        public string Country;
        public IReadOnlyList<Commune> Communes;

        public Commune Find(string id)
        {
            foreach (Commune commune in Communes)
                if (commune.Id == id) return commune;
            return null;
        }

        IReadOnlyList<Area> areas;

        /// <summary>Les quartiers et les cités de toute la ville.</summary>
        public IReadOnlyList<Area> Areas => areas ?? (areas = Quarters.Of(this));

        /// <summary>Une commune, un quartier ou une cité ; null si le lieu n'existe pas.</summary>
        public Commune FindPlace(string id)
        {
            Commune commune = Find(id);
            if (commune != null) return commune;
            foreach (Area area in Areas)
                if (area.Id == id) return area;
            return null;
        }

        /// <summary>Distance à vol d'oiseau entre deux communes, en kilomètres.</summary>
        public float Distance(string fromId, string toId)
        {
            Commune from = Find(fromId), to = Find(toId);
            float dx = from.X - to.X, dy = from.Y - to.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Prix d'un trajet simple en gbaka ou wôrô-wôrô.</summary>
        public int Fare(string fromId, string toId)
        {
            float km = Distance(fromId, toId);
            return km < 3f ? 200 : km < 6f ? 300 : km < 11f ? 500 : 700;
        }

        /// <summary>Durée d'un trajet simple, embouteillages compris.</summary>
        public float CommuteMinutes(string fromId, string toId) => 15f + 6f * Distance(fromId, toId);
    }
}
