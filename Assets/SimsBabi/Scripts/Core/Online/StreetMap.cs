using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    public sealed class StreetProp
    {
        public string Model;
        public float X, Y, Yaw;
        /// <summary>Demi-taille de l'emprise au sol ; 0 = on passe au travers.</summary>
        public float HalfX, HalfY;
    }

    /// <summary>
    /// Une rue où l'on se promène. Le serveur et le téléphone partagent ce plan :
    /// l'un vérifie les trajets, l'autre dessine le décor. X suit la rue, Y la traverse, en mètres.
    /// </summary>
    public sealed class StreetMap
    {
        public const float Length = 60f, Width = 16f;
        /// <summary>Limites de la chaussée ; le reste est du trottoir en terre.</summary>
        public const float RoadMinY = 5f, RoadMaxY = 11f;

        public static readonly MapPoint Spawn = new MapPoint(30f, 3f);

        public readonly string DistrictId;
        public readonly IReadOnlyList<StreetProp> Props;
        readonly HouseGrid grid = new HouseGrid((int)Length, (int)Width);

        StreetMap(string districtId, StreetProp[] props)
        {
            DistrictId = districtId;
            Props = props;
            foreach (StreetProp prop in props)
                for (int x = 0; x < grid.Width; x++)
                    for (int y = 0; y < grid.Height; y++)
                        if (Math.Abs(x + 0.5f - prop.X) < prop.HalfX + 0.3f && Math.Abs(y + 0.5f - prop.Y) < prop.HalfY + 0.3f && prop.HalfX > 0f)
                            grid.SetBlocked(new Cell(x, y), true);
        }

        /// <summary>Rue de maquis à Yopougon : tables sous les parasols, gbaka et taxis garés.</summary>
        public static readonly StreetMap Yopougon = new StreetMap("yopougon", new[]
        {
            Prop("parasol", 24f, 13.6f, 0f, 1f, 1f), Prop("parasol", 28f, 14f, 30f, 1f, 1f), Prop("parasol", 36f, 13.7f, 60f, 1f, 1f),
            Prop("parasol", 40f, 14.1f, 10f, 1f, 1f), Prop("gbaka", 15f, 10f, 90f, 2.3f, 1.2f), Prop("taxi", 46f, 10f, 90f, 2.1f, 1.1f),
            Prop("woro", 9f, 6f, -90f, 2.1f, 1.1f), Prop("palmier_a", 5f, 13.5f, 20f, 0.4f, 0.4f), Prop("palmier_b", 33f, 14.6f, 200f, 0.4f, 0.4f),
            Prop("palmier_a", 54f, 13.6f, 90f, 0.4f, 0.4f), Prop("palmier_b", 20f, 1.4f, 40f, 0.4f, 0.4f), Prop("palmier_a", 44f, 1.5f, 130f, 0.4f, 0.4f),
            Prop("table", 24f, 2f, 0f, 1f, 0.5f), Prop("table", 38f, 2f, 0f, 1f, 0.5f), Prop("radio", 32f, 15.2f, 0f, 0.4f, 0.3f),
        });

        static StreetProp Prop(string model, float x, float y, float yaw, float halfX, float halfY) =>
            new StreetProp { Model = model, X = x, Y = y, Yaw = yaw, HalfX = halfX, HalfY = halfY };

        public bool IsFree(MapPoint p) => grid.IsFree(CellOf(p));

        static Cell CellOf(MapPoint p) => new Cell((int)Math.Floor(p.X), (int)Math.Floor(p.Y));
        static MapPoint CenterOf(Cell c) => new MapPoint(c.X + 0.5f, c.Y + 0.5f);

        public static float Distance(MapPoint a, MapPoint b)
        {
            float x = a.X - b.X, y = a.Y - b.Y;
            return (float)Math.Sqrt(x * x + y * y);
        }

        /// <summary>Trajet qui contourne les obstacles, ou null si la destination est inaccessible.</summary>
        public MapPoint[] FindPath(MapPoint from, MapPoint to)
        {
            if (float.IsNaN(to.X) || float.IsNaN(to.Y) || !IsFree(to)) return null;
            if (IsClear(from, to)) return new[] { from, to };
            List<Cell> cells = Pathfinder.Find(grid, CellOf(from), new[] { CellOf(to) });
            if (cells == null) return null;

            // On coupe au plus droit : seuls les vrais virages restent.
            var points = new List<MapPoint> { from };
            MapPoint previous = from;
            foreach (Cell cell in cells)
            {
                MapPoint next = CenterOf(cell);
                if (!IsClear(points[points.Count - 1], next)) points.Add(previous);
                previous = next;
            }
            if (!IsClear(points[points.Count - 1], to)) points.Add(previous);
            points.Add(to);
            return points.ToArray();
        }

        bool IsClear(MapPoint a, MapPoint b)
        {
            int steps = Math.Max(1, (int)(Distance(a, b) / 0.05f));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (!IsFree(new MapPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t))) return false;
            }
            return true;
        }
    }
}
