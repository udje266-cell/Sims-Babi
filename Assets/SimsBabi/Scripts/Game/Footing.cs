using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// La hauteur du sol sous les pieds, dans une rue : bordures, terre-pleins, dalles des maquis, des quais et des stations.
    /// Affichage seulement : le serveur, lui, ne connaît qu'un plan. Sans elle, les pieds passent dans le sol.
    /// </summary>
    public sealed class Footing
    {
        const int PerMeter = 4;
        const float UpSpeed = 1.1f;

        struct Slab
        {
            public Rect Area;
            public float Top;
        }

        static Slab SlabOf(float minX, float minZ, float maxX, float maxZ, float top) => new Slab { Area = Rect.MinMaxRect(minX, minZ, maxX, maxZ), Top = top };

        // Mesuré sur les modèles. Un objet refait avec une autre dalle change ici.
        static readonly Dictionary<string, Slab> Slabs = new Dictionary<string, Slab>
        {
            ["maquis"] = SlabOf(-5f, -3.5f, 5f, 3.5f, 0.05f),
            ["quai_gare"] = SlabOf(-7f, -2.1f, 7f, 2.1f, 0.05f),
            ["station"] = SlabOf(-6f, -4.5f, 6f, 4.5f, 0.1f),
            ["station_verte"] = SlabOf(-6f, -4.5f, 6f, 4.5f, 0.1f),
            ["station_bleue"] = SlabOf(-6f, -4.5f, 6f, 4.5f, 0.1f),
            ["station_borne"] = SlabOf(-4f, -2.5f, 4f, 2.5f, 0.1f),
            ["station_borne_jaune"] = SlabOf(-4f, -2.5f, 4f, 2.5f, 0.1f),
            ["mosquee"] = SlabOf(-7.5f, -5.5f, 7.5f, 7.5f, 0.45f)
        };

        readonly int width, depth;
        readonly byte[] centimeters;

        /// <summary>La rue où l'on est, ou null chez quelqu'un.</summary>
        public static Footing Current { get; set; }

        public Footing(StreetMap map)
        {
            width = map.Width * PerMeter;
            depth = map.Depth * PerMeter;
            centimeters = new byte[width * depth];
        }

        /// <summary>Hauteur du sol, en mètres.</summary>
        public static float At(float x, float z) => Current == null ? 0f : Current.HeightAt(x, z);

        /// <summary>La même, en montant d'un pas au lieu de sauter.</summary>
        public static float Step(float from, float x, float z) => Mathf.MoveTowards(from, At(x, z), UpSpeed * Time.deltaTime);

        public float HeightAt(float x, float z)
        {
            int column = Mathf.FloorToInt(x * PerMeter), row = Mathf.FloorToInt(z * PerMeter);
            return column < 0 || row < 0 || column >= width || row >= depth ? 0f : centimeters[column + row * width] * 0.01f;
        }

        /// <summary>Un sol posé par-dessus ce qui est déjà là.</summary>
        public void Raise(float minX, float minZ, float maxX, float maxZ, float top) => Fill(minX, minZ, maxX, maxZ, top, null);

        public void RaiseRound(Vector2 center, float inner, float outer, float top, System.Predicate<Vector2> where = null) =>
            Fill(center.x - outer, center.y - outer, center.x + outer, center.y + outer, top, at =>
            {
                float far = (at - center).magnitude;
                return far >= inner && far <= outer && (where == null || where(at));
            });

        void Fill(float minX, float minZ, float maxX, float maxZ, float top, System.Predicate<Vector2> where)
        {
            var value = (byte)Mathf.Clamp(Mathf.RoundToInt(top * 100f), 0, 255);
            for (int row = Mathf.Max(0, Mathf.FloorToInt(minZ * PerMeter)); row < Mathf.Min(depth, Mathf.CeilToInt(maxZ * PerMeter)); row++)
                for (int column = Mathf.Max(0, Mathf.FloorToInt(minX * PerMeter)); column < Mathf.Min(width, Mathf.CeilToInt(maxX * PerMeter)); column++)
                {
                    int cell = column + row * width;
                    if (centimeters[cell] < value && (where == null || where(new Vector2((column + 0.5f) / PerMeter, (row + 0.5f) / PerMeter)))) centimeters[cell] = value;
                }
        }

        public void Add(StreetProp prop)
        {
            if (!Slabs.TryGetValue(prop.Model, out Slab slab)) return;
            Quaternion turn = Quaternion.Euler(0f, -prop.Yaw, 0f);
            float reach = Mathf.Max(slab.Area.width, slab.Area.height);
            Fill(prop.X - reach, prop.Y - reach, prop.X + reach, prop.Y + reach, slab.Top, at =>
            {
                Vector3 local = turn * new Vector3(at.x - prop.X, 0f, at.y - prop.Y);
                return slab.Area.Contains(new Vector2(local.x, local.z));
            });
        }
    }
}
