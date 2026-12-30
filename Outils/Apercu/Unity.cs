// Imitation minimale de l'API Unity : juste assez pour exécuter le code du jeu hors de l'éditeur et en exporter l'image.
// Ce n'est pas Unity : ombres, police et animations peuvent différer légèrement du vrai rendu.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace UnityEngine
{
    public static class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180f;
        public static float Abs(float v) => MathF.Abs(v);
        public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float DeltaAngle(float a, float b) => ((b - a + 180f) % 360f + 360f) % 360f - 180f;
        public static float InverseLerp(float a, float b, float v) => Clamp01((v - a) / (b - a));
        public static float Exp(float v) => MathF.Exp(v);
        public static float Ceil(float v) => MathF.Ceiling(v);
        public static float Floor(float v) => MathF.Floor(v);
        public static float Round(float v) => MathF.Round(v);
        public static float Tan(float v) => MathF.Tan(v);
        public static float Sin(float v) => MathF.Sin(v);
        public static float Sqrt(float v) => MathF.Sqrt(v);
        public static float LerpAngle(float a, float b, float t) => a + (((b - a) % 360f + 540f) % 360f - 180f) * Clamp01(t);
        public const float PI = MathF.PI;
        public const float Rad2Deg = 180f / MathF.PI;
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Cos(float v) => MathF.Cos(v);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default;
        public static Vector2 one => new(1, 1);
        public Vector2 normalized => magnitude > 1e-6f ? this / magnitude : zero;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Min(Vector2 a, Vector2 b) => new(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y));
        public static Vector2 Max(Vector2 a, Vector2 b) => new(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y));
        public static Vector2 operator -(Vector2 a) => new(-a.x, -a.y);
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float s) => new(a.x * s, a.y * s);
        public static Vector2 operator *(float s, Vector2 a) => a * s;
        public static Vector2 operator /(Vector2 a, float s) => new(a.x / s, a.y / s);
        public static float SignedAngle(Vector2 a, Vector2 b) => (MathF.Atan2(b.y, b.x) - MathF.Atan2(a.y, a.x)) / Mathf.Deg2Rad;
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public static Vector4 zero => default;
        public static Vector4 one => new() { x = 1, y = 1, z = 1, w = 1 };
        public static Vector4 operator *(Vector4 a, float s) => new() { x = a.x * s, y = a.y * s, z = a.z * s, w = a.w * s };
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => new(1, 1, 1);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 down => new(0, -1, 0);
        public static Vector3 right => new(1, 0, 0);
        public static Vector3 forward => new(0, 0, 1);
        public float magnitude => MathF.Sqrt(Dot(this, this));
        public Vector3 normalized => magnitude > 1e-6f ? this / magnitude : zero;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float s) => new(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => a * s;
        public static Vector3 operator /(Vector3 a, float s) => new(a.x / s, a.y / s, a.z / s);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new() { w = 1 };
        public static Quaternion AngleAxis(float degrees, Vector3 axis) => Axis(axis, degrees);
        public static Quaternion LerpUnclamped(Quaternion a, Quaternion b, float t) => Slerp(a, b, t);
        static Quaternion Axis(Vector3 a, float degrees)
        {
            float h = degrees * Mathf.Deg2Rad / 2f, s = MathF.Sin(h);
            return new Quaternion { x = a.x * s, y = a.y * s, z = a.z * s, w = MathF.Cos(h) };
        }
        public static Quaternion Euler(float x, float y, float z) => Axis(Vector3.up, y) * Axis(Vector3.right, x) * Axis(Vector3.forward, z);
        public static Quaternion LookRotation(Vector3 f)
        {
            f = f.normalized;
            return Euler(-MathF.Asin(f.y) / Mathf.Deg2Rad, MathF.Atan2(f.x, f.z) / Mathf.Deg2Rad, 0);
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, s = dot < 0 ? -1 : 1;
            var q = new Quaternion { x = a.x + (b.x * s - a.x) * t, y = a.y + (b.y * s - a.y) * t, z = a.z + (b.z * s - a.z) * t, w = a.w + (b.w * s - a.w) * t };
            float n = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion { x = q.x / n, y = q.y / n, z = q.z / n, w = q.w / n };
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new()
        {
            x = a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, y = a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            z = a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, w = a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z
        };
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            Vector3 t = 2f * Vector3.Cross(u, v);
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public Quaternion Inverse => new() { x = -x, y = -y, z = -z, w = w };
    }

    /// <summary>Matrice de transformation : trois axes et une origine.</summary>
    public struct Matrix4x4
    {
        Vector3 x, y, z, origin;
        public static Matrix4x4 TRS(Vector3 position, Quaternion rotation, Vector3 scale) => new()
        {
            x = rotation * new Vector3(scale.x, 0, 0), y = rotation * new Vector3(0, scale.y, 0), z = rotation * new Vector3(0, 0, scale.z), origin = position
        };
        public static Matrix4x4 identity => TRS(Vector3.zero, Quaternion.identity, Vector3.one);
        public Vector3 MultiplyVector(Vector3 v) => x * v.x + y * v.y + z * v.z;
        public Vector3 MultiplyPoint3x4(Vector3 p) => MultiplyVector(p) + origin;
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new()
        {
            x = a.MultiplyVector(b.x), y = a.MultiplyVector(b.y), z = a.MultiplyVector(b.z), origin = a.MultiplyPoint3x4(b.origin)
        };
        public Matrix4x4 inverse
        {
            get
            {
                Vector3 a = Vector3.Cross(y, z), b = Vector3.Cross(z, x), c = Vector3.Cross(x, y);
                float d = Vector3.Dot(x, a);
                a /= d; b /= d; c /= d;
                return new Matrix4x4
                {
                    x = new Vector3(a.x, b.x, c.x), y = new Vector3(a.y, b.y, c.y), z = new Vector3(a.z, b.z, c.z),
                    origin = new Vector3(-Vector3.Dot(a, origin), -Vector3.Dot(b, origin), -Vector3.Dot(c, origin))
                };
            }
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new(1, 1, 1);
        public static Color gray => new(.5f, .5f, .5f);
        public static Color clear => new(0, 0, 0, 0);
        public static Color Lerp(Color x, Color y, float t) => new(Mathf.Lerp(x.r, y.r, t), Mathf.Lerp(x.g, y.g, t), Mathf.Lerp(x.b, y.b, t), Mathf.Lerp(x.a, y.a, t));
        public override string ToString() => $"{r} {g} {b} {a}";
        public float[] Array => new[] { r, g, b, a };
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public Rect(Vector2 position, Vector2 size) : this(position.x, position.y, size.x, size.y) { }
        public Vector2 size => new(width, height);
        public Vector2 min => new(x, y);
        public Vector2 center => new(x + width / 2f, y + height / 2f);
        public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height;
        public bool Contains(Vector2 p) => p.x >= x && p.x <= xMax && p.y >= y && p.y <= yMax;
    }

    public struct Ray
    {
        public Vector3 origin, direction;
        public Vector3 GetPoint(float d) => origin + direction * d;
    }

    public struct Plane
    {
        readonly Vector3 normal, point;
        public Plane(Vector3 normal, Vector3 point) { this.normal = normal; this.point = point; }
        public bool Raycast(Ray ray, out float d)
        {
            float along = Vector3.Dot(ray.direction, normal);
            d = MathF.Abs(along) < 1e-6f ? 0 : Vector3.Dot(point - ray.origin, normal) / along;
            return d > 0;
        }
    }

    public struct Bounds
    {
        Vector3 min, max;
        public Bounds(Vector3 center, Vector3 size) { min = center - size / 2f; max = center + size / 2f; }
        public bool IntersectRay(Ray r, out float d)
        {
            float near = float.MinValue, far = float.MaxValue;
            void Slab(float o, float v, float a, float b)
            {
                float t1 = (a - o) / v, t2 = (b - o) / v;
                near = MathF.Max(near, MathF.Min(t1, t2));
                far = MathF.Min(far, MathF.Max(t1, t2));
            }
            Slab(r.origin.x, r.direction.x, min.x, max.x);
            Slab(r.origin.y, r.direction.y, min.y, max.y);
            Slab(r.origin.z, r.direction.z, min.z, max.z);
            d = near;
            return near <= far && far > 0;
        }
    }

    public class Object
    {
        string ownName = "";
        /// <summary>Comme dans Unity, un composant porte le nom de son objet.</summary>
        public string name { get => this is Component { gameObject: not null } c ? c.gameObject.name : ownName; set => ownName = value; }
        public bool Destroyed;
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b) || (IsNull(a) && IsNull(b));
        public static bool operator !=(Object a, Object b) => !(a == b);
        static bool IsNull(Object o) => o is null || o.Destroyed;
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

        public static void Destroy(Object o)
        {
            if (o is GameObject go) go.Remove();
            else if (o is not null) o.Destroyed = true;
        }

        public static GameObject Instantiate(GameObject source, Transform parent, bool worldPositionStays)
        {
            var copy = new GameObject(source.name) { Model = source.Model, Size = source.Size };
            copy.transform.SetParent(parent, false);
            copy.transform.localPosition = source.transform.localPosition;
            copy.transform.localRotation = source.transform.localRotation;
            copy.transform.localScale = source.transform.localScale;
            if (source.GetComponent<MeshRenderer>() is { } renderer) copy.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
            foreach (Transform child in source.transform.Children) Instantiate(child.gameObject, copy.transform, false);
            return copy;
        }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool includeInactive) => gameObject.GetComponentsInChildren<T>();
        public T GetComponentInChildren<T>() => gameObject.GetComponentsInChildren<T>().FirstOrDefault();
        public string tag;
    }

    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public class GameObject : Object
    {
        public static readonly List<GameObject> All = new();
        public readonly List<Component> Components = new();
        public Transform transform;
        public string Model;
        public float Size;
        public bool activeSelf = true;
        public GameObject(string name, params Type[] types)
        {
            this.name = name;
            All.Add(this);
            transform = types.Contains(typeof(RectTransform)) ? new RectTransform() : new Transform();
            transform.gameObject = this;
            foreach (Type type in types)
                if (type != typeof(RectTransform)) Add((Component)Activator.CreateInstance(type));
        }
        public bool activeInHierarchy => activeSelf && (transform.parent is null || transform.parent.gameObject.activeInHierarchy);
        public void SetActive(bool value) => activeSelf = value;
        Component Add(Component c)
        {
            c.gameObject = this;
            Components.Add(c);
            if (c is Canvas && transform is not RectTransform)
            {
                Transform old = transform;
                transform = new RectTransform { gameObject = this, parent = old.parent };
                if (old.parent is not null) old.parent.Children[old.parent.Children.IndexOf(old)] = transform;
            }
            c.GetType().GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(c, null);
            return c;
        }
        public T AddComponent<T>() where T : Component => (T)Add(Activator.CreateInstance<T>());
        public T GetComponent<T>() => typeof(T) == typeof(RectTransform) ? (T)(object)transform : Components.OfType<T>().FirstOrDefault();
        IEnumerable<T> Own<T>() => transform is T own ? Components.OfType<T>().Prepend(own) : Components.OfType<T>();
        public T[] GetComponentsInChildren<T>() => Own<T>().Concat(transform.Children.SelectMany(c => c.gameObject.GetComponentsInChildren<T>())).ToArray();
        public static GameObject CreatePrimitive(PrimitiveType type) => throw new NotSupportedException("Modèle manquant");
        public T[] GetComponentsInChildren<T>(bool includeInactive) => GetComponentsInChildren<T>();
        public void Remove()
        {
            foreach (Transform child in transform.Children.ToArray()) child.gameObject.Remove();
            Destroyed = true;
            foreach (Component c in Components)
            {
                c.Destroyed = true;
                c.GetType().GetMethod("OnDestroy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(c, null);
            }
            transform.parent?.Children.Remove(transform);
            All.Remove(this);
        }
    }

    public class Transform : Component
    {
        public readonly List<Transform> Children = new();
        public Transform parent;
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;
        public Matrix4x4 localToWorldMatrix
        {
            get
            {
                Matrix4x4 own = Matrix4x4.TRS(localPosition, localRotation, localScale);
                return parent is null ? own : parent.localToWorldMatrix * own;
            }
        }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public Vector3 InverseTransformPoint(Vector3 world) => worldToLocalMatrix.MultiplyPoint3x4(world);
        public void LookAt(Vector3 target) => rotation = Quaternion.LookRotation(target - position);
        public int childCount => Children.Count;
        public Transform GetChild(int i) => Children[i];
        public void SetParent(Transform newParent, bool stays)
        {
            parent?.Children.Remove(this);
            parent = newParent;
            newParent?.Children.Add(this);
        }
        public void SetAsFirstSibling() { parent.Children.Remove(this); parent.Children.Insert(0, this); }
        public void SetAsLastSibling() { parent.Children.Remove(this); parent.Children.Add(this); }
        public Quaternion rotation
        {
            get => parent is null ? localRotation : parent.rotation * localRotation;
            set => localRotation = parent is null ? value : parent.rotation.Inverse * value;
        }
        public Vector3 position
        {
            get => parent is null ? localPosition : parent.localToWorldMatrix.MultiplyPoint3x4(localPosition);
            set => localPosition = parent is null ? value : parent.InverseTransformPoint(value);
        }
        public Vector3 forward => rotation * Vector3.forward;
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { localPosition = p; localRotation = r; }
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin = new(.5f, .5f), anchorMax = new(.5f, .5f), pivot = new(.5f, .5f), anchoredPosition, sizeDelta = new(100, 100);
        public Vector2 offsetMin
        {
            get => anchoredPosition - new Vector2(sizeDelta.x * pivot.x, sizeDelta.y * pivot.y);
            set { Vector2 o = value - offsetMin; sizeDelta -= o; anchoredPosition += new Vector2(o.x * (1 - pivot.x), o.y * (1 - pivot.y)); }
        }
        public Vector2 offsetMax
        {
            get => anchoredPosition + new Vector2(sizeDelta.x * (1 - pivot.x), sizeDelta.y * (1 - pivot.y));
            set { Vector2 o = value - offsetMax; sizeDelta += o; anchoredPosition += new Vector2(o.x * pivot.x, o.y * pivot.y); }
        }
        /// <summary>Rectangle à l'écran, en unités du canevas, depuis le bas gauche.</summary>
        public Rect World
        {
            get
            {
                if (gameObject.GetComponent<Canvas>() is not null) return new Rect(0, 0, Screen.width * 900f / Screen.height, 900f);
                Rect p = ((RectTransform)parent).World;
                float ax = p.x + anchorMin.x * p.width, ay = p.y + anchorMin.y * p.height;
                float bx = p.x + anchorMax.x * p.width, by = p.y + anchorMax.y * p.height;
                float w = bx - ax + sizeDelta.x, h = by - ay + sizeDelta.y;
                float px = ax + (bx - ax) * pivot.x + anchoredPosition.x, py = ay + (by - ay) * pivot.y + anchoredPosition.y;
                return new Rect(px - w * pivot.x, py - h * pivot.y, w, h);
            }
        }
        public Rect rect { get { Rect w = World; return new Rect(-w.width * pivot.x, -w.height * pivot.y, w.width, w.height); } }
    }

    public class Material : Object
    {
        public Color color = Color.white;
        public Texture mainTexture;
        public bool Changed;
        public Material() { }
        public void SetFloat(string property, float value) { }
        public bool HasProperty(string property) => false;
        public void SetColor(string property, Color value) => color = value;
        public Material(Material source) { name = source.name; color = source.color; mainTexture = source.mainTexture; Changed = true; }
    }

    public class Mesh : Object
    {
        public List<Vector3> V, N; public List<Vector2> U;
        /// <summary>Triangles de chaque partie ; une partie par matériau.</summary>
        public readonly List<List<int>> Parts = new();
        public List<int> T => Parts[0];
        public Rendering.IndexFormat indexFormat;
        public BoneWeight[] boneWeights;
        public Matrix4x4[] bindposes;
        public int subMeshCount { get => Parts.Count; set { while (Parts.Count < value) Parts.Add(new List<int>()); } }
        public void SetVertices(List<Vector3> v) => V = v;
        public void SetNormals(List<Vector3> v) => N = v;
        public void SetUVs(int channel, List<Vector2> v) => U = v;
        public void SetTriangles(List<int> v, int sub) { if (Parts.Count == 0) subMeshCount = 1; Parts[sub] = v; }
        public void RecalculateBounds() { }
    }
    public struct BoneWeight { public int boneIndex0, boneIndex1, boneIndex2, boneIndex3; public float weight0, weight1, weight2, weight3; }

    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        Material[] materials = new Material[1];
        public Rendering.ShadowCastingMode shadowCastingMode;
        public Material material => materials[0] = materials[0] is { } shared ? new Material(shared) : new Material();
        public Material sharedMaterial { get => materials[0]; set => materials[0] = value; }
        public Material[] sharedMaterials { get => (Material[])materials.Clone(); set => materials = value; }
    }
    public class MeshRenderer : Renderer { }
    public class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh;
        public Transform[] bones;
        public Bounds localBounds;

        /// <summary>Sommets et normales dans la pose du squelette, en coordonnées du monde.</summary>
        public (Vector3[] vertices, Vector3[] normals) Bake()
        {
            Matrix4x4[] moves = bones.Select((bone, i) => bone.localToWorldMatrix * sharedMesh.bindposes[i]).ToArray();
            var vertices = new Vector3[sharedMesh.V.Count];
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                BoneWeight w = sharedMesh.boneWeights[i];
                foreach ((int bone, float weight) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                {
                    vertices[i] += moves[bone].MultiplyPoint3x4(sharedMesh.V[i]) * weight;
                    normals[i] += moves[bone].MultiplyVector(sharedMesh.N[i]) * weight;
                }
                normals[i] = normals[i].normalized;
            }
            return (vertices, normals);
        }
    }
    public struct LOD
    {
        public float screenRelativeTransitionHeight;
        public Renderer[] renderers;
        public LOD(float height, Renderer[] parts) { screenRelativeTransitionHeight = height; renderers = parts; }
    }
    public class LODGroup : Component
    {
        public LOD[] Levels;
        public float size;
        public void SetLODs(LOD[] levels) => Levels = (LOD[])levels.Clone();
        public void RecalculateBounds() => size = Levels[0].renderers.Max(r => r.gameObject.Size);
        /// <summary>Même règle que Unity : part de la hauteur d'écran occupée par le modèle.</summary>
        public Renderer[] Visible(Vector3 eye, float fieldOfView)
        {
            float height = size / (2f * MathF.Max(0.01f, (transform.position - eye).magnitude) * MathF.Tan(fieldOfView * MathF.PI / 360f));
            foreach (LOD level in Levels) if (height >= level.screenRelativeTransitionHeight) return level.renderers;
            return Array.Empty<Renderer>();
        }
    }
    public class Texture : Object { public int width = 128, height = 128; public string Skin; }
    public class Texture2D : Texture { }
    public class RenderTexture : Texture { public RenderTexture(int width, int height, int depth) { this.width = width; this.height = height; } }
    public enum SpriteMeshType { FullRect }
    public class Sprite : Object
    {
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu, uint extrude, SpriteMeshType type, Vector4 border) => new() { name = t.name };
    }
    public class Font : Object { }
    public class TextAsset : Object { public string text; public byte[] bytes; }

    public class Camera : Behaviour
    {
        public float fieldOfView = 60f, nearClipPlane, farClipPlane;
        public RenderTexture targetTexture;
        public void Render() { }
        public CameraClearFlags clearFlags;
        public Color backgroundColor;
        float Tan => MathF.Tan(fieldOfView * Mathf.Deg2Rad / 2f);
        public Ray ScreenPointToRay(Vector2 p)
        {
            float x = (p.x / Screen.width * 2 - 1) * Tan * Screen.width / Screen.height, y = (p.y / Screen.height * 2 - 1) * Tan;
            return new Ray { origin = transform.position, direction = (transform.rotation * new Vector3(x, y, 1)).normalized };
        }
        public Vector3 WorldToScreenPoint(Vector3 w)
        {
            Vector3 v = transform.rotation.Inverse * (w - transform.position);
            return new Vector3((v.x / v.z / Tan * Screen.height / Screen.width + 1) / 2 * Screen.width, (v.y / v.z / Tan + 1) / 2 * Screen.height, v.z);
        }
    }
    public enum CameraClearFlags { SolidColor }
    public enum LightShadows { Soft }
    public enum LightType { Spot, Directional, Point }
    public class Light : Behaviour { public float intensity, range, spotAngle; public Color color; public LightShadows shadows; public LightType type; }
    public class AudioClip : Object
    {
        public static AudioClip Create(string name, int samples, int channels, int frequency, bool stream) => new() { name = name };
        public bool SetData(float[] data, int offset) => true;
    }
    public class AudioSource : Behaviour { public float spatialBlend, maxDistance, volume; public bool loop; public AudioClip clip; public void Play() { } public void Stop() { } }
    public enum FogMode { Linear }
    public static class RenderSettings
    {
        public static Rendering.AmbientMode ambientMode;
        public static Color ambientSkyColor, ambientEquatorColor, ambientGroundColor, fogColor;
        public static bool fog; public static FogMode fogMode; public static float fogStartDistance, fogEndDistance;
    }

    public enum ScreenOrientation { AutoRotation }
    public static class Screen
    {
        public static int width = 1600, height = 740;
        public static float dpi = 200;
        public static Rect safeArea => new(0, 0, width, height);
        public static ScreenOrientation orientation;
        public static bool autorotateToPortrait, autorotateToPortraitUpsideDown, autorotateToLandscapeLeft, autorotateToLandscapeRight;
    }
    public static class Application { public static int targetFrameRate; public static bool runInBackground; public static void OpenURL(string url) => Console.WriteLine("page " + url); }
    public static class Time { public static float time; public static float deltaTime, unscaledDeltaTime, unscaledTime; }
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, string> Values = new();
        public static string GetString(string key, string fallback) => Values.GetValueOrDefault(key, fallback);
        public static void SetString(string key, string value) => Values[key] = value;
        public static int GetInt(string key, int fallback) => Values.TryGetValue(key, out string value) ? int.Parse(value) : fallback;
        public static void SetInt(string key, int value) => Values[key] = value.ToString();
        public static void Save() { }
    }
    public static class Random { public static int Range(int a, int b) => System.Random.Shared.Next(a, b); }

    public static class Resources
    {
        public static string Folder;
        static readonly Dictionary<string, Object> Cache = new();
        public static T Load<T>(string path) where T : Object
        {
            if (Cache.TryGetValue(path, out Object found)) return (T)found;
            Object loaded = null;
            if (typeof(T) == typeof(GameObject) && File.Exists($"{Folder}/{path}.glb"))
            {
                byte[] data = File.ReadAllBytes($"{Folder}/{path}.glb");
                using JsonDocument json = JsonDocument.Parse(data.AsMemory(20, BitConverter.ToInt32(data, 12)));
                var go = new GameObject(path) { Model = path };
                GameObject.All.Remove(go);
                foreach (JsonElement accessor in json.RootElement.GetProperty("accessors").EnumerateArray())
                    if (accessor.TryGetProperty("max", out JsonElement max) && max.GetArrayLength() == 3)
                        for (int i = 0; i < 3; i++) go.Size = MathF.Max(go.Size, max[i].GetSingle() - accessor.GetProperty("min")[i].GetSingle());
                if (json.RootElement.TryGetProperty("materials", out JsonElement materials))
                    go.AddComponent<MeshRenderer>().sharedMaterials = materials.EnumerateArray().Select(m => new Material { name = m.GetProperty("name").GetString() }).ToArray();
                else AddBones(json.RootElement, go.transform);
                loaded = go;
            }
            else if (typeof(T) == typeof(Material)) loaded = new Material();
            else if (File.Exists($"{Folder}/{path}.bytes")) loaded = new TextAsset { bytes = File.ReadAllBytes($"{Folder}/{path}.bytes") };
            else if (File.Exists($"{Folder}/{path}.jpg")) loaded = new Texture2D { Skin = path + ".jpg" };
            else if (path.StartsWith("Textures/Modeles/") || path.EndsWith("_loin") || path.EndsWith("_moyen")) return null;
            else if (File.Exists($"{Folder}/{path}.png")) loaded = new Texture2D { Skin = path.StartsWith("Textures/Personnage/") ? path + ".png" : null };
            else if (File.Exists($"{Folder}/{path}.txt")) loaded = new TextAsset { text = File.ReadAllText($"{Folder}/{path}.txt") };
            else if (File.Exists($"{Folder}/{path}.ttf") || File.Exists($"{Folder}/{path}.otf")) loaded = new Font();
            if (loaded is null) throw new FileNotFoundException(path);
            loaded.name = path.StartsWith("Objets/") ? path : Path.GetFileName(path);
            Cache[path] = loaded;
            return (T)loaded;
        }

        /// <summary>Un .glb sans matériau est un squelette. Comme glTFast, on passe au repère de Unity en inversant X.</summary>
        static void AddBones(JsonElement root, Transform parent)
        {
            JsonElement nodes = root.GetProperty("nodes");
            float[] Read(JsonElement node, string name, params float[] neutral) =>
                node.TryGetProperty(name, out JsonElement list) ? list.EnumerateArray().Select(v => v.GetSingle()).ToArray() : neutral;
            void Add(int index, Transform under)
            {
                JsonElement node = nodes[index];
                var bone = new GameObject(node.GetProperty("name").GetString());
                GameObject.All.Remove(bone);
                bone.transform.SetParent(under, false);
                float[] p = Read(node, "translation", 0, 0, 0), r = Read(node, "rotation", 0, 0, 0, 1), s = Read(node, "scale", 1, 1, 1);
                bone.transform.localPosition = new Vector3(-p[0], p[1], p[2]);
                bone.transform.localRotation = new Quaternion(r[0], -r[1], -r[2], r[3]);
                bone.transform.localScale = new Vector3(s[0], s[1], s[2]);
                if (node.TryGetProperty("children", out JsonElement children))
                    foreach (JsonElement child in children.EnumerateArray()) Add(child.GetInt32(), bone.transform);
            }
            foreach (JsonElement top in root.GetProperty("scenes")[0].GetProperty("nodes").EnumerateArray()) Add(top.GetInt32(), parent);
        }
    }

    public enum PrimitiveType { Sphere, Cube }
    public class SerializeField : Attribute { }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public class RequireComponent : Attribute { public RequireComponent(Type type) { } }
    public enum RenderMode { ScreenSpaceOverlay }
    public class Canvas : Behaviour { public RenderMode renderMode; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screen, Camera camera, out Vector2 local)
        {
            Rect w = rect.World;
            local = screen * (900f / Screen.height) - new Vector2(w.x + w.width * rect.pivot.x, w.y + w.height * rect.pivot.y);
            return true;
        }
    }
    public enum VerticalWrapMode { Truncate, Overflow }
    public class CanvasRenderer : Component { }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum AmbientMode { Trilight }
    public enum ShadowCastingMode { Off, On }
}

namespace UnityEngine.UI
{
    public class CanvasScaler : Behaviour
    {
        public enum ScaleMode { ScaleWithScreenSize }
        public ScaleMode uiScaleMode; public Vector2 referenceResolution; public float matchWidthOrHeight;
    }
    public class GraphicRaycaster : Behaviour { }
    public class Graphic : Behaviour { public Color color = Color.white; public bool raycastTarget = true; public RectTransform rectTransform => (RectTransform)transform; }
    public class Image : Graphic
    {
        public enum Type { Simple, Sliced, Tiled, Filled }
        public enum FillMethod { Radial360 = 4 }
        public enum Origin360 { Bottom, Right, Top, Left }
        public Sprite sprite; public Type type; public FillMethod fillMethod; public int fillOrigin;
        public float fillAmount = 1, pixelsPerUnitMultiplier = 1; public bool preserveAspect;
    }
    public class Text : Graphic
    {
        public Font font; public int fontSize; public string text; public TextAnchor alignment; public float lineSpacing;
        public VerticalWrapMode verticalOverflow;
    }
    public struct Navigation { public enum Mode { None } public Mode mode; }
    public class ButtonClickedEvent { public Action Handlers; public void AddListener(Action a) => Handlers += a; }
    public class Button : Behaviour { public Graphic targetGraphic; public Navigation navigation; public bool interactable; public ButtonClickedEvent onClick = new(); }
    public class ChangeEvent { public Action<string> Handlers; public void AddListener(Action<string> a) => Handlers += a; }
    public class InputField : Behaviour
    {
        public enum ContentType { Standard, IntegerNumber }
        public ContentType contentType;
        string value = "";
        public Text textComponent; public Graphic placeholder; public int characterLimit; public ChangeEvent onValueChanged = new(), onEndEdit = new(), onSubmit = new(); public bool isFocused;
        public string text
        {
            get => value;
            set
            {
                this.value = value;
                textComponent.text = value;
                placeholder?.gameObject.SetActive(value.Length == 0);
                onValueChanged.Handlers?.Invoke(value);
            }
        }
    }
    public class RawImage : Graphic { public Texture texture; }
    public class ScrollRect : Behaviour { public enum MovementType { Unrestricted, Elastic, Clamped } public RectTransform viewport, content; public bool horizontal, vertical; public float scrollSensitivity; public MovementType movementType; }
    public class RectMask2D : Behaviour { }
    public class Mask : Behaviour { public bool showMaskGraphic = true; }
    public class Shadow : Behaviour { public Color effectColor; public Vector2 effectDistance; }
    public class Outline : Shadow { }
    public class VertexHelper
    {
        public readonly List<Vector2> Points = new(); public readonly List<Color> Colors = new(); public readonly List<int> Triangles = new();
        public int currentVertCount => Points.Count;
        public void Clear() { Points.Clear(); Colors.Clear(); Triangles.Clear(); }
        public void AddVert(Vector2 position, Color color, Vector2 uv) { Points.Add(position); Colors.Add(color); }
        public void AddTriangle(int a, int b, int c) { Triangles.Add(a); Triangles.Add(b); Triangles.Add(c); }
    }
    public class MaskableGraphic : Graphic
    {
        protected virtual void OnPopulateMesh(VertexHelper mesh) { }
        public void SetVerticesDirty() { }
        public VertexHelper Draw() { var mesh = new VertexHelper(); OnPopulateMesh(mesh); return mesh; }
    }
}

namespace UnityEngine.EventSystems
{
    public class EventSystem : Behaviour
    {
        public static EventSystem current;
        void Awake() => current = this;
        public void RaycastAll(PointerEventData data, List<RaycastResult> results)
        {
            Vector2 p = data.position * (900f / Screen.height);
            foreach (GameObject go in GameObject.All)
                if (go.GetComponent<UI.Graphic>() is { raycastTarget: true } g && go.activeInHierarchy && g.rectTransform.World.Contains(p))
                    results.Add(new RaycastResult { gameObject = go });
        }
    }
    public interface IPointerClickHandler { void OnPointerClick(PointerEventData eventData); }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IDragHandler { void OnDrag(PointerEventData eventData); }
    public class PointerEventData { public Camera pressEventCamera; public Vector2 position; public PointerEventData(EventSystem system) { } }
    public struct RaycastResult { public GameObject gameObject; }
}

namespace UnityEngine.InputSystem.Controls
{
    public class Press { public bool isPressed; }
    public class Value2 { public Vector2 Value; public Vector2 ReadValue() => Value; }
    public class TouchControl { public readonly Press press = new(); public readonly Value2 position = new(); }
}

namespace UnityEngine.InputSystem
{
    using Controls;
    public class Touchscreen { public static Touchscreen current = new(); public TouchControl[] touches = { new(), new() }; }
    public class Mouse { public static Mouse current; public Press leftButton, rightButton; public Value2 position, scroll, delta; }
}

namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : Behaviour { public void AssignDefaultActions() { } }
}

namespace SimsBabi.Game
{
    using UnityEngine;

    public sealed class ClipPlayer
    {
        public static readonly List<ClipPlayer> All = new();
        public Transform Body { get; }
        public string Clip = "Idle";
        public float Seconds;
        float speed = 1f;
        public ClipPlayer(GameObject body, string resource) { Body = body.transform; All.Add(this); }
        public void Play(string clip, float newSpeed = 1f) { Clip = clip; speed = newSpeed; }
        public void Tick(float seconds) => Seconds += seconds * speed;
        public void Dispose() => All.Remove(this);
    }
}
