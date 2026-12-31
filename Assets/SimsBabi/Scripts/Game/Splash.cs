using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Un corps entre dans l'eau : des gouttes qui sautent et retombent, et un rond d'écume qui s'élargit. S'efface tout seul.</summary>
    public sealed class Splash : MonoBehaviour
    {
        const float Seconds = 1.1f, Gravity = 7.5f;
        static readonly Color Foam = new Color(0.93f, 0.98f, 1f);

        Transform[] drops;
        Vector3[] speeds;
        Transform ring;
        float age, force;

        /// <param name="newForce">1 pour un plongeon, moins pour quelqu'un qui se glisse dans l'eau.</param>
        public static void Add(Transform parent, Vector3 place, Shapes shapes, float newForce)
        {
            var splash = new GameObject("Éclaboussure").AddComponent<Splash>();
            splash.transform.SetParent(parent, false);
            splash.transform.localPosition = place;
            splash.force = newForce;
            splash.Build(shapes);
        }

        void Build(Shapes shapes)
        {
            int count = Mathf.RoundToInt(Mathf.Lerp(10f, 34f, force));
            drops = new Transform[count];
            speeds = new Vector3[count];
            Material foam = shapes.GetMaterial(Foam);
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.4f, far = Random.Range(0.4f, 1.5f) * force;
                speeds[i] = new Vector3(Mathf.Cos(angle) * far, Random.Range(1.6f, 3.6f) * Mathf.Sqrt(force), Mathf.Sin(angle) * far);
                var builder = new MeshBuilder();
                float size = Random.Range(0.02f, 0.05f);
                builder.Box(foam, Vector3.zero, new Vector3(size, size * 1.4f, size));
                var drop = new GameObject("Goutte").transform;
                drop.SetParent(transform, false);
                builder.Build(drop);
                drops[i] = drop;
            }
            ring = new GameObject("Écume").transform;
            ring.SetParent(transform, false);
            var circle = new MeshBuilder();
            const int sides = 26;
            for (int i = 0; i < sides; i++)
            {
                // Un rond d'écume n'est jamais complet.
                if (i % 7 == 3 || i % 11 == 5) continue;
                float inner = 0.93f + 0.03f * (i % 3);
                Vector3 On(int side, float radius) => new Vector3(Mathf.Sin(side * 2f * Mathf.PI / sides), 0f, Mathf.Cos(side * 2f * Mathf.PI / sides)) * radius;
                circle.Face(foam, On(i, inner), On(i, 1f), On(i + 1, 1f), On(i + 1, inner), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            }
            circle.Build(ring);
            ring.localScale = Vector3.zero;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Seconds)
            {
                Destroy(gameObject);
                return;
            }
            for (int i = 0; i < drops.Length; i++)
            {
                Vector3 place = speeds[i] * age + Vector3.down * (0.5f * Gravity * age * age);
                bool isUp = place.y > -0.02f;
                if (drops[i].gameObject.activeSelf != isUp) drops[i].gameObject.SetActive(isUp);
                drops[i].localPosition = place;
            }
            // Le rond s'amincit en s'éloignant, puis passe sous la surface.
            float share = age / Seconds, wide = Mathf.Lerp(0.15f, 0.95f, 1f - (1f - share) * (1f - share)) * Mathf.Lerp(0.3f, 1f, force);
            ring.localScale = new Vector3(wide, 1f, wide);
            ring.localPosition = Vector3.up * Mathf.Lerp(0.025f, -0.02f, share);
        }

        void OnDestroy()
        {
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true)) Destroy(filter.sharedMesh);
        }
    }
}
