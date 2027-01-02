using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>
    /// Regroupe des faces en un seul maillage par matériau, pour limiter les appels de rendu sur téléphone.
    /// Les textures suivent la position dans le monde : elles se raccordent d'une face à l'autre.
    /// </summary>
    public sealed class MeshBuilder
    {
        sealed class Part
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        /// <summary>Le nom des maillages calculés : Clear les reconnaît à lui.</summary>
        public const string MeshName = "Décor";

        readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();

        /// <summary>Face rectangulaire ; right et up sont les demi-côtés, vus depuis l'extérieur.</summary>
        public void Quad(Material material, Vector3 center, Vector3 right, Vector3 up, float tilesPerMeter = 0.5f)
        {
            Vector3 normal = Vector3.Cross(up, right).normalized;
            Vector2 Uv(Vector3 p) => tilesPerMeter * (Mathf.Abs(normal.y) > 0.5f ? new Vector2(p.x, p.z)
                : Mathf.Abs(normal.x) > 0.5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
            Vector3 a = center - right - up, b = center - right + up, c = center + right + up, d = center + right - up;
            Face(material, a, b, c, d, Uv(a), Uv(b), Uv(c), Uv(d));
        }

        /// <summary>Face à quatre coins, dans le sens des aiguilles d'une montre vue de l'extérieur.</summary>
        public void Face(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
        {
            if (!parts.TryGetValue(material, out Part part)) parts.Add(material, part = new Part());
            // Un côté peut être réduit à un point (triangle) : la diagonale donne toujours une normale correcte.
            Vector3 normal = Vector3.Cross(c - a, d - b).normalized;
            int first = part.Vertices.Count;
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            part.Vertices.Add(d);
            part.Uvs.Add(uvA);
            part.Uvs.Add(uvB);
            part.Uvs.Add(uvC);
            part.Uvs.Add(uvD);
            for (int i = 0; i < 4; i++) part.Normals.Add(normal);
            part.Triangles.Add(first);
            part.Triangles.Add(first + 1);
            part.Triangles.Add(first + 2);
            part.Triangles.Add(first);
            part.Triangles.Add(first + 2);
            part.Triangles.Add(first + 3);
        }

        public void Floor(Material material, float minX, float minZ, float maxX, float maxZ, float y, float tilesPerMeter = 0.5f) =>
            Quad(material, new Vector3((minX + maxX) / 2f, y, (minZ + maxZ) / 2f),
                Vector3.right * (maxX - minX) / 2f, Vector3.forward * (maxZ - minZ) / 2f, tilesPerMeter);

        public void Box(Material material, Vector3 center, Vector3 size)
        {
            Vector3 x = Vector3.right * size.x / 2f, y = Vector3.up * size.y / 2f, z = Vector3.forward * size.z / 2f;
            Quad(material, center - z, x, y);
            Quad(material, center + z, -x, y);
            Quad(material, center + x, z, y);
            Quad(material, center - x, -z, y);
            Quad(material, center + y, x, z);
        }

        /// <param name="castsShadow">Faux pour un décor trop loin pour que son ombre arrive jusqu'au joueur.</param>
        public void Build(Transform parent, bool castsShadow = true)
        {
            foreach (object _ in Pieces(parent, castsShadow)) { }
        }

        /// <summary>La même chose un maillage à la fois, pour ne pas figer l'image.</summary>
        public IEnumerable<object> Pieces(Transform parent, bool castsShadow = true)
        {
            // Ce qui est dessiné quitte aussitôt la mémoire : un navigateur de téléphone en a très peu.
            var ready = new List<KeyValuePair<Material, Part>>(parts);
            parts.Clear();
            for (int i = 0; i < ready.Count; i++)
            {
                KeyValuePair<Material, Part> pair = ready[i];
                ready[i] = default;
                var mesh = new Mesh { name = MeshName, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(pair.Value.Vertices);
                mesh.SetNormals(pair.Value.Normals);
                mesh.SetUVs(0, pair.Value.Uvs);
                mesh.SetTriangles(pair.Value.Triangles, 0);
                mesh.RecalculateBounds();
                // Personne ne le relit : la carte graphique garde la seule copie.
                mesh.UploadMeshData(true);
                var child = new GameObject("Maillage");
                child.transform.SetParent(parent, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var part = child.AddComponent<MeshRenderer>();
                part.sharedMaterial = pair.Key;
                if (!castsShadow) part.shadowCastingMode = ShadowCastingMode.Off;
                yield return null;
            }
        }

        /// <summary>Détruit un groupe construit ici, maillages compris (Unity ne les libère pas seul).</summary>
        public static void Clear(GameObject root)
        {
            if (root == null) return;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && filter.sharedMesh.name == MeshName) Object.Destroy(filter.sharedMesh);
            Object.Destroy(root);
        }
    }
}
