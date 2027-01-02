using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Core.Tests
{
    /// <summary>Quartiers, cités et adresses à vendre.</summary>
    public class AreaTests
    {
        const string Papayes = "cocody/papayes", Angre = "cocody/angre";

        /// <summary>Les rues du fichier du jeu, comme sur le téléphone.</summary>
        static AreaTests() => LoadShops();

        static string ReadResource(string name) => File.ReadAllText(Path.Combine(Path.GetDirectoryName(Here()), "..", "Resources", name));

        /// <summary>Comme le jeu au démarrage : les rues, l'allure des magasins, puis les magasins.</summary>
        internal static void LoadShops()
        {
            AreaFile.Load(ReadResource("quartiers.txt"));
            StoreLooks.Load(ReadResource("grandes_surfaces.txt"));
            Shop.Load(ReadResource("commerces.txt"));
        }

        static string Here([CallerFilePath] string path = "") => path;

        static Area AreaOf(string id) => (Area)Abidjan.City.FindPlace(id);

        static World NewWorld(int money)
        {
            var world = new World(Abidjan.City, "Aya", 1, start: new StartPoint { Money = 700000, Education = Education.Master });
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.Studio));
            // On ne porte que dix millions : le reste vient d'une ancienne sauvegarde.
            SaveData data = world.Save();
            data.money = money;
            return World.Load(Abidjan.City, data, 1);
        }

        [Test]
        public void EveryStore_HasItsOwnBuildingAndItsInventedName()
        {
            string folder = Path.Combine(Path.GetDirectoryName(Here()), "..", "Resources");
            StoreLooks.Load(File.ReadAllText(Path.Combine(folder, "grandes_surfaces.txt")));
            StreetMap street = null;
            int stores = 0;
            foreach (string raw in File.ReadAllLines(Path.Combine(folder, "quartiers.txt")))
            {
                string[] words = raw.Split(' ');
                if (words[0] == "lieu") street = StreetMap.Of(words[1]);
                if (words[0] != "magasin") continue;
                StoreLook look = StoreLooks.Of(words[1]);
                Assert.IsNotNull(look, raw);
                Assert.AreEqual(look.Model, words[2], raw);
                bool isNamed = false;
                foreach (StreetPlace place in street.Places) isNamed |= place.Name == look.Name;
                Assert.IsTrue(isNamed, $"{street.CommuneId} : {look.Name}");
                stores++;
            }
            Assert.Greater(stores, 20);
        }

        static readonly HashSet<string> FreeInFrontOfADoor = new HashSet<string> { "passant", "passante", "passage_pieton", "passerelle", "parking_24", "parking_40" };

        [Test]
        public void NothingStands_InFrontOfAStoreDoor()
        {
            string folder = Path.Combine(Path.GetDirectoryName(Here()), "..", "Resources");
            StoreLooks.Load(File.ReadAllText(Path.Combine(folder, "grandes_surfaces.txt")));
            StreetMap street = null;
            int doors = 0;
            foreach (string raw in File.ReadAllLines(Path.Combine(folder, "quartiers.txt")))
            {
                string[] words = raw.Split(' ');
                if (words[0] == "lieu") street = StreetMap.Of(words[1]);
                if (words[0] != "magasin") continue;
                foreach (StreetProp store in street.Props)
                {
                    if (store.Model != words[2]) continue;
                    doors++;
                    float shift = StoreLooks.Of(words[1]).Door;
                    double angle = store.Yaw * Math.PI / 180, cos = Math.Cos(angle), sin = Math.Sin(angle);
                    MapPoint At(float x, float y) => new MapPoint((float)(store.X + x * cos + y * sin), (float)(store.Y + y * cos - x * sin));
                    // De la façade au bord opposé de la chaussée, plus le trottoir d'en face.
                    float front = -store.Size.Y / 2f, reach = 0.5f;
                    bool hasRoad = false;
                    for (; reach < 40f; reach += 0.5f)
                    {
                        MapPoint point = At(shift, front - reach);
                        bool isRoad = street.GroundAt(point.X, point.Y) == Ground.Tarmac;
                        if (hasRoad && !isRoad) break;
                        hasRoad |= isRoad;
                    }
                    Assert.IsTrue(hasRoad, $"{street.CommuneId} : {store.Model} ne donne pas sur une rue");
                    reach += 2f;
                    MapPoint middle = At(shift, front - reach / 2f);
                    var aisle = new Block { X = middle.X, Y = middle.Y, Yaw = store.Yaw, Width = 6f, Depth = reach };
                    foreach (StreetProp prop in street.Props)
                    {
                        if (prop == store || prop.Deck != null || FreeInFrontOfADoor.Contains(prop.Model)) continue;
                        PropSize size = prop.Size;
                        bool isTrunk = size.BlockX == 0.5f;
                        var block = new Block { X = prop.X, Y = prop.Y, Yaw = prop.Yaw, Width = isTrunk ? 0.6f : size.X, Depth = isTrunk ? 0.6f : size.Y };
                        Assert.IsFalse(aisle.Overlaps(block), $"{street.CommuneId} : {prop.Model} devant la porte de {store.Model}, en {prop.X}, {prop.Y}");
                    }
                }
            }
            Assert.Greater(doors, 20);
        }

        [Test]
        public void EveryCommune_HasItsQuartersAndEstates()
        {
            int quarters = 0, estates = 0, centers = 0;
            var ids = new HashSet<string>();
            foreach (Area area in Abidjan.City.Areas)
            {
                if (area.IsEstate) estates++;
                else if (area.IsCenter) centers++;
                else quarters++;
                Assert.IsTrue(ids.Add(area.Id), area.Id);
                Assert.IsNull(Abidjan.City.Find(area.Id), "les écrans des communes ne la voient pas");
                Assert.AreEqual(area.Parent.Id, Area.ParentId(area.Id));
                foreach (HousingType? type in area.Lots) Assert.IsTrue(type == null || area.Parent.Offers(type.Value), area.Id);
            }
            Assert.AreEqual(44, quarters);
            Assert.AreEqual(22, estates);
            Assert.AreEqual(19, centers, "les blocs des centres commerciaux");
        }

        [Test]
        public void EveryLot_IsReachedOnFoot()
        {
            foreach (Area area in Abidjan.City.Areas)
            {
                StreetMap street = StreetMap.Of(area.Id);
                IReadOnlyList<Plot> plots = Plots.Of(street);
                Assert.AreEqual(area.Lots.Count, plots.Count, area.Id);
                for (int i = 0; i < plots.Count; i++)
                {
                    Assert.IsNotNull(street.FindPath(street.Spawn, plots[i].Door), $"{area.Id}, n° {i + 1}");
                    if (plots[i].Width > 0f) Assert.IsFalse(street.IsFree(new MapPoint(plots[i].X, plots[i].Y)), $"{area.Id}, n° {i + 1} : on ne traverse pas la maison");
                }
                foreach (StreetPlace place in street.Places) Assert.IsNotNull(street.FindPath(street.Spawn, place.Entrance), $"{area.Id}, {place.Name}");
            }
        }

        [Test]
        public void EveryArea_HasARoadBackToItsCommune()
        {
            foreach (Area area in Abidjan.City.Areas)
            {
                Roads roads = Roads.Of(area.Id);
                Assert.Greater(roads.Exits.Count, 0, area.Id);
                // Une rue mène à sa commune, ou à un quartier de la même commune.
                foreach (RoadExit exit in roads.Exits) Assert.IsTrue(exit.To == area.Parent.Id || (Abidjan.City.FindPlace(exit.To) as Area)?.Parent == area.Parent, area.Id);
                string next = Roads.Way(area.Id, area.Parent.Id)[0];
                CarState car = roads.ArriveFrom(next, 0f);
                Assert.IsTrue(roads.IsClear(car, 1f, 2.2f), area.Id);
                Assert.IsNotNull(roads.RouteOut(car.Place, roads.ExitTo(next, car.Place)), area.Id);
                Assert.AreEqual(area.Parent.Id, Roads.Between(area.Id, "abobo").Count > 0 ? Roads.Between(area.Id, "abobo")[0] : area.Parent.Id);
            }
        }

        [Test]
        public void EveryArea_IsInTheFile_AndFitsTheMap()
        {
            foreach (Area area in Abidjan.City.Areas)
            {
                StreetMap street = StreetMap.Of(area.Id);
                Assert.IsTrue(street.Props.Count > 30 && street.Props.Count <= 222, $"{area.Id} : {street.Props.Count} objets");
                Assert.IsTrue(street.Width * street.Depth <= 17000, $"{area.Id} : {street.Width} x {street.Depth}");
                Assert.GreaterOrEqual(street.Places.Count, 2, area.Id);
                Assert.IsTrue(Has(street, prop => prop.Model == "kiosque" && prop.Sign == "vague"), $"{area.Id}, La Vague");
                Assert.IsTrue(Has(street, prop => prop.Model == "kiosque" && (prop.Sign == "mandarine" || prop.Sign == "atn" || prop.Sign == "bouj")), $"{area.Id}, un opérateur");
                Assert.IsTrue(Has(street, prop => prop.Model == "garbadrome" || prop.Model == "maquis"), $"{area.Id}, un repas");
            }
            Assert.AreEqual(85, AreaFile.Count, "les plans provisoires ne servent plus");
        }

        static bool Has(StreetMap street, Predicate<StreetProp> match)
        {
            foreach (StreetProp prop in street.Props)
                if (match(prop)) return true;
            return false;
        }

        /// <summary>Un objet plein ou une parcelle, à son orientation réelle.</summary>
        struct Block
        {
            public string Name;
            public float X, Y, Yaw, Width, Depth;

            public MapPoint Corner(int i)
            {
                double angle = Yaw * Math.PI / 180, cos = Math.Cos(angle), sin = Math.Sin(angle);
                double x = (i == 0 || i == 3 ? -0.5 : 0.5) * (Width - 0.1), y = (i < 2 ? -0.5 : 0.5) * (Depth - 0.1);
                return new MapPoint((float)(X + x * cos + y * sin), (float)(Y + y * cos - x * sin));
            }

            public bool Overlaps(Block other) => !IsApart(this, other) && !IsApart(other, this);

            static bool IsApart(Block a, Block b)
            {
                for (int i = 0; i < 2; i++)
                {
                    MapPoint from = a.Corner(i), to = a.Corner(i + 1);
                    float nx = to.X - from.X, ny = to.Y - from.Y, minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
                    for (int k = 0; k < 4; k++)
                    {
                        float onA = a.Corner(k).X * nx + a.Corner(k).Y * ny, onB = b.Corner(k).X * nx + b.Corner(k).Y * ny;
                        minA = Math.Min(minA, onA); maxA = Math.Max(maxA, onA); minB = Math.Min(minB, onB); maxB = Math.Max(maxB, onB);
                    }
                    if (maxA <= minB || maxB <= minA) return true;
                }
                return false;
            }
        }

        [Test]
        public void Buildings_NeverOverlap_NorStandOnTheRoad()
        {
            foreach (Area area in Abidjan.City.Areas)
            {
                StreetMap street = StreetMap.Of(area.Id);
                var blocks = new List<Block>();
                foreach (StreetProp prop in street.Props)
                {
                    if (prop.Deck != null) continue;
                    PropSize size = StreetModels.SizeOf(prop.Model);
                    if (size.BlockX > 0.6f) blocks.Add(new Block { Name = prop.Model, X = prop.X, Y = prop.Y, Yaw = prop.Yaw, Width = size.BlockX, Depth = size.BlockY });
                }
                foreach (Plot plot in Plots.Of(street))
                    if (plot.Width > 0f) blocks.Add(new Block { Name = "parcelle", X = plot.X, Y = plot.Y, Yaw = plot.Yaw, Width = plot.Width, Depth = plot.Depth });
                for (int i = 0; i < blocks.Count; i++)
                {
                    for (int j = 0; j < i; j++) Assert.IsFalse(blocks[i].Overlaps(blocks[j]), $"{area.Id} : {blocks[i].Name} sur {blocks[j].Name}, en {blocks[i].X}, {blocks[i].Y}");
                    if (blocks[i].Name != "giratoire")
                        for (int k = 0; k < 4; k++) Assert.AreNotEqual(Ground.Tarmac, street.GroundAt(blocks[i].Corner(k).X, blocks[i].Corner(k).Y), $"{area.Id} : {blocks[i].Name} sur la chaussée, en {blocks[i].X}, {blocks[i].Y}");
                }
            }
        }

        [Test]
        public void Lot_IsReadBackFromItsId()
        {
            var lot = new Lot(AreaOf(Papayes), 3, 7);
            Assert.AreEqual("cocody/papayes/3/7", lot.Id);
            Assert.AreEqual("Cité Les Papayés, 3e tranche, n° 7", lot.Address);
            Assert.IsTrue(lot.Equals(Lot.Parse(Abidjan.City, lot.Id)));
            foreach (string wrong in new[] { "", null, "cocody", "cocody/papayes", "cocody/papayes/0/1", "cocody/papayes/1/11", "cocody/papayes/1/0", "cocody/papayes/un/1", "cocody/nulle/1/1", "cocody/papayes/1/1/1" })
                Assert.IsNull(Lot.Parse(Abidjan.City, wrong), wrong ?? "rien");
        }

        [Test]
        public void NextBlock_OpensWhenHomesOrLandsRunOut()
        {
            Area area = AreaOf(Papayes);
            var taken = new HashSet<string>();
            AreaSales Sales(int last) => AreaSales.Of(area, lot => taken.Contains(lot.Id), last);
            Assert.AreEqual(1, Sales(0).Blocks);
            Assert.AreEqual(7, Sales(0).CountHomes);
            Assert.AreEqual(3, Sales(0).CountLands);

            foreach (Lot lot in Sales(0).Free)
                if (lot.IsLand) taken.Add(lot.Id);
            AreaSales next = Sales(1);
            Assert.AreEqual(2, next.Blocks, "plus de terrain : la deuxième tranche s'ouvre");
            Assert.AreEqual(14, next.CountHomes, "les maisons de la première restent à vendre");
            Assert.AreEqual(3, next.CountLands);

            // Quel que soit le nombre de joueurs, il reste toujours les deux.
            for (int player = 0; player < 60; player++)
            {
                AreaSales sales = Sales(next.Blocks);
                Assert.Greater(sales.CountHomes, 0);
                Assert.Greater(sales.CountLands, 0);
                taken.Add(sales.Free.Find(lot => !lot.IsLand).Id);
            }
            taken.Clear();
            Assert.AreEqual(5, Sales(5).Blocks, "une tranche habitée ne se referme pas");
        }

        [Test]
        public void HomeInAnEstate_KeepsItsAddress()
        {
            World world = NewWorld(80000000);
            var lot = new Lot(AreaOf(Papayes), 2, 1);
            Assert.IsTrue(world.BuyHome(lot.Area.Parent, lot.Type.Value, false, lot));
            Assert.AreEqual("cocody", world.Commune.Id, "les prix et les factures sont ceux de la commune");
            Assert.AreEqual(Papayes, world.StreetId);
            Assert.AreEqual(2, world.StreetBlock);
            Assert.IsFalse(world.BuyHome(lot.Area.Parent, lot.Type.Value, false, lot), "déjà à elle");

            World again = World.Load(Abidjan.City, world.Save(), 0);
            Assert.IsTrue(lot.Equals(again.HomeLot));
            Assert.IsTrue(world.SellHome());
            Assert.IsNull(world.HomeLot);
        }

        /// <summary>Une enseigne sans dessin arrête l'affichage de toute la rue.</summary>
        [Test]
        public void EverySign_IsDrawnOnABoard()
        {
            var drawn = new HashSet<string>();
            foreach (string board in new[] { "enseignes", "enseignes_quartiers", "enseignes_magasins" })
                foreach (string line in ReadResource(Path.Combine("Textures", board + "_plan.txt")).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)) drawn.Add(line.Split(' ')[0]);
            var plans = new HashSet<string>();
            foreach (Commune commune in Abidjan.City.Communes) plans.Add(commune.Id);
            foreach (string line in ReadResource("quartiers.txt").Split('\n'))
                if (line.StartsWith("lieu ")) plans.Add(line.Split(' ')[1]);
            foreach (Shop shop in Shop.All) plans.Add(shop.PlanId);
            var missing = new SortedSet<string>();
            foreach (string plan in plans)
                foreach (StreetProp prop in StreetMap.Of(plan).Props)
                    // Les murs et la porte portent la clé de leurs couleurs, pas une enseigne.
                    if (prop.Sign != null && prop.Model != "mur_enseigne" && prop.Model != "porte_enseigne" && !drawn.Contains(prop.Sign)) missing.Add($"{prop.Model} {prop.Sign}");
            Assert.IsEmpty(missing);
        }

        [Test]
        public void LandInAQuarter_BecomesHome()
        {
            World world = NewWorld(80000000);
            var lot = new Lot(AreaOf(Angre), 1, 3);
            Assert.IsTrue(lot.IsLand);
            Assert.IsTrue(world.BuyLand(lot.Area.Parent, HousingType.TwoRooms, lot));
            Assert.IsTrue(lot.Equals(world.SiteLot));
            Assert.AreEqual("abobo", world.StreetId, "elle garde son logement pendant les travaux");
            Assert.IsTrue(lot.Equals(World.Load(Abidjan.City, world.Save(), 0).SiteLot));
            for (BuildStage stage = BuildStage.Foundations; stage <= BuildStage.Finished; stage++)
            {
                Assert.IsTrue(world.Build(), stage.ToString());
                world.AdvanceTo(world.Clock.TotalMinutes + Works.Minutes(stage) + 5, true);
            }
            Assert.IsTrue(world.MoveIn());
            Assert.IsTrue(lot.Equals(world.HomeLot));
            Assert.IsNull(world.SiteLot);
            Assert.AreEqual(Angre, world.StreetId);
        }
    }
}
