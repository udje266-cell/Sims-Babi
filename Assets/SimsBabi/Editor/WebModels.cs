using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using SimsBabi.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.EditorTools
{
    /// <summary>
    /// Range chaque modèle dans un petit paquet que le navigateur télécharge à la demande (voir ModelStore).
    /// Le temps de la fabrication, les modèles quittent Resources : sinon ils seraient aussi dans le premier téléchargement.
    /// </summary>
    public sealed class WebModels : IDisposable
    {
        const string Root = "Assets/SimsBabi/", Aside = Root + "AuDemande", Light = Aside + "/Leger", Streaming = "Assets/StreamingAssets/Modeles";
        // Au-delà, un nombre sur 16 bits placerait les points à plus de 2 mm près.
        const float LightSize = 4f;
        // Les deux squelettes portent les animations et servent dès l'écran de création : ils restent dans Resources.
        static readonly string[] Bodies = { "/Modeles/personnage_f.glb", "/Modeles/personnage_h.glb" };
        static readonly string[] Folders = { "Modeles", "Textures/Modeles" };

        public WebModels()
        {
            Return();
            AssetDatabase.CreateFolder(Root.TrimEnd('/'), "AuDemande");
            AssetDatabase.CreateFolder(Aside, "Leger");
            foreach (string folder in Folders) Move(Root + "Resources/" + folder, Aside + "/" + folder.Replace('/', '_'));
            AssetDatabase.CreateFolder(Root + "Resources", "Modeles");
            foreach (string body in Bodies) Move(Aside + body, Root + "Resources" + body);
            Build();
        }

        public void Dispose()
        {
            Return();
            AssetDatabase.DeleteAsset(Streaming);
        }

        static void Return()
        {
            if (AssetDatabase.IsValidFolder(Aside + "/Modeles"))
            {
                foreach (string body in Bodies)
                    if (File.Exists(Root + "Resources" + body)) Move(Root + "Resources" + body, Aside + body);
                AssetDatabase.DeleteAsset(Root + "Resources/Modeles");
            }
            foreach (string folder in Folders)
                if (AssetDatabase.IsValidFolder(Aside + "/" + folder.Replace('/', '_'))) Move(Aside + "/" + folder.Replace('/', '_'), Root + "Resources/" + folder);
            AssetDatabase.DeleteAsset(Aside);
        }

        static void Move(string from, string to)
        {
            string problem = AssetDatabase.MoveAsset(from, to);
            if (problem.Length > 0) throw new BuildFailedException(problem);
        }

        static void Build()
        {
            var builds = new List<AssetBundleBuild>();
            var shaders = new HashSet<string>();
            string[] models = Directory.GetFiles(Aside + "/Modeles", "*.glb").Select(Path.GetFileNameWithoutExtension).ToArray();
            AssetDatabase.StartAssetEditing();
            var lights = new Dictionary<string, string>();
            try { foreach (string model in models) lights.Add(model, Lighten(model)); }
            finally { AssetDatabase.StopAssetEditing(); }

            foreach (IGrouping<string, string> family in models.GroupBy(ModelStore.FamilyOf))
            {
                var files = family.Select(model => (lights[model], model)).ToList();
                string image = AssetDatabase.FindAssets(family.Key + " t:Texture2D", new[] { Aside + "/Textures_Modeles" }).Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(path => Path.GetFileNameWithoutExtension(path) == family.Key);
                if (image != null) files.Add((image, family.Key + "_image"));
                builds.Add(new AssetBundleBuild { assetBundleName = family.Key, assetNames = files.Select(file => file.Item1).ToArray(), addressableNames = files.Select(file => file.Item2).ToArray() });
                foreach (string path in AssetDatabase.GetDependencies(files.Select(file => file.Item1).ToArray(), true))
                    if (AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(Shader)) shaders.Add(path);
            }
            builds.Add(new AssetBundleBuild { assetBundleName = "communs", assetNames = shaders.ToArray() });

            string raw = "Temp/ModelesWeb";
            Directory.CreateDirectory(raw);
            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(raw, builds.ToArray(), BuildAssetBundleOptions.UncompressedAssetBundle, BuildTarget.WebGL);
            if (manifest == null) throw new BuildFailedException("Les paquets de modèles ne se fabriquent pas.");

            if (Directory.Exists(Streaming)) Directory.Delete(Streaming, true);
            Directory.CreateDirectory(Streaming);
            Parallel.ForEach(manifest.GetAllAssetBundles(), name =>
            {
                using (FileStream from = File.OpenRead($"{raw}/{name}"))
                using (var to = new BrotliStream(File.Create($"{Streaming}/{name}.{VersionOf(raw, name)}.br"), System.IO.Compression.CompressionLevel.Optimal))
                    from.CopyTo(to);
            });
            File.WriteAllLines(Streaming + "/liste.txt", manifest.GetAllAssetBundles().Select(name => $"{name} {VersionOf(raw, name)}"));
            AssetDatabase.Refresh();
        }

        /// <summary>L'empreinte du contenu : même fichier, même adresse.</summary>
        static string VersionOf(string folder, string name)
        {
            using (var hasher = System.Security.Cryptography.SHA256.Create())
            using (FileStream file = File.OpenRead($"{folder}/{name}"))
                return BitConverter.ToString(hasher.ComputeHash(file), 0, 6).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>Copie un modèle avec des points deux fois plus légers. Rend le fichier à mettre dans le paquet.</summary>
        static string Lighten(string model)
        {
            string source = $"{Aside}/Modeles/{model}.glb";
            GameObject copy = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(source));
            try
            {
                if (copy.GetComponentInChildren<SkinnedMeshRenderer>() != null) return source;
                var meshes = new Dictionary<Mesh, Mesh>();
                foreach (MeshFilter filter in copy.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null) continue;
                    if (!meshes.TryGetValue(filter.sharedMesh, out Mesh light))
                    {
                        meshes.Add(filter.sharedMesh, light = Halve(filter.sharedMesh));
                        AssetDatabase.CreateAsset(light, $"{Light}/{model}_{meshes.Count}.asset");
                    }
                    filter.sharedMesh = light;
                }
                string prefab = $"{Light}/{model}.prefab";
                PrefabUtility.SaveAsPrefabAsset(copy, prefab);
                return prefab;
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }

        static Mesh Halve(Mesh mesh)
        {
            Vector3 size = mesh.bounds.max, low = mesh.bounds.min;
            float reach = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z), Mathf.Abs(low.x), Mathf.Abs(low.y), Mathf.Abs(low.z));
            Mesh light = UnityEngine.Object.Instantiate(mesh);
            light.name = mesh.name;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            mesh.GetVertices(points);
            mesh.GetNormals(normals);
            mesh.GetUVs(0, uvs);
            // Seulement les modèles ordinaires : points, normales et une texture.
            if (mesh.vertexAttributeCount != 1 + (normals.Count > 0 ? 1 : 0) + (uvs.Count > 0 ? 1 : 0)) return light;

            bool isSmall = reach <= LightSize;
            var layout = new List<VertexAttributeDescriptor> { new VertexAttributeDescriptor(VertexAttribute.Position, isSmall ? VertexAttributeFormat.Float16 : VertexAttributeFormat.Float32, isSmall ? 4 : 3) };
            if (normals.Count > 0) layout.Add(new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float16, 4));
            if (uvs.Count > 0) layout.Add(new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            var data = new MemoryStream();
            var writer = new BinaryWriter(data);
            for (int i = 0; i < points.Count; i++)
            {
                if (isSmall) WriteHalves(writer, points[i]);
                else
                {
                    writer.Write(points[i].x);
                    writer.Write(points[i].y);
                    writer.Write(points[i].z);
                }
                if (normals.Count > 0) WriteHalves(writer, normals[i]);
                if (uvs.Count > 0)
                {
                    writer.Write(Round(uvs[i].x));
                    writer.Write(Round(uvs[i].y));
                }
            }
            light.SetVertexBufferParams(points.Count, layout.ToArray());
            light.SetVertexBufferData(data.ToArray(), 0, 0, (int)data.Length, 0, MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds);
            light.bounds = mesh.bounds;
            return light;
        }

        static void WriteHalves(BinaryWriter writer, Vector3 value)
        {
            writer.Write(Mathf.FloatToHalf(value.x));
            writer.Write(Mathf.FloatToHalf(value.y));
            writer.Write(Mathf.FloatToHalf(value.z));
            writer.Write((ushort)0);
        }

        /// <summary>Un huitième de point sur une image de 2 048 : invisible, et bien mieux compressé.</summary>
        static float Round(float value) => Mathf.Round(value * 16384f) / 16384f;
    }
}
