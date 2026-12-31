using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>En cellule, un membre d'un groupe suivi par la police peut parler : sa peine baisse, et la police avance d'un pas vers la planque.</summary>
    public sealed class TalkCard
    {
        const float Width = 620f, Bottom = 456f, Pad = 18f, Gap = 10f, Inside = Width - 2f * Pad;

        readonly OnlineClient client;
        readonly RectTransform panel;
        string drawn = "";
        bool isAsking;

        /// <summary>Une fois par peine : le bouton ne revient qu'à la suivante.</summary>
        bool hasTalked;

        public TalkCard(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, Bottom), new Vector2(Width, Ui.Touch), Ui.Panel, "Parler");
            panel.gameObject.SetActive(false);
        }

        public void Tick()
        {
            bool isJailed = client.World != null && client.World.Law.IsJailed;
            if (!isJailed) hasTalked = isAsking = false;
            bool isShown = isJailed && !hasTalked && client.IsInStreet && GangWords.IsOpen(client) && GangWords.HasGang(client) && client.MyGang.Clues > 0;
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            string state = $"{isAsking} {client.MyGang.Id}";
            if (!isShown || state == drawn) return;
            drawn = state;
            Draw();
        }

        void Draw()
        {
            const float half = (Inside - Gap) / 2f;
            Ui.Clear(panel);
            if (!isAsking)
            {
                panel.sizeDelta = new Vector2(Width, Ui.Touch + 2f * 14f);
                Ui.Button(panel, new Rect(Pad, 14f, Inside, Ui.Touch), "Parler à la police", Ui.Card, () => isAsking = true, Ui.Body, "message");
                return;
            }
            panel.sizeDelta = new Vector2(Width, 172f + Ui.Touch + 14f);
            PaperCard.Shrink(Ui.Label(panel, new Rect(Pad + 8f, 12f, Inside - 16f, 46f), $"Parler de « {client.MyGang.Name} » ?", Ui.Body));
            Ui.Label(panel, new Rect(Pad + 8f, 58f, Inside - 16f, 108f), $"Ta peine baisse de {Gang.TalkCut} %. La police fait un pas de plus vers la planque. Une seule fois par peine.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(panel, new Rect(Pad, 172f, half, Ui.Touch), "Me taire", Ui.Card, () => isAsking = false, Ui.Small);
            Ui.Button(panel, new Rect(Pad + half + Gap, 172f, half, Ui.Touch), "Parler", Ui.Red, () =>
            {
                hasTalked = true;
                client.Do(ActionKind.TalkToPolice);
            }, Ui.Small);
        }
    }
}
