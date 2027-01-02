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
        internal OutingCard Outing => outing;
        readonly OutingCard outing;
        readonly string waiting;
        float messageUntil;

        /// <summary>Dans un navigateur, la rue où l'on arrive se dessine peu à peu.</summary>
        public bool IsArriving { get; set; }

        /// <summary>Celui qui est à l'écran : un panneau peut y dire un mot sans qu'on le lui passe.</summary>
        public static Overlay Current { get; private set; }

        /// <param name="onRestart">Appelé quand le compte ne répond plus et que le joueur veut en changer.</param>
        /// <param name="waiting">Ce que l'on lit tant que le serveur n'a pas répondu ; null pour les mots habituels.</param>
        public Overlay(RectTransform parent, OnlineClient client, Action onRestart, string waiting = null)
        {
            this.client = client;
            this.waiting = waiting;
            Current = this;
            RectTransform root = Ui.Fill(parent, "Messages");
            RectTransform panel = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, -226f), new Vector2(800f, 76f), Ui.Selected);
            panel.GetComponent<Graphic>().raycastTarget = false;
            message = Ui.Label(panel, new Rect(20f, 0f, 760f, 76f), "", 27, Ui.Ink, TextAnchor.MiddleCenter);
            toast = panel.gameObject;
            toast.SetActive(false);

            RectTransform lost = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(800f, 130f), Ui.Window);
            offlineText = Ui.Label(lost, new Rect(24f, 0f, 752f, 130f), "", 30, null, TextAnchor.MiddleCenter);
            restart = Ui.Button(lost, new Rect(180f, 148f, 440f, 96f), "Revenir à l'accueil", Ui.Accent, onRestart, 30).gameObject;
            restart.SetActive(false);
            offline = lost.gameObject;
            outing = new OutingCard(root, client);
            client.NoticeReceived += messages.Enqueue;
        }

        public void Say(string text) => messages.Enqueue(text);

        public void Tick()
        {
            bool isWaiting = !client.IsConnected || IsArriving;
            if (offline.activeSelf != isWaiting) offline.SetActive(isWaiting);
            if (!client.IsConnected) offlineText.text = client.Refusal ?? (client.World == null && waiting != null ? waiting : "Connexion à Abidjan…");
            else if (IsArriving) offlineText.text = "On arrive…";
            if (restart.activeSelf != client.CanRestart) restart.SetActive(client.CanRestart);

            outing.Tick();
            if (messages.Count > 0 && Time.unscaledTime > messageUntil - MessageSeconds + MessageMinimum)
            {
                message.text = messages.Dequeue();
                Sounds.Play("message", 0.45f);
                messageUntil = Time.unscaledTime + MessageSeconds;
            }
            bool show = Time.unscaledTime < messageUntil;
            if (toast.activeSelf != show) toast.SetActive(show);
        }
    }
}
