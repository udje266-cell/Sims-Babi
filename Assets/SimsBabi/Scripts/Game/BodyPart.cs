using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Morceau de personnage (corps, cheveux, vêtement) lu dans Resources/Personnage. Ces fichiers sont écrits par
    /// Outils/Uma/fabrique.py. Les sommets sont au repos, debout, la face vers +Z.
    /// </summary>
    public sealed class BodyPart
    {
        /// <summary>Niveaux de détail : portrait, près, loin.</summary>
        public const int LevelCount = 3;
        const int BonesPerVertex = 4;

        /// <summary>Déformation du visage ou du corps : seuls les sommets qui bougent sont enregistrés.</summary>
        public sealed class Shape
        {
            public int[] Vertices;
            public Vector3[] Offsets;
        }

        static readonly Dictionary<string, BodyPart> Loaded = new Dictionary<string, BodyPart>();

        public string Name { get; private set; }
        public string[] Bones { get; private set; }
        public Vector3[] Vertices { get; private set; }
        public Vector3[] Normals { get; private set; }
        public Vector2[] Uvs { get; private set; }
        /// <summary>Quatre os et quatre poids par sommet ; les poids vont de 0 à 255.</summary>
        public byte[] BoneIndices { get; private set; }
        public byte[] BoneWeights { get; private set; }
        public int[][] Triangles { get; private set; }
        /// <summary>Rangées par numéro de forme.</summary>
        public Dictionary<int, Shape> Shapes { get; } = new Dictionary<int, Shape>();
        /// <summary>
        /// Un bit par sommet recouvert. La clé « corps » dit ce que ce vêtement cache de la peau ;
        /// une autre clé dit ce qui est caché de ce morceau quand on porte aussi le vêtement nommé.
        /// </summary>
        public Dictionary<string, byte[]> Covered { get; } = new Dictionary<string, byte[]>();
        /// <summary>Point le plus bas, pour poser les pieds au sol.</summary>
        public float Bottom { get; private set; }

        public static BodyPart Load(string name)
        {
            if (!Loaded.TryGetValue(name, out BodyPart part))
            {
                part = new BodyPart { Name = name.Substring(name.LastIndexOf('/') + 1) };
                TextAsset file = Resources.Load<TextAsset>("Personnage/" + name);
                using (var reader = new BinaryReader(new MemoryStream(file.bytes), Encoding.UTF8)) part.Read(reader);
                // Lu une fois pour toutes.
                Resources.UnloadAsset(file);
                Loaded.Add(name, part);
            }
            return part;
        }

        void Read(BinaryReader reader)
        {
            Bones = new string[reader.ReadByte()];
            for (int i = 0; i < Bones.Length; i++) Bones[i] = reader.ReadString();

            int count = reader.ReadUInt16();
            Vector3 origin = ReadVector(reader), size = ReadVector(reader);
            Vertices = new Vector3[count];
            Bottom = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float x = ReadShare(reader), y = ReadShare(reader), z = ReadShare(reader);
                Vertices[i] = new Vector3(origin.x + x * size.x, origin.y + y * size.y, origin.z + z * size.z);
                Bottom = Mathf.Min(Bottom, Vertices[i].y);
            }
            Normals = new Vector3[count];
            for (int i = 0; i < count; i++) Normals[i] = ReadSmallVector(reader, 1f / 127f);
            Uvs = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float u = ReadShare(reader), v = ReadShare(reader);
                Uvs[i] = new Vector2(u, v);
            }
            BoneIndices = reader.ReadBytes(count * BonesPerVertex);
            BoneWeights = reader.ReadBytes(count * BonesPerVertex);

            Triangles = new int[LevelCount][];
            for (int level = 0; level < LevelCount; level++) Triangles[level] = ReadIndices(reader, reader.ReadUInt16() * 3);

            int shapeCount = reader.ReadByte();
            for (int i = 0; i < shapeCount; i++)
            {
                int shape = reader.ReadByte(), moved = reader.ReadUInt16();
                float scale = reader.ReadSingle();
                var offsets = new Vector3[moved];
                int[] vertices = ReadIndices(reader, moved);
                for (int j = 0; j < moved; j++) offsets[j] = ReadSmallVector(reader, scale);
                Shapes.Add(shape, new Shape { Vertices = vertices, Offsets = offsets });
            }

            int coverCount = reader.ReadByte();
            for (int i = 0; i < coverCount; i++)
            {
                string other = reader.ReadString();
                Covered.Add(other, reader.ReadBytes(reader.ReadUInt16()));
            }
        }

        // Sommets doublés aux coutures : ils partagent le même numéro de point.
        int[] welded;
        int pointCount;
        Vector3[] baseSums;

        /// <summary>Normales du morceau déformé : celles d'origine, corrigées de ce que la déformation a tourné.</summary>
        public Vector3[] NormalsFor(Vector3[] positions)
        {
            if (welded == null) Weld();
            Vector3[] sums = SumNormals(positions);
            var normals = new Vector3[positions.Length];
            for (int i = 0; i < normals.Length; i++) normals[i] = (Normals[i] + sums[welded[i]] - baseSums[welded[i]]).normalized;
            return normals;
        }

        void Weld()
        {
            welded = new int[Vertices.Length];
            var points = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < welded.Length; i++)
            {
                Vector3Int place = Vector3Int.RoundToInt(Vertices[i] * 5000f);
                if (!points.TryGetValue(place, out int point)) points.Add(place, point = points.Count);
                welded[i] = point;
            }
            pointCount = points.Count;
            baseSums = SumNormals(Vertices);
        }

        Vector3[] SumNormals(Vector3[] positions)
        {
            var sums = new Vector3[pointCount];
            int[] triangles = Triangles[1];
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 face = Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]);
                sums[welded[a]] += face;
                sums[welded[b]] += face;
                sums[welded[c]] += face;
            }
            for (int i = 0; i < pointCount; i++) sums[i].Normalize();
            return sums;
        }

        static float ReadShare(BinaryReader reader) => reader.ReadUInt16() / 65535f;

        static Vector3 ReadVector(BinaryReader reader)
        {
            float x = reader.ReadSingle(), y = reader.ReadSingle(), z = reader.ReadSingle();
            return new Vector3(x, y, z);
        }

        static Vector3 ReadSmallVector(BinaryReader reader, float scale)
        {
            float x = reader.ReadSByte(), y = reader.ReadSByte(), z = reader.ReadSByte();
            return new Vector3(x * scale, y * scale, z * scale);
        }

        static int[] ReadIndices(BinaryReader reader, int count)
        {
            var indices = new int[count];
            for (int i = 0; i < count; i++) indices[i] = reader.ReadUInt16();
            return indices;
        }
    }
}
