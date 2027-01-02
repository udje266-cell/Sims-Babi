using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Quelqu'un du jeu croisé dans la rue, voisin ou simple passant : on le touche ou on s'en approche, il s'arrête, et l'on choisit quoi lui dire.
    /// Le même menu sert à sa porte et chez lui.
    /// </summary>
    public sealed class StrollMenu
    {
        const float NearMeters = 3f, FarMeters = 9f, OpenMeters = 4f, Width = 620f, Header = 112f, Row = 98f;
        const float StepSeconds = 0.8f, PatienceSeconds = 25f;
        const int MostTopics = 5;

        /// <summary>Où l'on se parle : dans la rue, devant sa porte ou chez lui.</summary>
        enum Spot { Street, Door, Home }

        readonly OnlineClient client;
        readonly RectTransform root, hint;
        readonly Text label;
        Neighbour near, wanted;
        float nextStep, giveUpAt;
        Spot spot;
        MapPoint door;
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
            Ui.MakeClickable(Ui.Box(hint, new Rect(0f, -10f, 250f, Ui.Touch), Color.clear), () => Open(near, Spot.Street));
            hint.gameObject.SetActive(false);
            Desk.Pin(hint);
        }

        /// <summary>On l'a touché du doigt : on va vers lui, et la discussion s'ouvre en arrivant.</summary>
        public void Approach(Neighbour person)
        {
            wanted = person;
            nextStep = 0f;
            giveUpAt = Time.time + PatienceSeconds;
        }

        /// <summary>Le joueur est parti ailleurs.</summary>
        public void Forget() => wanted = null;

        /// <summary>On frappe à sa porte, il vient ouvrir.</summary>
        public void Knock(Neighbour person)
        {
            Citizen citizen = Citizens.Find(client.StreetCommuneId, person.Id);
            if (citizen?.Home == null) return;
            door = citizen.Home.Door;
            Open(person, Spot.Door);
        }

        /// <summary>Chez lui.</summary>
        public void Host() => Open(Citizens.Person(client.HostId), Spot.Home);

        public void TickHome()
        {
            wanted = near = null;
            if (hint.gameObject.activeSelf) hint.gameObject.SetActive(false);
            if (Talking == null) return;
            if (spot != Spot.Home || client.HostId != Talking.Id) Close();
            else if (State != drawn) Draw();
        }

        public void Tick(StreetNeighbours strollers, StreetCrowd crowd, bool isFree, Camera view, float labelScale)
        {
            Neighbour found = null;
            Vector3 place = default;
            RemotePlayer me = client.Me;
            bool canTalk = isFree && me != null && me.Seat == RemotePlayer.NoSeat && me.Doing == 0 && !me.IsInCar;
            MapPoint position = default;
            if (canTalk)
            {
                me.Walk.At(client.Now, out position, out _);
                if (Talking == null)
                {
                    float reach = NearMeters;
                    found = strollers.Nearest(position, reach, out place);
                    if (found != null) reach = StreetMap.Distance(position, new MapPoint(place.x, place.z));
                    found = crowd.Nearest(position, ref reach, ref place) ?? found;
                }
                Walk(strollers, crowd, position);
            }
            if (Talking != null && !(canTalk && IsClose(strollers, crowd, position))) Close();
            if (found != near)
            {
                near = found;
                if (near != null)
                {
                    label.text = client.World.Neighbours.Meeting(near).HasMet ? near.Name : "Saluer";
                    Ui.Fit(label);
                }
            }
            if (Talking != null && State != drawn) Draw();
            bool isShown = near != null && Talking == null && wanted == null;
            if (hint.gameObject.activeSelf != isShown) hint.gameObject.SetActive(isShown);
            if (!isShown) return;
            Vector3 screen = view.WorldToScreenPoint(place + Vector3.up * 2f);
            hint.anchoredPosition = Ui.Float(screen, labelScale, hint.sizeDelta.x);
        }

        static bool TryFind(StreetNeighbours strollers, StreetCrowd crowd, Neighbour person, out Vector3 place) => person.IsCitizen ? crowd.TryFind(person, out place) : strollers.TryFind(person, out place);

        bool IsClose(StreetNeighbours strollers, StreetCrowd crowd, MapPoint me)
        {
            if (spot == Spot.Door) return StreetMap.Distance(me, door) < Citizens.DoorMeters;
            return spot == Spot.Street && TryFind(strollers, crowd, Talking, out Vector3 place) && StreetMap.Distance(me, new MapPoint(place.x, place.z)) < FarMeters;
        }

        /// <summary>Il marche peut-être encore : on refait quelques pas vers lui jusqu'à le rejoindre.</summary>
        void Walk(StreetNeighbours strollers, StreetCrowd crowd, MapPoint me)
        {
            if (wanted == null) return;
            if (Time.time > giveUpAt || !TryFind(strollers, crowd, wanted, out Vector3 place))
            {
                wanted = null;
                return;
            }
            var there = new MapPoint(place.x, place.z);
            if (StreetMap.Distance(me, there) < OpenMeters)
            {
                Neighbour person = wanted;
                wanted = null;
                client.MoveTo(me);
                Open(person, Spot.Street);
            }
            else if (Time.time >= nextStep)
            {
                nextStep = Time.time + StepSeconds;
                client.MoveTo(there);
            }
        }

        void Open(Neighbour person, Spot where)
        {
            if (person == null) return;
            spot = where;
            wanted = null;
            Talking = person;
            Draw();
        }

        public void Close()
        {
            if (panel != null) Object.Destroy(panel.gameObject);
            panel = null;
            Talking = null;
        }

        Neighbours Neighbours => client.World.Neighbours;

        List<Topic> Topics(Bond bond)
        {
            List<Topic> topics = Neighbours.TopicsOutside(bond);
            // Ce qui ne peut plus se dire aujourd'hui passe à la fin.
            if (Talking.IsCitizen) topics = topics.FindAll(topic => Neighbours.WhyCannotSay(bond, topic) == null);
            int most = CanEnter(bond) ? MostTopics - 1 : MostTopics;
            if (Talking.IsCitizen && topics.Count > most)
            {
                // On peut toujours lui manquer de respect, sur la dernière ligne.
                Topic insult = topics.Find(topic => topic.IsInsult);
                topics.RemoveRange(most, topics.Count - most);
                if (insult != null) topics[most - 1] = insult;
            }
            return topics;
        }

        bool CanEnter(Bond bond) => Talking.IsCitizen && spot != Spot.Home && Citizens.Find(client.StreetCommuneId, Talking.Id)?.Home != null && bond.Level >= BondLevel.Friend && !Neighbours.IsUpset(bond);

        string State
        {
            get
            {
                Bond bond = Neighbours.Meeting(Talking);
                string state = $"{Neighbours.Version} {bond.Friendship:0} {CanEnter(bond)}";
                foreach (Topic topic in Topics(bond)) state += $" {topic.Id} {Neighbours.WhyCannotSay(bond, topic)}";
                return state;
            }
        }

        void Draw()
        {
            if (panel != null) Object.Destroy(panel.gameObject);
            drawn = State;
            Bond bond = Neighbours.Meeting(Talking);
            List<Topic> topics = Topics(bond);
            bool canEnter = CanEnter(bond), isCitizen = Talking.IsCitizen;
            float header = isCitizen ? Header + 64f : Header;
            int rows = topics.Count + (canEnter ? 1 : 0);
            panel = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 134f), new Vector2(Width, header + Mathf.Max(1, rows) * Row + 8f), Ui.Window, "Voisin");
            Ui.Label(panel, new Rect(28f, 10f, Width - 140f, 52f), Talking.FullName, Ui.Heading);
            string trade = isCitizen ? $"{Talking.Trade.Substring(0, 1).ToUpperInvariant()}{Talking.Trade.Substring(1)}" : client.World.Quarter.LabelOf(Talking);
            Ui.Fit(Ui.Label(panel, new Rect(28f, 60f, Width - 140f, 40f), trade, Ui.Small, Ui.Muted));
            Ui.CloseButton(panel, Width, Close);
            if (isCitizen) NeighbourPanel.Friendship(panel, bond, Neighbours.IsUpset(bond), 28f, Header - 6f, Width - 56f);
            float y = header;
            if (canEnter)
            {
                string who = Talking.IsWoman ? "elle" : "lui";
                Ui.Button(panel, new Rect(18f, y, Width - 36f, Ui.Touch), $"Aller chez {who}", Ui.Accent, () =>
                {
                    client.Do(ActionKind.VisitCitizen, Talking.Id);
                    Close();
                }, Ui.Small, "maison");
                y += Row;
            }
            if (rows == 0) Ui.Label(panel, new Rect(28f, y, Width - 56f, Ui.Touch), "Vous vous êtes tout dit aujourd'hui. À demain !", Ui.Small, Ui.Muted);
            int code = isCitizen ? 0 : Household.CodeOf(Talking) + 1;
            foreach (Topic each in topics)
            {
                Topic topic = each;
                string problem = Neighbours.WhyCannotSay(bond, topic), note = NeighbourPanel.HintFor(bond, topic, out _);
                string text = problem != null ? $"{topic.Label} · {problem}" : note.Length > 0 ? $"{topic.Label} · {note}" : topic.Label;
                Ui.Button(panel, new Rect(18f, y, Width - 36f, Ui.Touch), text, problem == null ? topic.Id == Topic.Friends ? Ui.Accent : Ui.Card : Ui.Disabled, problem != null ? (System.Action)null : () =>
                {
                    if (isCitizen) client.Do(ActionKind.SayToCitizen, Talking.Id, Topic.IndexOf(topic));
                    else client.Do(ActionKind.SayToNeighbour, topic.Id, code);
                }, Ui.Small, topic.Icon);
                y += Row;
            }
        }
    }
}
