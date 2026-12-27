using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Un voisin croisé dans la rue : son prénom quand on est près de lui, puis ce que l'on peut lui dire.</summary>
    public sealed class StrollMenu
    {
        const float NearMeters = 3f, FarMeters = 9f, Width = 620f, Header = 112f, Row = 104f;

        readonly OnlineClient client;
        readonly RectTransform root, hint;
        readonly Text label;
        Neighbour near;
        RectTransform panel;
        string drawn;

        /// <summary>Celui à qui l'on parle, menu ouvert ; sinon null.</summary>
        public Neighbour Talking { get; private set; }

        public StrollMenu(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            root = parent;
            hint = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(250f, 72f), "Voisin");
            hint.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(hint, new Rect(24f, 16f, 40f, 40f), "message", Ui.GoldEdge);
            label = Ui.Label(hint, new Rect(76f, 0f, 164f, 72f), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(hint, new Rect(0f, -10f, 250f, Ui.Touch), Color.clear), Open);
            hint.gameObject.SetActive(false);
        }

        public void Tick(StreetNeighbours street, Camera view, float labelScale)
        {
            Neighbour found = null;
            Vector3 place = default;
            RemotePlayer me = client.Me;
            if (me != null && me.Seat == RemotePlayer.NoSeat && me.Doing == 0 && !me.IsInCar)
            {
                me.Walk.At(client.Now, out MapPoint position, out _);
                found = street.Nearest(position, Talking != null ? FarMeters : NearMeters, out place);
            }
            if (Talking != null && found != Talking) Close();
            if (found != near)
            {
                near = found;
                if (near != null)
                {
                    label.text = near.Name;
                    Ui.Fit(label);
                }
            }
            if (Talking != null && State != drawn) Draw();
            bool isShown = near != null && Talking == null;
            if (hint.gameObject.activeSelf != isShown) hint.gameObject.SetActive(isShown);
            if (!isShown) return;
            Vector3 screen = view.WorldToScreenPoint(place + Vector3.up * 2f);
            hint.anchoredPosition = new Vector2(screen.x, screen.y) * labelScale;
        }

        void Open()
        {
            if (near == null) return;
            Talking = near;
            Draw();
        }

        public void Close()
        {
            if (panel != null) Object.Destroy(panel.gameObject);
            panel = null;
            Talking = null;
        }

        Neighbours Neighbours => client.World.Neighbours;

        string State
        {
            get
            {
                Bond bond = Neighbours.Find(Talking.Id);
                string state = $"{Neighbours.Version} {bond.Friendship:0}";
                foreach (Topic topic in Neighbours.TopicsOutside(bond)) state += $" {topic.Id} {Neighbours.WhyCannotSay(bond, topic)}";
                return state;
            }
        }

        void Draw()
        {
            if (panel != null) Object.Destroy(panel.gameObject);
            drawn = State;
            Bond bond = Neighbours.Find(Talking.Id);
            List<Topic> topics = Neighbours.TopicsOutside(bond);
            panel = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + topics.Count * Row + 8f), Ui.Window, "Voisin");
            Ui.Label(panel, new Rect(28f, 10f, Width - 140f, 52f), Talking.Name, Ui.Heading);
            Ui.Fit(Ui.Label(panel, new Rect(28f, 60f, Width - 140f, 40f), client.World.Quarter.LabelOf(Talking), Ui.Small, Ui.Muted));
            Ui.CloseButton(panel, Width, Close);
            int code = Household.CodeOf(Talking) + 1;
            for (int i = 0; i < topics.Count; i++)
            {
                Topic topic = topics[i];
                string problem = Neighbours.WhyCannotSay(bond, topic), note = NeighbourPanel.HintFor(bond, topic, out _);
                string text = problem != null ? $"{topic.Label} · {problem}" : note.Length > 0 ? $"{topic.Label} · {note}" : topic.Label;
                Ui.Button(panel, new Rect(18f, Header + i * Row, Width - 36f, Ui.Touch), text, problem == null ? Ui.Card : Ui.Disabled,
                    problem == null ? () => client.Do(ActionKind.SayToNeighbour, topic.Id, code) : (System.Action)null, Ui.Small, topic.Icon);
            }
        }
    }
}
