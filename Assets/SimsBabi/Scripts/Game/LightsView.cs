using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les feux des carrefours d'une rue : un poteau à droite de chaque voie qui arrive, et sa lampe allumée.</summary>
    public sealed class LightsView : MonoBehaviour
    {
        const float PoleHeight = 3.4f, BoxHeight = 1.05f, LampStep = 0.32f, LampSize = 0.24f, Aside = 0.9f, LineWidth = 0.35f;
        static readonly Color[] Lit = { new Color(0.2f, 1f, 0.35f), new Color(1f, 0.72f, 0.1f), new Color(1f, 0.16f, 0.12f) };
        static readonly Color Off = new Color(0.1f, 0.1f, 0.1f);

        /// <summary>Les lampes d'un poteau, dans l'ordre de LightColor.</summary>
        sealed class Post
        {
            public Crossing Crossing;
            public bool IsAlongX;
            public readonly Renderer[] Lamps = new Renderer[3];
            public Vector3 Head;
            public int Shown = -1;
        }

        readonly List<Post> posts = new List<Post>();
        Material[] on;
        Material off;
        bool isLight;

        public void Initialize(string communeId, Shapes shapes)
        {
            isLight = shapes.IsPremium;
            on = new[] { shapes.GetMaterial(Lit[0]), shapes.GetMaterial(Lit[1]), shapes.GetMaterial(Lit[2]) };
            off = shapes.GetMaterial(Off);
            Material grey = shapes.GetMaterial(new Color(0.42f, 0.43f, 0.45f)), black = shapes.GetMaterial(new Color(0.08f, 0.08f, 0.09f)), white = shapes.IsPremium ? StreetView.PaintOf(shapes) : shapes.GetMaterial(new Color(0.92f, 0.92f, 0.9f));
            var builder = new MeshBuilder();
            foreach (Crossing crossing in Crossing.Of(communeId))
                foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North })
                    if (crossing.HasArm(side)) AddPost(crossing, side, builder, grey, black, white, shapes);
            builder.Build(transform);
        }

        void AddPost(Crossing crossing, Side side, MeshBuilder builder, Material grey, Material black, Material white, Shapes shapes)
        {
            bool isAlongX = side == Side.West || side == Side.East;
            // On arrive par ce côté, donc en lui tournant le dos.
            Vector3 ahead = side == Side.West ? Vector3.right : side == Side.East ? -Vector3.right : side == Side.South ? Vector3.forward : -Vector3.forward;
            var right = new Vector3(ahead.z, 0f, -ahead.x);
            var middle = new Vector3((crossing.MinX + crossing.MaxX) / 2f, 0f, (crossing.MinY + crossing.MaxY) / 2f);
            float half = (isAlongX ? crossing.MaxY - crossing.MinY : crossing.MaxX - crossing.MinX) / 2f, deep = (isAlongX ? crossing.MaxX - crossing.MinX : crossing.MaxY - crossing.MinY) / 2f;
            Vector3 line = middle - ahead * (deep + Crossing.LineMeters);

            // La ligne d'arrêt, sur la moitié droite de la chaussée.
            Vector3 strip = middle - ahead * (deep + crossing.LineBefore(side)) + right * half / 2f + Vector3.up * (shapes.IsPremium ? 0.013f : 0.03f);
            builder.Quad(white, strip, right * (half / 2f - 0.15f), ahead * LineWidth / 2f);

            Vector3 foot = line + right * (half + Aside);
            builder.Box(grey, foot + Vector3.up * PoleHeight / 2f, new Vector3(0.12f, PoleHeight, 0.12f));
            Vector3 head = foot + Vector3.up * (PoleHeight - BoxHeight / 2f) - ahead * 0.16f;
            builder.Box(black, head, new Vector3(0.36f, BoxHeight, 0.3f));

            var post = new Post { Crossing = crossing, IsAlongX = isAlongX };
            if (isLight)
            {
                // Les lampes éteintes sont dans le maillage commun ; seule l'allumée est dessinée à part.
                for (int i = 0; i < 3; i++) Disc(builder, off, head + Vector3.up * ((i - 1) * LampStep) - ahead * 0.155f, right);
                post.Head = head - ahead * 0.16f;
                Renderer only = AddDisc(right);
                for (int i = 0; i < 3; i++) post.Lamps[i] = only;
                posts.Add(post);
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                // Le rouge en haut, le vert en bas.
                post.Lamps[i] = AddLamp(head + Vector3.up * ((i - 1) * LampStep) - ahead * 0.14f);
                post.Lamps[i].sharedMaterial = off;
            }
            posts.Add(post);
        }

        /// <summary>Un verre rond, tourné vers les voitures qui arrivent.</summary>
        static void Disc(MeshBuilder builder, Material material, Vector3 center, Vector3 right)
        {
            const int sides = 12;
            Vector3 On(int i) => center + (right * Mathf.Sin(i * 2f * Mathf.PI / sides) + Vector3.up * Mathf.Cos(i * 2f * Mathf.PI / sides)) * LampSize / 2f;
            for (int i = 0; i < sides; i += 2) builder.Face(material, center, On(i), On(i + 1), On(i + 2), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        }

        Renderer AddDisc(Vector3 right)
        {
            var lamp = new GameObject("Lampe");
            lamp.transform.SetParent(transform, false);
            var builder = new MeshBuilder();
            Disc(builder, off, Vector3.zero, right);
            builder.Build(lamp.transform, false);
            return lamp.GetComponentInChildren<Renderer>();
        }

        Renderer AddLamp(Vector3 position)
        {
            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(lamp.GetComponent<Collider>());
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = position;
            lamp.transform.localScale = Vector3.one * LampSize;
            return lamp.GetComponent<Renderer>();
        }

        public void Tick(long now)
        {
            foreach (Post post in posts)
            {
                int color = (int)post.Crossing.LightFor(post.IsAlongX, now);
                if (color == post.Shown) continue;
                post.Shown = color;
                if (isLight)
                {
                    post.Lamps[0].sharedMaterial = on[color];
                    post.Lamps[0].transform.parent.localPosition = post.Head + Vector3.up * ((color - 1) * LampStep);
                    continue;
                }
                for (int i = 0; i < 3; i++) post.Lamps[i].sharedMaterial = i == color ? on[i] : off;
            }
        }
    }
}
