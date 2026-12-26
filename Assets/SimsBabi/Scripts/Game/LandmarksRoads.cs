using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    // Ponts, viaducs et péage.
    public sealed partial class Landmarks
    {
        /// <summary>Un modèle à poser avec l'objet : le bâtiment lui-même, ou un véhicule sur un pont.</summary>
        public struct Rider
        {
            public string Model;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        static readonly string[] Traffic = { "taxi", "gbaka", "voiture", "gbaka", "gbaka_b", "voiture_b", "taxi" };

        /// <summary>Modèles des objets dessinés, à instancier avec eux.</summary>
        public readonly List<Rider> Riders = new List<Rider>();

        /// <summary>Tronçon de pont : caisson de béton, garde-corps, marquage, pile ronde et lampadaire.</summary>
        void DrawDeck(StreetProp prop)
        {
            StreetDeck deck = prop.Deck;
            float half = deck.Width / 2f, length = deck.Length / 2f;
            int cuts = Mathf.Abs(deck.FromTurn) + Mathf.Abs(deck.ToTurn) > 0.02f ? 4 : 1;
            // Le tronçon suit la courbe : ses bouts ont la direction moyenne des deux voisins.
            Vector3 At(float t, float z, float height)
            {
                float u = (t + 1f) / 2f, start = Mathf.Tan(-deck.FromTurn / 2f), end = Mathf.Tan(deck.ToTurn / 2f);
                float bend = 2f * length * (start * u * (1f - u) * (1f - u) - end * u * u * (1f - u));
                float slope = start * (1f - u) * (1f - 3f * u) + end * u * (3f * u - 2f);
                return new Vector3(t * length - z * slope, Mathf.Lerp(deck.FromZ, deck.ToZ, u) + height, bend + z);
            }
            void Strip(Paint paint, float z0, float y0, float z1, float y1)
            {
                for (int i = 0; i < cuts; i++)
                {
                    float from = i * 2f / cuts - 1f, to = (i + 1) * 2f / cuts - 1f;
                    s.Face(paint, At(from, z0, y0), At(to, z0, y0), At(to, z1, y1), At(from, z1, y1));
                }
            }
            Vector3 Ground(float side, float z)
            {
                Vector3 p = At(side, z, 0f);
                p.y = deck.Kind == DeckKind.Trench ? -StreetMap.TrenchDepth : -1f;
                return p;
            }

            // Chaussée, dessinée d'un bord à l'autre.
            Strip(Paint.DarkGrey, half, 0f, -half, 0f);
            if (deck.IsSolid)
            {
                foreach (float z in new[] { -half, half })
                {
                    for (int i = 0; i < cuts; i++)
                    {
                        float from = i * 2f / cuts - 1f, to = (i + 1) * 2f / cuts - 1f;
                        if (z > 0f) (from, to) = (to, from);
                        s.Face(Paint.Concrete, Ground(from, z), At(from, z, 0f), At(to, z, 0f), Ground(to, z));
                    }
                }
                foreach (float side in new[] { -1f, 1f })
                    s.Face(Paint.Concrete, Ground(side, -side * half), At(side, -side * half, 0f), At(side, side * half, 0f), Ground(side, side * half));
            }
            else
            {
                // Caisson : bords minces, ventre plus étroit.
                Strip(Paint.Stone, -half, 0f, -half, -0.4f);
                Strip(Paint.Concrete, -half, -0.4f, -half * 0.5f, -StreetDeck.Thickness);
                Strip(Paint.Concrete, -half * 0.5f, -StreetDeck.Thickness, half * 0.5f, -StreetDeck.Thickness);
                Strip(Paint.Concrete, half * 0.5f, -StreetDeck.Thickness, half, -0.4f);
                Strip(Paint.Stone, half, -0.4f, half, 0f);
                foreach (float side in new[] { -1f, 1f })
                    if (deck.Kind == DeckKind.Closed)
                        s.Face(Paint.Grey, At(side, side * half, 0f), At(side, side * half * 0.5f, -StreetDeck.Thickness), At(side, -side * half * 0.5f, -StreetDeck.Thickness), At(side, -side * half, 0f));
            }
            if (deck.Kind == DeckKind.Trench)
            {
                AddRider(prop, 0f, 0f, seed);
                return;
            }

            foreach (float z in new[] { -half, half })
            {
                float inner = z < 0f ? z + 0.22f : z - 0.22f;
                // Muret, puis main courante.
                if (z < 0f)
                {
                    Strip(Paint.White, z, 0.55f, z, 0f);
                    Strip(Paint.White, inner, 0.55f, z, 0.55f);
                    Strip(Paint.Stone, inner, 0f, inner, 0.55f);
                }
                else
                {
                    Strip(Paint.White, z, 0f, z, 0.55f);
                    Strip(Paint.White, z, 0.55f, inner, 0.55f);
                    Strip(Paint.Stone, inner, 0.55f, inner, 0f);
                }
                for (int i = 0; i < cuts; i++) s.Beam(Paint.Grey, At(i * 2f / cuts - 1f, (z + inner) / 2f, 0.95f), At((i + 1) * 2f / cuts - 1f, (z + inner) / 2f, 0.95f), 0.08f, 0.08f);
                for (int i = 0; i < 4; i++)
                {
                    float t = (i + 0.5f) / 4f;
                    Vector3 foot = At(2f * t - 1f, (z + inner) / 2f, 0.5f);
                    s.Beam(Paint.Grey, foot, foot + Vector3.up * 0.45f, 0.07f, 0.07f);
                }
            }
            if (deck.HasPier) DrawPier(deck, half);
            if (deck.Kind == DeckKind.Rail) DrawRailway(deck, length);
            DrawDeckDressing(prop, half, length);
        }

        /// <summary>Écart entre la courbe et la corde au milieu du tronçon.</summary>
        static float Bulge(StreetDeck deck) => deck.Length / 8f * (Mathf.Tan(-deck.FromTurn / 2f) - Mathf.Tan(deck.ToTurn / 2f));

        void DrawPier(StreetDeck deck, float half)
        {
            float bulge = Bulge(deck);
            float top = (deck.FromZ + deck.ToZ) / 2f - StreetDeck.Thickness;
            // Chevêtre évasé sur un ou deux gros fûts ronds.
            s.Block(Paint.Stone, 0f, top - 0.7f, bulge, 1.7f, 0.75f, half * 1.25f);
            float spread = half > 5f ? half * 0.5f : 0f;
            foreach (float z in spread > 0f ? new[] { -spread, spread } : new[] { 0f })
            {
                s.Column(Paint.Concrete, 0f, -1.5f, bulge + z, 0.75f, 0.75f, top + 0.6f, 12);
                s.Column(Paint.Grey, 0f, -1.5f, bulge + z, 1.1f, 1.1f, 1.7f, 12);
            }
        }

        /// <summary>L'étage du train, sous la route.</summary>
        void DrawRailway(StreetDeck deck, float length)
        {
            if (deck.LowestZ < 6f) return;
            float y = deck.LowestZ - 5.2f;
            s.Box(Paint.Concrete, new Vector3(0f, y - 0.3f, 0f), new Vector3(length * 2f, 0.6f, 5.4f));
            foreach (float z in new[] { -0.7f, 0.7f }) s.Block(Paint.Rust, 0f, y, z, length * 2f, 0.12f, 0.1f);
            foreach (float z in new[] { -2.6f, 2.6f })
                for (int i = 0; i < 2; i++)
                    s.Beam(Paint.Grey, new Vector3((i - 1f) * length, y, z), new Vector3((i == 0 ? -0.5f : 1f) * length, deck.LowestZ - 0.6f, z), 0.25f, 0.25f);
            // Le train occupe trois tronçons de suite.
            if (seed / 156 % 6 > 2) return;
            s.Box(Paint.Orange, new Vector3(0f, y + 1.1f, 0f), new Vector3(length * 1.94f, 1.5f, 2.5f));
            s.Box(Paint.White, new Vector3(0f, y + 2.4f, 0f), new Vector3(length * 1.94f, 1.1f, 2.5f));
            foreach (float z in new[] { -1.26f, 1.26f }) s.Box(Paint.Glass, new Vector3(0f, y + 2.4f, z), new Vector3(length * 1.8f, 0.65f, 0.03f));
        }

        void DrawDeckDressing(StreetProp prop, float half, float length)
        {
            StreetDeck deck = prop.Deck;
            float middle = (deck.FromZ + deck.ToZ) / 2f, bulge = Bulge(deck);
            var slope = new Vector3(length, (deck.ToZ - deck.FromZ) / 2f, 0f);
            if (deck.Kind == DeckKind.Closed)
            {
                // Fers à béton et barrières de chantier.
                foreach (float x in new[] { -length, length })
                    for (int i = 0; i < 6; i++) s.Beam(Paint.Rust, new Vector3(x - 0.2f, middle - 0.3f, -half + 0.6f + i * (half - 0.6f) * 0.4f), new Vector3(x + (x < 0f ? -0.8f : 0.8f), middle - 0.25f, -half + 0.6f + i * (half - 0.6f) * 0.4f), 0.06f, 0.06f);
                for (int i = 0; i < 6; i++) s.Block(i % 2 == 0 ? Paint.Red : Paint.White, 0f, middle + 0.7f, -1.25f + i * 0.5f, 0.1f, 0.35f, 0.5f);
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                Vector3 center = new Vector3(0f, middle + 0.02f, bulge) + slope * (i - 0.5f);
                s.Beam(Paint.White, center - slope * 0.18f, center + slope * 0.18f, 0.16f, 0.01f);
            }
            if (Mathf.RoundToInt(prop.X + prop.Y) % 2 == 0)
            {
                s.Column(Paint.Grey, 0f, middle, bulge + half - 0.1f, 0.09f, 0.05f, 6f, 6);
                s.Beam(Paint.Grey, new Vector3(0f, middle + 6f, bulge + half - 0.1f), new Vector3(0f, middle + 6.2f, bulge + half - 1.7f), 0.07f, 0.07f);
                s.Box(Paint.White, new Vector3(0f, middle + 6.16f, bulge + half - 1.8f), new Vector3(0.25f, 0.1f, 0.6f));
            }
            if (prop.Sign != null)
                foreach (float side in new[] { -1f, 1f })
                {
                    s.Box(Paint.White, new Vector3(0f, middle - 0.2f, bulge + side * (half + 0.06f)), new Vector3(8.2f, 2.1f, 0.1f));
                    s.Sign(prop.Sign, 0f, middle - 0.2f, bulge + side * (half + 0.13f), 8f, side < 0f ? 0f : 180f);
                }
            float lane = deck.Width / 4f;
            if (seed % 3 != 0) AddRider(prop, -lane, 0f, seed);
            if (deck.Width > 6.5f && seed % 4 != 1) AddRider(prop, lane, 180f, seed / 3);
        }

        void AddRider(StreetProp prop, float z, float turn, int pick)
        {
            StreetDeck deck = prop.Deck;
            float pitch = Mathf.Atan2(deck.ToZ - deck.FromZ, deck.Length) * Mathf.Rad2Deg;
            Riders.Add(new Rider
            {
                Model = Traffic[pick % Traffic.Length], Position = s.PointOf(new Vector3(0f, (deck.FromZ + deck.ToZ) / 2f, Bulge(deck) + z)),
                Rotation = s.Turn * Quaternion.Euler(0f, 0f, pitch) * Quaternion.Euler(0f, turn - 90f, 0f)
            });
        }

        /// <summary>Portique d'autoroute et son panneau.</summary>
        void DrawGantry(StreetProp prop)
        {
            foreach (float x in new[] { -4.8f, 4.8f }) s.Column(Paint.Grey, x, 0f, 0f, 0.16f, 0.12f, 6.6f, 8);
            s.Box(Paint.Grey, new Vector3(0f, 6.5f, 0f), new Vector3(9.8f, 0.2f, 0.2f));
            s.Box(Paint.Grey, new Vector3(0f, 5.3f, 0f), new Vector3(9.8f, 0.14f, 0.14f));
            foreach (float side in new[] { -1f, 1f })
            {
                s.Box(Paint.White, new Vector3(0f, 5.9f, side * 0.18f), new Vector3(7f, 1.85f, 0.08f));
                s.Sign(prop.Sign, 0f, 5.9f, side * 0.24f, 6.8f, side < 0f ? 0f : 180f);
            }
        }

        /// <summary>Gare de péage : cinq cabines sous un auvent, et les arches grises du troisième pont.</summary>
        void DrawToll(StreetProp prop)
        {
            s.Block(Paint.DarkGrey, 0f, 5.4f, 0f, 26f, 0.5f, 6f);
            s.Block(Paint.White, 0f, 5.3f, -3.05f, 26.2f, 0.8f, 0.15f);
            s.Block(Paint.White, 0f, 5.3f, 3.05f, 26.2f, 0.8f, 0.15f);
            for (int i = 0; i < 6; i++)
            {
                float x = -12f + i * 4.8f;
                s.Block(Paint.Yellow, x, 0f, 0f, 1.1f, 0.25f, 7f);
                s.Block(Paint.White, x, 0.25f, 0.2f, 1f, 2.3f, 1.8f);
                s.Block(Paint.Glass, x, 1.2f, 0.2f, 1.04f, 0.9f, 1.6f);
                foreach (float z in new[] { -2.4f, 2.4f }) s.Column(Paint.Grey, x, 0.25f, z, 0.16f, 0.16f, 5.2f, 8);
                if (i == 5) continue;
                // Feu vert ou croix rouge, et barrière levée une fois sur deux.
                s.Box(i == 3 ? Paint.Red : Paint.Green, new Vector3(x + 2.4f, 5.65f, -3.16f), new Vector3(0.7f, 0.5f, 0.05f));
                bool isOpen = i % 2 == 0;
                s.Beam(Paint.Red, new Vector3(x + 0.6f, 1f, -1.4f), isOpen ? new Vector3(x + 1f, 4f, -1.4f) : new Vector3(x + 3.9f, 1f, -1.4f), 0.1f, 0.1f);
            }
            // Arches au-dessus de l'auvent.
            for (int arch = 0; arch < 3; arch++)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 P(int k) => new Vector3(-8.6f + arch * 8.6f - Mathf.Cos(Mathf.PI * k / 8f) * 3.6f, 5.6f + Mathf.Sin(Mathf.PI * k / 8f) * 3f, 0f);
                    s.Beam(Paint.Concrete, P(i), P(i + 1), 0.5f, 0.5f);
                }
            s.Block(Paint.White, 0f, 6.1f, -3.1f, 6.4f, 1.6f, 0.1f);
            s.Sign(prop.Sign, 0f, 6.9f, -3.2f, 6f);
        }

        void DrawCrane(StreetProp prop)
        {
            s.Block(Paint.Concrete, 0f, 0f, 0f, 3f, 0.8f, 3f);
            foreach (float x in new[] { -0.6f, 0.6f })
                foreach (float z in new[] { -0.6f, 0.6f }) s.Block(Paint.Yellow, x, 0.8f, z, 0.16f, 22f, 0.16f);
            for (int i = 0; i < 14; i++)
            {
                float y = 0.8f + i * 1.57f, side = i % 2 == 0 ? 0.6f : -0.6f;
                s.Beam(Paint.Yellow, new Vector3(-side, y, -0.6f), new Vector3(side, y + 1.57f, -0.6f), 0.08f, 0.08f);
                s.Beam(Paint.Yellow, new Vector3(-side, y, 0.6f), new Vector3(side, y + 1.57f, 0.6f), 0.08f, 0.08f);
                s.Beam(Paint.Yellow, new Vector3(-0.6f, y, -side), new Vector3(-0.6f, y + 1.57f, side), 0.08f, 0.08f);
            }
            s.Block(Paint.White, 0.9f, 21.4f, 0f, 1.2f, 1.6f, 1.2f);
            s.Beam(Paint.Yellow, new Vector3(-7f, 23f, 0f), new Vector3(20f, 23f, 0f), 0.5f, 0.5f);
            s.Block(Paint.Concrete, -6f, 21.4f, 0f, 1.6f, 1.6f, 1.2f);
            s.Beam(Paint.Yellow, new Vector3(0f, 22.8f, 0f), new Vector3(0f, 26f, 0f), 0.4f, 0.4f);
            foreach (float x in new[] { -6f, 14f }) s.Beam(Paint.DarkGrey, new Vector3(0f, 26f, 0f), new Vector3(x, 23.2f, 0f), 0.06f, 0.06f);
            s.Beam(Paint.Black, new Vector3(10f, 22.8f, 0f), new Vector3(10f, 13f, 0f), 0.05f, 0.05f);
            s.Box(Paint.Rust, new Vector3(10f, 12.8f, 0f), new Vector3(3f, 0.4f, 0.6f));
        }
    }
}
