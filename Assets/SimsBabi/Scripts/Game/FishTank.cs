using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les poissons de l'aquarium : ils vont et viennent, et montent tous à la surface quand on les nourrit.</summary>
    public sealed class FishTank : MonoBehaviour
    {
        const int Count = 6;
        const float HalfWidth = 0.72f, Low = 0.76f, High = 1.12f, Glass = -0.2f, Gather = 1.4f;

        readonly Transform[] fish = new Transform[Count];
        float gather;

        /// <summary>Jusqu'à quand on les nourrit, en secondes de Time.time.</summary>
        float fedUntil;

        public static void Add(GameObject tank, Shapes shapes)
        {
            var added = tank.AddComponent<FishTank>();
            for (int i = 0; i < Count; i++) added.fish[i] = shapes.AddModel(tank.transform, i % 3 == 2 ? "objet_poisson_bleu" : i % 3 == 1 ? "objet_poisson_jaune" : "objet_poisson_orange", Vector3.zero).transform;
        }

        public void Feed() => fedUntil = Time.time + 0.5f;

        void Update()
        {
            gather = Mathf.MoveTowards(gather, Time.time < fedUntil ? 1f : 0f, Time.deltaTime / Gather);
            float pull = Mathf.SmoothStep(0f, 1f, gather);
            for (int i = 0; i < Count; i++)
            {
                float pace = 0.32f + 0.07f * i, at = Time.time * pace + i * 2.1f;
                // Nourris, ils tournent court sous la main ; sinon, toute la largeur du bac.
                float reach = Mathf.Lerp(HalfWidth, 0.2f, pull), x = reach * Mathf.Sin(at) + pull * (i - 2.5f) * 0.05f, way = Mathf.Cos(at);
                float y = Mathf.Lerp(Mathf.Lerp(Low, High - 0.1f, (i + 0.5f) / Count) + 0.03f * Mathf.Sin(at * 2.7f), High - 0.015f * i, pull);
                fish[i].localPosition = new Vector3(x, y, Glass - 0.004f * i);
                // Le demi-tour se fait au bout, en douceur, et la queue bat.
                fish[i].localRotation = Quaternion.Euler(0f, Mathf.LerpAngle(-90f, 90f, Mathf.Clamp01(0.5f + 2.2f * way)) + 9f * Mathf.Sin(Time.time * (7f + i)), 0f);
            }
        }
    }
}
