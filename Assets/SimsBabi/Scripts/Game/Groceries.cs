using System.Collections.Generic;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les sacs de courses au bout des bras. Ils pendent toujours droit, quel que soit le mouvement de la main.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class Groceries : MonoBehaviour
    {
        const string Model = "sac_courses";
        static readonly string[] Hands = { "RightHand", "LeftHand" };
        const float PalmMeters = 0.09f, SwingDegrees = 7f;

        readonly Transform[] hands = new Transform[Hands.Length], bags = new Transform[Hands.Length];
        Transform body;
        Shapes shapes;
        int shown;

        public static Groceries Add(Transform body, Transform owner, Shapes shapes)
        {
            var added = owner.gameObject.AddComponent<Groceries>();
            added.body = body;
            added.shapes = shapes;
            return added;
        }

        /// <param name="count">0 : rien ; 1 : un petit sac ; 2 : un sac dans chaque main.</param>
        public void Show(int count)
        {
            if (count > 0 && bags[0] == null)
            {
                if (!ModelStore.IsReady(Model)) return;
                var bones = new Dictionary<string, Transform>();
                foreach (Transform bone in body.GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
                for (int i = 0; i < Hands.Length; i++)
                {
                    bones.TryGetValue(Hands[i], out hands[i]);
                    bags[i] = shapes.AddModel(transform, Model, Vector3.zero, 0f).transform;
                }
                shown = -1;
            }
            if (count == shown || bags[0] == null) return;
            shown = count;
            for (int i = 0; i < bags.Length; i++) bags[i].gameObject.SetActive(i < count && hands[i] != null);
        }

        void LateUpdate()
        {
            for (int i = 0; i < shown; i++)
            {
                if (hands[i] == null) continue;
                bags[i].position = hands[i].position + Vector3.down * PalmMeters;
                // L'anse suit le bras, avec un léger balancement.
                bags[i].rotation = body.rotation * Quaternion.Euler(SwingDegrees * Mathf.Sin(Time.time * 4.5f + i * 2f) * 0.5f, 90f, 0f);
            }
        }
    }
}
