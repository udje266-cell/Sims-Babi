using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Ceux qui habitent avec le joueur : qui est là, comment il va, ce qu'il paie, et à qui proposer de venir.
    /// Rien ne se décide ici : chaque bouton envoie une demande au serveur.
    /// </summary>
    public sealed class HouseholdPanel
    {
        const float Width = 700f, Height = 690f, Pad = 16f, Inside = Width - 2f * Pad, Header = 116f, Row = 102f, Step = Row + 10f, Heading = 52f;
        static readonly NeedType[] Shown = { NeedType.Hunger, NeedType.Energy, NeedType.Hygiene, NeedType.Social, NeedType.Fun };

        readonly RectTransform parent;
        readonly OnlineClient client;
        readonly World world;
        readonly Shapes shapes;
        readonly Action<SimAgent> talk;
        RectTransform panel;
        Texture face;

        /// <summary>Celui dont la fiche est ouverte, ou null pour la liste ; puis celui à qui l'on a demandé une fois de partir.</summary>
        Neighbour person;
        string leaving = "", drawn = "";
        float nextLook;

        /// <param name="onTalk">Ouvre la discussion avec un voisin qui habite ici.</param>
        public HouseholdPanel(RectTransform parent, OnlineClient client, Shapes shapes, Action<SimAgent> onTalk)
        {
            this.parent = parent;
            this.client = client;
            this.shapes = shapes;
            talk = onTalk;
            world = client.World;
        }

        public bool IsOpen => panel != null;

        public void Open(Neighbour chosen)
        {
            Close();
            Select(chosen);
        }

        public void Close()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            if (face != null) UnityEngine.Object.Destroy(face);
            panel = null;
            face = null;
            person = null;
            leaving = "";
        }

        void Select(Neighbour chosen)
        {
            if (face != null) UnityEngine.Object.Destroy(face);
            face = chosen != null ? FacePicture.Take(Look.ForNeighbour(chosen), shapes) : null;
            person = chosen;
            leaving = "";
            Draw();
        }

        public void Tick()
        {
            if (!IsOpen || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.25f;
            // Il est parti pendant qu'on regardait sa fiche.
            if (person != null && !world.Household.Has(person)) Select(null);
            else if (State != drawn) Draw();
        }

        string State
        {
            get
            {
                Household household = world.Household;
                string state = $"{world.Neighbours.Version} {client.FlatVersion} {client.FriendsVersion} {household.Dishes} {household.FreeBeds} {household.WhyCannotWash()} {world.Clock.Day}";
                if (person == null) return state;
                Housemate mate = household.Find(person);
                SimAgent body = world.FindBody(person);
                state += $" {mate?.Spirit:0} {body?.ActivityLabel} {household.WhyCannotAskChore(person)}";
                if (mate != null)
                    foreach (NeedType need in Shown) state += $" {mate.Needs[need] / 4f:0}";
                return state;
            }
        }

        void Draw()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            drawn = State;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 16f), new Vector2(Width, Height), Ui.Window, "Maisonnée");
            Ui.CloseButton(panel, Width, Close);
            Housemate mate = world.Household.Find(person);
            if (mate != null) DrawCard(mate);
            else DrawList();
        }

        // ---------------------------------------------------------------- La liste

        void DrawList()
        {
            Household household = world.Household;
            Ui.Label(panel, new Rect(Pad + 8f, 14f, 480f, 50f), "Ma maisonnée", Ui.Title);
            string beds = household.FreeBeds > 0 ? $"{household.Beds} lits, dont {household.FreeBeds} libre{(household.FreeBeds > 1 ? "s" : "")}" : "Pas de lit libre";
            Ui.Label(panel, new Rect(Pad + 8f, 66f, 540f, 40f), household.WhyIsNoHome() ?? beds, Ui.Small, Ui.Muted);

            var rows = new List<Action<RectTransform, float>>();
            var heights = new List<float>();
            void Add(float height, Action<RectTransform, float> draw)
            {
                heights.Add(height);
                rows.Add(draw);
            }
            void Title(string text) => Add(Heading, (list, y) => Ui.Label(list, new Rect(8f, y, Inside - 16f, Heading), text, Ui.Small, Ui.Muted));

            if (client.FlatAsker.Length > 0) Add(Step, DrawInvitation);
            if (household.Dishes > 0) Add(Step, DrawDishes);
            foreach (Housemate mate in household.All) Add(Step, (list, y) => DrawMate(list, y, mate));
            if (client.FlatmateId.Length > 0) Add(Step, DrawFlatmate);

            Title("Proposer d'habiter ici");
            foreach (Neighbour neighbour in Candidates()) Add(Step, (list, y) => DrawCandidate(list, y, neighbour));
            if (client.FlatmateId.Length == 0 && client.Friends.Count > 0)
            {
                Title("Habiter avec un autre joueur");
                foreach (Friend friend in client.Friends)
                    if (friend.State != FriendState.AskedMe) Add(Step, (list, y) => DrawFriend(list, y, friend));
            }

            float total = 0f;
            foreach (float height in heights) total += height;
            RectTransform content = Ui.Scroll(panel, new Rect(Pad, Header, Inside, Height - Header - 16f), new Vector2(Inside, total));
            float at = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i](content, at);
                at += heights[i];
            }
        }

        /// <summary>La famille, puis les voisins déjà amis.</summary>
        List<Neighbour> Candidates()
        {
            var candidates = new List<Neighbour>();
            foreach (Neighbour parent in Neighbour.Family)
                if (!world.Household.Has(parent)) candidates.Add(parent);
            foreach (Bond bond in world.Neighbours.All)
                if (bond.HasMet && bond.Level >= BondLevel.Friend && !world.Household.Has(bond.Neighbour)) candidates.Add(bond.Neighbour);
            return candidates;
        }

        /// <summary>Une ligne : deux textes, et la place d'un bouton à droite.</summary>
        static Image Line(RectTransform list, float y, string title, string detail, Color? tint = null, float free = 220f)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, Row), Ui.Card);
            Ui.Fit(Ui.Label(row.transform, new Rect(24f, 8f, Inside - free - 30f, 48f), title, Ui.Body));
            Ui.Fit(Ui.Label(row.transform, new Rect(24f, 54f, Inside - free - 30f, 40f), detail, Ui.Small, tint ?? Ui.Muted));
            return row;
        }

        static void Button(Image row, string label, Color color, Action onClick) =>
            Ui.Button(row.transform, new Rect(Inside - 212f, (Row - Ui.Touch) / 2f, 200f, Ui.Touch), label, onClick != null ? color : Ui.Disabled, onClick);

        void DrawInvitation(RectTransform list, float y)
        {
            Image row = Line(list, y, $"{client.FlatAsker} te propose d'habiter ensemble", $"Ta part : {Ui.Money(client.FlatOffer)} par mois", Ui.GoldEdge, 316f);
            Button(row, "Accepter", Ui.Accent, () => client.Do(ActionKind.AnswerFlatmate, client.FlatAsker, client.FlatOffer + 1));
            Ui.Button(row.transform, new Rect(Inside - 314f, (Row - Ui.Touch) / 2f, 94f, Ui.Touch), null, Ui.Card, () => client.Do(ActionKind.AnswerFlatmate), Ui.Body, "fermer");
        }

        void DrawDishes(RectTransform list, float y)
        {
            Household household = world.Household;
            string problem = household.WhyCannotWash();
            Image row = Line(list, y, $"Vaisselle sale : {household.Dishes}", problem ?? (household.IsMessy ? "Ça commence à agacer tout le monde" : "Vingt minutes de jeu"), household.IsMessy ? Ui.Warning : (Color?)null);
            Button(row, "Laver", Ui.Accent, problem == null ? () => client.Do(ActionKind.WashDishes) : (Action)null);
        }

        void DrawMate(RectTransform list, float y, Housemate mate)
        {
            Image row = Line(list, y, mate.Person.Name, $"{mate.SpiritLabel}, {Ui.Money(world.Household.ShareOf(mate))} par mois", mate.IsLeaving ? Ui.GoldEdge : (Color?)null);
            Ui.MakeClickable(row, () => Select(mate.Person));
            Button(row, "Voir", Ui.Card, () => Select(mate.Person));
        }

        void DrawFlatmate(RectTransform list, float y)
        {
            string detail = client.IsFlatHost ? $"Te verse {Ui.Money(client.FlatShare)} par mois" : $"Tu lui verses {Ui.Money(client.FlatShare)} par mois";
            if (client.FlatMissed > 0) detail = "Un mois impayé";
            Image row = Line(list, y, client.IsFlatHost ? $"{client.FlatmateName} habite ici" : $"Tu as la clé de {client.FlatmateName}", detail, client.FlatMissed > 0 ? Ui.Warning : (Color?)null);
            bool isSure = leaving == client.FlatmateId;
            Button(row, isSure ? "Oui, arrêter" : "Arrêter", isSure ? Ui.Red : Ui.Card, () =>
            {
                if (isSure) client.Do(ActionKind.EndFlat);
                leaving = isSure ? "" : client.FlatmateId;
                Draw();
            });
        }

        void DrawCandidate(RectTransform list, float y, Neighbour neighbour)
        {
            Household household = world.Household;
            string problem = household.WhyCannotInvite(neighbour);
            Image row = Line(list, y, $"{neighbour.Name}, {(neighbour.Kin ?? (neighbour.IsWoman ? "voisine" : "voisin"))}", problem ?? $"Paierait {Ui.Money(household.OfferOf(neighbour))} par mois");
            Button(row, "Proposer", Ui.Accent, problem == null ? () => client.Do(ActionKind.InviteHousemate, neighbour.Id) : (Action)null);
        }

        void DrawFriend(RectTransform list, float y, Friend friend)
        {
            Household household = world.Household;
            string problem = !world.Wave.IsOpen ? "Il te faut un compte La Vague" : household.WhyNoRoom();
            Image row = Line(list, y, friend.Name, problem ?? $"Paierait {Ui.Money(household.FlatmateShare)} par mois");
            Button(row, "Proposer", Ui.Accent, problem == null ? () => client.Do(ActionKind.InviteFlatmate, friend.Id) : (Action)null);
        }

        // ---------------------------------------------------------------- La fiche

        void DrawCard(Housemate mate)
        {
            Household household = world.Household;
            SimAgent body = world.FindBody(person);
            const float size = 176f, left = Pad + size + 24f;
            Glass portrait = Ui.Pane(panel, new Rect(Pad, Pad, size, size), new Color(0.93f, 0.72f, 0.36f), 20f, Color.white);
            var photo = Ui.Place(Ui.Rect(portrait.transform, "Visage"), new Rect(6f, 6f, size - 12f, size - 12f)).gameObject.AddComponent<RawImage>();
            photo.texture = face;
            photo.raycastTarget = false;
            Ui.Label(panel, new Rect(left, 14f, 330f, 58f), person.Name, Ui.Title);
            Ui.Fit(Ui.Label(panel, new Rect(left, 70f, 370f, 40f), household.LabelOf(person), Ui.Small, Ui.Muted));
            Ui.Fit(Ui.Label(panel, new Rect(left, 110f, Width - left - Pad, 40f), body == null ? "T'attend à la maison" : body.ActivityLabel, Ui.Small));
            string mood = mate.IsLeaving ? $"Part dans {Mathf.Max(0, mate.LeavesDay - world.Clock.Day)} jours" : mate.SpiritLabel;
            Ui.Fit(Ui.Label(panel, new Rect(left, 150f, Width - left - Pad, 40f), $"{mood}. Verse {Ui.Money(household.ShareOf(mate))} par mois", Ui.Small, mate.IsLeaving ? Ui.GoldEdge : Ui.Gain));

            float each = Inside / Shown.Length;
            for (int i = 0; i < Shown.Length; i++)
            {
                float value = mate.Needs[Shown[i]] / Needs.Max;
                Ui.Label(panel, new Rect(Pad + i * each, 212f, each - 10f, 38f), Needs.Label(Shown[i]), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                Ui.Bar(panel, new Rect(Pad + i * each + 6f, 254f, each - 22f, 14f), value, Ui.Level(value * 100f));
            }

            float y = 292f;
            void Act(string label, string icon, Color color, string problem, Action onClick)
            {
                Ui.Button(panel, new Rect(Pad, y, Inside, Ui.Touch), problem == null ? label : $"{label} : {char.ToLowerInvariant(problem[0])}{problem.Substring(1)}", problem == null ? color : Ui.Disabled, problem == null ? onClick : null, Ui.Body, icon);
                y += Ui.Touch + 6f;
            }
            Act("Discuter", "social", Ui.Accent, body == null || !body.IsHome ? "N'est pas à la maison" : body.IsAsleep ? "Dort en ce moment" : null, () =>
            {
                if (world.Neighbours.Find(person.Id) != null) talk(body);
                else client.Do(ActionKind.TalkTo, person.Id);
            });
            Act("Demander la vaisselle", "menage", Ui.Card, household.WhyCannotAskChore(person), () => client.Do(ActionKind.AskChore, person.Id));
            string id = person.Id;
            if (mate.IsLeaving) Act("Lui demander de rester", "maison", Ui.Card, mate.IsOwnChoice ? "Sa décision est prise" : null, () => client.Do(ActionKind.KeepHousemate, id));
            else
            {
                bool isSure = leaving == id;
                Act(isSure ? $"Oui, partir dans {Household.NoticeDays} jours" : "Lui demander de partir", "sortie", isSure ? Ui.Red : Ui.Card, null, () =>
                {
                    if (isSure) client.Do(ActionKind.SendHousemateAway, id);
                    leaving = isSure ? "" : id;
                    Draw();
                });
            }
        }
    }
}
