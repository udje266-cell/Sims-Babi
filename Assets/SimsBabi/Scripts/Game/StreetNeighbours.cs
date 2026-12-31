using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les voisins du joueur, dans la rue de sa commune (voir Strolls).</summary>
    public sealed class StreetNeighbours : MonoBehaviour
    {
        /// <summary>Au-delà, on ne le dessine plus ; plus près que Sudden, il n'apparaît ni ne disparaît sous les yeux du joueur.</summary>
        const float Reach = 45f, Sudden = 16f;
        const float ModelSpeed = 1.25f / Walk.MetersPerSecond;

        sealed class Figure
        {
            public ClipPlayer Player;
            public PlayerLook Look;
            public GameObject Body;
        }

        readonly Dictionary<Neighbour, Figure> figures = new Dictionary<Neighbour, Figure>();
        OnlineClient client;
        Shapes shapes;
        string communeId;
        bool isFirst = true;

        public void Initialize(OnlineClient client, string communeId, Shapes shapes)
        {
            this.client = client;
            this.communeId = communeId;
            this.shapes = shapes;
        }

        /// <param name="talking">Celui à qui le joueur parle : il s'arrête et se tourne vers lui.</param>
        /// <param name="center">Ce que regarde la caméra, donc le joueur.</param>
        /// <param name="steps">Pour s'écarter de ceux que l'on croise.</param>
        public void Tick(Neighbour talking, Vector3 center, SideSteps steps)
        {
            World world = client.World;
            if (world == null || world.StreetId != communeId) return;
            foreach (Neighbour neighbour in Neighbour.All)
            {
                bool isOut = Strolls.At(world, neighbour, client.Now, out MapPoint position, out MapPoint direction, out bool isWalking);
                figures.TryGetValue(neighbour, out Figure figure);
                bool wasShown = figure != null && figure.Body.activeSelf;
                var place = new Vector3(position.X, 0f, position.Y);
                if (wasShown && isOut) place += steps.Of(figure.Body.transform, place, isWalking ? new Vector3(direction.X, 0f, direction.Y) : Vector3.zero, neighbour == talking, Time.deltaTime);
                if (!isOut)
                {
                    if (wasShown && ((figure.Body.transform.localPosition - center).magnitude > Sudden && neighbour != talking)) figure.Body.SetActive(false);
                    continue;
                }
                place.y = Footing.At(place.x, place.z);
                float distance = (place - center).magnitude;
                bool isShown = distance < Reach && (wasShown || isFirst || distance > Sudden);
                if (!isShown)
                {
                    if (wasShown) figure.Body.SetActive(false);
                    continue;
                }
                if (figure == null) figures.Add(neighbour, figure = Create(neighbour));
                if (!wasShown) figure.Body.SetActive(true);
                Transform body = figure.Body.transform;
                bool isStill = neighbour == talking && wasShown;
                Vector3 way = isStill ? center - body.localPosition : new Vector3(direction.X, 0f, direction.Y);
                way.y = 0f;
                if (!isStill)
                {
                    // Après une discussion, il rattrape sa promenade au lieu de sauter.
                    Vector3 step = place - body.localPosition;
                    if (wasShown && step.magnitude < Sudden)
                    {
                        body.localPosition = Vector3.MoveTowards(body.localPosition, place, 2.5f * Time.deltaTime);
                        if (step.magnitude > 0.4f)
                        {
                            way = step;
                            isWalking = true;
                        }
                    }
                    else body.localPosition = place;
                }
                if (way.sqrMagnitude > 0.001f)
                {
                    Quaternion facing = Quaternion.LookRotation(way);
                    body.localRotation = wasShown ? Quaternion.Slerp(body.localRotation, facing, 1f - Mathf.Exp(-6f * Time.deltaTime)) : facing;
                }
                bool walks = isWalking && !isStill;
                if (isStill) Chat.Tick(figure.Player, figure.Look, Chat.IsMyTurn(client.Now, false), 0.9f);
                else
                {
                    figure.Player.Do(Habit.None);
                    figure.Player.Play(walks ? "Walk" : "Idle", walks ? ModelSpeed : 1f);
                }
                figure.Player.Tick(Time.deltaTime);
            }
            isFirst = false;
        }

        /// <summary>Le voisin visible le plus proche de ce point, ou null.</summary>
        public Neighbour Nearest(MapPoint point, float reach, out Vector3 place)
        {
            Neighbour nearest = null;
            place = default;
            foreach (KeyValuePair<Neighbour, Figure> each in figures)
            {
                if (!each.Value.Body.activeSelf) continue;
                Vector3 there = each.Value.Body.transform.localPosition;
                float distance = StreetMap.Distance(point, new MapPoint(there.x, there.z));
                if (distance >= reach) continue;
                reach = distance;
                nearest = each.Key;
                place = there;
            }
            return nearest;
        }

        /// <summary>Où se trouve cette personne, si elle est à l'écran.</summary>
        public bool TryFind(Neighbour person, out Vector3 place)
        {
            bool isShown = figures.TryGetValue(person, out Figure figure) && figure.Body.activeSelf;
            place = isShown ? figure.Body.transform.localPosition : default;
            return isShown;
        }

        /// <summary>Le voisin touché du doigt, ou null.</summary>
        public Neighbour Hit(Ray ray, ref float nearest)
        {
            Neighbour touched = null;
            foreach (KeyValuePair<Neighbour, Figure> each in figures)
            {
                if (!each.Value.Body.activeSelf || !StreetCrowd.IsHit(each.Value.Body.transform, ray, out float distance) || distance >= nearest) continue;
                nearest = distance;
                touched = each.Key;
            }
            return touched;
        }

        Figure Create(Neighbour neighbour)
        {
            var body = new GameObject(neighbour.Name);
            body.transform.SetParent(transform, false);
            PlayerLook look = Look.ForNeighbour(neighbour);
            return new Figure { Body = body, Look = look, Player = Look.Create(look, body.transform, shapes, false, Reach) };
        }

        void OnDestroy()
        {
            foreach (Figure figure in figures.Values) figure.Player.Dispose();
        }
    }
}
