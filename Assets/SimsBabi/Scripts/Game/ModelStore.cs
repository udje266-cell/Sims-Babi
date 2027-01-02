using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Linq;
using UnityEngine.Networking;
#endif

namespace SimsBabi.Game
{
    /// <summary>
    /// D'où viennent les modèles. Dans le navigateur, chacun se télécharge la première fois qu'on en a besoin
    /// (paquets faits par Editor/WebModels.cs) : la page s'ouvre sans attendre toute la ville. Ailleurs, ils sont dans Resources.
    /// </summary>
    public static class ModelStore
    {
        /// <summary>Un modèle, sa version moyenne, sa version de loin et sa texture forment un seul paquet.</summary>
        public static string FamilyOf(string model)
        {
            foreach (string ending in new[] { "_loin", "_moyen", "_silhouette" })
                if (model.EndsWith(ending, StringComparison.Ordinal)) return model.Substring(0, model.Length - ending.Length);
            return model;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>Les effets communs à tous les modèles.</summary>
        const string Shared = "communs";
        const int LongestWait = 20, NotFound = 404;

        /// <summary>Paquet et version : la version change l'adresse, le navigateur peut donc garder le fichier pour toujours.</summary>
        static Dictionary<string, string> versions;
        /// <summary>Les paquets déjà ouverts. Le paquet lui-même est rendu aussitôt : gardé, il occuperait la mémoire une seconde fois.</summary>
        static readonly HashSet<string> opened = new HashSet<string>();
        static readonly Dictionary<string, UnityEngine.Object> assets = new Dictionary<string, UnityEngine.Object>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Peu de téléchargements à la fois : toute une ville d'un coup remplissait la mémoire du téléphone.</summary>
        const int MostAtOnce = 6;
        static readonly Queue<Action> line = new Queue<Action>();
        static int running;
        static readonly Dictionary<string, Action> waiting = new Dictionary<string, Action>();

        static string Folder => Application.streamingAssetsPath + "/Modeles/";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Open() => Fetch(() => UnityWebRequest.Get(Folder + "liste.txt"), 0, request =>
        {
            versions = request == null
                ? new Dictionary<string, string>()
                : request.downloadHandler.text.Split('\n').Select(line => line.Split(' ')).Where(cells => cells.Length == 2).ToDictionary(cells => cells[0], cells => cells[1]);
            Download(Shared, () =>
            {
                foreach (string family in waiting.Keys.ToArray()) Download(family, () => Finish(family));
            });
        });

        /// <summary>Un modèle inconnu est « prêt » : l'affichage ne met alors rien à sa place.</summary>
        public static bool IsReady(string model)
        {
            string family = FamilyOf(model);
            return opened.Contains(family) || opened.Contains(Shared) && !versions.ContainsKey(family);
        }

        public static void Want(string model, Action ready)
        {
            string family = FamilyOf(model);
            if (waiting.TryGetValue(family, out Action others))
            {
                waiting[family] = others + ready;
                return;
            }
            waiting.Add(family, ready);
            if (opened.Contains(Shared)) Download(family, () => Finish(family));
        }

        static void Finish(string family)
        {
            Action ready = waiting[family];
            waiting.Remove(family);
            // Un objet qui échoue ne doit pas priver les autres du modèle.
            foreach (Action one in ready.GetInvocationList().Cast<Action>())
            {
                try { one(); }
                catch (Exception error) { Debug.LogException(error); }
            }
        }

        static void Download(string family, Action done)
        {
            versions.TryGetValue(family, out string version);
            if (version == null) { opened.Add(family); done(); return; }
            line.Enqueue(() => Fetch(() => UnityWebRequestAssetBundle.GetAssetBundle($"{Folder}{family}.{version}.br"), 0, request =>
            {
                running--;
                try { if (request != null) Unpack(DownloadHandlerAssetBundle.GetContent(request), family); }
                catch (Exception error) { Debug.LogException(error); }
                opened.Add(family);
                done();
                Next();
            }));
            Next();
        }

        static void Next()
        {
            while (running < MostAtOnce && line.Count > 0)
            {
                running++;
                line.Dequeue()();
            }
        }

        /// <summary>Sort du paquet ses modèles et sa texture, puis rend sa place.</summary>
        static void Unpack(AssetBundle bundle, string family)
        {
            // Les effets communs servent à tous les paquets suivants : celui-là reste ouvert.
            if (bundle == null || family == Shared) return;
            foreach (string name in bundle.GetAllAssetNames())
            {
                GameObject model = bundle.LoadAsset<GameObject>(name);
                if (model == null)
                {
                    assets[name] = bundle.LoadAsset<Texture2D>(name);
                    continue;
                }
                assets[name] = model;
                // Les points sont chez la carte graphique : personne ne les relit ici.
                foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>(true))
                    if (part.sharedMesh != null && part.sharedMesh.isReadable) part.sharedMesh.UploadMeshData(true);
            }
            bundle.Unload(false);
        }

        /// <summary>Réessaie tant que le réseau coupe ou que le serveur redémarre : l'objet apparaît quand il arrive enfin. Rend null si le fichier n'existe pas.</summary>
        static void Fetch(Func<UnityWebRequest> open, int tried, Action<UnityWebRequest> done)
        {
            UnityWebRequest request = open();
            request.SendWebRequest().completed += async _ =>
            {
                bool isFine = request.result == UnityWebRequest.Result.Success;
                if (!isFine && request.responseCode != NotFound)
                {
                    request.Dispose();
                    await Awaitable.WaitForSecondsAsync(Mathf.Min(LongestWait, 1 << Mathf.Min(tried, 8)));
                    Fetch(open, tried + 1, done);
                    return;
                }
                if (!isFine) Debug.LogWarning($"Non téléchargé : {request.url} ({request.error})");
                done(isFine ? request : null);
                request.Dispose();
            };
        }

        static T Load<T>(string name) where T : UnityEngine.Object => assets.TryGetValue(name, out UnityEngine.Object asset) ? asset as T : null;

        public static GameObject Model(string model) => Load<GameObject>(model);

        public static Texture2D Skin(string model) => Load<Texture2D>(model + "_image");
#else
        public static bool IsReady(string model) => true;

        /// <summary>Appelle ready quand le modèle est là.</summary>
        public static void Want(string model, Action ready) => ready();

        public static GameObject Model(string model) => Resources.Load<GameObject>("Modeles/" + model);

        /// <summary>Texture faite dans Blender, compressée par Unity à part du .glb. Null pour les modèles sans texture.</summary>
        public static Texture2D Skin(string model) => Resources.Load<Texture2D>("Textures/Modeles/" + model);
#endif
    }
}
