using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les lumières de la nuit dans une rue du style « Stylized Premium », sans vraie lampe : une carte de lumière vue d'en haut, lue par le sol
    /// et le bas des murs (Shaders/Ciel.hlsl), et un seul maillage de halos. Les fenêtres et les enseignes s'allument dans Shaders/Facade.shader.
    /// </summary>
    public sealed class NightView : MonoBehaviour
    {
        const int Pixels = 256;
        const float Margin = 24f, TallBuilding = 9f;
        static readonly int NightMap = Shader.PropertyToID("_NightMap"), NightArea = Shader.PropertyToID("_NightArea");
        static readonly Color Lamp = new Color(1f, 0.56f, 0.22f), Stall = new Color(1f, 0.64f, 0.3f), Hall = new Color(1f, 0.7f, 0.4f), Halo = new Color(1f, 0.74f, 0.42f);

        readonly Color[] lights = new Color[Pixels * Pixels];
        readonly List<Vector3> places = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> corners = new List<Vector2>(), sizes = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        Vector2 size;
        Texture2D map;
        Renderer halos;

        /// <param name="hasPoleLamps">La mairie a posé des lampes sur les poteaux électriques.</param>
        public void Initialize(StreetMap street, bool hasPoleLamps = false)
        {
            size = new Vector2(street.Width, street.Depth) + 2f * Margin * Vector2.one;
            foreach (StreetProp prop in street.Props)
            {
                Quaternion turn = Quaternion.Euler(0f, prop.Yaw, 0f);
                Vector3 At(float x, float y, float z) => new Vector3(prop.X, prop.Z, prop.Y) + turn * new Vector3(x, y, z);
                switch (prop.Model)
                {
                    case "lampadaire":
                        AddPool(At(0f, 0f, -1.5f), 7f, Lamp, 0.62f);
                        AddHalo(At(0f, 5.84f, -1.5f), 1.1f, 0.2f);
                        break;
                    case "poteau_bois":
                        if (!hasPoleLamps) break;
                        Vector3 bulb = CivicStreet.LampOf(street, prop);
                        AddPool(new Vector3(bulb.x, 0f, bulb.z), 7f, Lamp, 0.62f);
                        AddHalo(bulb, 1.1f, 0.2f);
                        break;
                    case "garbadrome":
                        AddPool(At(0f, 0f, -1.2f), 4.6f, Stall, 0.6f);
                        foreach (float x in new[] { -1.2f, 1.2f }) AddHalo(At(x, 2.15f, -1.2f), 0.5f, 0.16f);
                        break;
                    case "kiosque":
                        AddPool(At(0f, 0f, -1.5f), 3.6f, Stall, 0.55f);
                        AddHalo(At(0f, 2.15f, -1.1f), 0.45f, 0.16f);
                        break;
                    case "distributeur":
                        AddPool(At(0f, 0f, -0.9f), 2.6f, Stall, 0.5f);
                        AddHalo(At(0f, 1.95f, -0.45f), 0.4f, 0.16f);
                        break;
                    case "maquis":
                        AddPool(At(0f, 0f, -1.5f), 6.5f, Stall, 0.5f);
                        foreach (float x in new[] { -2.4f, 0f, 2.4f }) AddHalo(At(x, 2.7f, -2.6f), 0.5f, 0.15f);
                        break;
                    case "etals_vivres":
                    case "etals_pagnes":
                    case "etals_telephones":
                        AddPool(At(0f, 0f, 0f), 4.2f, Stall, 0.42f);
                        AddHalo(At(0f, 2.1f, 0f), 0.45f, 0.13f);
                        break;
                    case "station_borne":
                    case "station_borne_jaune":
                        AddPool(At(0f, 0f, -0.8f), 5.5f, Hall, 0.5f);
                        break;
                    case "station":
                    case "station_bleue":
                    case "station_verte":
                        AddPool(At(0f, 0f, -1f), 8f, Hall, 0.55f);
                        break;
                    case "affiche":
                        AddPool(At(0f, 0f, 0f), 3.4f, Stall, 0.25f);
                        break;
                    default:
                        // Les halls vitrés débordent sur le trottoir ; un ouvrage en l'air n'éclaire pas la rue.
                        if (prop.Size.Height > TallBuilding && prop.Deck == null) AddHall(prop);
                        break;
                }
            }
            map = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false, true) { name = "Lumières", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            // Rien au bord : au-delà de la carte, c'est lui qui se prolonge.
            for (int i = 0; i < Pixels; i++) lights[i] = lights[(Pixels - 1) * Pixels + i] = lights[i * Pixels] = lights[i * Pixels + Pixels - 1] = Color.black;
            map.SetPixels(lights);
            map.Apply(false, true);
            BuildHalos();
            Refresh();
        }

        void AddPool(Vector3 center, float radius, Color color, float strength) => Light(center.x, center.z, radius, color, (x, y) =>
        {
            float edge = Mathf.Clamp01(1f - ((x - center.x) * (x - center.x) + (y - center.z) * (y - center.z)) / (radius * radius));
            return strength * edge * edge;
        });

        void AddHall(StreetProp prop)
        {
            const float reach = 4.5f, strength = 0.4f;
            float radius = Mathf.Sqrt(prop.Size.X * prop.Size.X + prop.Size.Y * prop.Size.Y) / 2f + reach;
            Light(prop.X, prop.Y, radius, Hall, (x, y) =>
            {
                MapPoint local = prop.ToLocal(x, y);
                float aside = Mathf.Max(0f, Mathf.Abs(local.X) - prop.Size.X / 2f), before = Mathf.Max(0f, Mathf.Abs(local.Y) - prop.Size.Y / 2f);
                float near = Mathf.Clamp01(1f - Mathf.Sqrt(aside * aside + before * before) / reach);
                return strength * near * near;
            });
        }

        /// <summary>Ajoute une lumière aux points de la carte qu'elle peut atteindre.</summary>
        void Light(float x, float y, float radius, Color color, System.Func<float, float, float> strengthAt)
        {
            float stepX = size.x / Pixels, stepY = size.y / Pixels;
            int left = Mathf.Max(0, Mathf.FloorToInt((x - radius + Margin) / stepX)), right = Mathf.Min(Pixels - 1, Mathf.CeilToInt((x + radius + Margin) / stepX));
            int low = Mathf.Max(0, Mathf.FloorToInt((y - radius + Margin) / stepY)), high = Mathf.Min(Pixels - 1, Mathf.CeilToInt((y + radius + Margin) / stepY));
            for (int row = low; row <= high; row++)
                for (int column = left; column <= right; column++)
                    lights[row * Pixels + column] += color * strengthAt((column + 0.5f) * stepX - Margin, (row + 0.5f) * stepY - Margin);
        }

        /// <summary>Les quatre coins au même point : le shader les écarte, face à la caméra.</summary>
        void AddHalo(Vector3 center, float radius, float strength)
        {
            int first = places.Count;
            foreach (var corner in new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) })
            {
                places.Add(center);
                colors.Add(new Color(Halo.r, Halo.g, Halo.b, strength));
                corners.Add(corner);
                sizes.Add(new Vector2(radius, 0f));
            }
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        /// <summary>Le halo d'une seule lampe, pour un intérieur : il ne se voit que la nuit, lumières allumées (_NightLamps).</summary>
        public static void AddLamp(Transform parent, Vector3 place, float radius, float strength)
        {
            var mesh = new Mesh { name = "Décor" };
            mesh.SetVertices(new[] { place, place, place, place });
            var color = new Color(Halo.r, Halo.g, Halo.b, strength);
            mesh.SetColors(new[] { color, color, color, color });
            mesh.SetUVs(0, new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) });
            var wide = new Vector2(radius, 0f);
            mesh.SetUVs(1, new[] { wide, wide, wide, wide });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.bounds = new Bounds(place, 2f * radius * Vector3.one);
            var child = new GameObject("Halo");
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = child.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = Resources.Load<Material>("Materiaux/Halo");
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
        }

        void BuildHalos()
        {
            if (places.Count == 0) return;
            var mesh = new Mesh { name = "Décor" };
            mesh.SetVertices(places);
            mesh.SetColors(colors);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, sizes);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var child = new GameObject("Halos");
            child.transform.SetParent(transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            halos = child.AddComponent<MeshRenderer>();
            halos.sharedMaterial = Resources.Load<Material>("Materiaux/Halo");
            halos.shadowCastingMode = ShadowCastingMode.Off;
            halos.receiveShadows = false;
        }

        void Update() => Refresh();

        public void Refresh()
        {
            Shader.SetGlobalTexture(NightMap, map);
            Shader.SetGlobalVector(NightArea, new Vector4(-Margin, -Margin, 1f / size.x, 1f / size.y));
            bool isLit = PremiumLight.Lamps > 0f;
            if (halos != null && halos.enabled != isLit) halos.enabled = isLit;
        }

        void OnDestroy()
        {
            if (halos != null) MeshBuilder.Clear(halos.gameObject);
            // La rue suivante a pu poser la sienne : on ne retire que la nôtre.
            if (Shader.GetGlobalTexture(NightMap) == map) Shader.SetGlobalTexture(NightMap, Texture2D.blackTexture);
            Destroy(map);
        }
    }
}
