using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using static SimsBabi.Core.Online.Ground;

namespace SimsBabi.Core.Online
{
    /// <summary>La taille d'un intérieur, d'après la vraie surface de vente (Docs/COMMERCES.md) : supérette, supermarché ou hypermarché.</summary>
    public enum StoreSize : byte { Superette, Market, Hyper }

    /// <summary>
    /// L'intérieur des supermarchés, un par magasin de la ville : « magasin-super_eux-marcory.zone-4 ».
    /// La vraie surface est divisée par deux ou trois, pour que l'on traverse vite et que le téléphone suive.
    /// Le nombre de caisses et d'allées est inventé : aucune source ne le donne.
    /// </summary>
    public static class StoreInteriors
    {
        const string Prefix = "magasin-";
        static readonly ConcurrentDictionary<string, StreetMap> Known = new ConcurrentDictionary<string, StreetMap>();

        public static string PlanOf(string brand, string areaId) => Prefix + brand + "-" + areaId.Replace('/', '.');

        public static bool IsStore(string planId) => planId.StartsWith(Prefix, StringComparison.Ordinal);

        internal static StreetMap Of(string planId) => Known.GetOrAdd(planId, id =>
        {
            Shop shop = Shop.InPlan(id) ?? throw new ArgumentException(id);
            if (shop.Mall != null) return MallInteriors.Build(shop, shop.Mall);
            // Kiabien et Hugo Stagiaire ont la même boutique dans tous les centres.
            return shop.Boutique == "kiabien" ? StreetPlans.Kiabien(id) : shop.Boutique == "hugo" ? StreetPlans.HugoStagiaire(id)
                : shop.Boutique == "friperie_adj" ? StreetPlans.Thrift(id, "a", "portique_yougou", true) : Build(shop);
        });

        /// <summary>À vider quand on recharge les magasins.</summary>
        internal static void Forget() => Known.Clear();

        /// <summary>Les meubles qui montrent un rayon : au milieu du magasin, et le long du mur du fond.</summary>
        static string GondolaOf(string aisle) => aisle == "frais" ? "etal_frais" : aisle == "boulangerie" ? "etal_pains" : "rayon_" + aisle;

        static StreetMap Build(Shop shop)
        {
            int columns = shop.Size == StoreSize.Hyper ? 5 : shop.Size == StoreSize.Market ? 3 : 2;
            int rows = shop.Size == StoreSize.Hyper ? 5 : shop.Size == StoreSize.Market ? 3 : 2;
            // Des panneaux de mur de 4 m : la largeur est un multiple de 4.
            int width = shop.Size == StoreSize.Hyper ? 48 : shop.Size == StoreSize.Market ? 32 : 20;
            const float firstRow = 13f, rowStep = 4.3f;
            int depth = ((int)Math.Ceiling(firstRow + rows * rowStep + 3f) + 3) / 4 * 4;
            int panels = (width - 4) / 4, before = (panels - 2) / 2;
            float door = 6f + 4f * before;

            var plan = new StreetPlans.Plan(shop.PlanId, width, depth, door, 6f, Paving).Zone(Tiles, 2, 2, width - 2, depth - 2);
            for (int i = 0; i < panels; i++)
            {
                if (i != before && i != before + 1) plan.Put("mur_enseigne", 4f + 4f * i, 2f, 180f, shop.Brand);
                plan.Put("mur_enseigne", 4f + 4f * i, depth - 2f, 0f, shop.Brand);
            }
            for (float y = 4f; y < depth - 2f; y += 4f) plan.Put("mur_enseigne", 2f, y, -90f, shop.Brand).Put("mur_enseigne", width - 2f, y, 90f, shop.Brand);
            plan.Put("porte_enseigne", door, 2f, 0f, shop.Brand).Place("Sortie", door, 3.6f, PlaceUse.LeaveShop);

            // Les caisses, à droite de l'entrée ; la dernière est fermée dans les grands magasins.
            int tills = shop.Size == StoreSize.Hyper ? 4 : shop.Size == StoreSize.Market ? 2 : 1;
            for (int i = 0; i < tills; i++)
            {
                float x = door + 5f + i * 5f;
                if (i < tills - 1 || tills < 4) plan.Till("caisse", x, 8f);
                else plan.Put("caisse_fermee", x, 8f, 0f);
            }
            plan.Put("caddies", 4.4f, 5f, 0f);

            // Les rayons tournent dans l'ordre du fichier ; le froid et les boissons finissent le long du mur du fond.
            // Dans une supérette, les gondoles se touchent au milieu : on passe des deux côtés, le long des murs.
            float step = shop.Size == StoreSize.Superette ? 6f : (width - 6f) / columns, first = width / 2f - step * (columns - 1) / 2f;
            var gondolas = new List<string>();
            foreach (Aisle aisle in shop.Aisles)
                // Une supérette n'a la place que pour le frais et les boissons du mur.
                if (shop.Size != StoreSize.Superette || aisle.Id != "frais" && aisle.Id != "boissons") gondolas.Add(aisle.Id);
            int next = 0;
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    string aisle = gondolas[next++ % gondolas.Count];
                    plan.Shelf(GondolaOf(aisle), aisle, first + column * step, firstRow + row * rowStep);
                }
            for (int column = 0; column < columns; column++)
                plan.Shelf("frigo_mural", column % 2 == 0 ? "frais" : "boissons", first + column * step, depth - 2.75f);

            plan.Put("bandeau_enseigne", width / 2f, depth - 2.4f, 0f, "int_" + shop.Brand);
            plan.Put(depth % 8 == 0 ? "passante" : "passant", first + step / 2f, firstRow + 2.1f, 90f);
            if (columns > 2) plan.Put("passant", first + step * 1.5f, firstRow + rowStep + 2.1f, -90f);
            return plan.Build();
        }
    }
}
