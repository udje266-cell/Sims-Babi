using System;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Ce que chaque patron ajoute devant un commerce tout fait : son panneau, ses couleurs, ses plantes, ses parasols, ses guirlandes.
    /// Les dix commerces ont chacun un seul bâtiment ; sans cela, deux patrons du même métier auraient la même devanture.
    /// </summary>
    public sealed partial class Premises
    {
        /// <summary>La place d'un commerce tout fait.</summary>
        public const float TradeWidth = 10f, TradeDepth = 8f;

        /// <summary>La couleur des logos que porte le panneau de ce patron, et la teinte légère donnée à tout le bâtiment (0xRRVVBB).</summary>
        public byte Logo { get; }
        public int Tint { get; }

        static readonly int[] Tints = { 0xFFFFFF, 0xFFE9CF, 0xD9ECFF, 0xFFDAD6, 0xDDF6DF, 0xEFE0FF, 0xFFF6BF, 0xD5D9DF };

        /// <param name="ownerId">Le joueur : sa devanture est la même à chaque visite.</param>
        /// <param name="level">1 à 3 : plus il est grand, plus la devanture est soignée.</param>
        public Premises(string ownerId, string kindId, int level)
        {
            kind = kindId;
            this.level = Math.Max(1, Math.Min(level, Business.MaxLevel));
            dice = SeedOf(ownerId + kindId);
            int color = Roll(Accents.Length);
            accent = Accents[color];
            Logo = (byte)(Roll(8) * Company.LogoColors + color);
            Tint = Tints[Roll(Tints.Length)];
            wall = Walls[Roll(Walls.Length)];
            plants = Roll(4);
            trim = White;
            int border = Roll(4), garland = Roll(3);
            bool isLeft = Roll(2) == 0;
            float front = -TradeDepth / 2f + 0.25f, half = TradeWidth / 2f - 0.3f, side = isLeft ? -1f : 1f;
            Totem(side * (half - 1.15f), front);
            Border(border, front, half, side);
            Shrub(-side * half, 0.06f, front + 0.1f, 0.8f);
            if (this.level > 1)
            {
                Garland(garland, front, half);
                Shrub(-side * (half - 1f), 0.06f, front + 0.1f, 0.65f);
            }
            if (this.level > 2)
            {
                Flag(-side * (half + 0.1f), front - 0.1f);
                Flag(-side * (half - 1.9f), front - 0.1f);
            }
            foreach (Piece piece in pieces) Top = Math.Max(Top, piece.Kind == Piece.Shape.Box ? piece.A.Y + piece.B.Y / 2f : Math.Max(piece.A.Y, piece.B.Y));
        }

        /// <summary>Le panneau au nom du patron, sur deux poteaux.</summary>
        void Totem(float x, float z)
        {
            float bottom = 1.5f + Roll(3) * 0.35f;
            for (int i = -1; i <= 1; i += 2) Pole(Dark, x + i * 0.95f, z, 0f, bottom + 0.75f, 0.05f);
            Block(Mix(accent, 0x000000, 0.25f), x, bottom + 0.66f, z, 2.2f, 0.1f, 0.14f);
            SignX = x;
            Sign = (bottom, z - 0.06f, 2.1f, 0.62f);
        }

        /// <summary>Où se trouve le panneau le long de la façade ; 0, au milieu, pour une entreprise jouée.</summary>
        public float SignX { get; private set; }

        /// <summary>Le bord de la parcelle, en laissant l'entrée libre.</summary>
        void Border(int kind, float z, float half, float side)
        {
            for (int i = 0; i < 4; i++)
            {
                // De petits morceaux de chaque côté : on entre par le milieu.
                float x = (i < 2 ? -1f : 1f) * (half - 0.35f - i % 2 * 0.95f);
                if (kind == 0) Block(i % 2 == 0 ? accent : White, x, 0f, z + 0.15f, 0.9f, 0.45f, 0.22f);
                else if (kind == 1)
                {
                    Block(wall, x, 0f, z + 0.15f, 0.92f, 0.5f, 0.2f);
                    Block(accent, x, 0.5f, z + 0.15f, 0.95f, 0.08f, 0.26f);
                }
                else if (kind == 2)
                {
                    Block(Wood, x, 0f, z + 0.15f, 0.85f, 0.32f, 0.36f);
                    for (int j = -1; j <= 1; j++) Pole(Leaf, x + j * 0.26f, z + 0.15f, 0.32f, 0.34f, 0.16f, 0.04f, 7);
                }
                else
                {
                    Pole(White, x, z + 0.15f, 0f, 0.8f, 0.05f);
                    Tube(accent, x - 0.45f, 0.7f, z + 0.15f, x + 0.45f, 0.7f, z + 0.15f, 0.035f);
                    Tube(accent, x - 0.45f, 0.4f, z + 0.15f, x + 0.45f, 0.4f, z + 0.15f, 0.035f);
                }
            }
        }

        /// <summary>Fanions, lampions ou ampoules tendus au-dessus de l'entrée.</summary>
        void Garland(int kind, float z, float half)
        {
            const float height = 3.5f;
            const int count = 15;
            foreach (float x in new[] { -half, half }) Pole(Dark, x, z, 0f, height, 0.05f);
            float HeightAt(float part) => height - 0.1f - 0.9f * 4f * part * (1f - part);
            for (int i = 0; i < count; i++)
            {
                float from = i / (float)count, to = (i + 1f) / count, x = -half + 2f * half * from, next = -half + 2f * half * to, y = HeightAt(from), y2 = HeightAt(to);
                Tube(Dark, x, y, z, next, y2, z, 0.015f, sides: 4);
                int color = i % 3 == 0 ? accent : i % 3 == 1 ? White : Gold;
                if (kind == 0) Face(color, new P3(x + 0.06f, y, z), new P3(next - 0.06f, y2, z), new P3((x + next) / 2f, Math.Min(y, y2) - 0.36f, z), new P3((x + next) / 2f, Math.Min(y, y2) - 0.36f, z));
                else if (kind == 1) Pole(color, x + 0.3f, z, (y + y2) / 2f - 0.34f, 0.3f, 0.14f, 0.1f, 8);
                else Pole(Lit, x + 0.3f, z, (y + y2) / 2f - 0.16f, 0.13f, 0.06f, 0.04f, 6);
            }
        }

        void Flag(float x, float z)
        {
            Pole(Steel, x, z, 0f, 4.4f, 0.04f);
            Block(accent, x + 0.38f, 2.7f, z, 0.68f, 1.6f, 0.03f);
            Block(White, x + 0.38f, 3.3f, z, 0.7f, 0.25f, 0.035f);
        }
    }
}
