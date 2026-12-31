using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Devant un lieu utile, une pastille dit ce que l'on peut y faire : entrer au commissariat, porter plainte,
    /// visiter un détenu, travailler en prison, faire ses courses. Le serveur vérifie que le joueur est bien là.
    /// </summary>
    public sealed class PlaceMenu
    {
        const float NearMeters = 3f, SignMeters = 5f, Width = 620f, Header = 104f, Row = 104f;

        readonly OnlineClient client;
        readonly RectTransform root, hint;
        readonly Text label;
        readonly RectTransform touch;
        readonly Image icon;
        readonly ShopMenu shopping;

        /// <summary>L'élection, le budget et les travaux, à l'accueil d'une mairie.</summary>
        readonly CivicPanel civic;
        public bool IsCivicOpen => civic.IsOpen;
        public void CloseCivic() => civic.Close();
        StreetPlace near;

        /// <summary>Le panneau de quartier devant lequel on se trouve, quand il n'y a rien d'autre à faire là.</summary>
        Turning turning;
        string street = "";
        RectTransform panel;

        /// <summary>Le temps d'un trajet en escalator, rien ne s'affiche.</summary>
        float quietUntil;

        public PlaceMenu(RectTransform parent, OnlineClient client, Shapes shapes)
        {
            this.client = client;
            root = parent;
            shopping = new ShopMenu(parent, client, shapes);
            civic = new CivicPanel(parent, client, shapes);
            hint = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(330f, 72f), "Lieu utile");
            hint.pivot = new Vector2(0.5f, 0f);
            icon = Ui.Icon(hint, new Rect(24f, 16f, 40f, 40f), "police", Ui.GoldEdge);
            label = Ui.Label(hint, new Rect(76f, 0f, 246f, 72f), "", Ui.Small);
            Image zone = Ui.Box(hint, new Rect(0f, -10f, 330f, Ui.Touch), Color.clear);
            Ui.MakeClickable(zone, Use);
            touch = zone.rectTransform;
            hint.gameObject.SetActive(false);
        }

        public void Tick(Camera view, float labelScale)
        {
            if (street != client.StreetCommuneId)
            {
                street = client.StreetCommuneId;
                shopping.Forget();
            }
            StreetPlace found = null;
            Turning ahead = null;
            RemotePlayer me = client.Me;
            if (Time.time > quietUntil && me != null && me.Seat == RemotePlayer.NoSeat && me.Doing == 0 && !me.Walk.At(client.Now, out MapPoint position, out _))
            {
                // La tâche demandée passe avant le poste, souvent tout près.
                StreetMap map = StreetMap.Of(client.StreetCommuneId);
                if (client.MyShift.IsOn && client.MyShift.Task != null) found = map.NearestUse(position, NearMeters, place => place.Task == client.MyShift.Task);
                found ??= map.NearestUse(position, NearMeters, IsForMe);
                if (found == null && client.World != null) ahead = NearTurning(position);
            }
            // Pas de prison dans cette ville : rien à y visiter.
            if (found != null && found.Use == PlaceUse.VisitPrison && client.Town == Town.Youth) found = null;
            if (found != near || ahead != turning)
            {
                near = found;
                turning = ahead;
                Close();
                shopping.Close();
                civic.Close();
                if (near != null) Describe();
                else if (turning != null) Describe($"Entrer · {turning.Area.Name}", "carte");
            }
            else if (near != null && near.Use == PlaceUse.Post) Describe();
            shopping.Tick();
            civic.Tick();
            bool isShown = (near != null || turning != null) && panel == null && !shopping.IsOpen && !civic.IsOpen;
            if (hint.gameObject.activeSelf != isShown) hint.gameObject.SetActive(isShown);
            if (!isShown) return;
            MapPoint spot = near != null ? near.Entrance : turning.Post;
            Vector3 screen = view.WorldToScreenPoint(new Vector3(spot.X, 2.6f, spot.Y));
            hint.anchoredPosition = new Vector2(screen.x, screen.y) * labelScale;
        }

        /// <summary>Le panneau du quartier où l'on peut entrer d'ici, à pied.</summary>
        Turning NearTurning(MapPoint place)
        {
            Turning best = null;
            float nearest = SignMeters;
            foreach (Turning way in Turnings.Of(client.World.City, client.StreetCommuneId))
            {
                float distance = StreetMap.Distance(place, way.Post);
                if (distance >= nearest) continue;
                nearest = distance;
                best = way;
            }
            return best;
        }

        /// <summary>Un poste ne se montre qu'à ceux qui travaillent là, et une tâche que quand elle est demandée.</summary>
        bool IsForMe(StreetPlace place) =>
            place.Use == PlaceUse.WorkTask ? client.MyShift.IsOn && client.MyShift.Task == place.Task
            : place.Use != PlaceUse.Post || Workplace.Of(client.World?.Job) == Workplace.Inside(client.StreetCommuneId);

        void Describe()
        {
            switch (near.Use)
            {
                case PlaceUse.EnterStation: Describe("Commissariat", "police"); break;
                case PlaceUse.LeaveStation: Describe("Sortir", "sortie"); break;
                case PlaceUse.EnterWork: Describe($"Entrer · {near.Name}", near.Work.Icon); break;
                case PlaceUse.LeaveWork: Describe("Sortir", "sortie"); break;
                case PlaceUse.Post: Describe(client.MyShift.IsOn ? "Quitter mon poste" : "Prendre mon poste", "travail"); break;
                case PlaceUse.WorkTask: Describe(near.Task.Name, near.Task.Icon); break;
                case PlaceUse.Complain: Describe("Parler à l'agent", "police"); break;
                case PlaceUse.CivicDesk: Describe("La vie de la commune", "groupe"); break;
                case PlaceUse.VisitPrison: Describe("Visiter un détenu", "cadenas"); break;
                case PlaceUse.PrisonActivity: Describe(near.Activity.Name, near.Activity.Icon); break;
                case PlaceUse.EnterShop: Describe($"Entrer · {near.Name}", "courses"); break;
                case PlaceUse.LeaveShop: Describe("Sortir", "sortie"); break;
                case PlaceUse.Shelf: Describe(Here.FindAisle(near.AisleId).Name, Here.FindAisle(near.AisleId).Icon); break;
                case PlaceUse.Checkout: Describe("Passer en caisse", "argent"); break;
                case PlaceUse.Lift: Describe(near.Name, near.Lift == LiftKind.Elevator ? "etage" : near.Lift == LiftKind.EscalatorUp || near.Lift == LiftKind.StairsUp ? "monter" : "descendre"); break;
                case PlaceUse.Closed: Describe($"{near.Name} : bientôt", "cadenas"); break;
            }
        }

        /// <summary>Le magasin où l'on se trouve.</summary>
        Shop Here => Shop.InPlan(client.StreetCommuneId);

        string iconName;

        void Describe(string text, string picture)
        {
            if (label.text == text && iconName == picture) return;
            label.text = text;
            iconName = picture;
            Ui.Fit(label);
            // La pastille épouse son texte.
            float width = Mathf.Clamp(label.preferredWidth + 104f, 190f, 330f);
            hint.sizeDelta = new Vector2(width, hint.sizeDelta.y);
            touch.sizeDelta = new Vector2(width, touch.sizeDelta.y);
            icon.sprite = Ui.Sprite("Icones/" + picture);
        }

        void Use()
        {
            if (near == null)
            {
                if (turning == null) return;
                Lot home = client.World.HomeLot;
                client.Do(ActionKind.TurnInto, turning.Area.Id, home != null && home.Area == turning.Area ? home.Block : 1);
                return;
            }
            switch (near.Use)
            {
                case PlaceUse.EnterStation: client.Do(ActionKind.EnterStation); break;
                case PlaceUse.LeaveStation: client.Do(ActionKind.LeaveStation); break;
                case PlaceUse.PrisonActivity: client.Do(ActionKind.DoInPrison, near.Activity.Id); break;
                case PlaceUse.EnterWork: client.Do(ActionKind.EnterWork); break;
                case PlaceUse.LeaveWork: client.Do(ActionKind.LeaveWork); break;
                case PlaceUse.Post: client.Do(ActionKind.TakePost, "", client.MyShift.IsOn ? 0 : 1); break;
                case PlaceUse.WorkTask: client.Do(ActionKind.DoTask); break;
                case PlaceUse.Complain: ShowDesk(); break;
                case PlaceUse.CivicDesk: civic.Open(); break;
                case PlaceUse.VisitPrison: ShowVisits(); break;
                case PlaceUse.EnterShop: client.Do(ActionKind.EnterShop); break;
                case PlaceUse.LeaveShop: client.Do(ActionKind.LeaveShop); break;
                case PlaceUse.Lift:
                    if (near.Lift == LiftKind.Elevator) ShowLevels();
                    else
                    {
                        client.Do(ActionKind.TakeLift);
                        quietUntil = Time.time + AvatarView.RideSeconds;
                    }
                    break;
                case PlaceUse.Shelf: shopping.ShowShelf(Here, near.AisleId); break;
                case PlaceUse.Checkout: shopping.ShowTill(Here); break;
            }
        }

        /// <summary>Le sac s'ouvre à la même place que les rayons et la caisse.</summary>
        public void CloseShop() => shopping.Close();

        void Close()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            panel = null;
        }

        void ShowLevels()
        {
            StreetMap plan = StreetMap.Of(client.StreetCommuneId);
            int here = plan.LevelOf(near.Entrance.Y);
            Open("Ascenseur", plan.Levels);
            for (int i = 0; i < plan.Levels; i++)
            {
                // Le plus haut en premier, comme sur les vrais boutons.
                int level = plan.Levels - 1 - i;
                string name = level == 0 ? "Rez-de-chaussée" : level == 1 ? "1er étage" : level + "e étage";
                if (level == here) Note(i, name + " · tu es ici");
                else Button(i, name, Ui.Card, "ascenseur", () =>
                {
                    client.Do(ActionKind.TakeLift, "", level);
                    Close();
                });
            }
        }

        RectTransform Open(string title, int rows)
        {
            Close();
            panel = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + rows * Row + 8f), Ui.Window, title);
            Ui.Label(panel, new Rect(28f, 10f, Width - 140f, 84f), title, Ui.Heading);
            Ui.CloseButton(panel, Width, Close);
            return panel;
        }

        void Button(int row, string text, Color color, string picture, Action onClick) =>
            Ui.Button(panel, new Rect(18f, Header + row * Row, Width - 36f, Ui.Touch), text, color, onClick, Ui.Body, picture);

        void Note(int row, string text) => Ui.Label(panel, new Rect(28f, Header + row * Row, Width - 56f, Ui.Touch), text, Ui.Small, Ui.Muted);

        void Send(ActionKind kind, string text = "")
        {
            client.Do(kind, text);
            Close();
        }

        // ---------------------------------------------------------------- Commissariat

        void ShowDesk()
        {
            Law law = client.World.Law;
            bool isWanted = law.Wanted > 0;
            Open("Accueil", isWanted ? 3 : 2);
            if (law.ComplaintDay > 0) Note(0, "Ta plainte pour vol est en cours. Réponse demain.");
            else if (law.Stolen > 0) Button(0, $"Plainte pour vol : {Ui.Money(law.Stolen)}", Ui.Accent, "argent", () => Send(ActionKind.ReportTheft));
            else Note(0, "Porter plainte est gratuit. On ne t'a rien volé récemment.");
            Button(1, "Plainte contre quelqu'un", Ui.Card, "alerte", ShowSuspects);
            if (isWanted) Button(2, "Me rendre", Ui.Red, "police", () => Send(ActionKind.Surrender));
        }

        void ShowSuspects()
        {
            IReadOnlyList<RemotePlayer> met = client.Met;
            const int shown = 4;
            int count = Mathf.Min(met.Count, shown);
            Open("Contre qui ?", Mathf.Max(1, count));
            if (count == 0) Note(0, "Tu n'as croisé personne récemment.");
            for (int i = 0; i < count; i++)
            {
                RemotePlayer suspect = met[i];
                Button(i, suspect.Name, Ui.Card, "groupe", () => Send(ActionKind.Accuse, suspect.Id));
            }
        }

        // ---------------------------------------------------------------- Prison

        void ShowVisits()
        {
            var jailed = new List<Friend>();
            foreach (Friend friend in client.Friends)
                if (friend.State == FriendState.Jailed && jailed.Count < 4) jailed.Add(friend);
            Open("Visites · repas 2 000 F", Mathf.Max(1, jailed.Count));
            if (jailed.Count == 0) Note(0, "Aucun de tes amis n'est en prison en ce moment.");
            for (int i = 0; i < jailed.Count; i++)
            {
                Friend friend = jailed[i];
                Button(i, friend.Name, Ui.Accent, "repas", () => Send(ActionKind.VisitPrisoner, friend.Id));
            }
        }
    }
}
