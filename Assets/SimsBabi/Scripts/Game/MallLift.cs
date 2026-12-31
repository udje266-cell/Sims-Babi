using System.Collections.Generic;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les portes de l'ascenseur d'un centre commercial : fermées, elles s'ouvrent pour celui qui le prend.</summary>
    public sealed class MallLift : MonoBehaviour
    {
        const string Door = "ascenseur_porte";
        const float HalfWidth = 0.98f, DoorDepth = -1.44f, Speed = 1.8f, Hold = 0.25f, Reach = 4f, Parked = 0.36f;

        static readonly List<MallLift> all = new List<MallLift>();

        readonly Transform[] doors = new Transform[2];
        float open, openUntil;

        /// <param name="position">Le pied de l'ascenseur, sa façade vers -Z.</param>
        public static void Add(Transform parent, Shapes shapes, Vector3 position)
        {
            var root = new GameObject("Portes d'ascenseur");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            var lift = root.AddComponent<MallLift>();
            for (int i = 0; i < 2; i++)
            {
                Transform door = lift.doors[i] = new GameObject("Battant").transform;
                door.SetParent(root.transform, false);
                door.localPosition = new Vector3(i == 0 ? -HalfWidth : HalfWidth, 0f, DoorDepth);
                // L'autre battant est le même, retourné comme dans un miroir.
                door.localScale = new Vector3(i == 0 ? 1f : -1f, 1f, 1f);
                shapes.AddModel(door, Door, Vector3.zero);
            }
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Ouvre l'ascenseur le plus proche, tant qu'on le demande.</summary>
        /// <param name="place">Devant la porte, dans la rue.</param>
        public static void Open(Transform street, Vector3 place)
        {
            Vector3 there = street != null ? street.TransformPoint(place) : place;
            foreach (MallLift lift in all)
                if ((lift.transform.position - there).sqrMagnitude < Reach * Reach) lift.openUntil = Time.time + Hold;
        }

        void Update()
        {
            float wanted = Time.time < openUntil ? 1f : 0f;
            if (open == wanted) return;
            open = Mathf.MoveTowards(open, wanted, Speed * Time.deltaTime);
            // Derrière le montant, le battant n'a pas toute la place : il se resserre en coulissant.
            float width = Mathf.Lerp(1f, Parked, Mathf.SmoothStep(0f, 1f, open));
            doors[0].localScale = new Vector3(width, 1f, 1f);
            doors[1].localScale = new Vector3(-width, 1f, 1f);
            float slide = Mathf.SmoothStep(0f, 1f, open) * 0.3f;
            doors[0].localPosition = new Vector3(-HalfWidth - slide, 0f, DoorDepth);
            doors[1].localPosition = new Vector3(HalfWidth + slide, 0f, DoorDepth);
        }
    }
}
