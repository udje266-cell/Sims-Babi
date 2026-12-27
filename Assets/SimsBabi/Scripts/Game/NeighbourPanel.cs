using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Discuter avec le voisin qui passe à la maison : sa fiche, puis ce qu'on peut lui dire. Le serveur décide de sa réaction.</summary>
    public sealed class NeighbourPanel
    {
        const float Width = 700f, Pad = 16f, Inside = Width - 2f * Pad, Face = 176f, Card = 300f;
        const float Cell = (Inside - 12f) / 2f, Row = 104f, Step = Row + 10f;
        const float FeltPoints = 1.5f, FeltSeconds = 2.6f;
        static readonly Color Careful = new Color(1f, 0.8f, 0.24f);

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform parent;
        readonly Shapes shapes;
        readonly Action<SimAgent, Gesture> react;
        readonly RectTransform felt;
        readonly Text feltText;
        RectTransform panel;
        Texture face;
        SimAgent guest;

        /// <summary>Ce que montre la grille : la discussion, l'histoire à deux, ou les lieux d'un rendez-vous.</summary>
        enum Page { Talk, Love, Date }
        Page page;

        /// <summary>« Rompre » se touche deux fois.</summary>
        bool isLeaving;
        string drawn = "";
        float shownFriendship, feltUntil, nextLook;

        /// <param name="onReaction">Fait rire le voisin, ou le fait se fermer.</param>
        public NeighbourPanel(RectTransform parent, OnlineClient client, Shapes shapes, Action<SimAgent, Gesture> onReaction)
        {
            this.parent = parent;
            this.client = client;
            this.shapes = shapes;
            react = onReaction;
            world = client.World;
            felt = Ui.Capsule(parent, new Vector2(1f, 1f), new Vector2(-Ui.Margin - Width - 16f, -200f), new Vector2(170f, 70f), "Réaction");
            Ui.Icon(felt, new Rect(24f, 15f, 40f, 40f), "humeur");
            feltText = Ui.Label(felt, new Rect(76f, 0f, 84f, 70f), "", Ui.Heading);
            felt.gameObject.SetActive(false);
        }

        public bool IsOpen => panel != null;

        /// <summary>La relation avec celui à qui l'on parle : le voisin de passage, ou celui qui habite ici.</summary>
        Bond Current => guest == null ? null : guest.IsHousemate ? world.Neighbours.Find(guest.Housemate.Id) : world.Neighbours.Present;

        /// <summary>Ouvre la fiche du voisin présent et va lui parler.</summary>
        public void Open(SimAgent neighbour)
        {
            Close();
            guest = neighbour;
            if (Current == null)
            {
                guest = null;
                return;
            }
            page = Page.Talk;
            isLeaving = false;
            face = FacePicture.Take(Look.ForNeighbour(Current.Neighbour), shapes);
            shownFriendship = Current.Friendship;
            // Ils discutent peut-être déjà.
            if (world.Player.Current?.Other != guest) client.Do(ActionKind.TalkTo, guest.IsHousemate ? guest.Housemate.Id : "");
            Draw();
        }

        public void Close()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            if (face != null) UnityEngine.Object.Destroy(face);
            panel = null;
            face = null;
            guest = null;
            felt.gameObject.SetActive(false);
        }

        public void Tick()
        {
            if (!IsOpen) return;
            // Il est reparti.
            if (guest.IsHousemate ? world.FindBody(guest.Housemate) != guest || !guest.IsHome : world.Guest != guest)
            {
                Close();
                return;
            }
            if (felt.gameObject.activeSelf && Time.unscaledTime > feltUntil) felt.gameObject.SetActive(false);
            Feel(Current.Friendship - shownFriendship);
            shownFriendship = Current.Friendship;
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.25f;
            if (State != drawn) Draw();
        }

        /// <summary>Un sujet vient de faire son effet ; la discussion ordinaire, elle, ne monte que petit à petit.</summary>
        void Feel(float change)
        {
            if (Mathf.Abs(change) < FeltPoints) return;
            bool isGood = change > 0f;
            feltText.text = (isGood ? "+ " : "- ") + Mathf.RoundToInt(Mathf.Abs(change));
            felt.GetComponent<Glass>().color = isGood ? new Color(0.24f, 0.52f, 0.12f, 0.98f) : new Color(0.55f, 0.3f, 0.1f, 0.98f);
            felt.gameObject.SetActive(true);
            feltUntil = Time.unscaledTime + FeltSeconds;
            react(guest, isGood ? Gesture.Laugh : Gesture.Refuse);
        }

        string State
        {
            get
            {
                Bond bond = Current;
                string state = $"{world.Neighbours.Version} {bond.Friendship:0} {world.Neighbours.IsUpset(bond)}";
                foreach (Topic topic in world.Neighbours.TopicsFor(bond)) state += " " + world.Neighbours.WhyCannotSay(bond, topic);
                if (!HasLove(bond)) return state;
                state += $" {page} {isLeaving} {world.Love.Version}";
                foreach (LoveAct act in world.Love.ActsFor(bond.Neighbour)) state += " " + world.Love.WhyCannot(act, bond.Neighbour);
                foreach (DatePlace place in DatePlace.All) state += " " + world.Love.WhyCannotDate(bond.Neighbour, place);
                return state;
            }
        }

        void Draw()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            drawn = State;
            Bond bond = Current;
            var cells = new List<Action<Rect>>();
            if (!HasLove(bond)) page = Page.Talk;
            if (page == Page.Talk)
            {
                foreach (Topic topic in world.Neighbours.TopicsFor(bond)) cells.Add(area => AddTopic(bond, topic, area));
                if (HasLove(bond)) cells.Add(area => AddCell(area, "Tous les deux", "coeur", world.Love.LabelOf(bond.Neighbour), null, Ui.Card, () => Show(Page.Love)));
            }
            else AddLove(bond.Neighbour, cells);
            float height = Card + (cells.Count + 1) / 2 * Step + 6f;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 16f), new Vector2(Width, height), Ui.Window, "Voisin");
            DrawCard(bond);
            float width = cells.Count > 1 ? Cell : Inside;
            for (int i = 0; i < cells.Count; i++) cells[i](new Rect(Pad + i % 2 * (Cell + 12f), Card + i / 2 * Step, width, Row));
        }

        /// <summary>Vide pour un joueur qui n'est pas adulte : rien ne le laisse deviner.</summary>
        bool HasLove(Bond bond) => world.Love.ActsFor(bond.Neighbour).Count > 0;

        void Show(Page next)
        {
            page = next;
            isLeaving = false;
            Draw();
        }

        void AddLove(Neighbour neighbour, List<Action<Rect>> cells)
        {
            Love love = world.Love;
            if (page == Page.Date)
            {
                for (int i = 0; i < DatePlace.All.Count; i++)
                {
                    int rank = i;
                    DatePlace place = DatePlace.All[i];
                    cells.Add(area => AddCell(area, place.Name, place.Icon, Ui.Money(place.Activity.Cost), love.WhyCannotDate(neighbour, place), Ui.Card, () => client.Do(ActionKind.AskOnDate, neighbour.Id, rank)));
                }
                cells.Add(area => AddCell(area, "Retour", "precedent", "", null, Ui.Card, () => Show(Page.Love)));
                return;
            }
            foreach (LoveAct act in love.ActsFor(neighbour))
                cells.Add(area => AddCell(area, act.Label, act.Icon, "", love.WhyCannot(act, neighbour), Ui.Card, () => client.Do(ActionKind.LoveAct, neighbour.Id, LoveAct.IndexOf(act))));
            cells.Add(area => AddCell(area, "Un rendez-vous", "sortie", "Choisir le lieu", null, Ui.Card, () => Show(Page.Date)));
            if (love.Partner == neighbour)
                cells.Add(area => AddCell(area, isLeaving ? "Oui, rompre" : "Rompre", "fermer", isLeaving ? "Touche encore pour confirmer" : "", null, isLeaving ? Ui.Red : Ui.Card, () =>
                {
                    if (isLeaving) client.Do(ActionKind.BreakUp, neighbour.Id);
                    isLeaving = !isLeaving;
                    Draw();
                }));
            cells.Add(area => AddCell(area, "Discuter", "precedent", "", null, Ui.Card, () => Show(Page.Talk)));
        }

        void AddCell(Rect area, string label, string icon, string detail, string problem, Color color, Action onClick)
        {
            bool isFree = problem == null;
            Image button = Ui.Box(panel, area, isFree ? color : Ui.Disabled);
            Ui.MakeClickable(button, isFree ? onClick : null);
            Color ink = isFree ? Color.white : Ui.Muted;
            string line = problem ?? detail;
            Ui.Icon(button.transform, new Rect(16f, (area.height - 38f) / 2f, 38f, 38f), icon, ink);
            Ui.Fit(Ui.Label(button.transform, new Rect(66f, line.Length > 0 ? 12f : 0f, area.width - 76f, line.Length > 0 ? 42f : area.height), label, Ui.Small, ink));
            if (line.Length > 0) Ui.Fit(Ui.Label(button.transform, new Rect(66f, 52f, area.width - 76f, 38f), line, Ui.Small, color == Ui.Red ? Color.white : Ui.Muted));
        }

        void DrawCard(Bond bond)
        {
            Neighbour neighbour = bond.Neighbour;
            Glass portrait = Ui.Pane(panel, new Rect(Pad, Pad, Face, Face), new Color(0.93f, 0.72f, 0.36f), 20f, Color.white);
            var photo = Ui.Place(Ui.Rect(portrait.transform, "Visage"), new Rect(6f, 6f, Face - 12f, Face - 12f)).gameObject.AddComponent<RawImage>();
            photo.texture = face;
            photo.raycastTarget = false;
            Ui.Label(panel, new Rect(Pad + Face + 24f, 14f, 330f, 58f), neighbour.Name, Ui.Title);
            Ui.Label(panel, new Rect(Pad + Face + 24f, 70f, 360f, 40f), world.Quarter.LabelOf(neighbour), Ui.Small, Ui.Muted);
            Ui.CloseButton(panel, Width, Close);
            Traits(panel, bond, Pad + Face + 24f, 124f, Inside - Face - 24f);
            Friendship(panel, bond, world.Neighbours.IsUpset(bond), Pad, 200f, Inside);
            Ui.Icon(panel, new Rect(Pad, 258f, 28f, 28f), "etoile", Ui.GoldEdge);
            Ui.Fit(Ui.Label(panel, new Rect(Pad + 40f, 252f, Inside - 40f, 40f), world.Love.HeartOf(neighbour) > 0f ? world.Love.LabelOf(neighbour) + "." : Thought(world, bond), Ui.Small));
        }

        /// <summary>Les traits découverts, puis un point d'interrogation pour chacun des autres.</summary>
        static void Traits(Transform parent, Bond bond, float x, float y, float width)
        {
            float each = (width - 12f) / Trait.PerPerson;
            for (int i = 0; i < Trait.PerPerson; i++)
            {
                bool isKnown = i < bond.Known;
                Glass pill = Ui.Pane(parent, new Rect(x + i * (each + 6f), y, each, 46f), isKnown ? new Color(1f, 1f, 1f, 0.17f) : Ui.Disabled, 23f, Color.clear);
                Ui.Fit(Ui.Label(pill.transform, new Rect(4f, 0f, each - 8f, 46f), isKnown ? bond.Neighbour.Traits[i].NameFor(bond.Neighbour.IsWoman) : "?", Ui.Small, isKnown ? Color.white : Ui.Muted, TextAnchor.MiddleCenter));
            }
        }

        public static void Friendship(Transform parent, Bond bond, bool isUpset, float x, float y, float width)
        {
            Color color = isUpset ? Careful : Ui.Gain;
            Ui.Label(parent, new Rect(x, y - 2f, width / 2f, 38f), isUpset ? bond.Neighbour.IsWoman ? "Fâchée" : "Fâché" : bond.LevelLabel, Ui.Small, color);
            Ui.Label(parent, new Rect(x + width / 2f, y - 2f, width / 2f, 38f), $"{Mathf.FloorToInt(bond.Friendship)} sur 100", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            Ui.Bar(parent, new Rect(x, y + 36f, width, 14f), bond.Friendship / Bond.Max, color);
        }

        /// <summary>Son dernier souvenir, ou à défaut si les deux caractères vont ensemble.</summary>
        public static string Thought(World world, Bond bond)
        {
            if (bond.Memories.Count > 0) return $"{bond.Neighbour.Pronoun} se souvient : {bond.Memories[0].Text}.";
            int likeness = bond.Known == Trait.PerPerson ? world.Neighbours.LikenessOf(bond.Neighbour) : 0;
            return likeness > 0 ? "Vous vous ressemblez." : likeness < 0 ? "Vous êtes très différents." : "Prends de ses nouvelles pour faire connaissance.";
        }

        void AddTopic(Bond bond, Topic topic, Rect area)
        {
            string problem = world.Neighbours.WhyCannotSay(bond, topic);
            bool isFree = problem == null;
            Color color = !isFree ? Ui.Disabled : topic.Id == Topic.Sorry ? Ui.Accent : topic.IsHarsh ? new Color(0.45f, 0.27f, 0.16f) : Ui.Card;
            Color ink = isFree ? Ui.On(color) : Ui.Muted;
            Image button = Ui.Box(panel, area, color);
            Ui.MakeClickable(button, isFree ? () => client.Do(ActionKind.SayToNeighbour, topic.Id, guest.IsHousemate ? Household.CodeOf(guest.Housemate) + 1 : 0) : (Action)null);
            string hint = HintFor(bond, topic, out Color tint);
            bool hasHint = !isFree || hint.Length > 0;
            Ui.Icon(button.transform, new Rect(16f, (area.height - 38f) / 2f, 38f, 38f), topic.Icon, ink);
            Ui.Fit(Ui.Label(button.transform, new Rect(66f, hasHint ? 12f : 0f, area.width - 76f, hasHint ? 42f : area.height), topic.Label, Ui.Small, ink));
            if (hasHint) Ui.Fit(Ui.Label(button.transform, new Rect(66f, 52f, area.width - 76f, 38f), isFree ? hint : problem, Ui.Small, !isFree ? Ui.Muted : color == Ui.Accent ? ink : tint));
        }

        /// <summary>Le trait connu qui aide ou qui gêne ; sinon ce que ça coûte.</summary>
        internal static string HintFor(Bond bond, Topic topic, out Color tint)
        {
            string cost = topic.Cost > 0 ? Ui.Money(topic.Cost) : topic.Meals > 0 ? $"{topic.Meals} repas" : "";
            tint = Ui.Muted;
            for (int i = 0; i < bond.Known; i++)
            {
                Trait trait = bond.Neighbour.Traits[i];
                int fit = topic.FitFor(trait.Id);
                if (fit == 0) continue;
                tint = fit > 0 ? Ui.Gain : Careful;
                return trait.NameFor(bond.Neighbour.IsWoman) + (cost.Length > 0 ? $", {cost}" : "");
            }
            return cost;
        }
    }
}
