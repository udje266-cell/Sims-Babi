using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les contacts : les amis, puis les voisins déjà venus à la maison, que l'on peut appeler, inviter ou retrouver au maquis.</summary>
    public sealed partial class PhoneScreen
    {
        const string NoContacts = "Pas encore de contacts.\nTes voisins passent le soir. Dans la rue, touche un joueur pour le demander en ami.";
        static readonly Color NeighbourColor = new Color(0.72f, 0.48f, 0.16f);
        const float Heading = 52f;

        string neighbourId = "";

        /// <summary>« Rompre » se touche deux fois.</summary>
        bool isLeavingPartner;

        /// <summary>Ce que la fiche d'un voisin montre et qui change sans lui : l'heure, et qui est à la maison.</summary>
        string NeighbourState => $"{world.Neighbours.Version} {world.Love.Version} {isLeavingPartner} {(int)world.Clock.HourOfDay} {world.Guest?.Name} {world.Player.State == SimState.Away} {world.IsOutside}";

        void ShowContacts()
        {
            Head("Contacts");
            List<Friend> friends = Contacts();
            var known = new List<Bond>();
            foreach (Bond bond in world.Neighbours.All)
                if (bond.HasMet) known.Add(bond);
            // Les habitants de la rue une fois devenus copains, du plus proche au moins proche.
            var others = new List<Bond>();
            foreach (Bond bond in world.Neighbours.Met)
                if (bond.Level >= BondLevel.Buddy) others.Add(bond);
            others.Sort((a, b) => b.Friendship.CompareTo(a.Friendship));
            known.AddRange(others);
            if (friends.Count + known.Count == 0)
            {
                Empty(NoContacts);
                return;
            }
            RectTransform list = List(4f, (friends.Count + known.Count) * Row + (known.Count > 0 ? Heading : 0f));
            float y = 0f;
            foreach (Friend friend in friends)
            {
                AddFriendRow(list, y, friend, NumberOf(friend), friend.IsHere ? SocialScreen.StateLabel(friend.State) : "", () =>
                {
                    chosenId = friend.Id;
                    Go(ShowContact);
                });
                y += Row;
            }
            if (known.Count == 0) return;
            Ui.Label(list, new Rect(Pad, y, Column, Heading), "Voisins", Ui.Small, Ui.Muted);
            y += Heading;
            foreach (Bond bond in known)
            {
                bool isUpset = world.Neighbours.IsUpset(bond);
                string level = !isUpset ? bond.LevelLabel : bond.Neighbour.IsWoman ? "Fâchée" : "Fâché";
                AddRow(list, y, bond.Neighbour.Name.Substring(0, 1), NeighbourColor, bond.Neighbour.Name, $"{level}, {world.Quarter.PlaceOf(bond.Neighbour)}", () =>
                {
                    neighbourId = bond.Neighbour.Id;
                    Go(ShowNeighbour);
                }, $"{Mathf.FloorToInt(bond.Friendship)}/100", isUpset ? Ui.GoldEdge : Ui.Muted);
                y += Row;
            }
        }

        /// <summary>« Drôle, têtue, ? » : les traits découverts, puis ce qui reste à découvrir.</summary>
        static string CharacterOf(Bond bond)
        {
            var names = new List<string>();
            for (int i = 0; i < Trait.PerPerson; i++)
            {
                string name = i < bond.Known ? bond.Neighbour.Traits[i].NameFor(bond.Neighbour.IsWoman) : "?";
                names.Add(i == 0 ? name : name.ToLowerInvariant());
            }
            return bond.Known > 0 ? string.Join(", ", names) : "Caractère à découvrir";
        }

        void ShowNeighbour()
        {
            Bond bond = world.Neighbours.Find(neighbourId);
            Neighbours neighbours = world.Neighbours;
            Head(bond.Neighbour.Name);
            const float top = TitleHeight;
            Ui.Label(page, new Rect(Pad, top + 8f, Column, 40f), world.Quarter.LabelOf(bond.Neighbour), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Fit(Ui.Label(page, new Rect(Pad, top + 58f, Column, 46f), CharacterOf(bond), Ui.Body, null, TextAnchor.MiddleCenter));
            NeighbourPanel.Friendship(page, bond, neighbours.IsUpset(bond), Pad + 6f, top + 120f, Column - 12f);
            Ui.Label(page, new Rect(Pad + 6f, top + 180f, Column - 12f, 76f), world.Love.HeartOf(bond.Neighbour) > 0f ? world.Love.LabelOf(bond.Neighbour) + "." : NeighbourPanel.Thought(world, bond), Ui.Small);

            void Act(int row, string label, string icon, Color color, string problem, string detail, ActionKind kind, bool closes)
            {
                float y = top + 268f + row * 142f;
                Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), label, problem == null ? color : Ui.Disabled, problem != null ? (Action)null : () =>
                {
                    client.Do(kind, bond.Neighbour.Id);
                    if (closes) Close();
                }, Ui.Body, icon);
                Ui.Label(page, new Rect(Pad, y + 94f, Column, 38f), problem ?? detail, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            }
            Act(0, neighbours.CallTopic(bond).Label, "telephone", Ui.Accent, neighbours.WhyCannotCall(bond), Phone.CostOf(Usage.Call).Label(Usage.Call), ActionKind.CallNeighbour, false);
            Act(1, "Inviter chez moi", "maison", Ui.Card, neighbours.WhyCannotInvite(bond), "Pour discuter ou manger", ActionKind.InviteNeighbour, true);
            // Pour un joueur adulte, quand il se passe quelque chose entre eux.
            if (world.Love.HeartOf(bond.Neighbour) > 0f)
            {
                Ui.Button(page, new Rect(Pad, top + 552f, Column, Ui.Touch), "Un rendez-vous", Ui.Card, () =>
                {
                    isLeavingPartner = false;
                    Go(ShowDates);
                }, Ui.Body, "coeur");
                return;
            }
            Act(2, "Retrouver au maquis", "fete", Ui.Card, neighbours.WhyCannotMeet(bond), $"{Ui.Money(Activity.Find(Topic.Outing).Cost)}, trois heures", ActionKind.MeetNeighbour, true);
        }

        /// <summary>Où sortir à deux. Le serveur vérifie tout, et l'autre peut dire non.</summary>
        void ShowDates()
        {
            Neighbour neighbour = Neighbour.Find(neighbourId);
            Head($"Avec {neighbour.Name}");
            bool isPartner = world.Love.Partner == neighbour;
            RectTransform list = List(4f, DatePlace.All.Count * Row + (isPartner ? Ui.Touch + 20f : 0f));
            for (int i = 0; i < DatePlace.All.Count; i++)
            {
                int rank = i;
                DatePlace place = DatePlace.All[i];
                string problem = world.Love.WhyCannotDate(neighbour, place);
                AddRow(list, i * Row, place.Icon, problem == null ? NeighbourColor : Ui.Disabled, place.Name, problem ?? Ui.Money(place.Activity.Cost), problem != null ? (Action)null : () =>
                {
                    client.Do(ActionKind.AskOnDate, neighbour.Id, rank);
                    Close();
                });
            }
            if (!isPartner) return;
            Ui.Button(list, new Rect(Pad, DatePlace.All.Count * Row + 12f, Column, Ui.Touch), isLeavingPartner ? "Oui, rompre" : "Rompre", isLeavingPartner ? Ui.Red : Ui.Card, () =>
            {
                if (isLeavingPartner)
                {
                    client.Do(ActionKind.BreakUp, neighbour.Id);
                    Back();
                }
                isLeavingPartner = !isLeavingPartner;
            }, Ui.Body, "fermer");
        }
    }
}
