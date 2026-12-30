using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Visages d'autres joueurs, photographiés un par un pour ne pas figer l'écran, et gardés tant que le panneau est ouvert.</summary>
    public sealed class FaceShelf
    {
        /// <summary>Images laissées entre deux photos.</summary>
        const int Rest = 3;

        readonly Shapes shapes;
        readonly Dictionary<string, Texture> faces = new Dictionary<string, Texture>();
        readonly List<(string Key, PlayerLook Look, int Size, RawImage Frame)> waiting = new List<(string, PlayerLook, int, RawImage)>();
        int pause;

        public FaceShelf(Shapes shapes) => this.shapes = shapes;

        /// <summary>Pose le visage dans ce cadre, tout de suite s'il est déjà pris.</summary>
        /// <param name="size">Côté de la photo : petit dans une liste, grand sur une fiche.</param>
        public void Show(Transform parent, Rect area, string id, PlayerLook look, int size, bool isRound = false)
        {
            Image back = Ui.Box(parent, area, new Color(0.93f, 0.72f, 0.36f), isRound ? "_rond" : "_cadre");
            float edge = isRound ? 0f : area.width * 0.05f;
            GameObject holder = Ui.Place(Ui.Rect(back.transform, "Visage"), new Rect(edge, edge, area.width - 2f * edge, area.height - 2f * edge)).gameObject;
            RawImage frame = isRound ? holder.AddComponent<RoundPhoto>() : holder.AddComponent<RawImage>();
            frame.raycastTarget = false;
            string key = id + " " + size;
            if (faces.TryGetValue(key, out Texture face)) frame.texture = face;
            else
            {
                frame.enabled = false;
                waiting.Add((key, look, size, frame));
            }
        }

        public void Tick()
        {
            if (pause-- > 0 || waiting.Count == 0) return;
            // Les lignes ont pu disparaître entre-temps.
            waiting.RemoveAll(one => one.Frame == null || !one.Frame.gameObject.activeInHierarchy);
            // Dans une longue liste, seulement les visages que l'on voit : chaque photo demande de construire un personnage.
            int next = waiting.FindIndex(one => faces.ContainsKey(one.Key) || IsInView(one.Frame.rectTransform));
            if (next < 0) return;
            (string key, PlayerLook look, int size, RawImage frame) = waiting[next];
            waiting.RemoveAt(next);
            if (!faces.TryGetValue(key, out Texture face)) faces.Add(key, face = FacePicture.Take(look, shapes, null, size));
            frame.texture = face;
            frame.enabled = true;
            pause = Rest;
        }

        static bool IsInView(RectTransform face)
        {
            var scroll = face.GetComponentInParent<ScrollRect>();
            if (scroll == null) return true;
            float y = scroll.viewport.InverseTransformPoint(face.TransformPoint(face.rect.center)).y;
            Rect view = scroll.viewport.rect;
            return y > view.yMin - face.rect.height && y < view.yMax + face.rect.height;
        }

        public void Clear()
        {
            waiting.Clear();
            foreach (Texture face in faces.Values) Object.Destroy(face);
            faces.Clear();
        }
    }
}
