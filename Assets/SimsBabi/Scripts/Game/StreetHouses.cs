using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les maisons des joueurs, chacune sur sa parcelle : portes fermées et toit posé, vues de la rue.</summary>
    public sealed class StreetHouses : MonoBehaviour
    {
        const float Overhang = 0.8f;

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
        Color original;
        int shownVersion = -1;

        public void Initialize(StreetView newStreet, Shapes newShapes)
        {
            street = newStreet;
            shapes = newShapes;
            plots = Plots.Of(StreetMap.Of(street.CommuneId));
            original = HouseShell.OriginalPaint(street.CommuneId);
        }

        public void Tick(OnlineClient client)
        {
            // Pendant un trajet, les maisons reçues sont déjà celles de l'autre commune.
            if (shownVersion == client.FacadesVersion || client.StreetCommuneId != street.CommuneId) return;
            shownVersion = client.FacadesVersion;
            gone.Clear();
            foreach (int plot in houses.Keys)
                if (!client.Facades.TryGetValue(plot, out Facade facade) || facade != houses[plot].Facade) gone.Add(plot);
            foreach (int plot in gone)
            {
                street.ShowHouse(plots[plot], null);
                MeshBuilder.Clear(houses[plot].Object);
                houses.Remove(plot);
            }
            foreach (KeyValuePair<int, Facade> entry in client.Facades)
            {
                if (houses.ContainsKey(entry.Key) || entry.Key >= plots.Count) continue;
                GameObject house = Build(entry.Value.House, plots[entry.Key]);
                street.ShowHouse(plots[entry.Key], house);
                houses.Add(entry.Key, new Built { Facade = entry.Value, Object = house });
            }
        }

        GameObject Build(HouseGrid grid, Plot plot)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Cell cell in grid.Floors)
            {
                minX = Mathf.Min(minX, cell.X - 0.5f);
                maxX = Mathf.Max(maxX, cell.X + 0.5f);
                minY = Mathf.Min(minY, cell.Y - 0.5f);
                maxY = Mathf.Max(maxY, cell.Y + 0.5f);
            }
            float scale = Mathf.Min(1f, Mathf.Min(plot.Width / (maxX - minX + Overhang), plot.Depth / (maxY - minY + Overhang)));

            var house = new GameObject("Maison");
            house.transform.SetParent(transform, false);
            house.transform.localPosition = new Vector3(plot.X, 0f, plot.Y);
            house.transform.localRotation = Quaternion.Euler(0f, plot.Yaw, 0f);
            for (int level = 0; level <= grid.HighestLevel; level++)
            {
                var builder = new MeshBuilder();
                var shell = new HouseShell(builder, shapes, grid, original) { IsClosed = true };
                foreach (WallEdge edge in grid.Walls)
                {
                    if (edge.Level != level) continue;
                    shell.AddWall(edge, false);
                    if (level < grid.HighestLevel && grid.LookOf(edge).Kind != WallKind.Rail) MansionParts.AddSlab(builder, shapes, edge);
                }
                // Une terrasse se voit d'en face : son sol ferme la maison du dessous.
                if (level > 0) shell.AddFloors(level);
                shell.AddRoof(level);
                var floor = new GameObject("Niveau");
                floor.transform.SetParent(house.transform, false);
                floor.transform.localScale = Vector3.one * scale;
                // La façade vient au bord de la parcelle, côté rue.
                floor.transform.localPosition = new Vector3(-(minX + maxX) / 2f * scale, level * Shapes.StoreyHeight * scale, (Overhang / 2f - minY) * scale - plot.Depth / 2f);
                builder.Build(floor.transform);
            }
            return house;
        }
    }
}
