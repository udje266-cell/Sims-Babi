using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les maisons des joueurs, chacune sur sa parcelle : portes fermées et toit posé, vues de la rue. Leurs commerces aussi.
    /// Dans une cité ou un quartier, on voit aussi les chantiers, les maisons à vendre et les terrains vierges.
    /// </summary>
    public sealed class StreetHouses : MonoBehaviour
    {
        const float Overhang = 0.8f;

        /// <summary>Taille des dix bâtiments « commerce_ », la même pour tous (Outils/blender/commerces.py).</summary>
        const float ShopWidth = 10f, ShopDepth = 8f;

        sealed class Built
        {
            public Facade Facade;
            public GameObject Object;
        }

        readonly Dictionary<int, Built> houses = new Dictionary<int, Built>();
        readonly List<int> gone = new List<int>();
        StreetView street;
        Shapes shapes;
        IReadOnlyList<Plot> plots;

        /// <summary>Dans un quartier ou une cité : ce que montre chaque parcelle tant que personne ne l'a achetée. Vide ailleurs.</summary>
        readonly List<Facade> unsold = new List<Facade>();
        Color original;
        int shownVersion = -1;

        public void Initialize(StreetView newStreet, Shapes newShapes)
        {
            street = newStreet;
            shapes = newShapes;
            plots = Plots.Of(StreetMap.Of(street.CommuneId));
            original = HouseShell.OriginalPaint(Area.ParentId(street.CommuneId));
            if (!(Abidjan.City.FindPlace(street.CommuneId) is Area area)) return;
            var models = new Dictionary<HousingType, HouseGrid>();
            for (int i = 0; i < area.Lots.Count; i++)
            {
                HouseGrid house = null;
                if (area.Lots[i] is HousingType type && !models.TryGetValue(type, out house)) models.Add(type, house = Facade.Of(World.Plan(type, Fitting.Empty).Grid));
                unsold.Add(new Facade { Plot = i, House = house });
            }
        }

        public void Tick(OnlineClient client)
        {
            // Pendant un trajet, les maisons reçues sont déjà celles de l'autre commune.
            if (shownVersion == client.FacadesVersion || client.StreetCommuneId != street.CommuneId) return;
            shownVersion = client.FacadesVersion;
            gone.Clear();
            foreach (int plot in houses.Keys)
                if (ShownAt(client, plot) != houses[plot].Facade) gone.Add(plot);
            foreach (int plot in gone)
            {
                street.ShowHouse(plots[plot], null);
                MeshBuilder.Clear(houses[plot].Object);
                houses.Remove(plot);
            }
            for (int i = 0; i < plots.Count; i++)
            {
                Facade shown = ShownAt(client, i);
                // Largeur nulle : un appartement, déjà dessiné avec son immeuble.
                if (shown == null || houses.ContainsKey(i) || plots[i].Width <= 0f) continue;
                bool isLand = shown.House == null && !shown.IsBusiness;
                GameObject house = isLand ? BuildLand(plots[i]) : shown.IsBusiness ? BuildShop(shown.BusinessId, plots[i]) : Build(shown, plots[i]);
                // Un terrain vide ne cache personne.
                if (!isLand && shown.Stage > BuildStage.Foundations) street.ShowHouse(plots[i], house);
                houses.Add(i, new Built { Facade = shown, Object = house });
            }
        }

        /// <summary>La maison du propriétaire, ou ce qui est à vendre ; null s'il n'y a rien à ajouter au décor.</summary>
        Facade ShownAt(OnlineClient client, int plot) => client.Facades.TryGetValue(plot, out Facade facade) ? facade : plot < unsold.Count ? unsold[plot] : null;

        GameObject BuildShop(string kindId, Plot plot)
        {
            float scale = Mathf.Min(1f, plot.Width / ShopWidth, plot.Depth / ShopDepth);
            GameObject shop = Child(plot);
            var body = new GameObject("Bâtiment");
            body.transform.SetParent(shop.transform, false);
            body.transform.localScale = Vector3.one * scale;
            body.transform.localPosition = new Vector3(0f, 0f, (ShopDepth * scale - plot.Depth) / 2f);
            shapes.AddModel(body.transform, "commerce_" + kindId, Vector3.zero);
            if (kindId == "lavage") shapes.AddModel(body.transform, "karite", new Vector3(-3.1f, 0.06f, 0.2f), 180f);
            if (kindId == "gbakas")
            {
                shapes.AddModel(body.transform, "gbaka", new Vector3(-3.3f, 0.06f, 0.5f));
                shapes.AddModel(body.transform, "gbaka_b", new Vector3(-0.2f, 0.06f, 0.9f));
            }
            return shop;
        }

        /// <summary>Un terrain vierge : quatre piquets, une corde et le panneau du côté de la rue.</summary>
        GameObject BuildLand(Plot plot)
        {
            const float height = 0.7f, thickness = 0.09f;
            GameObject land = Child(plot);
            var builder = new MeshBuilder();
            Material wood = shapes.GetMaterial(new Color(0.62f, 0.44f, 0.26f)), cord = shapes.GetMaterial(new Color(0.95f, 0.78f, 0.2f));
            float x = plot.Width / 2f - 0.3f, y = plot.Depth / 2f - 0.3f;
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float end in new[] { -1f, 0f, 1f })
                {
                    builder.Box(wood, new Vector3(side * x, height / 2f, end * y), new Vector3(thickness, height, thickness));
                    if (end != 0f) builder.Box(cord, new Vector3(0f, height * 0.8f, end * y), new Vector3(2f * x, 0.035f, 0.035f));
                }
                builder.Box(cord, new Vector3(side * x, height * 0.8f, 0f), new Vector3(0.035f, 0.035f, 2f * y));
            }
            AddSaleSign(builder, 0f, -y + 0.5f, 3.4f);
            builder.Build(land.transform);
            return land;
        }

        /// <summary>« À vendre », tourné vers la rue et lisible des deux côtés.</summary>
        void AddSaleSign(MeshBuilder builder, float x, float z, float width)
        {
            const string sign = "a_vendre";
            const float bottom = 0.75f;
            float height = Sculptor.SignHeight(sign, width);
            var sculptor = new Sculptor(builder, shapes);
            foreach (float side in new[] { -1f, 1f }) sculptor.Block(Paint.DarkWood, x + side * width * 0.42f, 0f, z, 0.1f, bottom + height, 0.1f);
            sculptor.Block(Paint.White, x, bottom, z - 0.08f, width + 0.08f, height + 0.08f, 0.06f);
            sculptor.Sign(sign, x, bottom + 0.04f + height / 2f, z - 0.12f, width);
        }

        GameObject Child(Plot plot)
        {
            var child = new GameObject("Maison");
            child.transform.SetParent(transform, false);
            child.transform.localPosition = new Vector3(plot.X, 0f, plot.Y);
            child.transform.localRotation = Quaternion.Euler(0f, plot.Yaw, 0f);
            return child;
        }

        GameObject Build(Facade facade, Plot plot)
        {
            HouseGrid grid = facade.House;
            bool isBare = facade.Stage != BuildStage.Finished;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Cell cell in grid.Floors)
            {
                minX = Mathf.Min(minX, cell.X - 0.5f);
                maxX = Mathf.Max(maxX, cell.X + 0.5f);
                minY = Mathf.Min(minY, cell.Y - 0.5f);
                maxY = Mathf.Max(maxY, cell.Y + 0.5f);
            }
            float scale = Mathf.Min(1f, Mathf.Min(plot.Width / (maxX - minX + Overhang), plot.Depth / (maxY - minY + Overhang)));

            GameObject house = Child(plot);
            for (int level = 0; level <= grid.HighestLevel; level++)
            {
                var builder = new MeshBuilder();
                var shell = new HouseShell(builder, shapes, grid, original) { IsClosed = true, IsBare = isBare };
                if (isBare && level == 0) Worksite.Build(builder, grid, facade.Stage, shapes);
                if (facade.Stage >= BuildStage.Walls)
                    foreach (WallEdge edge in grid.Walls)
                    {
                        if (edge.Level != level) continue;
                        shell.AddWall(edge, false);
                        if (level < grid.HighestLevel && grid.LookOf(edge).Kind != WallKind.Rail) MansionParts.AddSlab(builder, shapes, edge);
                    }
                // Une terrasse se voit d'en face : son sol ferme la maison du dessous.
                if (level > 0 && !isBare) shell.AddFloors(level);
                if (!isBare) shell.AddRoof(level);
                var floor = new GameObject("Niveau");
                floor.transform.SetParent(house.transform, false);
                floor.transform.localScale = Vector3.one * scale;
                // La façade vient au bord de la parcelle, côté rue.
                floor.transform.localPosition = new Vector3(-(minX + maxX) / 2f * scale, level * Shapes.StoreyHeight * scale, (Overhang / 2f - minY) * scale - plot.Depth / 2f);
                builder.Build(floor.transform);
            }
            if (facade.Id.Length == 0)
            {
                // À côté de la porte, au bord du trottoir.
                var sign = new MeshBuilder();
                AddSaleSign(sign, plot.Width / 2f - 1.3f, -plot.Depth / 2f + 0.2f, 2f);
                sign.Build(house.transform);
            }
            return house;
        }
    }
}
