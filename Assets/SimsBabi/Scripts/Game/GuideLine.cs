using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Le trajet du GPS peint au sol, à pied comme en voiture : un filet orange, fin et transparent, pour guider sans gêner. Un seul dessin.</summary>
    public sealed class GuideLine : MonoBehaviour
    {
        /// <summary>L'orange du logo.</summary>
        public static readonly Color Orange = new Color(1f, 0.54f, 0.07f);

        const float Lift = 0.15f, Reach = 90f, FadeMeters = 25f, FootWidth = 0.14f, CarWidth = 0.28f, Strength = 0.45f;
        const int Near = 30, JoinPoints = 3;

        readonly List<Vector3> points = new List<Vector3>(), way = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> flat = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        MapPoint[] line;
        int passed;
        Mesh mesh;
        MeshRenderer view;

        void Awake()
        {
            mesh = new Mesh { name = "Trajet" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = Resources.Load<Material>("Materiaux/Poussiere");
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.enabled = false;
        }

        void OnDestroy() => Destroy(mesh);

        /// <param name="path">Le trajet, de mètre en mètre ; null pour l'effacer.</param>
        /// <param name="here">Le joueur ou sa voiture.</param>
        public void Tick(MapPoint[] path, MapPoint here, bool isDriving)
        {
            if (path == null || path.Length < 2)
            {
                line = null;
                if (view.enabled) view.enabled = false;
                return;
            }
            if (path != line)
            {
                line = path;
                passed = 0;
            }
            int best = passed;
            for (int i = passed; i < Mathf.Min(line.Length, passed + Near); i++)
                if (StreetMap.Distance(line[i], here) < StreetMap.Distance(line[best], here)) best = i;
            passed = best;

            way.Clear();
            way.Add(new Vector3(here.X, Lift, here.Y));
            int first = Mathf.Min(passed + JoinPoints, line.Length - 1);
            for (int i = first; i < line.Length && i - first < Reach; i++)
            {
                var next = new Vector3(line[i].X, Lift, line[i].Y);
                if ((next - way[way.Count - 1]).sqrMagnitude > 0.04f) way.Add(next);
            }
            Build(isDriving ? CarWidth : FootWidth);
        }

        void Build(float width)
        {
            points.Clear();
            colors.Clear();
            flat.Clear();
            triangles.Clear();
            view.enabled = way.Count > 1;
            mesh.Clear();
            if (way.Count < 2) return;
            Color color = Orange.linear;
            color.a = Strength;
            Ribbon(width / 2f, color);
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0, flat);
            mesh.SetUVs(1, flat);
            mesh.SetTriangles(triangles, 0);
        }

        Vector3 Along(int i) => (way[Mathf.Min(way.Count - 1, i + 1)] - way[Mathf.Max(0, i - 1)]).normalized;
        static Vector3 Right(Vector3 way) => new Vector3(way.z, 0f, -way.x);

        /// <summary>Loin devant, le trait s'efface.</summary>
        Color Fade(Color color, int i)
        {
            color.a *= way.Count < Reach ? 1f : Mathf.Clamp01((way.Count - 1 - i) / FadeMeters);
            return color;
        }

        void Add(Vector3 place, Color color)
        {
            points.Add(place);
            colors.Add(color);
            flat.Add(Vector2.zero);
        }

        void Ribbon(float half, Color color)
        {
            int start = points.Count;
            for (int i = 0; i < way.Count; i++)
            {
                Vector3 side = Right(Along(i)) * half;
                Add(way[i] - side, Fade(color, i));
                Add(way[i] + side, Fade(color, i));
                if (i == 0) continue;
                int a = start + 2 * i;
                triangles.AddRange(new[] { a - 2, a, a + 1, a - 2, a + 1, a - 1 });
            }
        }
    }
}
