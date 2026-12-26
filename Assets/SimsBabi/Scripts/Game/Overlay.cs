using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Au-dessus de tous les écrans : messages du serveur et état de la connexion.</summary>
    public sealed class Overlay
    {
        const float MessageSeconds = 4f, MessageMinimum = 1.2f;

        readonly OnlineClient client;
        readonly Queue<string> messages = new Queue<string>();
        readonly GameObject toast, offline, restart;
        readonly Text message, offlineText;
        float messageUntil;

        /// <param name="onRestart">Appelé quand le compte ne répond plus et que le joueur veut en changer.</param>
        public Overlay(RectTransform parent, OnlineClient client, Action onRestart)
        {
            this.client = client;
            RectTransform root = Ui.Fill(parent, "Messages");
            RectTransform panel = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(720f, 60f), new Color(0.98f, 0.97f, 0.93f, 0.97f));
            panel.GetComponent<Image>().raycastTarget = false;
            message = Ui.Label(panel, new Rect(16f, 0f, 688f, 60f), "", 24, new Color(0.1f, 0.18f, 0.25f), TextAnchor.MiddleCenter);
            toast = panel.gameObject;
            toast.SetActive(false);

            RectTransform lost = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(720f, 110f), Ui.Panel);
            offlineText = Ui.Label(lost, new Rect(20f, 0f, 680f, 110f), "", 28, null, TextAnchor.MiddleCenter);
            restart = Ui.Button(lost, new Rect(160f, 122f, 400f, 76f), "Revenir à l'accueil", Ui.Green, onRestart, 28).gameObject;
            restart.SetActive(false);
            offline = lost.gameObject;
            client.NoticeReceived += messages.Enqueue;
        }

        public void Say(string text) => messages.Enqueue(text);

        public void Tick()
        {
            if (offline.activeSelf == client.IsConnected) offline.SetActive(!client.IsConnected);
            if (!client.IsConnected) offlineText.text = client.Refusal ?? "Connexion à Abidjan…";
            if (restart.activeSelf != client.CanRestart) restart.SetActive(client.CanRestart);

            if (messages.Count > 0 && Time.unscaledTime > messageUntil - MessageSeconds + MessageMinimum)
            {
                message.text = messages.Dequeue();
                messageUntil = Time.unscaledTime + MessageSeconds;
            }
            bool show = Time.unscaledTime < messageUntil;
            if (toast.activeSelf != show) toast.SetActive(show);
        }
    }
}
