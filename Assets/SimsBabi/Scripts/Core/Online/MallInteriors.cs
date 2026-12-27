using System;
using System.Collections.Generic;
using static SimsBabi.Core.Online.Ground;

namespace SimsBabi.Core.Online
{
    /// <summary>Un centre commercial, lu dans commerces.txt (lignes « centre » et « niveau »).</summary>
    public sealed class Mall
    {
        /// <summary>Clé de StoreLooks : l'extérieur du même centre.</summary>
        public string Key;

        /// <summary>Longueur de la galerie, un multiple de 4 mètres.</summary>
        public int Width;
        public bool HasEscalators, HasStairs, HasElevator;

        /// <summary>Un marché à étages : des étals au milieu, et des prix qui se discutent.</summary>
        public bool IsMarket;

        /// <summary>Escalators ou escaliers : les étages s'ouvrent sur un vide.</summary>
        public bool HasFlights => HasEscalators || HasStairs;

        /// <summary>Au milieu de la galerie : un modèle de rue (fontaine, palmier…), ou null.</summary>
        public string Centerpiece;

        /// <summary>
        /// Les vitrines de chaque niveau, dans l'ordre : le côté nord de gauche à droite, puis le côté sud. « grand:clé » est le supermarché du bout ;
        /// « tables », des tables où l'on mange ; « + », un rideau baissé.
        /// </summary>
        public readonly List<string[]> Levels = new List<string[]>();
    }

    /// <summary>Un comptoir de galerie : on y choisit et on y paie sans changer de lieu. Id : son rayon.</summary>
    public sealed class Counter
    {
        public string Aisle, Name;

        /// <summary>Le modèle de la façade, et l'enseigne posée dessus.</summary>
        public string Model;
        public string Sign => "bt_" + Aisle;
    }

    /// <summary>
    /// L'intérieur des centres commerciaux. Une galerie entre deux rangs de vitrines, un supermarché au bout, et au-dessus les mêmes murs
    /// autour d'un vide. Les niveaux sont posés l'un derrière l'autre sur le même plan, tous les LevelDepth mètres.
    /// </summary>
    static class MallInteriors
    {
        public const int Depth = 28, Gap = 14, Step = Depth + Gap;

        /// <summary>La galerie de Galaxie Yop, dessinée à la main, passe à 10 mètres du mur ; celles d'ici, à 14.</summary>
        public const float UpstairsShift = 4f;

        /// <summary>L'étage de Galaxie Yop : les jeux et les services, comme dans le vrai centre. Le rez-de-chaussée est dans StreetPlans.</summary>
        internal static readonly Mall GalaxieYop = new Mall { Key = "galaxie_yop", Width = 52, HasEscalators = true };

        static MallInteriors()
        {
            GalaxieYop.Levels.Add(Array.Empty<string>());
            GalaxieYop.Levels.Add(new[] { "arcade", "manege", "voyage", "assurance", "banque", "+" });
        }

        /// <summary>Pose l'étage au-dessus d'un rez-de-chaussée dessiné à la main, et l'escalator qui y mène.</summary>
        internal static void AddUpstairs(StreetPlans.Plan plan, Mall mall)
        {
            Flight(plan, mall, EscalatorAt(mall, 0), 0f, Step);
            Floor(plan, mall, 1, Step, 0f);
        }

        const float Slot = 6.6f, Middle = 14f;

        /// <summary>Longueur au sol d'un escalator, et où il se trouve : au tiers de la galerie, puis aux deux tiers pour l'étage suivant.</summary>
        const float LiftLength = 11f;

        static float EscalatorAt(Mall mall, int from) => (float)Math.Round(mall.Width * (from % 2 == 0 ? .3f : .7f));

        public static StreetMap Build(Shop shop, Mall mall)
        {
            // Une galerie trop courte pour ses vitrines s'allonge d'un panneau de mur à la fois.
            while (!Fits(mall)) mall.Width += 4;
            int step = Step, levels = mall.Levels.Count, width = mall.Width;
            float door = DoorAt(mall);
            var plan = new StreetPlans.Plan(shop.PlanId, width, levels * step - Gap, door, 6.5f, Paving) { LevelDepth = levels > 1 ? step : 0 };
            for (int level = 0; level < levels; level++) Floor(plan, mall, level, level * step, door);
            return plan.Build();
        }

        /// <summary>Le bas de l'entrée, au milieu du mur sud.</summary>
        static float DoorAt(Mall mall) => 6f + 4f * (((mall.Width - 4) / 4 - 2) / 2);

        /// <summary>Les places libres d'un niveau. L'ascenseur prend celle du milieu au nord, et l'entrée celle du sud au rez-de-chaussée.</summary>
        static List<(float X, bool IsNorth)> Fronts(Mall mall, int level)
        {
            int side = (int)((mall.Width - 6f) / Slot);
            float center = mall.Width / 2f, first = center - (side - 1) * Slot / 2f;
            var free = new List<(float X, bool IsNorth)>();
            foreach (bool isNorth in new[] { true, false })
                for (int i = 0; i < side; i++)
                {
                    float x = first + i * Slot;
                    bool isKept = isNorth ? mall.HasElevator && mall.Levels.Count > 1 && Math.Abs(x - center) < 5f : level == 0 && Math.Abs(x - DoorAt(mall)) < 7.4f;
                    if (!isKept) free.Add((x, isNorth));
                }
            return free;
        }

        static bool Fits(Mall mall)
        {
            for (int level = 0; level < mall.Levels.Count; level++)
                if (Array.FindAll(mall.Levels[level], item => item != "tables" && !item.StartsWith("grand:", StringComparison.Ordinal)).Length > Fronts(mall, level).Count) return false;
            return true;
        }

        static void Floor(StreetPlans.Plan plan, Mall mall, int level, float y0, float door)
        {
            int width = mall.Width, panels = (width - 4) / 4, before = (panels - 2) / 2, levels = mall.Levels.Count;
            plan.Zone(Tiles, 2, y0 + 2, width - 2, y0 + Depth - 2);
            for (int i = 0; i < panels; i++)
            {
                if (level > 0 || i != before && i != before + 1) plan.Put("mur_enseigne", 4f + 4f * i, y0 + 2f, 180f, mall.Key);
                plan.Put("mur_enseigne", 4f + 4f * i, y0 + Depth - 2f, 0f, mall.Key);
            }
            for (float y = 4f; y < Depth - 2f; y += 4f) plan.Put("mur_enseigne", 2f, y0 + y, -90f, mall.Key).Put("mur_enseigne", width - 2f, y0 + y, 90f, mall.Key);
            if (level == 0) plan.Put("porte_enseigne", door, 2f, 0f, mall.Key).Place("Sortie", door, 3.6f, PlaceUse.LeaveShop);

            // Le vide, bordé d'un garde-corps, d'où l'on voit l'étage du dessous.
            float center = width / 2f;
            bool hasHole = level > 0 && mall.HasFlights;
            // Entre les deux escalators, en laissant de quoi en descendre.
            float half = Math.Min(5f, width * .2f - 7.9f);
            if (hasHole) plan.Zone(Atrium, center - half, y0 + Middle - 4f, center + half, y0 + Middle + 4f);
            if (mall.HasFlights)
            {
                if (level + 1 < levels) Flight(plan, mall, EscalatorAt(mall, level), y0, y0 + Depth + Gap);
                if (level > 0)
                {
                    // Le même, vu d'en haut : il sort du vide.
                    float x = EscalatorAt(mall, level - 1);
                    plan.Zone(Atrium, x - LiftLength / 2f, y0 + Middle - 2f, x + LiftLength / 2f, y0 + Middle + 2f, true).Under(FlightOf(mall), x, y0 + Middle, 90f);
                }
            }
            if (mall.Centerpiece != null)
            {
                if (hasHole) plan.Under(mall.Centerpiece, center, y0 + Middle, 0f);
                else plan.Put(mall.Centerpiece, center, y0 + Middle, 0f);
            }
            if (mall.HasElevator && levels > 1)
            {
                plan.Put("ascenseur", center, y0 + Depth - 3.8f, 0f);
                plan.Lift(LiftKind.Elevator, "Ascenseur", center, y0 + Depth - 6.4f, new MapPoint(center, y0 + Depth - 6.4f));
            }

            float north = y0 + Depth - 2.8f, south = y0 + 2.8f;
            int next = 0;
            List<(float X, bool IsNorth)> free = Fronts(mall, level);
            foreach (string item in mall.Levels[level])
            {
                if (item == "tables")
                {
                    // À l'écart des escalators et du vide.
                    float at = level == 0 ? width - 12f : 6f;
                    for (int i = 0; i < 4; i++) plan.Put("tablee", at + i % 2 * 3.6f, y0 + 12.2f + i / 2 * 3.6f, i * 90f);
                    continue;
                }
                if (item.StartsWith("grand:", StringComparison.Ordinal))
                {
                    plan.Front("facade_super", "int_" + item.Substring(6), StoreLooks.Of(item.Substring(6)).Name, width - 2.8f, y0 + Middle, 90f, PlaceUse.EnterShop);
                    continue;
                }
                (float X, bool IsNorth) spot = free[next++];
                float yaw = spot.IsNorth ? 0f : 180f, y = spot.IsNorth ? north : south;
                if (item == "+") plan.Put("facade_fermee", spot.X, y, yaw);
                else if (Shop.FindCounter(item) is Counter counter) plan.Counter(counter, spot.X, y, yaw);
                else if (Shop.IsBoutique(item)) plan.Front("facade_mode", "bt_" + item, Shop.BoutiqueName(item), spot.X, y, yaw, PlaceUse.EnterShop);
                else plan.Put("facade_service", spot.X, y, yaw, "bt_" + item);
            }
            for (; next < free.Count; next++) plan.Put(next % 2 == 0 ? "banc" : "bac_plante", free[next].X, free[next].IsNorth ? north : south, free[next].IsNorth ? 0f : 180f);

            if (mall.IsMarket)
            {
                // Des étals au milieu des allées, et du monde qui discute les prix.
                foreach (float x in new[] { center - width * .27f, center + width * .27f })
                {
                    plan.Put(level == 0 ? "etals_vivres" : "etals_pagnes", x, y0 + 8.4f, 0f).Put("vendeuse", x + 1f, y0 + 9.9f, 180f);
                    plan.Put(level % 2 == 0 ? "etals_pagnes" : "etals_vivres", x, y0 + 19.6f, 180f).Put("vendeur", x - 1f, y0 + 18.1f, 0f);
                }
                plan.Put("passante", center - 2f, y0 + 20.4f, 130f).Put("passant", center + 2f, y0 + 7.6f, -40f);
                return;
            }

            // De quoi s'asseoir, et quelques promeneurs.
            foreach (float x in new[] { center - 8.4f, center + 8.4f })
                if (!mall.HasFlights) plan.Put("banc", x, y0 + Middle, 0f).Put("bac_plante", x + 2f, y0 + Middle, 0f);
            if (width >= 40)
                foreach (float x in new[] { center - width * .22f, center + width * .22f })
                {
                    foreach (float y in new[] { y0 + 8.6f, y0 + 19.4f }) plan.Put("bac_plante", x - 1.7f, y, 0f).Put("banc", x, y, 0f).Put("bac_plante", x + 1.7f, y, 0f);
                    plan.Put(x < center ? "assise" : "assis", x + .3f, y0 + 8.6f, 0f);
                }
            if (width >= 48) plan.Put("passant", center - 5f, y0 + 20.6f, 10f).Put("passante", center - 4.2f, y0 + 20.9f, 220f).Put("passante", width - 14f, y0 + 20.8f, 20f);
            plan.Put("passante", 7f, y0 + 18.4f, 60f).Put("passant", width - 9f, y0 + 7.4f, 200f);
        }

        static string FlightOf(Mall mall) => mall.HasStairs ? "escalier_marche" : "escalator";

        /// <summary>Un escalator et son voisin qui descend, ou un escalier à double sens, le pied vers l'ouest.</summary>
        static void Flight(StreetPlans.Plan plan, Mall mall, float x, float y0, float above)
        {
            const float side = .8f, reach = LiftLength / 2f + 1.2f;
            plan.Put(FlightOf(mall), x, y0 + Middle, 90f);
            plan.Lift(mall.HasStairs ? LiftKind.StairsUp : LiftKind.EscalatorUp, "Monter", x - reach, y0 + Middle - side, new MapPoint(x + reach, above + Middle - side));
            plan.Lift(mall.HasStairs ? LiftKind.StairsDown : LiftKind.EscalatorDown, "Descendre", x + reach, above + Middle + side, new MapPoint(x - reach, y0 + Middle + side));
        }
    }
}
