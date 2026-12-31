using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Deux personnes qui se croisent s'écartent d'un pas au lieu de se traverser. C'est un écart d'affichage :
    /// leur vraie place, celle du serveur, ne change pas.
    /// </summary>
    public sealed class SideSteps
    {
        /// <summary>Deux carrures, et la distance où l'on commence à s'écarter.</summary>
        const float Personal = 0.95f, Ahead = 2.1f, Quickness = 5f;
        const int Arriving = 4;

        sealed class Body
        {
            public Vector3 Place, Way, Shift;
            public bool IsFixed;
            public int Frame, Rank, Age;
        }

        readonly Dictionary<Transform, Body> bodies = new Dictionary<Transform, Body>();
        /// <summary>Les habitants immobiles du décor.</summary>
        readonly List<Body> still = new List<Body>();
        readonly List<Transform> gone = new List<Transform>();
        StreetMap map;
        int count;

        public void Initialize(StreetMap street)
        {
            map = street;
            bodies.Clear();
            still.Clear();
            foreach (StreetProp prop in street?.Props ?? new StreetProp[0])
                if (StreetModels.IsPerson(prop.Model)) still.Add(new Body { Place = new Vector3(prop.X, 0f, prop.Y), IsFixed = true });
        }

        /// <summary>Oublie ceux qui ne sont plus dans la rue. Une fois par image, avant les autres appels.</summary>
        public void Clean()
        {
            gone.Clear();
            foreach (KeyValuePair<Transform, Body> each in bodies)
                if (each.Key == null || Time.frameCount - each.Value.Frame > 2) gone.Add(each.Key);
            foreach (Transform key in gone) bodies.Remove(key);
        }

        /// <param name="who">Le personnage, qui sert de clé.</param>
        /// <param name="place">Sa vraie place.</param>
        /// <param name="way">Le sens de sa marche.</param>
        /// <param name="isFixed">Il ne s'écarte pas : le joueur lui-même, ou quelqu'un d'assis ou de couché. Les autres le contournent.</param>
        /// <param name="seconds">Le temps passé depuis la dernière image.</param>
        /// <returns>De combien le décaler à l'écran.</returns>
        public Vector3 Of(Transform who, Vector3 place, Vector3 way, bool isFixed, float seconds)
        {
            if (!bodies.TryGetValue(who, out Body me)) bodies.Add(who, me = new Body { Rank = ++count });
            me.Place = place;
            me.Way = way;
            me.IsFixed = isFixed;
            me.Frame = Time.frameCount;
            Vector3 goal = Vector3.zero;
            // Vrai si l'autre s'écarte aussi : changer de côté mènerait au même endroit que lui.
            bool isShared = false;
            if (!isFixed)
            {
                foreach (Body other in still)
                    if (Mathf.Abs(other.Place.x - place.x) < Ahead) goal += Push(me, other);
                foreach (Body other in bodies.Values)
                {
                    if (other == me) continue;
                    Vector3 push = Push(me, other);
                    if (push == Vector3.zero) continue;
                    goal += push;
                    if (!other.IsFixed && other.Way != Vector3.zero) isShared = true;
                }
            }
            goal = Vector3.ClampMagnitude(goal, Personal);
            // Déjà écarté d'un côté, on y reste : en changer ferait traverser l'autre.
            if (!isShared && Vector3.Dot(goal, me.Shift) < 0f && IsOpen(place - goal)) goal = -goal;
            // Jamais dans un mur pour éviter quelqu'un : on passe de l'autre côté, sinon on reste sur son chemin.
            if (goal != Vector3.zero && !IsOpen(place + goal)) goal = !isShared && IsOpen(place - goal) ? -goal : Vector3.zero;
            // En apparaissant, il est tout de suite à côté des autres : ceux d'une même maison partent de la même porte.
            me.Shift = me.Age++ < Arriving ? goal : Vector3.Lerp(me.Shift, goal, 1f - Mathf.Exp(-Quickness * seconds));
            return me.Shift;
        }

        static Vector3 Push(Body me, Body other)
        {
            Vector3 gap = me.Place - other.Place;
            gap.y = 0f;
            float distance = gap.magnitude;
            if (distance >= Ahead) return Vector3.zero;
            // Celui qui marche s'écarte de côté ; celui qui attend se pousse un peu.
            Vector3 way = me.Way != Vector3.zero ? me.Way : other.Way;
            Vector3 side;
            float aside;
            if (way == Vector3.zero)
            {
                // Deux personnes arrêtées au même endroit.
                aside = distance;
                side = distance > 0.01f ? gap / distance : (me.Rank < other.Rank ? Vector3.right : Vector3.left);
            }
            else
            {
                Vector3 right = Vector3.Cross(Vector3.up, way);
                aside = Vector3.Dot(gap, right);
                // Face à face, chacun prend sa droite. Dans le même sens, l'un prend la droite et l'autre la gauche, toujours les mêmes : sinon on changerait de côté en doublant.
                bool isLevel = Mathf.Abs(aside) < 0.05f, isSameWay = Vector3.Dot(me.Way, other.Way) > 0f;
                float sign = !isLevel ? Mathf.Sign(aside) : isSameWay && me.Rank > other.Rank ? -1f : 1f;
                side = right * sign;
                aside = Mathf.Abs(aside);
            }
            float room = Personal - aside;
            if (room <= 0f) return Vector3.zero;
            // Le voisin qui s'écarte aussi fait la moitié du chemin.
            float share = other.IsFixed || other.Way == Vector3.zero && me.Way != Vector3.zero ? 1f : me.Way == Vector3.zero && other.Way != Vector3.zero ? 0f : 0.5f;
            float near = Mathf.Clamp01((Ahead - distance) / (Ahead - Personal));
            return side * (room * share * near);
        }

        bool IsOpen(Vector3 place) => map == null || map.IsFree(new MapPoint(place.x, place.z));
    }
}
