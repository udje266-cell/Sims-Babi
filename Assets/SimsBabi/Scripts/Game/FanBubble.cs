using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La célébrité se voit dans la rue : un passant reconnaît le joueur et lui dit un mot, plus souvent quand il est plus connu.</summary>
    public sealed class FanBubble
    {
        const float Width = 400f, High = 96f, HeadHeight = 2.05f, ReachMeters = 7f, ShownSeconds = 4.5f, First = 12f, Shortest = 22f, Longest = 60f;
        static readonly string[] Starting = { "Ton visage me dit quelque chose…", "Tiens, c'est l'artiste du quartier !", "On m'a parlé de toi !" };
        static readonly string[] Loved = { "{0} ! Une photo, s'il te plaît !", "{0} ! Un autographe pour ma maman !", "Courage {0}, on est ensemble !", "C'est {0} ! Je ne rêve pas ?" };
        static readonly string[] Disliked = { "C'est {0}… Hum.", "Ah, {0}. On a parlé de toi, et pas en bien." };

        readonly OnlineClient client;
        readonly RectTransform bubble;
        readonly Text text;
        Transform fan;
        float next, until;

        public FanBubble(Transform parent, OnlineClient client)
        {
            this.client = client;
            bubble = Ui.Anchored(parent, Vector2.zero, Vector2.zero, new Vector2(Width, High), Ui.Selected, "Un admirateur");
            bubble.pivot = new Vector2(0.5f, 0f);
            bubble.GetComponent<Graphic>().raycastTarget = false;
            text = Ui.Label(bubble, new Rect(18f, 0f, Width - 36f, High), "", Ui.Small, Ui.Ink, TextAnchor.MiddleCenter);
            bubble.gameObject.SetActive(false);
            next = Time.time + First;
        }

        public void Tick(StreetCrowd crowd, bool isStrolling, Camera view, float labelScale)
        {
            Fame fame = client.World.Arts.Fame;
            if (fan != null && (Time.time > until || !isStrolling || !fan.gameObject.activeInHierarchy))
            {
                fan = null;
                bubble.gameObject.SetActive(false);
            }
            if (fan == null)
            {
                if (fame.Stars == 0 || !isStrolling || crowd == null || client.Me == null || client.MyCar != null || Time.time < next) return;
                client.Me.Walk.At(client.Now, out MapPoint me, out _);
                fan = crowd.NearestBody(me, ReachMeters);
                // Personne à côté : on regarde de nouveau dans une seconde.
                next = Time.time + (fan == null ? 1f : Random.Range(Shortest, Longest) / (0.6f + 0.25f * fame.Stars));
                if (fan == null) return;
                until = Time.time + ShownSeconds;
                text.text = Words(fame);
                bubble.gameObject.SetActive(true);
            }
            Vector3 at = view.WorldToScreenPoint(fan.position + Vector3.up * HeadHeight);
            bool isSeen = at.z > 0f;
            bubble.anchoredPosition = isSeen ? new Vector2(Mathf.Clamp(at.x * labelScale, Width / 2f + Ui.Margin, Ui.Width - Width / 2f - Ui.Margin), at.y * labelScale) : new Vector2(-Width, -High);
        }

        string Words(Fame fame)
        {
            string name = Protocol.FirstName(client.PlayerName);
            if (fame.Image < -8f) return string.Format(Pick(Disliked), name);
            if (fame.Stars == 1) return Pick(Starting);
            if (Random.value < 0.4f)
                for (int i = client.World.Arts.Works.Count - 1; i >= 0; i--)
                {
                    Work work = client.World.Arts.Works[i];
                    if (work.Seen >= Reception.Good) return $"J'ai adoré « {work.title} » !";
                }
            return string.Format(Pick(Loved), name);
        }

        static string Pick(string[] words) => words[Random.Range(0, words.Length)];
    }
}
