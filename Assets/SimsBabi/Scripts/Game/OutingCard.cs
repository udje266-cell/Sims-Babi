using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La carte qui apparaît quand un ami attend, ou quand l'heure d'un rendez-vous arrive : un seul appui pour y aller.
    /// Fermée, tout reste dans « Social », rubrique « Sorties ». Rien au volant, ni par-dessus le téléphone ou l'écran social.
    /// </summary>
    public sealed class OutingCard
    {
        const float Width = 820f, Height = 128f;

        readonly OnlineClient client;
        readonly RectTransform root;

        /// <summary>Ce que le joueur a déjà vu et fermé.</summary>
        readonly HashSet<string> closed = new HashSet<string>();
        string shown = "";

        public OutingCard(Transform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Rect(parent, "Sortie");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(Ui.Margin, -96f);
            root.sizeDelta = new Vector2(Width, Height);
            root.gameObject.AddComponent<Daylight>();
        }

        public void Tick()
        {
            string wanted = "", title = null, detail = null, button = null;
            Action go = null;
            // Pendant une intervention, le haut de l'écran est pris : l'invitation attend dans « Social ».
            if (client.IsConnected && client.MyDuty.Call == null && !client.IsDriving && !PhoneScreen.IsOut && !SocialScreen.IsShown)
            {
                foreach (Invite invite in client.Invites)
                {
                    string key = invite.Id + invite.Until;
                    if (closed.Contains(key) || client.Now >= invite.Until) continue;
                    wanted = key;
                    title = $"{Protocol.FirstName(invite.Name)} t'attend";
                    detail = invite.Place;
                    button = "Rejoindre";
                    go = () => client.Do(ActionKind.AnswerInvite, invite.Id, 1);
                    break;
                }
                if (wanted.Length == 0)
                    foreach (Meetup meetup in client.Meetups)
                    {
                        if (closed.Contains(meetup.Id) || meetup.Mine != MeetupAnswer.Yes || !meetup.IsOn || !meetup.IsOpen(client.Now)) continue;
                        wanted = meetup.Id;
                        title = client.Now < meetup.At ? "Bientôt ton rendez-vous" : "C'est l'heure du rendez-vous";
                        detail = $"{meetup.Place}, {client.World?.City.Find(meetup.CommuneId)?.Name}";
                        button = "Y aller";
                        go = () => client.Do(ActionKind.GoToMeetup, meetup.Id);
                        break;
                    }
            }
            string state = wanted + title + detail;
            if (state == shown) return;
            shown = state;
            Ui.Clear(root);
            if (wanted.Length == 0) return;
            Glass panel = Ui.Pane(root, new Rect(0f, 0f, Width, Height), Ui.Window, Daylight.Corner, Color.clear);
            panel.raycastTarget = true;
            void Put()
            {
                closed.Add(wanted);
            }
            Ui.Icon(panel.transform, new Rect(30f, 38f, 52f, 52f), button == "Rejoindre" ? "groupe" : "horloge", Ui.Accent);
            Ui.Fit(Ui.Label(panel.transform, new Rect(106f, 20f, 380f, 48f), title, 32));
            Ui.Fit(Ui.Label(panel.transform, new Rect(106f, 68f, 380f, 40f), detail, Ui.Small, Ui.Muted));
            Ui.Button(panel.transform, new Rect(502f, 18f, 196f, Ui.Touch), button, Ui.Accent, () =>
            {
                Put();
                go();
            });
            Ui.Button(panel.transform, new Rect(710f, 18f, Ui.Touch, Ui.Touch), null, Ui.Card, Put, Ui.Body, "fermer");
        }
    }
}
