using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Un morceau de bâtiment : une pièce modelée dans Blender (A = sa place, B = son étirement, C = son encombrement), une boîte (A = centre, B = taille),
    /// un tube (A et B = ses bouts, puis ses deux rayons), ou un pan à quatre coins.
    /// </summary>
    public readonly struct Piece
    {
        public enum Shape : byte { Box, Tube, Face, Model }
        public readonly Shape Kind;

        /// <summary>0xRRVVBB.</summary>
        public readonly int Color;
        public readonly P3 A, B, C, D;
        public readonly float Radius, End;
        public readonly int Sides;

        /// <summary>Le nom de la pièce dans Resources/Kit/batiments.bytes, son tour en degrés, et si ses fenêtres sont allumées.</summary>
        public readonly string Name;
        public int Yaw => Sides;
        public bool IsLit => End > 0f;

        /// <summary>Où s'arrête ce morceau, en hauteur.</summary>
        public float Top => Kind == Shape.Box ? A.Y + B.Y / 2f : Kind == Shape.Model ? A.Y + C.Y : Math.Max(A.Y, B.Y);

        /// <summary>Le plus loin qu'il va de chaque côté du milieu.</summary>
        public float Reach => Kind == Shape.Box ? Math.Abs(A.X) + B.X / 2f : Kind == Shape.Model ? Math.Abs(A.X) + C.X / 2f : Math.Max(Math.Abs(A.X), Math.Abs(B.X));

        Piece(Shape kind, int color, P3 a, P3 b, P3 c, P3 d, float radius, float end, int sides, string name = "") { Kind = kind; Color = color; A = a; B = b; C = c; D = d; Radius = radius; End = end; Sides = sides; Name = name; }

        /// <param name="color">La couleur de ses murs ; le cadre et la couleur du patron viennent du bâtiment.</param>
        public static Piece Model(string name, int color, P3 place, P3 stretch, P3 size, int yaw, bool isLit) => new Piece(Shape.Model, color, place, stretch, size, default, 0f, isLit ? 1f : 0f, yaw, name);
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
        public static readonly string[] Styles = { "Moderne", "Colonial", "Sahel", "Verre", "Cubes", "Jardin", "Brique", "Art déco", "Techno" };

        /// <summary>L'architecture des business d'informatique, ouverte à tous. Les huit premières seules se tirent au sort : une entreprise d'avant garde la sienne.</summary>
        public const int Techno = 8;
        const int Drawn = 8;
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
            return Encode((int)(seed % (uint)Drawn), (int)(seed / 31 % (uint)Walls.Length));
        }

        const int White = 0xF3F1EC, Lit = 0xF6DE9A, Slab = 0xB4B1AA, Dark = 0x33373D, Wood = 0x7A4B28, LightWood = 0xB98A55, Gold = 0xD9B45A, Brick = 0xA24E33;

        readonly List<Piece> pieces = new List<Piece>();
        readonly int wall, accent, style, level, trim;
        readonly string kind;
        readonly bool isTech;
        readonly CompanyStage stage;
        uint dice;

        /// <summary>Ce qui distingue deux bâtiments de même architecture.</summary>
        readonly int balconies, roof, awning, door, plants, rhythm;

        /// <summary>Un bit par colonne de fenêtres, en partant du bord : les façades restent symétriques.</summary>
        readonly int windowMask, balconyMask;

        public IReadOnlyList<Piece> Pieces => pieces;

        /// <summary>La couleur du patron et celle des cadres et corniches.</summary>
        public int Accent => accent;
        public int Trim => trim;

        /// <summary>Où se pose l'enseigne du joueur : bas, avancée, largeur et hauteur.</summary>
        public (float Bottom, float Z, float Width, float Height) Sign { get; private set; }

        /// <summary>Le point le plus haut.</summary>
        public float Top { get; private set; }

        public Premises(CompanyKind kind, int level, byte paint, byte logo, string companyId)
        {
            Logo = logo;
            Tint = 0xFFFFFF;
            this.kind = kind.Id;
            isTech = kind.IsTech;
            this.level = Math.Max(1, Math.Min(level, kind.Stages.Length));
            stage = kind.At(this.level);
            style = StyleOf(paint);
            wall = Walls[WallOf(paint)];
            accent = Accents[logo % Company.LogoColors % Accents.Length];
            dice = SeedOf(companyId);
            balconies = Roll(5);
            roof = Roll(5);
            awning = Roll(4);
            door = Roll(3) - 1;
            plants = Roll(4);
            rhythm = Roll(5);
            windowMask = 1 + Roll(6);
            balconyMask = 1 + Roll(6);
            trim = new[] { White, Mix(wall, 0x000000, 0.25f), accent, Mix(wall, 0xFFFFFF, 0.5f) }[Roll(4)];
            if (kind.Id == CompanyKind.HotelId) Hotel();
            else if (this.level == 1) Stall();
            else Shop();
            foreach (Piece piece in pieces) Top = Math.Max(Top, piece.Top);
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

        public static int Mix(int a, int b, float part)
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

        /// <summary>Une pièce modelée dans Blender. Ses mesures de référence sont dans Sizes.</summary>
        void Part(string name, float x, float y, float z, int color, float sx = 1f, float sy = 1f, float sz = 1f, int yaw = 0, bool isLit = false)
        {
            P3 size = Sizes[name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8')];
            bool isSideways = Math.Abs(yaw) == 90;
            pieces.Add(Piece.Model(name, color, new P3(x, y, z), new P3(sx, sy, sz), new P3(isSideways ? size.Z * sz : size.X * sx, size.Y * sy, isSideways ? size.X * sx : size.Z * sz), yaw, isLit));
        }

        /// <summary>Les mesures de référence des pièces (Outils/blender/kit_*.py) : largeur, hauteur, profondeur.</summary>
        public static readonly IReadOnlyDictionary<string, P3> Sizes = new Dictionary<string, P3>
        {
            ["a"] = new P3(Bay, Storey3, 0.3f), ["b"] = new P3(Bay, Storey3, 0.3f), ["c"] = new P3(Bay, Storey3, 1f), ["g"] = new P3(Bay, Ground4, 0.3f), ["d"] = new P3(Bay, Ground4, 0.6f), ["l"] = new P3(Bay, Storey3, 0.3f),
            ["t"] = new P3(Bay, Storey3, 0.3f), ["u"] = new P3(Bay, Storey3, 0.9f), ["v"] = new P3(Bay, Storey3, 0.3f), ["coin"] = new P3(0.4f, Storey3, 0.4f), ["corniche"] = new P3(Bay, 0.8f, 0.4f), ["marquise"] = new P3(7.6f, 3.44f, 1.9f),
            ["toit_croupe"] = new P3(8f, 2.7f, 6f), ["toit_pans"] = new P3(8f, 2.4f, 6f), ["toit_chaume"] = new P3(8f, 3.2f, 6f), ["toit_scie"] = new P3(Bay, 1.5f, 6f), ["fronton"] = new P3(5.2f, 3.4f, 0.8f),
            ["cime"] = new P3(8f, 6f, 7f), ["store_raye"] = new P3(Bay, 0.1f, 1f), ["store_capote"] = new P3(Bay, 0.1f, 1f), ["store_plat"] = new P3(Bay, 0.5f, 1f), ["store_tuile"] = new P3(Bay, 0.1f, 1f), ["store_chaume"] = new P3(Bay, 0.1f, 1f),
            ["reservoir"] = new P3(1.5f, 2.8f, 1.5f), ["chateau"] = new P3(2f, 3.8f, 2f), ["solaire"] = new P3(1.9f, 1.1f, 1.3f), ["pergola"] = new P3(4.1f, 2.5f, 3.1f), ["terrasse"] = new P3(4.4f, 2.5f, 2.2f), ["jardin_toit"] = new P3(3.9f, 1.5f, 0.8f),
            ["climatiseurs"] = new P3(2.3f, 1f, 0.8f), ["antennes"] = new P3(1.2f, 2.4f, 0.9f), ["piscine"] = new P3(6f, 1.1f, 3.8f), ["cheminee"] = new P3(1f, 2f, 0.6f),
            ["plante"] = new P3(1f, 2.1f, 1f), ["table"] = new P3(1.8f, 0.9f, 0.8f), ["parasol"] = new P3(1.9f, 2.4f, 1.9f), ["fourneau"] = new P3(0.9f, 1f, 0.9f), ["cornet"] = new P3(0.9f, 2.1f, 0.9f), ["barbier"] = new P3(0.4f, 1.6f, 0.4f),
            ["pains"] = new P3(0.9f, 1.1f, 0.5f), ["portant"] = new P3(1.3f, 1.45f, 0.6f), ["cageots"] = new P3(1.75f, 1f, 0.5f), ["velo"] = new P3(1.75f, 1f, 0.5f), ["chariot"] = new P3(1.1f, 1.7f, 0.6f), ["drapeau"] = new P3(0.4f, 4.4f, 0.3f),
            ["totem"] = new P3(2.3f, 2.7f, 0.4f), ["bordure"] = new P3(0.95f, 0.8f, 0.4f), ["etal"] = new P3(4.4f, 3.5f, 3.6f),
            // Le matériel d'informatique (kit_numerique.py).
            ["poste"] = new P3(1.9f, 1.25f, 1.2f), ["totem_ecran"] = new P3(0.9f, 2.2f, 0.46f), ["etabli"] = new P3(1.6f, 1.5f, 0.75f), ["presentoir"] = new P3(1.65f, 1.45f, 0.8f), ["balise"] = new P3(1.6f, 1.75f, 0.6f),
            ["arcade"] = new P3(0.8f, 1.85f, 0.8f), ["baie"] = new P3(1.45f, 2.2f, 0.75f), ["groupe"] = new P3(2.3f, 1.6f, 1f), ["parabole"] = new P3(2f, 2.5f, 1.9f), ["pylone"] = new P3(1.1f, 5.2f, 1.1f), ["froid"] = new P3(3.4f, 1.45f, 1.5f)
        };

        /// <summary>Une travée de façade, un étage et un rez-de-chaussée de référence, puis l'épaisseur d'un mur.</summary>
        const float Bay = 2.6f, Storey3 = CompanyStages.FloorHeight, Ground4 = CompanyStages.GroundHeight, Thick = 0.22f;
    }
}
