using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>La poussière rouge derrière les roues, la fumée des pneus et leurs traces : un seul maillage pour toute la rue, donc un seul dessin.</summary>
    public sealed class RoadDust : MonoBehaviour
    {
        /// <summary>Gardés ici : refaits à chaque image, ils feraient travailler le ramasse-miettes.</summary>
        static readonly int[] Corners = { 0, 1, 2, 0, 2, 3 };
        static readonly float[] Middle = { 0f }, Sides = { -1f, 1f };

        const int MaxPuffs = 72, MaxMarks = 90;
        const float PuffSeconds = 1.1f, MarkSeconds = 14f, MarkWidth = 0.17f, MarkHeight = 0.035f, MarkStep = 0.45f, PuffEvery = 0.055f;
        static readonly Color Laterite = new Color(0.66f, 0.36f, 0.22f, 0.34f), Sand = new Color(0.8f, 0.7f, 0.52f, 0.3f), Smoke = new Color(0.82f, 0.82f, 0.84f, 0.26f), Rubber = new Color(0.03f, 0.03f, 0.035f, 0.5f);

        struct Puff
        {
            public Vector3 Place, Drift;
            public Color Color;
            public float Born, Size;
        }

        struct Mark
        {
            public Vector3 From, To, Side;
            public float Born;
        }

        readonly Puff[] puffs = new Puff[MaxPuffs];
        readonly Mark[] marks = new Mark[MaxMarks];
        readonly Dictionary<CarView, Vector3> ends = new Dictionary<CarView, Vector3>();
        readonly Dictionary<CarView, float> nextPuff = new Dictionary<CarView, float>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector2> corners = new List<Vector2>(), sizes = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        int puff, mark;
        Mesh mesh;
        MeshRenderer view;

        void Awake()
        {
            Clean();
            mesh = new Mesh { name = "Poussière" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = gameObject.AddComponent<MeshRenderer>();
            view.sharedMaterial = Resources.Load<Material>("Materiaux/Poussiere");
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows = false;
        }

        void OnDestroy() => Destroy(mesh);

        /// <summary>On change de rue : rien ne reste de l'ancienne.</summary>
        public void Clean()
        {
            ends.Clear();
            nextPuff.Clear();
            for (int i = 0; i < MaxPuffs; i++) puffs[i].Born = float.NegativeInfinity;
            for (int i = 0; i < MaxMarks; i++) marks[i].Born = float.NegativeInfinity;
        }

        /// <param name="load">Ce que l'on demande aux pneus : ils glissent à partir de 1.</param>
        public void Follow(CarView car, Ground under, float load)
        {
            CarState state = car.State;
            float speed = Mathf.Abs(state.Speed);
            bool isSlipping = load > 1.05f && (under == Ground.Tarmac || under == Ground.Paving), isDusty = (under == Ground.Laterite || under == Ground.Sand) && speed > 2f;
            Vector3 back = car.transform.TransformPoint(0f, 0f, -car.Car.Model.HalfLength * 0.6f), side = car.transform.right * car.Car.Model.HalfWidth * 0.82f;
            if (!isSlipping) ends.Remove(car);
            else if (!ends.TryGetValue(car, out Vector3 last)) ends[car] = back;
            else if ((back - last).sqrMagnitude > MarkStep * MarkStep)
            {
                foreach (float way in car.Car.Model.IsMoto ? Middle : Sides)
                {
                    marks[mark] = new Mark { From = last + side * way, To = back + side * way, Side = car.transform.right * MarkWidth / 2f, Born = Time.time };
                    mark = (mark + 1) % MaxMarks;
                }
                ends[car] = back;
            }
            if (!isSlipping && !isDusty || nextPuff.TryGetValue(car, out float next) && Time.time < next) return;
            nextPuff[car] = Time.time + PuffEvery;
            float one = Random.value < 0.5f ? -1f : 1f;
            Color color = isDusty ? under == Ground.Sand ? Sand : Laterite : Smoke;
            color.a *= isDusty ? Mathf.Clamp01(speed / 6f) : Mathf.Clamp01((load - 1f) * 2f);
            puffs[puff] = new Puff
            {
                Place = back + side * one + Vector3.up * 0.18f, Drift = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.35f, 0.8f), Random.Range(-0.4f, 0.4f)),
                Color = color, Born = Time.time, Size = Random.Range(0.22f, 0.38f)
            };
            puff = (puff + 1) % MaxPuffs;
        }

        void LateUpdate()
        {
            points.Clear();
            colors.Clear();
            corners.Clear();
            sizes.Clear();
            triangles.Clear();
            foreach (Mark one in marks)
            {
                float age = Time.time - one.Born;
                if (age > MarkSeconds) continue;
                Color color = Rubber;
                color.a *= 1f - age / MarkSeconds;
                Vector3 up = Vector3.up * MarkHeight;
                Quad(one.From - one.Side + up, one.From + one.Side + up, one.To + one.Side + up, one.To - one.Side + up, color, 0f);
            }
            foreach (Puff one in puffs)
            {
                float part = (Time.time - one.Born) / PuffSeconds;
                if (part > 1f) continue;
                Color color = one.Color;
                color.a *= (1f - part) * Mathf.Min(1f, part * 8f);
                Vector3 place = one.Place + one.Drift * (part * PuffSeconds);
                Quad(place, place, place, place, color, one.Size * (1f + 2.6f * part));
            }
            view.enabled = points.Count > 0;
            mesh.Clear();
            if (points.Count == 0) return;
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, sizes);
            mesh.SetTriangles(triangles, 0);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float size)
        {
            int first = points.Count;
            points.Add(a);
            points.Add(b);
            points.Add(c);
            points.Add(d);
            corners.Add(new Vector2(-1f, -1f));
            corners.Add(new Vector2(1f, -1f));
            corners.Add(new Vector2(1f, 1f));
            corners.Add(new Vector2(-1f, 1f));
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                sizes.Add(new Vector2(size, 0f));
            }
            foreach (int corner in Corners) triangles.Add(first + corner);
        }
    }
}
