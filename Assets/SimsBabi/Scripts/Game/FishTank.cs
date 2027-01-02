using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>L'eau, les poissons et les bulles de l'aquarium. Les poissons nagent dans toute la profondeur du bac, et montent à la surface quand on les nourrit.</summary>
    public sealed class FishTank : MonoBehaviour
    {
        const int Bubbles = 6;

        // Le bac du modèle (Outils/metiers/aquarium.py), vu de l'intérieur.
        const float HalfWidth = 0.879f, Front = -0.2f, Back = 0.296f, Bottom = 0.65f, Surface = 1.195f;
        const float FishScale = 2f, Reach = 0.7f, Gather = 1.4f, BubbleX = -0.02f, BubbleLow = 0.76f;

        /// <summary>La place de chacun : profondeur et hauteur. Ceux du fond passent au-dessus des rochers.</summary>
        static readonly Vector2[] Lanes = { new Vector2(-0.13f, 0.84f), new Vector2(0.03f, 1.06f), new Vector2(0.17f, 0.97f), new Vector2(-0.06f, 0.95f), new Vector2(0.11f, 1.11f), new Vector2(-0.12f, 1.07f) };

        readonly Transform[] fish = new Transform[Lanes.Length], bubbles = new Transform[Bubbles];
        float gather;

        /// <summary>Jusqu'à quand on les nourrit, en secondes de Time.time.</summary>
        float fedUntil;

        static Mesh water;

        public static void Add(GameObject tank, Shapes shapes)
        {
            var added = tank.AddComponent<FishTank>();
            for (int i = 0; i < Lanes.Length; i++)
            {
                added.fish[i] = shapes.AddModel(tank.transform, i % 3 == 2 ? "objet_poisson_bleu" : i % 3 == 1 ? "objet_poisson_jaune" : "objet_poisson_orange", Vector3.zero).transform;
                added.fish[i].localScale *= FishScale;
            }
            for (int i = 0; i < Bubbles; i++) added.bubbles[i] = shapes.AddModel(tank.transform, "objet_bulle", Vector3.zero).transform;

            var glass = new GameObject("Eau", typeof(MeshFilter), typeof(MeshRenderer));
            glass.transform.SetParent(tank.transform, false);
            if (water == null) water = Water();
            glass.GetComponent<MeshFilter>().sharedMesh = water;
            var view = glass.GetComponent<MeshRenderer>();
            view.sharedMaterial = Resources.Load<Material>("Materiaux/Aquarium");
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
        }

        /// <summary>Trois vitres, et la surface. Le fond du bac est dans le modèle.</summary>
        static Mesh Water()
        {
            var corners = new[] { new Vector2(-HalfWidth, Back), new Vector2(-HalfWidth, Front), new Vector2(HalfWidth, Front), new Vector2(HalfWidth, Back) };
            var points = new Vector3[16];
            var places = new Vector2[16];
            var triangles = new int[24];
            for (int side = 0; side < 4; side++)
            {
                int first = side * 4;
                if (side < 3)
                {
                    Vector2 a = corners[side], b = corners[side + 1];
                    points[first] = new Vector3(a.x, Bottom, a.y);
                    points[first + 1] = new Vector3(a.x, Surface, a.y);
                    points[first + 2] = new Vector3(b.x, Surface, b.y);
                    points[first + 3] = new Vector3(b.x, Bottom, b.y);
                    places[first + 1] = places[first + 2] = new Vector2(0f, 1f);
                }
                else
                    for (int i = 0; i < 4; i++)
                    {
                        points[first + i] = new Vector3(corners[i].x, Surface, corners[i].y);
                        places[first + i] = Vector2.one;
                    }
                new[] { first, first + 1, first + 2, first, first + 2, first + 3 }.CopyTo(triangles, side * 6);
            }
            var mesh = new Mesh { name = "Eau de l'aquarium" };
            mesh.SetVertices(new List<Vector3>(points));
            mesh.SetUVs(0, new List<Vector2>(places));
            mesh.SetTriangles(new List<int>(triangles), 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Feed() => fedUntil = Time.time + 0.5f;

        void Update()
        {
            gather = Mathf.MoveTowards(gather, Time.time < fedUntil ? 1f : 0f, Time.deltaTime / Gather);
            float pull = Mathf.SmoothStep(0f, 1f, gather);
            for (int i = 0; i < fish.Length; i++)
            {
                float pace = 0.32f + 0.07f * i, at = Time.time * pace + i * 2.1f;
                // Nourris, ils tournent court sous la main ; sinon, toute la largeur du bac.
                float reach = Mathf.Lerp(Reach, 0.2f, pull), x = reach * Mathf.Sin(at) + pull * (i - 2.5f) * 0.07f, way = Mathf.Cos(at);
                float y = Mathf.Lerp(Lanes[i].y + 0.03f * Mathf.Sin(at * 2.7f), Surface - 0.05f - 0.015f * (i % 3), pull), z = Lanes[i].x + 0.03f * Mathf.Sin(at * 1.3f);
                fish[i].localPosition = new Vector3(x, y, z);
                // Le demi-tour se fait au bout, en douceur, et la queue bat.
                fish[i].localRotation = Quaternion.Euler(0f, Mathf.LerpAngle(-90f, 90f, Mathf.Clamp01(0.5f + 2.2f * way)) + 9f * Mathf.Sin(Time.time * (7f + i)), 0f);
            }
            for (int i = 0; i < Bubbles; i++)
            {
                float share = Mathf.Repeat(Time.time * 0.22f + (float)i / Bubbles, 1f);
                bubbles[i].localPosition = new Vector3(BubbleX + 0.012f * Mathf.Sin(share * 19f + i), Mathf.Lerp(BubbleLow, Surface - 0.01f, share), 0.02f);
                bubbles[i].localScale = Vector3.one * Mathf.Lerp(0.7f, 1.6f, share);
            }
        }
    }
}
