namespace SimsBabi.Core
{
    /// <summary>Partie de départ : une maison de quatre pièces et deux habitants.</summary>
    public static class StarterHouse
    {
        // Emprise de la maison, bornes incluses.
        public const int MinX = 2, MaxX = 13, MinY = 2, MaxY = 9;

        public static World Create(int seed)
        {
            var world = new World(16, 12, 150000, seed);

            // Murs extérieurs : cases (2,2) à (13,9), porte d'entrée en x = 5.
            for (int x = 2; x <= 13; x++)
            {
                if (x != 5) Wall(world, x, 1, false);
                Wall(world, x, 9, false);
            }
            for (int y = 2; y <= 9; y++)
            {
                Wall(world, 1, y, true);
                Wall(world, 13, y, true);
            }

            // Cloison salon / chambre (porte en y = 7) et salon / salle de bain (porte en y = 3).
            for (int y = 2; y <= 9; y++)
                if (y != 3 && y != 7) Wall(world, 8, y, true);
            // Cloison salle de bain / chambre.
            for (int x = 9; x <= 13; x++) Wall(world, x, 4, false);
            // Cuisine, ouverte sur le salon entre x = 5 et x = 6.
            for (int x = 2; x <= 8; x++)
                if (x != 5 && x != 6) Wall(world, x, 6, false);

            Put(world, "fridge", 2, 9, 0);
            Put(world, "desk", 6, 9, 0);
            Put(world, "sofa", 3, 5, 0);
            Put(world, "phone", 8, 5, 1);
            Put(world, "toilet", 13, 2, 1);
            Put(world, "shower", 11, 4, 0);
            Put(world, "bed", 10, 8, 0);
            Put(world, "bed", 12, 8, 0);

            world.AddSim("Aya", new Cell(4, 3));
            world.AddSim("Koffi", new Cell(6, 4));
            return world;
        }

        static void Wall(World world, int x, int y, bool vertical) =>
            world.Grid.SetWall(new WallEdge(x, y, vertical), true);

        static void Put(World world, string id, int x, int y, int rotation) =>
            world.Place(FurnitureCatalog.Get(id), new Cell(x, y), rotation);
    }
}
