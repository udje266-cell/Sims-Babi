using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Ce qui est à vendre dans un quartier ou une cité. Une tranche de plus s'ouvre dès qu'il ne reste plus de maison, ou plus de terrain :
    /// il y a toujours les deux, quel que soit le nombre de joueurs.
    /// </summary>
    public sealed class AreaSales
    {
        public string AreaId = "";

        /// <summary>Tranches ouvertes.</summary>
        public int Blocks = 1;

        /// <summary>Adresses libres, de la première tranche à la dernière.</summary>
        public readonly List<Lot> Free = new List<Lot>();

        public int CountHomes => Free.FindAll(lot => !lot.IsLand).Count;
        public int CountLands => Free.Count - CountHomes;

        /// <param name="isTaken">Vrai si l'adresse a un propriétaire.</param>
        /// <param name="lastTaken">La dernière tranche où quelqu'un a une adresse, ou 0 : elle reste ouverte même si des voisins partent.</param>
        public static AreaSales Of(Area area, Func<Lot, bool> isTaken, int lastTaken)
        {
            var sales = new AreaSales { AreaId = area.Id, Blocks = 0 };
            bool hasHomes = false, hasLands = false;
            foreach (HousingType? type in area.Lots)
            {
                hasHomes |= type != null;
                hasLands |= type == null;
            }
            while (sales.Blocks < lastTaken || (hasHomes && sales.CountHomes == 0) || (hasLands && sales.CountLands == 0))
            {
                sales.Blocks++;
                for (int number = 1; number <= area.Lots.Count; number++)
                {
                    var lot = new Lot(area, sales.Blocks, number);
                    if (!isTaken(lot)) sales.Free.Add(lot);
                }
            }
            return sales;
        }
    }
}
