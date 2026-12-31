using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Au-dessus de chaque tête : ce que la personne est en train de faire, et où elle en est.</summary>
    public sealed class HeadBars : MonoBehaviour
    {
        const float Width = 300f, Height = 74f, Pad = 18f, BarHeight = 12f, Above = 2.05f, AboveBed = 1.25f;

        sealed class Head
        {
            public RectTransform Root, Fill;
            public Text Doing, Left;
            public string Shown = "";
            public int Seconds = -1;
        }

        readonly List<Head> heads = new List<Head>();

        public static HeadBars Add(RectTransform parent)
        {
            RectTransform root = Ui.Fill(parent, "Occupations");
            root.SetAsFirstSibling();
            root.gameObject.AddComponent<Daylight>();
            return root.gameObject.AddComponent<HeadBars>();
        }

        /// <param name="scene">La maison à l'écran, ou null pour ne rien montrer.</param>
        public void Tick(HomeScene scene, Camera view, long now)
        {
            int used = 0;
            float scale = Ui.Height / view.pixelHeight;
            if (scene != null)
                foreach ((SimAgent sim, Vector3 place) in scene.Shown)
                {
                    float done = sim.Progress(now);
                    if (done < 0f) continue;
                    bool isLying = sim.State == SimState.Using && sim.Current.Furniture.Definition.Pose == UsePose.Lie;
                    Vector3 screen = view.WorldToScreenPoint(place + Vector3.up * (isLying ? AboveBed : Above));
                    if (screen.z <= 0f) continue;
                    if (used == heads.Count) heads.Add(Create());
                    Show(heads[used++], sim, done, sim.SecondsLeft(now), new Vector2(screen.x, screen.y) * scale);
                }
            for (int i = 0; i < heads.Count; i++)
                if (heads[i].Root.gameObject.activeSelf != i < used) heads[i].Root.gameObject.SetActive(i < used);
        }

        Head Create()
        {
            var head = new Head { Root = Ui.Capsule(transform, Vector2.zero, Vector2.zero, new Vector2(Width, Height), "Occupation") };
            head.Root.pivot = new Vector2(0.5f, 0f);
            head.Doing = Ui.Label(head.Root, new Rect(Pad, 6f, Width - 2f * Pad - 62f, 38f), "", 24);
            head.Left = Ui.Label(head.Root, new Rect(Width - Pad - 80f, 6f, 80f, 38f), "", 24, Ui.Muted, TextAnchor.MiddleRight);
            Ui.Box(head.Root, new Rect(Pad, 48f, Width - 2f * Pad, BarHeight), Ui.Card, "_rond").type = Image.Type.Sliced;
            Image fill = Ui.Box(head.Root, new Rect(Pad, 48f, BarHeight, BarHeight), Ui.Accent, "_rond");
            fill.type = Image.Type.Sliced;
            head.Fill = fill.rectTransform;
            return head;
        }

        void Show(Head head, SimAgent sim, float done, int seconds, Vector2 at)
        {
            head.Root.anchoredPosition = at;
            head.Fill.sizeDelta = new Vector2(Mathf.Max(BarHeight, done * (Width - 2f * Pad)), BarHeight);
            string doing = sim.ActivityLabel;
            if (doing != head.Shown) head.Doing.text = head.Shown = doing;
            if (seconds == head.Seconds) return;
            head.Seconds = seconds;
            head.Left.text = seconds >= 60 ? $"{(seconds + 30) / 60} min" : $"{seconds} s";
        }
    }
}
