using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// « Le Cercle » : son groupe illégal, chez les adultes seulement. Le fonder ou y entrer, ses membres, sa planque et ce que la police en sait.
    /// L'argent de la caisse et les coups se règlent sur place, devant la planque (HideoutHud.cs).
    /// </summary>
    public sealed partial class PhoneScreen
    {
        const long GangRefresh = 20000;
        static readonly Color GangColor = new Color(0.2f, 0.25f, 0.33f), GreyFace = new Color(0.39f, 0.455f, 0.545f);

        long gangAskedAt;
        string gangName = "", hideoutCommune = "";
        Gang Crew => client.MyGang;

        bool IsOnPage(params Action[] pages) => path.Count > 0 && Array.IndexOf(pages, path[path.Count - 1]) >= 0;

        /// <summary>Le temps qui reste au loyer se relit chaque minute, sur sa page seulement ; ceux qui passent à côté, là où l'on choisit quelqu'un.</summary>
        string GangState
        {
            get
            {
                string near = "";
                if (IsOnPage(ShowRecruits))
                    foreach (RemotePlayer player in PeopleNear(client)) near += player.Id + " ";
                return $"{client.GangVersion} {GangWords.IsBusy(client)} {(IsOnPage(ShowGang) ? client.Now / 60000 : 0)} {(IsOnPage(ShowGang) && client.IsInStreet)} {near}";
            }
        }

        /// <summary>Ouvre l'application, comme si on l'avait touchée.</summary>
        public void OpenGang()
        {
            if (!GangWords.IsOpen(client) || !Phone.HasSim || !Phone.IsSmart) return;
            Open(ShowHome);
            Go(ShowGang);
        }

        /// <summary>Demande l'état du groupe, sans insister à chaque dessin de la page.</summary>
        void AskGang()
        {
            if (gangAskedAt > 0 && client.Now - gangAskedAt < GangRefresh) return;
            gangAskedAt = Math.Max(1, client.Now);
            client.Do(ActionKind.AskGang);
        }

        void GangButton(string label, Color color, Action onClick) => SheetButton(label, color, GangWords.IsBusy(client) ? null : onClick);

        void ShowGang()
        {
            AskGang();
            if (!GangWords.HasGang(client))
            {
                ShowNoGang();
                return;
            }
            Gang gang = Crew;
            bool isChief = GangWords.IsChief(client);
            Head(gang.Name);
            StartSheet("cercle");
            SheetNote(GangWords.HeatText(gang), GangWords.HeatColor(gang));
            SheetLine("Caisse", Ui.Money(gang.Till));
            if (GangWords.HasHideout(client))
            {
                SheetLine("Planque", RouteTo.NameOf(client, gang.CommuneId));
                SheetLine("Loyer payé, encore", RealTime.Left(gang.RentUntil, client.Now), gang.RentUntil - client.Now < 86400000 ? AmberText : (Color?)null);
                if (GangWords.IsAtHideout(client)) SheetNote("Tu es devant la porte.", Ui.Gain);
                else
                {
                    GangButton($"M'y déposer, {Ui.Money(GangWords.HideoutFare(client))}", Ui.Accent, () => Go(ShowHideoutRide));
                    GangButton("Y aller avec le GPS", Ui.Card, () =>
                    {
                        RouteTo.Go(client, "La planque", gang.CommuneId, gang.Door);
                        Close();
                    });
                }
                if (isChief) GangButton($"Payer un mois de plus, {Ui.Money(Gang.HideoutRent)}", Ui.Card, () => Go(ShowRent));
            }
            else if (gang.ClosedUntil > client.Now) SheetNote($"La police a vidé la planque. Une autre sera possible dans {RealTime.Left(gang.ClosedUntil, client.Now)}.", AmberText);
            else if (!isChief) SheetNote("Pas de planque. Le chef peut en louer une.");
            else
            {
                SheetNote("Pas encore de planque. Choisis une commune : l'adresse est trouvée pour toi.");
                GangButton($"Louer une planque, {Ui.Money(Gang.HideoutRent)}", Ui.Accent, () => Go(ShowHideoutCommunes));
            }
            at += 4f;
            SheetLink("Membres", $"{gang.Members.Count} sur {Gang.MaxMembers}", () => Go(ShowGangTeam));
            if (isChief && gang.Members.Count < Gang.MaxMembers) GangButton("Inviter quelqu'un", Ui.Card, () => Go(ShowRecruits));
            GangButton("Quitter le groupe", Ui.Card, () => Go(ShowGangLeaving));
            EndSheet();
        }

        void ShowRent()
        {
            bool isMore = GangWords.HasHideout(client);
            string communeId = isMore ? Crew.CommuneId : hideoutCommune;
            Confirm(isMore ? "Payer un mois de plus ?" : "Louer une planque ?", RouteTo.NameOf(client, communeId), Gang.HideoutRent,
                $"En liquide. Un mois dure {GangWords.RentLength}. Seuls les membres voient la porte.", isMore ? "Payer" : "Louer", () => GangWords.Do(client, ActionKind.RentHideout, communeId), ShowGang);
        }

        /// <summary>Le chef choisit la commune d'ici, sans s'y rendre. La sienne et celle où il est passent en premier.</summary>
        void ShowHideoutCommunes()
        {
            if (GangWords.HasHideout(client))
            {
                Back();
                return;
            }
            Head("Où la planque ?");
            StartSheet("planque");
            string here = client.IsInStreet ? Area.ParentId(client.StreetCommuneId) : "", home = world.Commune?.Id ?? "";
            var communes = new List<Commune>(world.City.Communes);
            string from = here.Length > 0 ? here : home.Length > 0 ? home : communes[0].Id;
            int Rank(Commune one) => one.Id == here ? 0 : one.Id == home ? 1 : 2;
            communes.Sort((a, b) => Rank(a) != Rank(b) ? Rank(a).CompareTo(Rank(b)) : string.Compare(a.Name, b.Name, StringComparison.Ordinal));
            foreach (Commune commune in communes)
                SheetLink(commune.Name, commune.Id == here ? "Tu es ici" : commune.Id == home ? "Chez toi" : $"Pour t'y déposer : {Ui.Money(Gang.HideoutFare(from, commune.Id, world.Clock.HourOfDay))}", () =>
                {
                    hideoutCommune = commune.Id;
                    Go(ShowRent);
                });
            EndSheet();
        }

        /// <summary>Déposé devant la porte, au prix du voyage rapide. La Vague d'abord, comme sur la carte.</summary>
        void ShowHideoutRide()
        {
            if (!GangWords.HasHideout(client) || GangWords.IsAtHideout(client))
            {
                Back();
                return;
            }
            int fare = GangWords.HideoutFare(client);
            bool withWave = world.CanPay(fare, true);
            bool canPay = withWave || world.CanPay(fare, false);
            Confirm("Aller à la planque ?", RouteTo.NameOf(client, Crew.CommuneId), fare,
                canPay ? $"Tu arrives tout de suite, devant la porte. Payé {(withWave ? "avec La Vague" : "en liquide")}." : "Pas assez d'argent pour l'instant. Le GPS, lui, est gratuit.",
                canPay ? "M'y déposer" : "Y aller avec le GPS", () =>
                {
                    if (!GangWords.RideToHideout(client)) RouteTo.Go(client, "La planque", Crew.CommuneId, Crew.Door);
                    Close();
                }, ShowGang);
        }

        void ShowGangLeaving() => Confirm("Quitter le groupe ?", Crew.Name, null,
            GangWords.IsChief(client) && Crew.Members.Count > 1 ? "Le plus ancien membre devient chef. Ce que tu as versé reste dans la caisse." : "Ce que tu as versé reste dans la caisse. Pour revenir, il faudra une nouvelle invitation.",
            "Quitter", () => GangWords.Do(client, ActionKind.LeaveGang), ShowGang, true);

        // ---------------------------------------------------------------- Sans groupe

        void ShowNoGang()
        {
            Head("Le Cercle");
            StartSheet("cercle");
            foreach (GangInvite invite in client.GangInvites)
            {
                string id = invite.GangId;
                SheetTitle(invite.GangName);
                SheetNote($"{Protocol.FirstName(invite.FromName)} te propose d'entrer.");
                GangButton("Accepter", Ui.Accent, () => GangWords.Do(client, ActionKind.AnswerGang, id, 1));
                GangButton("Refuser", Ui.Card, () => GangWords.Do(client, ActionKind.AnswerGang, id, 0));
            }
            SheetTitle("Fonder un groupe");
            SheetNote($"Des coups à plusieurs, à {Gang.MinCrew} au moins. Jamais contre un autre joueur. La police peut remonter jusqu'à vous.");
            if (!client.MayWrite) SheetNote("Tu ne peux pas écrire de nom pour le moment.");
            else
            {
                NameField(sheet, new Rect(Pad, at, Column, Ui.Touch), "Le nom du groupe", Gang.MaxName, gangName, text => gangName = text);
                at += Ui.Touch + 10f;
                GangButton("Fonder", client.GangInvites.Count > 0 ? Ui.Card : Ui.Accent, () =>
                {
                    string name = gangName.Trim();
                    if (name.Length < Gang.MinName) Overlay.Current?.Say($"Un nom de {Gang.MinName} lettres au moins.");
                    else GangWords.Do(client, ActionKind.FoundGang, name);
                });
            }
            EndSheet();
        }

        /// <summary>Un nom à taper ; ce qui est écrit reste quand la page se refait.</summary>
        internal static void NameField(Transform parent, Rect area, string hint, int longest, string text, Action<string> onChange)
        {
            Image box = Ui.Box(parent, area, Ui.Card);
            box.raycastTarget = true;
            var field = box.gameObject.AddComponent<InputField>();
            var place = new Rect(24f, 0f, area.width - 48f, area.height);
            field.textComponent = Ui.Label(box.transform, place, "", Ui.Body);
            field.placeholder = Ui.Label(box.transform, place, hint, Ui.Body, Ui.Muted);
            field.customCaretColor = true;
            field.caretColor = Daylight.Ink;
            field.characterLimit = longest;
            field.text = text;
            field.onValueChanged.AddListener(typed => onChange(typed));
        }

        // ---------------------------------------------------------------- Les membres

        void ShowGangTeam()
        {
            if (!GangWords.HasGang(client))
            {
                Back();
                return;
            }
            bool isChief = GangWords.IsChief(client);
            Head("Membres", 0f, 110f);
            Ui.Label(page, new Rect(Inside - 124f, 0f, 110f, TitleHeight - 6f), $"{Crew.Members.Count} sur {Gang.MaxMembers}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            RectTransform list = List(4f, Crew.Members.Count * Row);
            for (int i = 0; i < Crew.Members.Count; i++)
            {
                GangMember one = Crew.Members[i];
                bool isMe = one.Id == client.PlayerId, canKick = isChief && !isMe && !GangWords.IsBusy(client);
                Image row = AddRow(list, i * Row, one.Name.Length > 0 ? one.Name.Substring(0, 1) : "?", GreyFace, "", "", canKick ? () => Go(() => ShowKick(one.Id, one.Name)) : (Action)null);
                string state = one.IsJailed ? "En cellule" : isMe || one.IsOnline ? "En ligne" : "Hors ligne", rank = one.Rank == GangRank.Chief ? "Chef, " : "";
                Shorten(Ui.Label(row.transform, new Rect(90f, 8f, Inside - 104f, 44f), isMe ? "Toi" : one.Name, Ui.Body));
                Ui.Label(row.transform, new Rect(90f, 48f, 166f, 38f), rank.Length > 0 ? rank + state.ToLowerInvariant() : state, Ui.Small, one.IsJailed ? AmberText : one.IsOnline || isMe ? Ui.Gain : Ui.Muted);
                // Ce qu'il a versé, sans phrase : la colonne est étroite.
                if (one.Given > 0) Ui.Label(row.transform, new Rect(Inside - 184f, 48f, 170f, 38f), $"+ {Ui.Money(one.Given)}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            }
        }

        void ShowKick(string id, string name)
        {
            GangMember one = Crew.Find(id);
            if (one == null)
            {
                Back();
                return;
            }
            string first = Protocol.FirstName(name);
            Confirm($"Renvoyer {first} ?", one.Given > 0 ? $"A versé {Ui.Money(one.Given)}" : "N'a rien versé", null, $"{first} ne verra plus la planque ni la caisse. Ce qui a été versé y reste.", "Renvoyer",
                () => GangWords.Do(client, ActionKind.KickFromGang, id), ShowGang, true);
        }

        void ShowRecruits()
        {
            if (!GangWords.IsChief(client))
            {
                Back();
                return;
            }
            Head("Inviter qui ?");
            var people = new List<(string Id, string Name, string Detail)>();
            void Add(string id, string name, string detail)
            {
                if (Crew.Find(id) == null && !people.Exists(one => one.Id == id)) people.Add((id, name, detail));
            }
            foreach (RemotePlayer player in PeopleNear(client)) Add(player.Id, player.Name, "À côté de toi");
            foreach (Friend friend in Contacts())
                if (friend.State != FriendState.Blocked) Add(friend.Id, friend.Name, SocialScreen.StateLabel(friend.State));
            if (people.Count == 0)
            {
                Empty("Personne pour l'instant.\nAjoute des amis, ou mets-toi à côté d'un joueur.");
                return;
            }
            RectTransform list = List(4f, people.Count * Row);
            for (int i = 0; i < people.Count; i++)
            {
                (string id, string name, string detail) = people[i];
                string first = Protocol.FirstName(name);
                Image row = AddRow(list, i * Row, name.Length > 0 ? name.Substring(0, 1) : "?", GreyFace, "", detail, () => Go(() => Confirm($"Inviter {first} ?", Crew.Name, null,
                    $"{first} verra le nom du groupe et le tien, et pourra refuser.", "Inviter", () => GangWords.Do(client, ActionKind.InviteToGang, id), ShowGang)));
                Shorten(Ui.Label(row.transform, new Rect(90f, 8f, Inside - 104f, 44f), name, Ui.Body));
            }
        }
    }
}
