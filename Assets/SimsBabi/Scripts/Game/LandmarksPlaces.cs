using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    // Les lieux connus. Repères pris sur photos et descriptions : voir Docs/RECHERCHES.md.
    public sealed partial class Landmarks
    {
        /// <summary>Façade vitrée, grande enseigne, bannières ; accent de couleur propre à chaque galerie.</summary>
        void DrawMall(StreetProp prop)
        {
            Paint accent = prop.Sign == "mall_kosmoss" ? Paint.Purple : prop.Sign == "plece" ? Paint.Red : Paint.Teal;
            s.Block(Paint.White, 0f, 0f, 0.6f, 28f, 8.6f, 12.8f);
            s.Block(accent, 0f, 8.6f, 0.6f, 28.2f, 0.6f, 13f);
            // Hall d'entrée avancé.
            s.Block(Paint.LightGlass, 0f, 0f, -5.4f, 9f, 9f, 2.6f);
            for (int i = 0; i <= 6; i++) s.Block(Paint.White, -4.5f + i * 1.5f, 0f, -6.72f, 0.12f, 9f, 0.06f);
            for (int i = 1; i <= 3; i++) s.Block(Paint.White, 0f, i * 2.4f, -6.72f, 9f, 0.12f, 0.06f);
            s.Block(Paint.Black, 0f, 0f, -6.76f, 3f, 2.3f, 0.06f);
            s.Block(accent, 0f, 2.5f, -6.4f, 5f, 0.2f, 1.2f);
            s.Block(accent, 0f, 9f, -5.4f, 9.6f, 2f, 2.8f);
            s.Sign(prop.Sign, 0f, 10f, -6.84f, 7.6f);
            foreach (float side in new[] { -1f, 1f })
            {
                s.Block(Paint.Glass, side * 9.3f, 0.3f, -5.84f, 8.4f, 2.7f, 0.06f);
                s.Block(accent, side * 9.3f, 3.2f, -6.1f, 8.8f, 0.2f, 0.7f);
                for (int i = 0; i < 4; i++) s.Block(Paint.White, side * (6.2f + i * 2.1f), 0.3f, -5.9f, 0.12f, 2.7f, 0.06f);
                foreach (float x in new[] { 6.8f, 11.8f }) s.Block(Pick(Brights, (int)x), side * x, 4f, -5.86f, 2.6f, 3.8f, 0.06f);
                s.Block(Paint.Lemon, side * 6.8f, 5.2f, -5.92f, 1.4f, 1.4f, 0.04f);
            }
            foreach (float x in new[] { -9f, -3f, 7f }) s.Block(Paint.Grey, x, 9.2f, 3f, 2.2f, 1f, 2f);
        }

        /// <summary>Murs beiges crénelés, grand dôme bleu, minaret unique.</summary>
        void DrawMosque(StreetProp prop)
        {
            s.Block(Paint.Beige, 0f, 0f, 1f, 14f, 6.5f, 11.6f);
            Battlements(Paint.Cream, 14f, 11.6f, 6.5f, 1f);
            s.Block(Paint.Beige, 0f, 6.5f, 1f, 9f, 2.2f, 8.5f);
            Battlements(Paint.Cream, 9f, 8.5f, 8.7f, 1f);
            s.Column(Paint.Cream, 0f, 8.7f, 1f, 3.6f, 3.6f, 0.8f, 16);
            s.Dome(Paint.Blue, 0f, 9.5f, 1f, 3.6f, 3.4f, 16);
            s.Column(Paint.Yellow, 0f, 12.8f, 1f, 0.12f, 0.02f, 1.6f, 6);
            // Porche bleu.
            s.Block(Paint.Blue, 0f, 0f, -5.2f, 5f, 5.4f, 1f);
            Arch(Paint.Cream, 0f, -5.74f, 3f, 4.4f);
            Arch(Paint.DarkWood, 0f, -5.78f, 2.1f, 3.6f);
            foreach (float x in new[] { -5.6f, -3.7f, 3.7f, 5.6f })
            {
                Arch(Paint.Cream, x, -4.84f, 1.3f, 4.2f);
                Arch(Paint.Bronze, x, -4.88f, 0.85f, 3.6f);
            }
            Minaret(-6.6f, 5.4f, Paint.Beige, Paint.Blue, 22f);
        }

        void Minaret(float x, float z, Paint wall, Paint roof, float height)
        {
            float shaft = height * 0.78f;
            s.Block(wall, x, 0f, z, 2f, shaft, 2f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Block(Paint.Cream, x, 1f, z + side * 1.02f, 0.5f, shaft - 2f, 0.04f);
                s.Block(Paint.Cream, x + side * 1.02f, 1f, z, 0.04f, shaft - 2f, 0.5f);
            }
            s.Block(Paint.Cream, x, shaft, z, 2.8f, 0.4f, 2.8f);
            s.Column(wall, x, shaft + 0.4f, z, 0.75f, 0.75f, height * 0.1f, 8);
            s.Column(Paint.Cream, x, shaft + 0.4f + height * 0.1f, z, 1.05f, 1.05f, 0.25f, 8);
            s.Dome(roof, x, shaft + 0.65f + height * 0.1f, z, 0.85f, 1.3f, 10);
        }

        void Battlements(Paint paint, float width, float depth, float y, float z)
        {
            for (float x = -width / 2f + 0.3f; x <= width / 2f; x += 0.95f)
                foreach (float side in new[] { -1f, 1f }) s.Block(paint, x, y, z + side * (depth / 2f - 0.12f), 0.5f, 0.55f, 0.24f);
            for (float p = -depth / 2f + 0.8f; p <= depth / 2f - 0.6f; p += 0.95f)
                foreach (float side in new[] { -1f, 1f }) s.Block(paint, side * (width / 2f - 0.12f), y, z + p, 0.24f, 0.55f, 0.5f);
        }

        /// <summary>Ouverture en ogive, à plat sur une façade tournée vers -Z.</summary>
        void Arch(Paint paint, float x, float z, float width, float height)
        {
            float spring = height * 0.66f, half = width / 2f;
            Vector3 P(float px, float py) => new Vector3(x + px, py, z);
            s.Face(paint, P(-half, 0f), P(-half, spring), P(half, spring), P(half, 0f));
            s.Face(paint, P(-half, spring), P(-half * 0.7f, spring + (height - spring) * 0.6f), P(half * 0.7f, spring + (height - spring) * 0.6f), P(half, spring));
            s.Face(paint, P(-half * 0.7f, spring + (height - spring) * 0.6f), P(0f, height), P(0f, height), P(half * 0.7f, spring + (height - spring) * 0.6f));
        }

        /// <summary>Style marocain : minaret carré ouvragé, tuiles vertes.</summary>
        void DrawSquareMosque(StreetProp prop)
        {
            s.Block(Paint.Cream, 0f, 0f, 1f, 15f, 6f, 11.6f);
            s.Gable(Paint.DarkGreen, Paint.Cream, 0f, 6f, 1f, 15.6f, 6f, 1.8f);
            s.Block(Paint.DarkGreen, 0f, 5.6f, -4.9f, 15.4f, 0.5f, 0.6f);
            s.Block(Paint.Stone, 0f, 0f, -5.2f, 5f, 6.4f, 1f);
            Arch(Paint.DarkGreen, 0f, -5.74f, 3.4f, 5.2f);
            Arch(Paint.Bronze, 0f, -5.78f, 2.5f, 4.3f);
            foreach (float x in new[] { -6f, -4f, 4f, 6f }) Arch(Paint.Bronze, x, -4.84f, 1.2f, 3.8f);
            const float mx = 5.4f, mz = 4.6f;
            s.Block(Paint.Cream, mx, 0f, mz, 4f, 19f, 4f);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    s.Block(i == 2 ? Paint.DarkGreen : Paint.Ochre, mx, 4f + i * 5f, mz + side * 2.02f, 2.6f, 3.4f, 0.04f);
                    s.Block(i == 2 ? Paint.DarkGreen : Paint.Ochre, mx + side * 2.02f, 4f + i * 5f, mz, 0.04f, 3.4f, 2.6f);
                    s.Block(Paint.Cream, mx, 5f + i * 5f, mz + side * 2.04f, 1.2f, 1.6f, 0.04f);
                }
            s.Block(Paint.DarkGreen, mx, 19f, mz, 4.4f, 0.5f, 4.4f);
            s.Block(Paint.Cream, mx, 19.5f, mz, 2f, 3.6f, 2f);
            s.Column(Paint.DarkGreen, mx, 23.1f, mz, 1.5f, 0f, 1.6f, 4);
            s.Column(Paint.Yellow, mx, 24.5f, mz, 0.12f, 0.02f, 1.4f, 6);
        }

        /// <summary>La nef en voile qui monte, tirée par les haubans d'une croix géante aux allures de personnage.</summary>
        void DrawCathedral(StreetProp prop)
        {
            // Hauteur du toit : basse au fond de la nef, élancée vers la croix (à gauche).
            float Roof(float t) => 6f + 13f * t * t * t;
            const int steps = 9;
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1f) / steps;
                float x0 = 12.5f - 17f * t0, x1 = 12.5f - 17f * t1, w0 = 7f - 4.5f * t0, w1 = 7f - 4.5f * t1;
                Vector3 a = new Vector3(x0, 0f, -w0 + 1f), b = new Vector3(x1, 0f, -w1 + 1f), c = new Vector3(x0, 0f, w0 + 1f), d = new Vector3(x1, 0f, w1 + 1f);
                Vector3 up0 = Vector3.up * Roof(t0), up1 = Vector3.up * Roof(t1);
                s.Face(Paint.Stone, b, b + up1, a + up0, a);
                s.Face(Paint.Stone, c, c + up0, d + up1, d);
                s.Face(Paint.LightGlass, b + up1, d + up1, c + up0, a + up0);
                if (i == steps - 1) s.Face(Paint.Stone, d, d + up1, b + up1, b);
                if (i == 0) s.Face(Paint.Stone, a, a + up0, c + up0, c);
            }
            // Vitrail en vague et porte.
            s.Face(Paint.Glass, new Vector3(3f, 0.8f, -5.2f), new Vector3(3.4f, 3.2f, -5.3f), new Vector3(10.5f, 4.2f, -6.55f), new Vector3(11.3f, 0.8f, -6.75f));
            for (int i = 0; i < 6; i++) s.Block(Paint.Stone, 4.2f + i * 1.25f, 0.8f, -5.45f - i * 0.22f, 0.12f, 2.8f, 0.12f);
            s.Block(Paint.DarkWood, 0.6f, 0f, -4.75f, 1.6f, 2.6f, 0.2f);
            // La croix : deux jambes, deux bras relevés aux bouts, une tête haute.
            Vector3 heart = new Vector3(-10f, 19f, 1f);
            foreach (float z in new[] { -2.6f, 2.6f }) s.Beam(Paint.White, new Vector3(-11f, 0f, 1f + z), heart + new Vector3(0f, 1f, z * 0.2f), 2f, 2f);
            s.Beam(Paint.White, heart, heart + new Vector3(0.6f, 10.5f, 0f), 1.7f, 1.7f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 elbow = heart + new Vector3(0f, 1.4f, side * 4.6f);
                s.Beam(Paint.White, heart + Vector3.up, elbow, 1.5f, 1.5f);
                s.Beam(Paint.White, elbow, elbow + new Vector3(0f, -1.6f, side * 0.9f), 1.4f, 1.2f);
            }
            for (int i = 0; i < 7; i++)
                s.Beam(Paint.DarkGrey, heart + new Vector3(0.6f, 2f, -0.6f + i * 0.2f), new Vector3(-4.4f, 18.6f, -1.2f + i * 0.73f), 0.1f, 0.1f);
        }

        /// <summary>Gradins de béton et brise-soleil qui se resserrent, nervures jusqu'au bloc du sommet.</summary>
        void DrawPyramid(StreetProp prop)
        {
            const int floors = 9;
            s.Block(Paint.DarkGrey, 0f, 0f, 0f, 24.5f, 3f, 24.5f);
            for (int i = 0; i < floors; i++)
            {
                float y = 3f + i * 2.6f, width = 24.5f - i * 1.95f;
                s.Block(Paint.Glass, 0f, y, 0f, width - 1.2f, 2.6f, width - 1.2f);
                s.Block(Paint.Concrete, 0f, y, 0f, width, 0.9f, width);
                s.Block(Paint.Bronze, 0f, y + 1.5f, 0f, width - 0.5f, 0.35f, width - 0.5f);
            }
            float top = 3f + floors * 2.6f;
            s.Block(Paint.Concrete, 0f, top, 0f, 7.5f, 3.2f, 7.5f);
            s.Block(Paint.DarkGrey, 0f, top + 0.8f, 0f, 7.6f, 1.2f, 7.6f);
            // Nervures en biais sur les quatre faces.
            for (int i = -1; i <= 1; i++)
                foreach (float side in new[] { -1f, 1f })
                {
                    s.Beam(Paint.Stone, new Vector3(i * 7f, 0f, side * 12.7f), new Vector3(i * 2.6f, top + 1f, side * 3.9f), 0.7f, 0.9f);
                    s.Beam(Paint.Stone, new Vector3(side * 12.7f, 0f, i * 7f), new Vector3(side * 3.9f, top + 1f, i * 2.6f), 0.7f, 0.9f);
                }
            s.Block(Paint.Black, 0f, 0f, -12.4f, 8f, 3f, 0.8f);
            s.Sign(prop.Sign, 0f, 3.6f, -12.95f, 8f);
        }

        void DrawCopperTower(StreetProp prop)
        {
            bool isGlass = seed % 2 == 0;
            Paint glass = isGlass ? Paint.LightGlass : Paint.Bronze, fin = isGlass ? Paint.White : Paint.Copper;
            s.Block(Paint.Stone, 0f, 0f, 0f, 13f, 4f, 13f);
            s.Block(Paint.Black, 0f, 0f, -6.52f, 7f, 3f, 0.06f);
            s.Block(glass, 0f, 4f, 0f, 11.4f, 40f, 11.4f);
            for (int i = 0; i < 9; i++)
            {
                float p = -5.6f + i * 1.4f;
                foreach (float side in new[] { -5.8f, 5.8f })
                {
                    s.Block(fin, p, 4f, side, 0.3f, 41f, 0.4f);
                    s.Block(fin, side, 4f, p, 0.4f, 41f, 0.3f);
                }
            }
            for (int i = 1; i < 10; i++) s.Block(Paint.DarkGrey, 0f, 4f + i * 4f, 0f, 11.5f, 0.2f, 11.5f);
            s.Block(fin, 0f, 44f, 0f, 12.4f, 1.2f, 12.4f);
            if (prop.Sign == null) return;
            s.Block(Paint.White, 0f, 3.1f, -6.7f, 8.4f, 1.6f, 0.2f);
            s.Sign(prop.Sign, 0f, 3.9f, -6.82f, 6.2f);
        }

        /// <summary>Une tour blanche élancée, une barre plus basse, un socle et un pavillon au toit conique.</summary>
        void DrawHotel(StreetProp prop)
        {
            s.Block(Paint.Cream, 0f, 0f, 0.5f, 34f, 4.4f, 13f);
            s.Block(Paint.Glass, 0f, 0.4f, -6.04f, 32f, 3f, 0.06f);
            for (int i = 0; i <= 16; i++) s.Block(Paint.White, -16f + i * 2f, 0f, -6.2f, 0.35f, 4.4f, 0.4f);
            s.Block(Paint.White, 0f, 4.4f, 0.3f, 34f, 0.5f, 13.4f);
            s.Block(Paint.DarkWood, 0f, 3.2f, -6.8f, 9f, 0.35f, 1.4f);
            // La tour.
            s.Block(Paint.Glass, -8f, 4.9f, 1.5f, 9f, 39f, 9f);
            for (int i = 0; i < 7; i++)
            {
                float p = -4.2f + i * 1.4f;
                foreach (float side in new[] { -4.6f, 4.6f })
                {
                    s.Block(Paint.White, -8f + p, 4.9f, 1.5f + side, 0.75f, 39.5f, 0.3f);
                    s.Block(Paint.White, -8f + side, 4.9f, 1.5f + p, 0.3f, 39.5f, 0.75f);
                }
            }
            s.Block(Paint.White, -8f, 44.4f, 1.5f, 9.8f, 1f, 9.8f);
            s.Block(Paint.Cream, -8f, 45.4f, 1.5f, 5f, 2f, 5f);
            // La barre.
            s.Block(Paint.Glass, 8f, 4.9f, 2.5f, 15f, 19f, 6f);
            for (int i = 0; i < 7; i++)
            {
                s.Block(Paint.White, 8f, 5.6f + i * 2.8f, 2.5f, 15.4f, 0.9f, 7f);
                if (i < 6) s.Block(Paint.Cream, 8f, 6.5f + i * 2.8f, 2.5f, 0.3f, 1.9f, 6.9f);
            }
            s.Sign(prop.Sign, 0f, 6.1f, -6.45f, 9f);
        }

        void DrawUniversity(StreetProp prop)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                s.Block(Paint.Cream, side * 8.6f, 0f, 0.6f, 8.6f, 8f, 7f);
                for (int floor = 0; floor < 3; floor++)
                {
                    s.Block(Paint.White, side * 8.6f, floor * 2.6f + 2.2f, 0.3f, 8.9f, 0.45f, 7.8f);
                    // Claustras de béton.
                    for (int i = 0; i < 9; i++) s.Block(i % 2 == 0 ? Paint.Glass : Paint.Ochre, side * 8.6f - 3.7f + i * 0.92f, floor * 2.6f + 0.6f, -2.94f, 0.6f, 1.4f, 0.06f);
                }
            }
            s.Block(Paint.Stone, 0f, 0f, 0.8f, 9f, 9.6f, 6.4f);
            s.Block(Paint.Glass, 0f, 0f, -2.44f, 6f, 5f, 0.06f);
            for (int i = 0; i < 4; i++) s.Column(Paint.White, -3.6f + i * 2.4f, 0f, -3.9f, 0.28f, 0.28f, 6.2f, 8);
            s.Block(Paint.White, 0f, 6.2f, -2.9f, 9.4f, 0.6f, 2.8f);
            s.Sign(prop.Sign, 0f, 7.9f, -2.45f, 7.6f);
            Flag(0f, -4.2f, 9f, true);
        }

        void DrawTownHall(StreetProp prop)
        {
            s.Block(Paint.Cream, 0f, 0f, 0.6f, 21f, 7f, 7f);
            s.Block(Paint.Orange, 0f, 6.8f, 0.4f, 21.6f, 0.6f, 7.8f);
            for (int floor = 0; floor < 2; floor++)
                for (int i = 0; i < 8; i++)
                {
                    float x = -9.2f + i * 2.63f;
                    s.Block(Paint.Glass, x, 0.9f + floor * 3.2f, -2.94f, 1.5f, 1.6f, 0.06f);
                    if (floor == 1) s.Block(Paint.White, x, 3.6f, -3f, 1.7f, 0.18f, 0.3f);
                }
            s.Block(Paint.White, 0f, 0f, -3.3f, 6.4f, 0.4f, 2.2f);
            for (int i = 0; i < 4; i++) s.Column(Paint.White, -2.7f + i * 1.8f, 0.4f, -3.9f, 0.22f, 0.22f, 5f, 8);
            s.Block(Paint.White, 0f, 5.4f, -3.4f, 6.6f, 2.2f, 1.7f);
            s.Sign(prop.Sign, 0f, 6.5f, -4.28f, 5.8f);
            Flag(-7f, -4f, 8.5f, false);
        }

        /// <summary>Drapeau orange, blanc, vert.</summary>
        void Flag(float x, float z, float height, bool isLeft)
        {
            s.Column(Paint.Grey, x, 0f, z, 0.07f, 0.04f, height, 6);
            float side = isLeft ? -1f : 1f;
            Paint[] bands = { Paint.Orange, Paint.White, Paint.Green };
            for (int i = 0; i < 3; i++) s.Box(bands[i], new Vector3(x + side * (0.4f + i * 0.65f), height - 0.75f, z), new Vector3(0.65f, 1.3f, 0.03f));
        }

        void DrawRoundabout(StreetProp prop)
        {
            s.Column(Paint.White, 0f, 0f, 0f, 5f, 5f, 0.3f, 20);
            s.Column(Paint.Leaf, 0f, 0.3f, 0f, 4.7f, 4.5f, 0.12f, 20);
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI / 5f;
                s.Dome(i % 2 == 0 ? Paint.Yellow : Paint.Red, Mathf.Cos(angle) * 3.9f, 0.4f, Mathf.Sin(angle) * 3.9f, 0.45f, 0.45f, 7);
            }
            // Trois lames qui montent ensemble.
            Paint[] blades = { Paint.Orange, Paint.White, Paint.Green };
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 2f * Mathf.PI / 3f + 0.5f;
                var foot = new Vector3(Mathf.Cos(angle) * 1.6f, 0.4f, Mathf.Sin(angle) * 1.6f);
                s.Beam(blades[i], foot, new Vector3(foot.x * 0.2f, 8.4f, foot.z * 0.2f), 0.9f, 0.3f);
            }
            float height = Sculptor.SignHeight(prop.Sign, 5.4f);
            for (int side = 0; side < 4; side++)
            {
                float yaw = side * 90f;
                Vector3 at = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.75f + height / 2f, -3f);
                s.Sign(prop.Sign, at.x, at.y, at.z, 5.4f, yaw);
            }
            s.Block(Paint.White, 0f, 0.4f, 0f, 5.9f, height + 0.4f, 5.9f);
        }

        void DrawMonument(StreetProp prop)
        {
            s.Block(Paint.Stone, 0f, 0f, 0f, 6f, 0.35f, 6f);
            s.Block(Paint.Concrete, 0f, 0.35f, 0f, 4.6f, 0.35f, 4.6f);
            foreach (float side in new[] { -1f, 1f }) s.Beam(Paint.White, new Vector3(side * 1.5f, 0.7f, 0f), new Vector3(side * 0.35f, 6.2f, 0f), 0.8f, 0.6f);
            s.Column(Paint.Orange, 0f, 5.6f, 0f, 0.3f, 1f, 0.9f, 10);
            s.Dome(Paint.Yellow, 0f, 6.5f, 0f, 1f, 1f, 10);
            if (prop.Sign == null) return;
            float height = Sculptor.SignHeight(prop.Sign, 4.6f);
            s.Block(Paint.White, 0f, 0.35f, -2.6f, 4.8f, height + 0.15f, 0.2f);
            s.Sign(prop.Sign, 0f, 0.42f + height / 2f, -2.72f, 4.6f);
        }

        /// <summary>Tour carrée à cinq étages, une galerie à chacun, petite lanterne.</summary>
        void DrawLighthouse(StreetProp prop)
        {
            for (int i = 0; i < 5; i++)
            {
                float y = i * 3.5f, width = 4.4f - i * 0.45f;
                s.Block(Paint.White, 0f, y, 0f, width, 3.5f, width);
                s.Block(i % 2 == 0 ? Paint.Red : Paint.Stone, 0f, y + 3.3f, 0f, width + 0.7f, 0.2f, width + 0.7f);
                foreach (float side in new[] { -1f, 1f })
                {
                    float rail = side * (width / 2f + 0.3f);
                    s.Block(Paint.DarkGrey, 0f, y + 4.1f, rail, width + 0.6f, 0.06f, 0.05f);
                    s.Block(Paint.DarkGrey, rail, y + 4.1f, 0f, 0.05f, 0.06f, width + 0.6f);
                    for (int k = 0; k < 5; k++)
                    {
                        float p = (k / 4f - 0.5f) * (width + 0.6f);
                        s.Block(Paint.DarkGrey, p, y + 3.5f, rail, 0.05f, 0.65f, 0.05f);
                        s.Block(Paint.DarkGrey, rail, y + 3.5f, p, 0.05f, 0.65f, 0.05f);
                    }
                    s.Block(Paint.Glass, 0f, y + 1.2f, side * (width / 2f + 0.01f), 0.6f, 1.1f, 0.05f);
                }
            }
            s.Block(Paint.DarkRed, 0f, 0f, -2.24f, 1f, 2.1f, 0.06f);
            s.Column(Paint.Lemon, 0f, 17.5f, 0f, 0.7f, 0.7f, 1.6f, 8);
            s.Column(Paint.DarkGrey, 0f, 19.1f, 0f, 0.95f, 0.1f, 0.9f, 8);
        }

        /// <summary>Le palais colonial : vérandas sur deux niveaux, persiennes, escalier à double volée.</summary>
        void DrawPalace(StreetProp prop)
        {
            s.Block(Paint.Cream, 0f, 0f, 1.6f, 22f, 9.4f, 7.4f);
            for (int floor = 0; floor < 2; floor++)
            {
                float y = floor * 4.7f;
                s.Block(Paint.White, 0f, y + 4.4f, -0.2f, 24f, 0.35f, 11f - floor * 0.4f);
                for (int i = 0; i < 11; i++)
                {
                    float x = -11.4f + i * 2.28f;
                    s.Block(Paint.White, x, y, -2.7f, 0.3f, 4.4f, 0.3f);
                    if (i == 10) continue;
                    s.Block(Paint.Teal, x + 1.14f, y + (floor == 0 ? 0.1f : 0.3f), -2.14f, 1.3f, 3f, 0.06f);
                    for (int k = 0; k < 6; k++) s.Block(Paint.DarkGreen, x + 1.14f, y + 0.5f + k * 0.45f, -2.19f, 1.1f, 0.06f, 0.03f);
                    if (floor == 1) s.Block(Paint.White, x + 1.14f, y + 1f, -2.7f, 2f, 0.1f, 0.1f);
                }
            }
            s.Gable(Paint.Rust, Paint.Cream, 0f, 9.75f, 0.6f, 24.6f, 10.4f, 3f);
            // Escalier à double volée : dix marches de chaque côté, palier au milieu.
            s.Block(Paint.Stone, 0f, 0f, -4f, 5f, 4.7f, 2.4f);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 10; i++) s.Block(i % 2 == 0 ? Paint.Stone : Paint.White, side * (2.75f + i * 0.45f), 0f, -4.3f, 0.45f, 4.7f - (i + 1) * 0.43f, 1.8f);
            Arch(Paint.DarkWood, 0f, -5.24f, 2f, 3.4f);
            for (int i = 0; i < 6; i++) s.Block(Paint.White, -2.4f + i * 0.96f, 4.7f, -5.1f, 0.12f, 0.9f, 0.12f);
            s.Block(Paint.White, 0f, 5.55f, -5.1f, 5f, 0.12f, 0.2f);
            s.Sign(prop.Sign, 0f, 4.1f, -5.27f, 4.4f);
        }

        /// <summary>La grande coque blanche au bord de l'eau, sa scène et ses projecteurs.</summary>
        void DrawStage(StreetProp prop)
        {
            s.Block(Paint.Beige, 0f, -0.5f, 0.5f, 18f, 1.6f, 11f);
            s.Block(Paint.Navy, 0f, 1.1f, 5.4f, 16f, 5f, 0.4f);
            // Voûte tendue, de gauche à droite.
            const int steps = 10;
            for (int i = 0; i < steps; i++)
            {
                float a0 = Mathf.PI * i / steps, a1 = Mathf.PI * (i + 1) / steps;
                Vector3 P(float a, float z, float grow) => new Vector3(-Mathf.Cos(a) * 8.8f, 1f + Mathf.Sin(a) * (7f + grow), z);
                Vector3 f0 = P(a0, -6f, 2.4f), f1 = P(a1, -6f, 2.4f), b0 = P(a0, 5.8f, 0f), b1 = P(a1, 5.8f, 0f);
                s.Face(i % 2 == 0 ? Paint.White : Paint.Cream, f0, b0, b1, f1);
                s.Face(Paint.Stone, f1, b1, b0, f0);
                s.Beam(Paint.DarkGrey, f0, f1, 0.25f, 0.25f);
            }
            for (int i = 0; i < 7; i++) s.Box(Clothes[i % Clothes.Length], new Vector3(-4.5f + i * 1.5f, 8f, -4.5f), new Vector3(0.5f, 0.6f, 0.5f));
            foreach (float side in new[] { -6.4f, 6.4f }) s.Block(Paint.Black, side, 1.1f, -3.6f, 1.6f, 3f, 1.4f);
            s.Block(Paint.White, 0f, 0f, -5.1f, 9f, 1f, 0.1f);
            s.Sign(prop.Sign, 0f, 5.2f, 5.15f, 11f);
        }

        /// <summary>La chapelle du village : rose pâle, fronton à redents, porche à colonnes.</summary>
        void DrawChapel(StreetProp prop)
        {
            s.Block(Paint.Pink, 0f, 0f, 0.8f, 7.6f, 6f, 11f);
            s.Gable(Paint.Rust, Paint.Pink, 0f, 6f, 0.9f, 7.6f, 11f, 1.2f);
            s.Block(Paint.Pink, 0f, 6f, -4.6f, 6.4f, 1.7f, 0.5f);
            s.Block(Paint.Pink, 0f, 7.7f, -4.6f, 4f, 1.4f, 0.5f);
            s.Block(Paint.Red, 0f, 5.9f, -4.7f, 8f, 0.25f, 0.8f);
            s.Block(Paint.Red, 0f, 7.6f, -4.7f, 6.7f, 0.2f, 0.7f);
            s.Block(Paint.Red, 0f, 9.1f, -4.7f, 4.3f, 0.2f, 0.7f);
            s.Block(Paint.DarkRed, 0f, 9.3f, -4.6f, 0.22f, 2.2f, 0.22f);
            s.Block(Paint.DarkRed, 0f, 10.5f, -4.6f, 1.2f, 0.22f, 0.22f);
            s.Block(Paint.White, 0f, 3.6f, -5.5f, 6f, 0.4f, 1.8f);
            foreach (float x in new[] { -2.7f, -1.1f, 1.1f, 2.7f }) s.Column(Paint.White, x, 0f, -6.2f, 0.2f, 0.2f, 3.6f, 8);
            Arch(Paint.DarkWood, 0f, -4.74f, 1.7f, 3.1f);
            foreach (float x in new[] { -2.6f, 2.6f }) Arch(Paint.Glass, x, -4.74f, 1.1f, 2.7f);
            foreach (float side in new[] { -3.82f, 3.82f })
                for (int i = 0; i < 4; i++) s.Block(Paint.Glass, side, 1.8f, -2.5f + i * 2.4f, 0.05f, 2.2f, 0.8f);
        }

        void DrawStation(StreetProp prop)
        {
            s.Block(Paint.Concrete, 0f, 0f, 0f, 12f, 0.12f, 9f);
            foreach (float x in new[] { -3.4f, 3.4f })
            {
                s.Block(Paint.White, x, 0f, -1.8f, 0.5f, 4.2f, 0.5f);
                s.Block(Paint.Stone, x, 0.1f, -1.8f, 1.2f, 0.25f, 3.2f);
                foreach (float z in new[] { -2.9f, -0.7f })
                {
                    s.Block(Paint.Red, x, 0.35f, z, 0.6f, 1.4f, 0.45f);
                    s.Block(Paint.Black, x, 1.2f, z - 0.24f, 0.4f, 0.35f, 0.03f);
                }
            }
            s.Block(Paint.White, 0f, 4.2f, -1.6f, 12f, 0.7f, 5.8f);
            s.Block(Paint.Red, 0f, 4.2f, -4.52f, 12f, 0.25f, 0.06f);
            s.Sign(prop.Sign, 0f, 4.7f, -4.58f, 4.4f);
            s.Block(Paint.Cream, 0f, 0f, 3.3f, 11f, 3.4f, 2.4f);
            s.Block(Paint.Glass, 0f, 0.5f, 2.08f, 8f, 2f, 0.06f);
        }

        /// <summary>Le pont à haubans : tablier courbe, pylône en A renversé, nappe de câbles.</summary>
        void DrawCableBridge(StreetProp prop)
        {
            float Deck(float x) => 6.5f + 3f * (1f - x * x / 3025f);
            for (int i = 0; i < 11; i++)
            {
                float x0 = -55f + i * 10f, x1 = x0 + 10f;
                s.Beam(Paint.White, new Vector3(x0, Deck(x0), 0f), new Vector3(x1, Deck(x1), 0f), 8f, 1.1f);
                if (i % 2 == 0 && Mathf.Abs(x0 - 10f) > 14f) s.Block(Paint.Concrete, x0, -1f, 0f, 1.6f, Deck(x0) + 0.6f, 4f);
            }
            Vector3 fork = new Vector3(10f, 25f, 0f), top = new Vector3(8f, 42f, 0f);
            foreach (float side in new[] { -1f, 1f }) s.Beam(Paint.White, new Vector3(13f, -1f, side * 7f), fork + new Vector3(0f, 0f, side * 0.7f), 1.9f, 2.2f);
            s.Beam(Paint.White, fork, top, 2.2f, 2.4f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 anchor = Vector3.Lerp(fork, top, 0.15f + i * 0.1f);
                float x = 1f - i * 4.6f;
                s.Beam(Paint.Stone, anchor, new Vector3(x, Deck(x) + 0.5f, 0f), 0.22f, 0.22f);
                float back = 19f + i * 2.4f;
                s.Beam(Paint.Stone, anchor, new Vector3(back, Deck(back) + 0.5f, 0f), 0.22f, 0.22f);
            }
        }

        void DrawBridge(StreetProp prop)
        {
            s.Block(Paint.Concrete, 0f, 5.4f, 0f, 110f, 1.2f, 9f);
            foreach (float side in new[] { -4.4f, 4.4f }) s.Block(Paint.White, 0f, 6.6f, side, 110f, 0.9f, 0.2f);
            for (int i = 0; i < 9; i++)
            {
                float x = -48f + i * 12f;
                s.Block(Paint.Concrete, x, -1f, 0f, 1.6f, 6.4f, 7f);
                s.Block(Paint.Stone, x, 4.6f, 0f, 4f, 0.8f, 8f);
            }
        }

        // ---------------------------------------------------------------- Horizon : quelques faces seulement

        void DrawFarBlock(StreetProp prop)
        {
            int floors = 3 + seed % 3;
            s.Block(Pick(Pastels), 0f, 0f, 0f, 11f, floors * 2.9f, 7f);
            for (int i = 0; i < floors; i++)
            {
                s.Block(Paint.DarkGrey, 0f, i * 2.9f + 1f, 0f, 9.6f, 1.2f, 7.1f);
                s.Block(Paint.Concrete, 0f, i * 2.9f + 2.7f, -0.3f, 11.4f, 0.3f, 7.8f);
            }
        }

        void DrawFarHouse(StreetProp prop)
        {
            s.Block(Pick(Pastels), 0f, 0f, 0f, 9.4f, 2.5f, 6f);
            s.Gable(seed % 2 == 0 ? Paint.Rust : Paint.Tin, Paint.Stone, 0f, 2.5f, 0f, 10f, 7f, 1.1f);
        }

        void DrawFarVilla(StreetProp prop)
        {
            s.Block(Paint.White, 0f, 0f, 0f, 9f, 5f, 7f);
            s.Block(Paint.Glass, 0f, 1f, 0f, 7f, 1.2f, 7.1f);
            s.Block(Paint.Glass, 0f, 3.4f, 0f, 7f, 1.1f, 7.1f);
            s.Gable(Paint.Rust, Paint.White, 0f, 5f, 0f, 10f, 8f, 1.8f);
        }

        void DrawFarTree(StreetProp prop)
        {
            float size = 0.8f + seed % 5 * 0.12f;
            s.Column(Paint.Bark, 0f, 0f, 0f, 0.4f, 0.3f, 4f * size, 5);
            s.Dome(seed % 2 == 0 ? Paint.DarkGreen : Paint.Leaf, 0f, 2.6f * size, 0f, 3.6f * size, 5.5f * size, 7);
            s.Dome(Paint.Leaf, 2.2f * size, 2f * size, 1f, 2.6f * size, 3.6f * size, 6);
        }

        void DrawFarTower(StreetProp prop)
        {
            float height = 28f + seed % 5 * 5f;
            s.Block(Pick(new[] { Paint.LightGlass, Paint.Glass, Paint.Bronze }), 0f, 0f, 0f, 12f, height, 12f);
            for (float y = 3f; y < height; y += 4f) s.Block(Pick(new[] { Paint.White, Paint.Stone, Paint.Copper }), 0f, y, 0f, 12.3f, 1f, 12.3f);
        }
    }
}
