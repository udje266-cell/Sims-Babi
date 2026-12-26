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
            Model(prop.Sign == "galaxie_yop" ? "centre_commercial_violet" : prop.Sign == "la_plasse" ? "centre_commercial_rouge" : "centre_commercial_vert");
            s.Sign(prop.Sign, 0f, 10f, -6.85f, 7.6f);
        }

        /// <summary>Murs beiges crénelés, grand dôme bleu, minaret unique.</summary>
        void DrawMosque(StreetProp prop) => Model("mosquee");

        /// <summary>Style marocain : minaret carré ouvragé, tuiles vertes.</summary>
        void DrawSquareMosque(StreetProp prop) => Model("mosquee_carree");

        /// <summary>La nef en voile qui monte, tirée par les haubans d'une croix géante aux allures de personnage.</summary>
        void DrawCathedral(StreetProp prop) => Model("cathedrale");

        /// <summary>Gradins de béton et brise-soleil qui se resserrent, nervures jusqu'au bloc du sommet.</summary>
        void DrawPyramid(StreetProp prop)
        {
            Model("pyramide");
            s.Sign(prop.Sign, 0f, 3.8f, -12.95f, 8f);
        }

        void DrawCopperTower(StreetProp prop)
        {
            Model($"tour_cuivre_{seed % 2}");
            if (prop.Sign == null) return;
            s.Block(Paint.White, 0f, 3.1f, -7.7f, 8.4f, 1.6f, 0.2f);
            s.Sign(prop.Sign, 0f, 3.9f, -7.82f, 6.2f);
        }

        /// <summary>Une tour blanche élancée, une barre plus basse, un socle et un pavillon au toit conique.</summary>
        void DrawHotel(StreetProp prop)
        {
            Model("hotel");
            s.Sign(prop.Sign, 0f, 6.1f, -6.45f, 9f);
        }

        void DrawUniversity(StreetProp prop)
        {
            Model("universite");
            s.Sign(prop.Sign, 0f, 7.9f, -2.45f, 7.6f);
        }

        void DrawTownHall(StreetProp prop)
        {
            Model("mairie");
            s.Sign(prop.Sign, 0f, 6.5f, -4.28f, 5.8f);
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
        void DrawLighthouse(StreetProp prop) => Model("phare");

        /// <summary>Le palais colonial : vérandas sur deux niveaux, persiennes, escalier à double volée.</summary>
        void DrawPalace(StreetProp prop)
        {
            Model("palais");
            s.Block(Paint.White, 0f, 4.2f, -5.8f, 5f, 0.95f, 0.12f);
            s.Sign(prop.Sign, 0f, 4.67f, -5.88f, 4.8f);
        }

        /// <summary>La grande coque blanche au bord de l'eau, sa scène et ses projecteurs.</summary>
        void DrawStage(StreetProp prop)
        {
            Model("scene");
            s.Sign(prop.Sign, 0f, 5.2f, 4.93f, 11f);
        }

        /// <summary>La chapelle du village : rose pâle, fronton à redents, porche à colonnes.</summary>
        void DrawChapel(StreetProp prop) => Model("chapelle");

        void DrawStation(StreetProp prop)
        {
            Model("station");
            s.Sign(prop.Sign, 0f, 4.62f, -4.58f, 4.4f);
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
