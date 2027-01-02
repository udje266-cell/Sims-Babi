using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les habitants gérés par le jeu qui marchent dans la rue, plus ou moins nombreux selon la commune et l'heure.</summary>
    public sealed class StreetCrowd : MonoBehaviour
    {
        /// <summary>Au-delà, le personnage n'est plus dessiné : inutile de l'animer.</summary>
        const float Reach = 45f;
        const float CatchUp = 0.4f, Sudden = 25f, HurrySpeed = 2.5f;
        const float ModelSpeed = 1.25f / Walk.MetersPerSecond;

        sealed class Citizen
        {
            public Passer Passer;
            public ClipPlayer Player;
            public PlayerLook Look;
            public GameObject Body;
            public bool IsOut;
            public Neighbour Person;
        }

        readonly List<Citizen> citizens = new List<Citizen>();
        Commune commune;
        StreetView street;

        /// <summary>Un passant à la fois : les habiller tous d'un coup figerait l'image.</summary>
        public IEnumerable<object> Steps(string communeId, Shapes shapes, StreetView newStreet)
        {
            street = newStreet;
            commune = Abidjan.City.FindPlace(communeId);
            // La cour de la prison n'est pas une commune.
            if (commune == null) yield break;
            foreach (Passer passer in Passers.Of(commune))
            {
                Neighbour person = Citizens.Of(communeId, passer)?.Person;
                // Chaque passant pèse plusieurs mégaoctets : un petit navigateur garde ceux à qui l'on peut parler, et la moitié des autres.
                if (Desk.IsSpare && person == null && passer.Rank >= 0.5f) continue;
                var body = new GameObject("Passant");
                body.transform.SetParent(transform, false);
                PlayerLook look = Look.ForPasser(passer.Seed, passer.Seed % 2 == 0);
                ClipPlayer player = Look.Create(look, body.transform, shapes, false, Reach);
                body.SetActive(false);
                citizens.Add(new Citizen { Passer = passer, Player = player, Look = look, Body = body, Person = person });
                yield return null;
            }
        }

        /// <param name="center">Ce que regarde la caméra.</param>
        /// <param name="steps">Pour s'écarter de ceux que l'on croise.</param>
        /// <param name="talking">Celui à qui le joueur parle : il s'arrête et se tourne vers lui.</param>
        public void Tick(long now, float hour, Neighbour talking, Vector3 center, SideSteps steps)
        {
            Attend(now, talking, center);
            if (commune == null) return;
            float share = Passers.ShareAt(commune, hour);
            foreach (Citizen citizen in citizens)
            {
                if (talking != null && citizen.Person == talking && citizen.Body.activeSelf)
                {
                    steps.Of(citizen.Body.transform, citizen.Body.transform.localPosition, Vector3.zero, true, Time.deltaTime);
                    Listen(citizen, center, now);
                    continue;
                }
                bool isWalking = citizen.Passer.At(now, out MapPoint position, out MapPoint direction);
                var place = new Vector3(position.X, 0f, position.Y);
                bool isNear = (place - center).magnitude < Reach;
                // On sort ou on rentre au bout du chemin, pas au milieu de la rue sous les yeux du joueur.
                if (!isWalking || !isNear) citizen.IsOut = citizen.Passer.Rank < share;
                bool isShown = citizen.IsOut && isNear, wasShown = citizen.Body.activeSelf;
                if (wasShown != isShown) citizen.Body.SetActive(isShown);
                if (!isShown) continue;
                var way = new Vector3(direction.X, 0f, direction.Y);
                place += steps.Of(citizen.Body.transform, place, isWalking ? way : Vector3.zero, false, Time.deltaTime);
                // Après une discussion, il rattrape sa promenade au lieu de sauter.
                Vector3 late = place - citizen.Body.transform.localPosition;
                if (wasShown && late.magnitude > CatchUp && late.magnitude < Sudden)
                {
                    place = Vector3.MoveTowards(citizen.Body.transform.localPosition, place, HurrySpeed * Time.deltaTime);
                    way = late;
                    way.y = 0f;
                    isWalking = true;
                }
                place.y = wasShown ? Footing.Step(citizen.Body.transform.localPosition.y, place.x, place.z) : Footing.At(place.x, place.z);
                citizen.Body.transform.localPosition = place;
                Quaternion facing = Quaternion.LookRotation(way);
                citizen.Body.transform.localRotation = wasShown ? Quaternion.Slerp(citizen.Body.transform.localRotation, facing, 1f - Mathf.Exp(-6f * Time.deltaTime)) : facing;
                citizen.Player.Do(Habit.None);
                citizen.Player.Play(isWalking ? "Walk" : "Idle", isWalking ? ModelSpeed : 1f);
                citizen.Player.Tick(Time.deltaTime);
            }
        }

        /// <summary>Celui du décor à qui l'on parle se tourne vers nous ; ensuite, il reprend sa pose.</summary>
        void Attend(long now, Neighbour talking, Vector3 center)
        {
            if (street == null) return;
            StreetView.Stander busy = talking == null ? null : street.Standers.Find(each => each.Person == talking && each.Body.activeInHierarchy);
            StreetView.Stander before = street.Busy;
            if (before != null && before != busy)
            {
                before.Player.Do(Habit.None);
                before.Player.Play(before.Pose);
                before.Body.transform.localRotation = before.Facing;
            }
            street.Busy = busy;
            if (busy == null) return;
            Vector3 way = center - busy.Body.transform.localPosition;
            way.y = 0f;
            // Assis, il tourne seulement la tête : le banc ne tourne pas avec lui.
            if (!busy.IsSeated && way.sqrMagnitude > 0.001f) busy.Body.transform.localRotation = Quaternion.Slerp(busy.Body.transform.localRotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-6f * Time.deltaTime));
            Chat.Tick(busy.Player, busy.Look, Chat.IsMyTurn(now, false), 0.9f, busy.IsSeated);
            busy.Player.Tick(Time.deltaTime);
        }

        static void Listen(Citizen citizen, Vector3 center, long now)
        {
            Vector3 way = center - citizen.Body.transform.localPosition;
            way.y = 0f;
            if (way.sqrMagnitude > 0.001f) citizen.Body.transform.localRotation = Quaternion.Slerp(citizen.Body.transform.localRotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-6f * Time.deltaTime));
            Chat.Tick(citizen.Player, citizen.Look, Chat.IsMyTurn(now, false), 0.9f);
            citizen.Player.Tick(Time.deltaTime);
        }

        /// <summary>Le corps du passant visible le plus proche, à cette distance au plus, ou null.</summary>
        public Transform NearestBody(MapPoint point, float reach)
        {
            Transform nearest = null;
            foreach (Citizen citizen in citizens)
            {
                if (!citizen.Body.activeSelf) continue;
                Vector3 there = citizen.Body.transform.localPosition;
                float distance = StreetMap.Distance(point, new MapPoint(there.x, there.z));
                if (distance >= reach) continue;
                reach = distance;
                nearest = citizen.Body.transform;
            }
            return nearest;
        }

        /// <summary>Le passant visible le plus proche de ce point, ou null.</summary>
        public Neighbour Nearest(MapPoint point, ref float reach, ref Vector3 place)
        {
            Neighbour nearest = null;
            foreach (Citizen citizen in citizens)
            {
                if (citizen.Person == null || !citizen.Body.activeSelf) continue;
                Vector3 there = citizen.Body.transform.localPosition;
                float distance = StreetMap.Distance(point, new MapPoint(there.x, there.z));
                if (distance >= reach) continue;
                reach = distance;
                nearest = citizen.Person;
                place = there;
            }
            if (street == null) return nearest;
            foreach (StreetView.Stander stander in street.Standers)
            {
                if (!stander.Body.activeInHierarchy) continue;
                Vector3 there = stander.Body.transform.localPosition;
                float distance = StreetMap.Distance(point, new MapPoint(there.x, there.z));
                if (distance >= reach) continue;
                reach = distance;
                nearest = stander.Person;
                place = there;
            }
            return nearest;
        }

        /// <summary>Où se trouve cette personne, si elle est à l'écran.</summary>
        public bool TryFind(Neighbour person, out Vector3 place)
        {
            place = default;
            foreach (Citizen citizen in citizens)
            {
                if (citizen.Person != person || !citizen.Body.activeSelf) continue;
                place = citizen.Body.transform.localPosition;
                return true;
            }
            StreetView.Stander stander = street == null ? null : street.Standers.Find(each => each.Person == person && each.Body.activeInHierarchy);
            if (stander == null) return false;
            place = stander.Body.transform.localPosition;
            return true;
        }

        /// <summary>Le passant touché du doigt, ou null.</summary>
        public Neighbour Hit(Ray ray, ref float nearest)
        {
            Neighbour touched = null;
            foreach (Citizen citizen in citizens)
            {
                if (citizen.Person == null || !citizen.Body.activeSelf || !IsHit(citizen.Body.transform, ray, out float distance) || distance >= nearest) continue;
                nearest = distance;
                touched = citizen.Person;
            }
            if (street == null) return touched;
            foreach (StreetView.Stander stander in street.Standers)
            {
                if (!stander.Body.activeInHierarchy || !IsHit(stander.Body.transform, ray, out float distance) || distance >= nearest) continue;
                nearest = distance;
                touched = stander.Person;
            }
            return touched;
        }

        /// <summary>Un peu plus large que le corps : un doigt vise mal quelqu'un qui marche.</summary>
        public static bool IsHit(Transform body, Ray ray, out float distance)
        {
            // Loin, il est tout petit à l'écran : la zone grandit avec la distance.
            float width = Mathf.Clamp((body.position - ray.origin).magnitude * 0.08f, 1.1f, 2.4f);
            return new Bounds(body.position + Vector3.up * 0.95f, new Vector3(width, 2.1f, width)).IntersectRay(ray, out distance);
        }

        void OnDestroy()
        {
            foreach (Citizen citizen in citizens) citizen.Player.Dispose();
        }
    }
}
