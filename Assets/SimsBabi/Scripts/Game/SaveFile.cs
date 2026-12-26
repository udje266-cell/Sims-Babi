using System;
using System.IO;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Sauvegarde unique, dans le dossier privé de l'application.</summary>
    public static class SaveFile
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "partie.json");

        public static void Write(SaveData data)
        {
            // Écrit à côté puis remplace : une coupure ne laisse jamais une sauvegarde à moitié écrite.
            string temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(temporary, FilePath);
        }

        public static SaveData Read()
        {
            if (!File.Exists(FilePath)) return null;
            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return data != null && data.version == SaveData.CurrentVersion ? data : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Sauvegarde illisible : {error.Message}");
                return null;
            }
        }
    }
}
