using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;
using Spot = SimsBabi.Core.Online.Spot;

namespace SimsBabi.Game
{
    /// <summary>
    /// La carte qui apparaît quand un ami attend, ou quand l'heure d'un rendez-vous arrive : un appui pour dire oui, puis le chemin se trace.
    /// Fermée, tout reste dans « Social », rubrique « Sorties ». Rien au volant, ni par-dessus le téléphone ou l'écran social.
    /// </summary>
    public sealed class OutingCard
    {
        const float Width = 820f, Height = 128f;

        readonly OnlineClient client;
        readonly RectTransform root;

        /// <summary>Ce que le joueur a déjà vu et fermé.</summary>
        readonly HashSet<string> closed = new HashSet<string>();
        string shown = "", traced = "";

        /// <summary>Le GPS de la rue, qui mène à l'ami.</summary>
        internal Gps Route { get; set; }
        Spot goal;

        public OutingCard(Transform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Rect(parent, "Sortie");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = new Vector2(Ui.Margin, -96f);
            root.sizeDelta = new Vector2(Width, Height);
            root.gameObject.AddComponent<Daylight>();
        }

        bool IsAtDoor(Invite invite)
        {
            if (!client.IsInStreet || client.Me == null || client.StreetCommuneId != invite.CommuneId) return false;
            client.Me.Walk.At(client.Now, out MapPoint place, out _);
            return StreetMap.Distance(place, invite.Spot) <= Invite.ArriveMeters;
        }

        /// <summary>Le GPS suit l'ami qui a invité, même s'il se déplace ; il s'efface quand l'invitation tombe.</summary>
        void Trace()
        {
            if (Route == null) return;
            Invite to = null;
            foreach (Invite invite in client.Invites)
                if (invite.IsAccepted && invite.CommuneId.Length > 0) to = invite;
            string key = to == null ? "" : $"{to.Id} {to.CommuneId} {to.Spot.X:0.0} {to.Spot.Y:0.0}";
            if (key == traced) return;
            // Il a choisi une autre destination entre-temps : on ne la lui prend pas.
            bool isOurs = goal != null && Route.ChosenSpot == goal, isNew = to != null && !traced.StartsWith(to.Id + " ", StringComparison.Ordinal);
            traced = key;
            if (to == null)
            {
                goal = null;
                if (isOurs) Route.Choose("", null);
                return;
            }
            if (!isNew && !isOurs) return;
            goal = new Spot { Kind = SpotKind.Home, Name = Protocol.FirstName(to.Name), Mark = to.Spot, Front = to.Spot };
            Route.Choose(to.CommuneId, goal);
        }

        public void Tick()
        {
            Trace();
            string wanted = "", title = null, detail = null, button = null;
            Action go = null;
            bool stays = false;
            // Pendant une intervention ou un coup, le haut de l'écran est pris : l'invitation attend dans « Social ».
            if (client.IsConnected && client.MyDuty.Call == null && client.MyHeist.Step == HeistStep.None && !client.IsDriving && !PhoneScreen.IsOut && !SocialScreen.IsShown)
            {
                foreach (Invite invite in client.Invites)
                {
                    string key = invite.Id + invite.Until + invite.IsAccepted;
                    if (closed.Contains(key) || client.Now >= invite.Until) continue;
                    wanted = key;
                    title = $"{Protocol.FirstName(invite.Name)} t'attend";
                    detail = invite.Place;
                    if (!invite.IsAccepted)
                    {
                        button = "J'y vais";
                        go = () => client.Do(ActionKind.AnswerInvite, invite.Id, (int)InviteAnswer.Yes);
                    }
                    else if (invite.IsHome && IsAtDoor(invite))
                    {
                        button = "Entrer";
                        go = () => client.Do(ActionKind.AnswerInvite, invite.Id, (int)InviteAnswer.Enter);
                    }
                    else
                    {
                        // Le chemin est tracé : à pied ou en voiture, il y va. Le taxi l'y dépose tout de suite.
                        title = $"En route vers {Protocol.FirstName(invite.Name)}";
                        button = $"Taxi, {Francs.Of(invite.TaxiPrice)}";
                        go = () => client.Do(ActionKind.AnswerInvite, invite.Id, (int)InviteAnswer.Taxi);
                    }
                    stays = invite.IsAccepted;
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
            string state = wanted + title + detail + button;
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
            Ui.Icon(panel.transform, new Rect(30f, 38f, 52f, 52f), button == "Y aller" ? "horloge" : "groupe", Ui.Accent);
            Ui.Fit(Ui.Label(panel.transform, new Rect(106f, 20f, 380f, 48f), title, 32));
            Ui.Fit(Ui.Label(panel.transform, new Rect(106f, 68f, 380f, 40f), detail, Ui.Small, Ui.Muted));
            Ui.Button(panel.transform, new Rect(502f, 18f, 196f, Ui.Touch), button, Ui.Accent, () =>
            {
                if (!stays) Put();
                go();
            });
            Ui.Button(panel.transform, new Rect(710f, 18f, Ui.Touch, Ui.Touch), null, Ui.Card, Put, Ui.Body, "fermer");
        }
    }
}
