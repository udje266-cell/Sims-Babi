using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Pendant une prestation (Core/Shows.cs) : ce qui arrive, trois façons de s'en sortir, et la jauge du public. Le haut de l'écran reste libre : on se voit jouer.
    /// </summary>
    public sealed class ShowHud
    {
        const float Width = 1180f, Pad = 22f, Head = 84f, Tall = 388f;
        static readonly string[] Reactions = { "Aïe, pas terrible.", "Ça passe.", "Bien joué !" }, CinemaReactions = { "Ton voisin soupire.", "Tu es bien installé.", "Quel bon moment !" };

        readonly OnlineClient client;
        readonly RectTransform panel;
        readonly GroovePlayer music;
        Image clock;
        int version = -1;
        float endsAt, seconds;
        bool isChosen;

        public bool IsOpen => panel.gameObject.activeSelf;

        public ShowHud(Transform parent, OnlineClient client)
        {
            this.client = client;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(Width, Tall), Ui.Window, "Prestation");
            music = panel.gameObject.AddComponent<GroovePlayer>();
            panel.gameObject.SetActive(false);
        }

        public void Tick()
        {
            ShowState show = client.Show;
            if (show == null)
            {
                if (IsOpen) panel.gameObject.SetActive(false);
                return;
            }
            if (version != client.ShowVersion)
            {
                version = client.ShowVersion;
                isChosen = false;
                seconds = show.Seconds;
                endsAt = Time.unscaledTime + seconds;
                panel.gameObject.SetActive(true);
                panel.SetAsLastSibling();
                Draw(show);
                Play(show);
            }
            if (clock != null) clock.rectTransform.sizeDelta = new Vector2((Width - 2f * Pad) * Mathf.Clamp01((endsAt - Time.unscaledTime) / Mathf.Max(1f, seconds)), 8f);
        }

        /// <summary>Un concert et une séance se font en musique : celle de sa chanson.</summary>
        void Play(ShowState show)
        {
            ShowKind kind = show.Kind;
            if (kind == null || show.IsOver || kind.Genre != ShowGenre.Concert && kind.Genre != ShowGenre.Studio && kind.Genre != ShowGenre.Dance && kind.Genre != ShowGenre.Fashion)
            {
                music.Stop();
                return;
            }
            if (music.IsOn) return;
            int style = kind.Genre == ShowGenre.Fashion ? 7 : 0, groove = Groove.Of(style);
            foreach (Work work in client.World.Arts.Works)
                if (work.art == Art.Song && work.title == show.Title && work.groove != 0)
                {
                    style = work.style;
                    groove = work.groove;
                }
            music.Play(style, groove, 0.35f);
        }

        void Draw(ShowState show)
        {
            Ui.Clear(panel);
            clock = null;
            ShowKind kind = show.Kind;
            Ui.Icon(panel, new Rect(Pad, 18f, 48f, 48f), kind?.Icon ?? "etoile", Ui.Accent);
            string title = show.Title.Length > 0 ? $"{kind?.Name} : « {show.Title} »" : kind?.Name ?? "";
            PaperCard.Shrink(Ui.Label(panel, new Rect(Pad + 62f, 0f, Width - 560f, Head), title, Ui.Body));
            Ui.Label(panel, new Rect(Width - 470f, 0f, 130f, Head), kind?.Genre == ShowGenre.Cinema ? "L'ambiance" : "Le public", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            Ui.Bar(panel, new Rect(Width - 324f, Head / 2f - 12f, 190f, 24f), show.Mood / 100f, show.Mood >= 60 ? Ui.Gain : show.Mood >= 35 ? Ui.Accent : Ui.Warning);
            if (show.IsOver)
            {
                Ui.Label(panel, new Rect(Pad, Head + 10f, Width - 2f * Pad, 130f), show.Result, Ui.Heading, null, TextAnchor.MiddleCenter);
                float half = (Width - 3f * Pad) / 2f;
                Ui.Button(panel, new Rect(Pad, Tall - Ui.Touch - Pad, half, Ui.Touch), "Rester un peu", Ui.Card, client.CloseShow, Ui.Body);
                Ui.Button(panel, new Rect(2f * Pad + half, Tall - Ui.Touch - Pad, half, Ui.Touch), "Rentrer chez moi", Ui.Accent, () =>
                {
                    client.CloseShow();
                    client.Do(ActionKind.GoHome);
                }, Ui.Body);
                return;
            }
            Ui.Button(panel, new Rect(Width - Ui.Touch - 8f, -2f, Ui.Touch, Ui.Touch), null, Color.clear, () => client.Do(ActionKind.PlayShow, "", -1), Ui.Body, "fermer");
            clock = Ui.Box(panel, new Rect(Pad, Head, Width - 2f * Pad, 8f), Ui.Accent);
            string before = show.Last > ShowRun.BestAnswer ? "" : (kind?.Genre == ShowGenre.Cinema ? CinemaReactions : Reactions)[show.Last] + " ";
            Text words = Ui.Label(panel, new Rect(Pad, Head + 14f, Width - 2f * Pad - 140f, 96f), before + show.Text, Ui.Body, null, TextAnchor.MiddleLeft);
            Ui.Fit(words);
            Ui.Label(panel, new Rect(Width - Pad - 130f, Head + 14f, 130f, 96f), $"{show.Step + 1} sur {show.Count}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            float each = (Width - 2f * Pad - 24f) / 3f, top = Head + 118f;
            for (int i = 0; i < show.Answers.Length; i++)
            {
                int rank = i;
                Image card = Ui.Box(panel, new Rect(Pad + i * (each + 12f), top, each, Tall - top - Pad), Ui.Card);
                Ui.Fit(Ui.Label(card.transform, new Rect(18f, 8f, each - 36f, Tall - top - Pad - 16f), show.Answers[i], Ui.Body, null, TextAnchor.MiddleCenter));
                Ui.MakeClickable(card, () =>
                {
                    // Un seul choix par moment, même avec deux doigts.
                    if (isChosen) return;
                    isChosen = true;
                    client.Do(ActionKind.PlayShow, "", rank);
                });
            }
        }
    }
}
