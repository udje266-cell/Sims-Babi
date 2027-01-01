using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Un morceau de bâtiment : une boîte (A = centre, B = taille), un tube (A et B = ses bouts, puis ses deux rayons), ou un pan à quatre coins.</summary>
    public readonly struct Piece
    {
        public enum Shape : byte { Box, Tube, Face }
        public readonly Shape Kind;

        /// <summary>0xRRVVBB.</summary>
        public readonly int Color;
        public readonly P3 A, B, C, D;
        public readonly float Radius, End;
        public readonly int Sides;

        Piece(Shape kind, int color, P3 a, P3 b, P3 c, P3 d, float radius, float end, int sides) { Kind = kind; Color = color; A = a; B = b; C = c; D = d; Radius = radius; End = end; Sides = sides; }
        public static Piece Box(int color, P3 center, P3 size) => new Piece(Shape.Box, color, center, size, default, default, 0f, 0f, 0);
        public static Piece Tube(int color, P3 from, P3 to, float radius, float end, int sides) => new Piece(Shape.Tube, color, from, to, default, default, radius, end, sides);

        /// <summary>Visible des deux côtés.</summary>
        public static Piece Face(int color, P3 a, P3 b, P3 c, P3 d) => new Piece(Shape.Face, color, a, b, c, d, 0f, 0f, 0);
    }

    /// <summary>Un point en mètres : x le long de la façade, y vers le haut, z vers le fond. La rue est du côté des z négatifs.</summary>
    public readonly struct P3
    {
        public readonly float X, Y, Z;
        public P3(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    /// <summary>
    /// Le bâtiment d'une entreprise, dessiné par calcul. Demandé par le créateur : deux patrons n'ont jamais le même.
    /// Le patron choisit l'architecture, les murs et sa couleur ; le reste (fenêtres, balcons, toit, auvent, côté de la porte, plantes) vient de l'identifiant de l'entreprise, toujours pareil pour elle.
    /// Les masses des hôtels suivent des plans d'hôtels des années 1920 du domaine public : voir Docs/BUSINESS.md.
    /// </summary>
    public sealed partial class Premises
    {
        public static readonly string[] Styles = { "Moderne", "Colonial", "Sahel", "Verre", "Cubes", "Jardin", "Brique", "Art déco" };
        public static readonly string[] WallNames = { "Blanc", "Crème", "Sable", "Ocre", "Terre cuite", "Rose", "Vert d'eau", "Bleu ciel", "Gris", "Anthracite" };
        public static readonly int[] Walls = { 0xF0EEE8, 0xEBDFC2, 0xD9C29A, 0xD39A57, 0xB9603D, 0xE3A99D, 0xA9CDB9, 0xA9C6DC, 0xA9ABAE, 0x4C5158 };

        /// <summary>Les mêmes huit couleurs que les logos (CompanyLogo.Colors).</summary>
        public static readonly int[] Accents = { 0x1F4FB8, 0x146E42, 0xB82929, 0xBA4F0A, 0x6B389E, 0x0A666E, 0xB32669, 0x5C3B24 };

        /// <summary>L'architecture et les murs tiennent dans un octet.</summary>
        public static byte Encode(int style, int wall) => (byte)(style * 16 + wall);
        public static int StyleOf(byte paint) => Math.Min(paint / 16, Styles.Length - 1);
        public static int WallOf(byte paint) => Math.Min(paint % 16, Walls.Length - 1);
        public static bool IsPaint(int paint) => paint >= 0 && paint / 16 < Styles.Length && paint % 16 < Walls.Length;

        /// <summary>Pour qui n'a rien choisi : chaque entreprise a déjà le sien.</summary>
        public static byte PaintOf(string companyId)
        {
            uint seed = SeedOf(companyId);
            return Encode((int)(seed % (uint)Styles.Length), (int)(seed / 31 % (uint)Walls.Length));
        }

        const int White = 0xF3F1EC, Glass = 0x54788A, Shine = 0x8FB4C2, Lit = 0xF6DE9A, Slab = 0xB4B1AA, Dark = 0x33373D, Wood = 0x7A4B28, LightWood = 0xB98A55, Leaf = 0x3E7B3A, Thatch = 0xC2A05E, Gold = 0xD9B45A, Steel = 0x9CA2A8,
            Pool = 0x4FB6CE, Brick = 0xA24E33, Tile = 0xA9482C;

        readonly List<Piece> pieces = new List<Piece>();
        readonly int wall, accent, style, level, trim;
        readonly string kind;
        readonly CompanyStage stage;
        uint dice;

        /// <summary>Ce qui distingue deux bâtiments de même architecture.</summary>
        readonly int balconies, roof, awning, door, plants;
        readonly float glazing;

        public IReadOnlyList<Piece> Pieces => pieces;

        /// <summary>Où se pose l'enseigne du joueur : bas, avancée, largeur et hauteur.</summary>
        public (float Bottom, float Z, float Width, float Height) Sign { get; private set; }

        /// <summary>Le point le plus haut.</summary>
        public float Top { get; private set; }

        public Premises(CompanyKind kind, int level, byte paint, byte logo, string companyId)
        {
            Logo = logo;
            Tint = 0xFFFFFF;
            this.kind = kind.Id;
            this.level = Math.Max(1, Math.Min(level, kind.Stages.Length));
            stage = kind.At(this.level);
            style = StyleOf(paint);
            wall = Walls[WallOf(paint)];
            accent = Accents[logo % Company.LogoColors % Accents.Length];
            dice = SeedOf(companyId);
            balconies = Roll(4);
            roof = Roll(5);
            awning = Roll(4);
            door = Roll(3) - 1;
            plants = Roll(4);
            glazing = 0.5f + Roll(5) * 0.05f;
            trim = new[] { White, Mix(wall, 0x000000, 0.25f), accent, Mix(wall, 0xFFFFFF, 0.5f) }[Roll(4)];
            if (kind.Id == CompanyKind.HotelId) Hotel();
            else if (this.level == 1) Stall();
            else Shop();
            foreach (Piece piece in pieces) Top = Math.Max(Top, piece.Kind == Piece.Shape.Box ? piece.A.Y + piece.B.Y / 2f : Math.Max(piece.A.Y, piece.B.Y));
        }

        /// <summary>Calcul maison : GetHashCode change d'un appareil à l'autre.</summary>
        internal static uint SeedOf(string text)
        {
            uint seed = 2166136261;
            foreach (char letter in text) seed = (seed ^ letter) * 16777619;
            return seed ^ seed >> 15;
        }

        int Roll(int sides)
        {
            dice = dice * 1664525 + 1013904223;
            return (int)((dice >> 16) % (uint)sides);
        }

        static int Mix(int a, int b, float part)
        {
            int Blend(int shift) => (int)((a >> shift & 255) * (1f - part) + (b >> shift & 255) * part + 0.5f) << shift;
            return Blend(16) | Blend(8) | Blend(0);
        }

        // ---------------------------------------------------------------- Les outils

        /// <summary>Une boîte posée à cette hauteur, centrée en x et z.</summary>
        void Block(int color, float x, float y, float z, float w, float h, float d) => pieces.Add(Piece.Box(color, new P3(x, y + h / 2f, z), new P3(w, h, d)));
        void Tube(int color, float x, float y, float z, float x2, float y2, float z2, float radius, float end = -1f, int sides = 10) => pieces.Add(Piece.Tube(color, new P3(x, y, z), new P3(x2, y2, z2), radius, end < 0f ? radius : end, sides));
        void Pole(int color, float x, float z, float y, float height, float radius, float end = -1f, int sides = 10) => Tube(color, x, y, z, x, y + height, z, radius, end, sides);
        void Face(int color, P3 a, P3 b, P3 c, P3 d) => pieces.Add(Piece.Face(color, a, b, c, d));

        /// <summary>Une fenêtre en façade : cadre, vitre, reflet, parfois la lumière allumée.</summary>
        void Window(float x, float y, float z, float w, float h, int frame, bool isLit = false)
        {
            Block(frame, x, y - 0.07f, z, w + 0.14f, h + 0.14f, 0.08f);
            Block(isLit ? Lit : Glass, x, y, z - 0.03f, w, h, 0.08f);
            if (!isLit && w > 0.7f) Block(Shine, x - w * 0.28f, y + h * 0.12f, z - 0.045f, w * 0.09f, h * 0.76f, 0.08f);
            if (style == 6 || style == 1) ArchOver(x, y + h, z, w, frame);
        }

        /// <summary>Un linteau cintré au-dessus d'une ouverture.</summary>
        void ArchOver(float x, float y, float z, float w, int color)
        {
            Block(color, x, y + 0.05f, z - 0.01f, w * 0.82f, 0.12f, 0.1f);
            Block(color, x, y + 0.15f, z - 0.01f, w * 0.5f, 0.1f, 0.1f);
        }

        void SideWindow(float x, float y, float z, float w, float h, int frame, int side, bool isLit = false)
        {
            Block(frame, x, y - 0.07f, z, 0.08f, h + 0.14f, w + 0.14f);
            Block(isLit ? Lit : Glass, x + 0.03f * side, y, z, 0.08f, h, w);
        }

        void Shrub(float x, float y, float z, float size)
        {
            switch (plants)
            {
                case 0:
                    Block(Slab, x, y, z, size * 0.7f, size * 0.55f, size * 0.7f);
                    Pole(Leaf, x, z, y + size * 0.55f, size * 1.3f, size * 0.42f, 0.03f, 8);
                    break;
                case 1:
                    Pole(Tile, x, z, y, size * 0.6f, size * 0.26f, size * 0.38f, 10);
                    Pole(Leaf, x, z, y + size * 0.6f, size * 0.4f, size * 0.3f, size * 0.5f, 9);
                    Pole(Leaf, x, z, y + size, size * 0.4f, size * 0.5f, size * 0.15f, 9);
                    break;
                case 2:
                    Pole(Dark, x, z, y, size * 0.5f, size * 0.34f, size * 0.34f, 8);
                    Pole(Wood, x, z, y + size * 0.5f, size * 1.1f, size * 0.07f, size * 0.05f, 6);
                    for (int i = 0; i < 6; i++)
                    {
                        double angle = i * Math.PI / 3.0;
                        Tube(Leaf, x, y + size * 1.6f, z, x + (float)Math.Cos(angle) * size * 0.8f, y + size * 1.35f, z + (float)Math.Sin(angle) * size * 0.8f, size * 0.12f, 0.02f, 5);
                    }
                    break;
                default:
                    Block(accent, x, y, z, size * 1.5f, size * 0.45f, size * 0.5f);
                    for (int i = -1; i <= 1; i++) Pole(i == 0 ? 0xD65A7A : Leaf, x + i * size * 0.45f, z, y + size * 0.45f, size * 0.5f, size * 0.24f, size * 0.1f, 7);
                    break;
            }
        }

        /// <summary>Un garde-corps devant une fenêtre ou le long d'un étage.</summary>
        void Balcony(float x, float y, float z, float w, int look)
        {
            Block(Slab, x, y, z - 0.33f, w, 0.1f, 0.66f);
            if (look == 0) Block(Shine, x, y + 0.1f, z - 0.63f, w, 0.85f, 0.04f);
            else if (look == 1)
            {
                Block(Dark, x, y + 0.92f, z - 0.63f, w, 0.05f, 0.05f);
                int bars = Math.Max(3, (int)(w / 0.45f));
                for (int i = 0; i <= bars; i++) Block(Dark, x - w / 2f + w * i / bars, y + 0.1f, z - 0.63f, 0.035f, 0.84f, 0.035f);
            }
            else if (look == 2) Block(trim, x, y + 0.1f, z - 0.63f, w, 0.8f, 0.09f);
            else
            {
                Block(Wood, x, y + 0.1f, z - 0.63f, w, 0.3f, 0.3f);
                for (float at = -w / 2f + 0.2f; at < w / 2f; at += 0.5f) Pole(Leaf, x + at, z - 0.63f, y + 0.38f, 0.42f, 0.22f, 0.06f, 6);
            }
        }

        /// <summary>L'auvent au-dessus de la vitrine : rayé, plat, en capote ou en tuiles.</summary>
        void Awning(float x, float y, float z, float w, float reach)
        {
            int light = style == 2 ? 0xE9D9B5 : White;
            if (style == 5 || awning == 3 && style == 1)
            {
                int cover = style == 5 ? Thatch : Tile;
                Face(cover, new P3(x - w / 2f, y - 0.5f, z - reach), new P3(x + w / 2f, y - 0.5f, z - reach), new P3(x + w / 2f, y, z), new P3(x - w / 2f, y, z));
                Block(Mix(cover, 0, 0.2f), x, y - 0.62f, z - reach, w, 0.13f, 0.08f);
            }
            else if (awning == 1 || style == 3)
            {
                Block(accent, x, y - 0.14f, z - reach / 2f, w, 0.14f, reach);
                for (int side = -1; side <= 1; side += 2) Tube(Dark, x + side * w * 0.42f, y + 0.55f, z, x + side * w * 0.42f, y, z - reach + 0.1f, 0.025f, sides: 5);
            }
            else
            {
                int stripes = Math.Max(5, (int)(w / (awning == 2 ? 1.1f : 0.6f)) | 1);
                float each = w / stripes, drop = awning == 2 ? 0.6f : 0.4f;
                for (int i = 0; i < stripes; i++)
                {
                    int color = i % 2 == 0 ? accent : light;
                    float left = x - w / 2f + i * each, right = left + each;
                    if (awning == 2)
                    {
                        float mid = z - reach * 0.72f, middle = y - drop * 0.35f;
                        Face(color, new P3(left, middle, mid), new P3(right, middle, mid), new P3(right, y, z), new P3(left, y, z));
                        Face(color, new P3(left, y - drop, z - reach), new P3(right, y - drop, z - reach), new P3(right, middle, mid), new P3(left, middle, mid));
                    }
                    else Face(color, new P3(left, y - drop, z - reach), new P3(right, y - drop, z - reach), new P3(right, y, z), new P3(left, y, z));
                    Block(color, (left + right) / 2f, y - drop - 0.2f, z - reach, each, 0.21f, 0.03f);
                }
            }
        }

        /// <summary>Un toit à deux pans, le faîte le long de la façade.</summary>
        void Gable(int color, float x, float y, float z, float w, float d, float rise)
        {
            float l = x - w / 2f, r = x + w / 2f, f = z - d / 2f, b = z + d / 2f;
            Face(color, new P3(l, y, f), new P3(r, y, f), new P3(r, y + rise, z), new P3(l, y + rise, z));
            Face(color, new P3(r, y, b), new P3(l, y, b), new P3(l, y + rise, z), new P3(r, y + rise, z));
            int end = Mix(wall, 0, 0.08f);
            Face(end, new P3(l + 0.3f, y, b - 0.3f), new P3(l + 0.3f, y, f + 0.3f), new P3(l + 0.3f, y + rise - 0.1f, z), new P3(l + 0.3f, y + rise - 0.1f, z));
            Face(end, new P3(r - 0.3f, y, f + 0.3f), new P3(r - 0.3f, y, b - 0.3f), new P3(r - 0.3f, y + rise - 0.1f, z), new P3(r - 0.3f, y + rise - 0.1f, z));
            Block(Mix(color, 0, 0.2f), x, y + rise - 0.05f, z, w, 0.14f, 0.22f);
        }

        /// <summary>Un toit à quatre pans.</summary>
        void Hip(int color, float x, float y, float z, float w, float d, float rise, float flat)
        {
            float l = x - w / 2f, r = x + w / 2f, f = z - d / 2f, b = z + d / 2f, tw = w * flat / 2f, td = d * flat * 0.5f;
            P3 a = new P3(x - tw, y + rise, z - td), c = new P3(x + tw, y + rise, z - td), e = new P3(x + tw, y + rise, z + td), g = new P3(x - tw, y + rise, z + td);
            Face(color, new P3(l, y, f), new P3(r, y, f), c, a);
            Face(color, new P3(r, y, f), new P3(r, y, b), e, c);
            Face(color, new P3(r, y, b), new P3(l, y, b), g, e);
            Face(color, new P3(l, y, b), new P3(l, y, f), a, g);
            Face(color, a, c, e, g);
        }

        void Parapet(float x, float y, float z, float w, float d, float height, int color)
        {
            Block(Slab, x, y, z, w, 0.1f, d);
            Block(color, x, y, z - d / 2f + 0.08f, w, height, 0.16f);
            Block(color, x, y, z + d / 2f - 0.08f, w, height, 0.16f);
            Block(color, x - w / 2f + 0.08f, y, z, 0.16f, height, d - 0.3f);
            Block(color, x + w / 2f - 0.08f, y, z, 0.16f, height, d - 0.3f);
        }

        /// <summary>Ce que l'on voit sur un toit plat : réservoir, panneaux solaires, pergola, jardin ou parasols.</summary>
        void RoofTop(float x, float y, float z, float w, float d)
        {
            switch (roof)
            {
                case 0:
                    Pole(White, x + w * 0.28f, z + d * 0.15f, y, 1.5f, 0.65f, 0.65f, 14);
                    Pole(Steel, x + w * 0.28f, z + d * 0.15f, y + 1.5f, 0.2f, 0.65f, 0.1f, 14);
                    break;
                case 1:
                    for (int i = 0; i < 3; i++)
                    {
                        float at = x - w * 0.3f + i * w * 0.3f;
                        Face(0x243A63, new P3(at - w * 0.12f, y + 0.25f, z - d * 0.22f), new P3(at + w * 0.12f, y + 0.25f, z - d * 0.22f), new P3(at + w * 0.12f, y + 1f, z + d * 0.18f), new P3(at - w * 0.12f, y + 1f, z + d * 0.18f));
                        Block(Steel, at, y, z + d * 0.14f, 0.08f, 0.95f, 0.08f);
                    }
                    break;
                case 2:
                    for (int side = -1; side <= 1; side += 2)
                        foreach (float deep in new[] { -0.28f, 0.1f }) Block(Wood, x + side * w * 0.3f, y, z + d * deep, 0.13f, 2.1f, 0.13f);
                    for (int i = 0; i < 7; i++) Block(LightWood, x - w * 0.33f + i * w * 0.11f, y + 2.1f, z - d * 0.09f, 0.1f, 0.12f, d * 0.5f);
                    break;
                case 3:
                    for (int i = 0; i < 4; i++) Shrub(x - w * 0.34f + i * w * 0.225f, y, z - d * 0.3f, 0.75f);
                    break;
                default:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Pole(White, x + i * w * 0.24f, z - d * 0.12f, y, 2f, 0.04f, sides: 6);
                        Pole(i < 0 ? accent : White, x + i * w * 0.24f, z - d * 0.12f, y + 1.8f, 0.45f, 1f, 0.03f, 10);
                    }
                    break;
            }
        }
    }
}
