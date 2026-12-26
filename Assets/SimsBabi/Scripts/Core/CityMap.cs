using System;
using System.Collections.Generic;
using System.Globalization;

namespace SimsBabi.Core
{
    public readonly struct MapPoint
    {
        public readonly float X;
        public readonly float Y;
        public MapPoint(float x, float y) { X = x; Y = y; }
    }

    /// <summary>Un morceau de terre d'une commune, déjà découpé en triangles.</summary>
    public sealed class MapPolygon
    {
        public MapPoint[] Points;
        /// <summary>Nombre de points du contour extérieur ; les suivants sont des trous.</summary>
        public int OutlineCount;
        public int[] Triangles;
    }

    public sealed class MapArea
    {
        public string CommuneId;
        public MapPoint Center;
        public readonly List<MapPolygon> Polygons = new List<MapPolygon>();

        public bool Contains(MapPoint p)
        {
            foreach (MapPolygon polygon in Polygons)
            {
                MapPoint[] v = polygon.Points;
                int[] t = polygon.Triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    float a = Side(p, v[t[i]], v[t[i + 1]]);
                    float b = Side(p, v[t[i + 1]], v[t[i + 2]]);
                    float c = Side(p, v[t[i + 2]], v[t[i]]);
                    if ((a >= 0f && b >= 0f && c >= 0f) || (a <= 0f && b <= 0f && c <= 0f)) return true;
                }
            }
            return false;
        }

        static float Side(MapPoint p, MapPoint a, MapPoint b) =>
            (p.X - b.X) * (a.Y - b.Y) - (a.X - b.X) * (p.Y - b.Y);
    }

    /// <summary>Carte réelle d'une ville : contours des communes et grands axes, en kilomètres.</summary>
    public sealed class CityMap
    {
        public readonly List<MapArea> Areas = new List<MapArea>();
        public readonly List<MapPoint[]> Roads = new List<MapPoint[]>();

        public MapArea AreaAt(MapPoint p)
        {
            foreach (MapArea area in Areas)
                if (area.Contains(p)) return area;
            return null;
        }

        /// <summary>Lit le format texte produit par Outils/carte.py.</summary>
        public static CityMap Parse(string text)
        {
            var map = new CityMap();
            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] parts = line.Split(' ');
                switch (parts[0])
                {
                    case "commune":
                        map.Areas.Add(new MapArea
                        {
                            CommuneId = parts[1],
                            Center = new MapPoint(Number(parts[2]), Number(parts[3]))
                        });
                        break;
                    case "contour":
                        map.Areas[map.Areas.Count - 1].Polygons.Add(new MapPolygon
                        {
                            OutlineCount = int.Parse(parts[1], CultureInfo.InvariantCulture),
                            Points = Points(parts, 2)
                        });
                        break;
                    case "triangles":
                        List<MapPolygon> polygons = map.Areas[map.Areas.Count - 1].Polygons;
                        var triangles = new int[parts.Length - 1];
                        for (int i = 0; i < triangles.Length; i++)
                            triangles[i] = int.Parse(parts[i + 1], CultureInfo.InvariantCulture);
                        polygons[polygons.Count - 1].Triangles = triangles;
                        break;
                    case "route":
                        map.Roads.Add(Points(parts, 1));
                        break;
                    default:
                        throw new FormatException($"Ligne de carte inconnue : {parts[0]}");
                }
            }
            return map;
        }

        static MapPoint[] Points(string[] parts, int first)
        {
            var points = new MapPoint[parts.Length - first];
            for (int i = 0; i < points.Length; i++)
            {
                string[] xy = parts[first + i].Split(',');
                points[i] = new MapPoint(Number(xy[0]), Number(xy[1]));
            }
            return points;
        }

        static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
