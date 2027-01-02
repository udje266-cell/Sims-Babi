using System;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les bâtiments eux-mêmes : l'étal du premier niveau, la boutique des suivants, puis l'hôtel, de l'auberge à la tour de cinquante étages.
    /// Chaque façade se compose travée par travée avec les pièces modelées dans Blender (Outils/blender/kit.py).
    /// </summary>
    public sealed partial class Premises
    {
        /// <summary>Jusqu'à cet étage, les fenêtres ont tous leurs détails ; au-dessus, dans une tour, on ne les voit plus que de loin.</summary>
        int LastDetailed => stage.Floors > 5 ? 3 : 4;

        /// <summary>La couleur des murs, selon l'architecture : la brique garde sa teinte, le verre est sombre.</summary>
        int Shell => style == 6 ? Mix(Brick, wall, 0.35f) : style == 3 ? Mix(Dark, wall, 0.45f) : style == 5 ? Mix(LightWood, wall, 0.25f) : style == Techno ? Mix(wall, 0x2B3442, 0.3f) : wall;

        // ---------------------------------------------------------------- Le premier niveau : un étal à soi

        /// <summary>Où l'enseigne s'accroche, par architecture : hauteur et avancée.</summary>
        static readonly (float Bottom, float Z)[] StallSigns = { (2.62f, -1.84f), (2.62f, -1.95f), (2.62f, -2.02f), (2.62f, -1.95f), (2.78f, -2.1f), (2.62f, -2.12f), (2.62f, -1.95f), (2.62f, -1.95f), (2.62f, -1.95f) };

        void Stall()
        {
            float w = stage.Width, d = stage.Depth, front = -d / 2f;
            Part("etal" + style, 0f, 0f, 0f, Shell, w / 4.4f, 1f, d / 3.6f);
            (float bottom, float z) = StallSigns[style];
            Sign = (bottom, z - 0.02f, w - 0.7f, 0.62f);
            int side = door == 0 ? (plants % 2 == 0 ? 1 : -1) : -door;
            Shrub(-side * (w / 2f - 0.1f), 0.1f, front + 0.05f, 0.62f);
            // Ce que chacun pose sur son toit ou devant son comptoir.
            if (style == 0 || style == 3 || style == 4 || style >= 7)
                switch (roof)
                {
                    case 0: Part("solaire", 0.8f, 2.66f, 0.5f, White); break;
                    case 1: Part("antennes", -1.2f, 2.66f, 0.9f, White); break;
                    case 2: Part("climatiseurs", -0.6f, 2.66f, 0.9f, White, 0.7f, 0.7f, 0.7f); break;
                }
            if (balconies == 0) Part("drapeau", -side * (w / 2f + 0.05f), 0f, front + 0.5f, wall, 0.85f, 0.85f, 0.85f);
            else if (balconies == 1) Part("bordure" + awning, side * (w / 2f - 0.5f), 0.1f, front + 0.18f, wall, 0.85f, 0.85f, 0.85f);
            Props(w, front + 0.75f);
        }

        // ---------------------------------------------------------------- Un mur, travée par travée

        static int BaysOf(float length) => Math.Max(1, (int)(length / Bay + 0.5f));

        /// <summary>Un pan de façade : count travées entre from et to, à l'avant (yaw 0), à l'arrière (180) ou sur un côté (90 et -90).</summary>
        void Row(Func<int, string> name, float from, float to, float line, float y, float tall, int yaw, int color, bool isLightable)
        {
            float length = to - from;
            int count = BaysOf(length);
            float each = length / count;
            for (int i = 0; i < count; i++)
            {
                float at = from + each * (i + 0.5f);
                string part = name(i);
                Part(part, yaw == 0 || yaw == 180 ? at : line, y, yaw == 0 || yaw == 180 ? line : at, color, each / Bay, tall / (part[0] == 'g' || part[0] == 'd' ? Ground4 : Storey3), 1f, yaw, isLightable && Roll(4) == 0);
            }
        }

        /// <summary>Les côtés, l'arrière et les angles d'un étage.</summary>
        void Around(float w, float body, float middle, float x, float y, float tall, int color, bool isTower, int floor)
        {
            float front = middle - body / 2f, back = middle + body / 2f;
            string plain = (isTower ? "v" : "l") + style;
            for (int side = -1; side <= 1; side += 2) Row(i => plain, front + Thick, back - Thick, x + side * w / 2f, y, tall, -90 * side, color, floor > 0);
            Row(i => plain, x - w / 2f, x + w / 2f, back, y, tall, 180, color, floor > 0);
            for (int side = -1; side <= 1; side += 2)
            {
                if (isTower)
                {
                    foreach (float z in new[] { front + 0.17f, back - 0.17f }) Block(style == 3 ? trim : color, x + side * (w / 2f - 0.17f), y, z, 0.38f, tall, 0.38f);
                    continue;
                }
                Part("coin" + style, x + side * (w / 2f - 0.18f), y, front, color, 1f, tall / Storey3);
                Part("coin" + style, x + side * (w / 2f - 0.18f), y, back, color, 1f, tall / Storey3, 1f, 180);
            }
        }

        /// <summary>Un étage : chaque hôtel, chaque boutique a son rythme de fenêtres et de balcons.</summary>
        void Floor(float w, float body, float middle, float x, float y, int floor, int color)
        {
            int bays = BaysOf(w);
            bool isTower = floor > LastDetailed;
            string Front(int i)
            {
                int column = Math.Min(i, bays - 1 - i);
                bool hasBalcony = balconies == 0 || balconies == 1 && (i + floor) % 2 == 0 || balconies == 2 && (bays < 4 ? i == bays / 2 : i == 0 || i == bays - 1) || balconies == 3 && (balconyMask >> column & 1) == 1;
                if (isTower) return (hasBalcony ? "u" : "t") + style;
                if (hasBalcony) return "c" + style;
                bool isPlain = rhythm == 0 || rhythm == 1 && floor % 2 == 0 || rhythm == 2 && (i + floor) % 2 == 0 || rhythm > 2 && (windowMask >> column & 1) == 1;
                return (isPlain ? "a" : "b") + style;
            }
            Row(Front, x - w / 2f, x + w / 2f, middle - body / 2f, y, Storey3, 0, color, true);
            Around(w, body, middle, x, y, Storey3, color, isTower, floor);
            // Un conteneur décalé laisse voir le dessus de celui d'en dessous.
            if (style == 4) Block(color, x, y + Storey3 - 0.05f, middle, w - 0.1f, 0.05f, body - 0.1f);
        }

        /// <summary>Le rez-de-chaussée : la porte au milieu ou sur un côté, des vitrines autour. Rend le milieu de la porte.</summary>
        float Entrance(float w, float body, float middle, float tall, int color, int place)
        {
            float front = middle - body / 2f, wide = Math.Min(Bay, w * 0.42f), at = place * (w / 2f - wide / 2f);
            Part("d" + style, at, 0f, front, color, wide / Bay, tall / Ground4);
            float left = at - wide / 2f + w / 2f, right = w / 2f - at - wide / 2f;
            if (left > 0.1f) Row(i => "g" + style, -w / 2f, at - wide / 2f, front, 0f, tall, 0, color, false);
            if (right > 0.1f) Row(i => "g" + style, at + wide / 2f, w / 2f, front, 0f, tall, 0, color, false);
            Around(w, body, middle, 0f, 0f, tall, color, false, 0);
            if (style == 4) Block(color, 0f, tall - 0.05f, middle, w - 0.1f, 0.05f, body - 0.1f);
            return at;
        }

        // ---------------------------------------------------------------- La boutique, d'un à trois niveaux

        void Shop()
        {
            const float deep = 1.35f, ground = CompanyStages.GroundHeight - 0.3f, storey = CompanyStages.FloorHeight;
            float w = stage.Width - 0.3f - Roll(3) * 0.25f, d = stage.Depth, front = -d / 2f + deep, body = d - deep - 0.25f, middle = front + body / 2f;
            int floors = stage.Floors;
            Block(style == 5 ? LightWood : Slab, 0f, 0f, 0f, stage.Width, 0.1f, d);
            float at = Entrance(w, body, middle, ground, PaintAt(0), door);
            string cover = "store_" + (style == 5 ? "chaume" : style == 1 && awning == 3 || style == 2 && awning == 1 ? "tuile" : awning == 1 || style == 3 || style == Techno ? "plat" : awning == 2 ? "capote" : "raye");
            int spans = BaysOf(w);
            for (int i = 0; i < spans; i++) Part(cover, -w / 2f + w / spans * (i + 0.5f), 2.98f, front - 0.02f, wall, w / spans / Bay, 1f, style == 1 ? 1.1f : 0.95f);
            Block(accent, 0f, 2.98f, front - 0.04f, w, ground - 2.98f + 0.16f, 0.1f);
            Sign = (3f, front - 0.17f, Math.Min(w - 0.5f, 7.5f), ground - 2.98f + 0.1f);
            if (level > 2)
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = at + side * 1.5f;
                    if (Math.Abs(x) < w / 2f) Shrub(x, 0.1f, front - 0.6f, 0.6f);
                }
            float y = ground;
            for (int floor = 1; floor < floors; floor++, y += storey) Floor(w, body, middle, style == 4 ? (Roll(3) - 1) * 0.3f : 0f, y, floor, PaintAt(floor));
            Cover(w, body, middle, y, floors < 4);
            if (isTech) TechRoof(w, body, middle, y);
            Props(w, front);
        }

        /// <summary>La couleur d'un étage : les conteneurs empilés en changent, les autres non.</summary>
        int PaintAt(int floor) => style != 4 ? Shell : new[] { wall, accent, Mix(wall, 0, 0.2f), trim }[(floor + roof) % 4];

        /// <summary>Le bord du toit, tout autour.</summary>
        void Edge(float w, float body, float middle, float y)
        {
            string name = "corniche" + style;
            float front = middle - body / 2f;
            Block(Slab, 0f, y, middle, w - 0.2f, 0.12f, body - 0.2f);
            Row(i => name, -w / 2f, w / 2f, front, y, Storey3, 0, Shell, false);
            Row(i => name, -w / 2f, w / 2f, front + body, y, Storey3, 180, Shell, false);
            for (int side = -1; side <= 1; side += 2) Row(i => name, front, front + body, side * w / 2f, y, Storey3, -90 * side, Shell, false);
        }

        /// <summary>Le toit.</summary>
        void Cover(float w, float body, float middle, float y, bool isLow)
        {
            float wide = (w + 0.5f) / 8f, deep = (body + 0.5f) / 6f;
            switch (style)
            {
                case 1:
                    Block(White, 0f, y, middle, w + 0.35f, 0.2f, body + 0.35f);
                    if (roof % 2 == 0) Part("toit_pans", 0f, y + 0.2f, middle, Shell, wide, 1f, deep);
                    else Part("toit_croupe", 0f, y + 0.3f, middle, Shell, wide, 1f, deep);
                    return;
                case 5:
                    Edge(w, body, middle, y);
                    for (int side = -1; side <= 1; side += 2)
                        foreach (float z in new[] { -body * 0.36f, body * 0.36f }) Block(Wood, side * w * 0.38f, y, middle + z, 0.16f, 0.95f, 0.16f);
                    Part("toit_chaume", 0f, y + 0.82f, middle, Shell, wide, 1f, deep);
                    return;
                case 6 when roof < 2 && isLow:
                    for (int i = 0; i < 3; i++) Part("toit_scie", -w / 2f + w / 3f * (i + 0.5f), y, middle, Shell, w / 3f / Bay, 1f, body / 6f);
                    return;
                case 6:
                    Edge(w, body, middle, y);
                    Part("chateau", w * 0.2f, y + 0.1f, middle + body * 0.08f, Shell);
                    Part("cheminee", -w * 0.28f, y + 0.1f, middle + body * 0.15f, Shell);
                    return;
                case 7:
                    Edge(w, body, middle, y);
                    Part("fronton", 0f, y + 0.5f, middle - body / 2f + 0.1f, Shell, Math.Min(1f, w * 0.6f / 5.2f));
                    break;
                default:
                    Edge(w, body, middle, y);
                    break;
            }
            if (!isTech) RoofTop(0f, y + 0.12f, middle, w, body);
        }

        /// <summary>Le toit d'un business d'informatique : ses antennes, sa parabole, et de quoi refroidir les machines. Sur un toit en pente, le pylône passe derrière.</summary>
        void TechRoof(float w, float body, float middle, float y)
        {
            bool isFlat = style != 1 && style != 5 && !(style == 6 && roof < 2), isCentre = kind == "donnees";
            float side = plants % 2 == 0 ? 1f : -1f, top = y + 0.12f;
            if (!isFlat)
            {
                if (level > 2) Part("pylone", side * (w / 2f - 0.7f), 0.1f, middle + body / 2f - 0.1f, White, 0.8f, (y + 3.2f) / 5.2f, 0.8f);
                return;
            }
            if (style == 6)
            {
                Part("parabole", -side * w * 0.05f, top, middle - body * 0.1f, White, 0.7f, 0.7f, 0.7f);
                return;
            }
            float fit = Math.Min(1f, w / 9f);
            if (isCentre)
            {
                int rows = level > 3 ? 2 : 1;
                for (int i = 0; i < rows; i++) Part("froid", -side * w * 0.16f, top, middle + (i - (rows - 1) / 2f) * 1.9f, White, fit, fit, fit);
                Part(level > 2 ? "pylone" : "parabole", side * (w / 2f - 1.1f), top, middle + body * 0.1f, White, level > 2 ? 0.9f : 0.8f, level > 2 ? 0.5f + 0.12f * level : 0.8f, level > 2 ? 0.9f : 0.8f);
                return;
            }
            Part("parabole", side * w * 0.24f, top, middle + body * 0.05f, White, 0.55f + 0.1f * level, 0.55f + 0.1f * level, 0.55f + 0.1f * level);
            if (roof % 2 == 0) Part("climatiseurs", -side * w * 0.18f, top, middle + body * 0.15f, White);
            else Part("solaire", -side * w * 0.2f, top, middle - body * 0.05f, White);
            if (level > 3) Part("pylone", -side * (w / 2f - 0.8f), top, middle + body * 0.25f, White, 0.8f, 0.7f, 0.8f);
        }

        /// <summary>Ce que l'on voit sur un toit plat : réservoir, panneaux solaires, pergola, jardin ou parasols.</summary>
        void RoofTop(float x, float y, float z, float w, float d)
        {
            float fit = Math.Min(1f, Math.Min(w * 0.6f / 4f, d * 0.6f / 3f));
            switch (roof)
            {
                case 0:
                    Part("reservoir", x + w * 0.26f, y, z + d * 0.14f, White);
                    Part("climatiseurs", x - w * 0.18f, y, z + d * 0.1f, White);
                    break;
                case 1:
                    int rows = Math.Max(2, (int)(w * 0.8f / 2.1f));
                    for (int i = 0; i < rows; i++) Part("solaire", x + (i - (rows - 1) / 2f) * 2.1f, y, z - d * 0.1f, White);
                    Part("antennes", x + w * 0.3f, y, z + d * 0.28f, White);
                    break;
                case 2: Part("pergola", x, y, z, Shell, fit, Math.Max(0.85f, fit), fit); break;
                case 3:
                    for (int i = -1; i <= 1; i += 2) Part("jardin_toit", x + i * w * 0.23f, y, z - d * 0.26f, Shell, Math.Min(1f, w * 0.42f / 3.9f));
                    Part("climatiseurs", x, y, z + d * 0.2f, White);
                    break;
                default: Part("terrasse", x, y, z, Shell, fit, Math.Max(0.85f, fit), fit); break;
            }
        }

        // ---------------------------------------------------------------- L'hôtel

        void Hotel()
        {
            const float deep = 1.9f, ground = CompanyStages.GroundHeight, storey = CompanyStages.FloorHeight;
            float w = stage.Width - 0.3f - Roll(4) * 0.22f, d = stage.Depth, front = -d / 2f + deep, body = d - deep - 0.3f, middle = front + body / 2f;
            int floors = stage.Floors;
            bool isRich = level > 5;
            Block(isRich ? White : Slab, 0f, 0f, 0f, stage.Width, 0.1f, d);
            float at = Entrance(w, body, middle, ground, PaintAt(0), level > 3 ? 0 : door);
            Porch(w, front, deep, at, isRich);

            float y = ground, size = 1f, shift = 0f;
            // Où la tour se resserre : chaque hôtel à sa hauteur à lui.
            int first = (int)(floors * (0.4f + Roll(4) * 0.07f)), second = (int)(floors * (0.74f + Roll(4) * 0.05f));
            bool isStepped = floors >= 8 && (style == 3 || style == 7 || style == 1 || style == 0 && roof > 2);
            for (int floor = 1; floor < floors; floor++, y += storey)
            {
                if (isStepped && (floor == first || floor == second))
                {
                    size *= style == 7 ? 0.8f : 0.87f;
                    Block(Slab, 0f, y, middle, w * size + 1f, 0.12f, body * size + 0.9f);
                    for (int side = -1; side <= 1; side += 2) Shrub(side * (w * size / 2f + 0.25f), y + 0.12f, middle - body * size / 2f - 0.1f, 0.6f);
                }
                if (style == 2) size = Math.Max(0.7f, 1f - floor * 0.012f);
                if (style == 4 && floor % 3 == 1) shift = (Roll(3) - 1) * 0.45f;
                Floor(w * (style == 4 ? 0.92f : 1f) * size, body * size, middle, shift, y, floor, style == 4 ? PaintAt((floor - 1) / 3) : Shell);
            }
            float last = w * (style == 4 ? 0.92f : 1f) * size;
            if (style == 7 || style == 3) Ribs(w, body, middle, ground, storey, floors, first, second, isStepped);
            if (floors >= 18) Crown(last, body * size, middle, y);
            else Cover(last, body * size, middle, y, floors < 4);
            if (floors >= 5 && floors < 18 && (style == 0 && roof != 2 && roof != 4 || style == 4 && roof < 2)) Part("piscine", -last * 0.04f, y + 0.14f, middle - body * size * 0.14f, White, last * 0.72f / 6f, 1f, body * size * 0.42f / 3.8f);
        }

        /// <summary>La marquise de l'entrée : ses colonnes, le tapis, l'enseigne au-dessus.</summary>
        void Porch(float w, float front, float deep, float at, bool isRich)
        {
            float span = level < 4 ? Math.Min(w - 0.4f, 5.2f) : w - 0.4f, centre = level < 4 ? Math.Max(-w / 2f + span / 2f + 0.1f, Math.Min(w / 2f - span / 2f - 0.1f, at)) : 0f;
            Part("marquise" + style, centre, 0f, front, Shell, span / 7.6f);
            if (level > 3) Block(0xA3262B, at, 0.1f, front - deep / 2f, 1.9f, 0.03f, deep);
            for (int side = -1; side <= 1; side += 2)
            {
                Shrub(at + side * 1.5f, 0.1f, front - 0.45f, isRich ? 0.8f : 0.65f);
                if (level > 4) Part("drapeau", side * (stage.Width / 2f - 0.25f), 0f, front - deep + 0.15f, wall, 1f, isRich ? 1.3f : 1f);
            }
            if (isRich) Part("chariot", at + 2.6f * (awning % 2 == 0 ? 1f : -1f), 0.1f, front - 0.8f, White);
            float board = Math.Min(span, 7f);
            Block(Mix(accent, 0, 0.1f), centre, 3.44f, front - deep + 0.22f, board + 0.1f, 0.86f, 0.1f);
            Sign = (3.45f, front - deep + 0.1f, board, 0.82f);
        }

        /// <summary>Les lames verticales des tours de verre et art déco, d'un retrait à l'autre.</summary>
        void Ribs(float w, float body, float middle, float ground, float storey, int floors, int first, int second, bool isStepped)
        {
            if (floors < 5) return;
            int count = style == 7 ? 5 : 3 + awning;
            float start = ground, size = 1f;
            foreach (int end in isStepped ? new[] { first, second, floors } : new[] { floors })
            {
                float stop = ground + (end - 1) * storey;
                for (int i = 0; i <= count; i++)
                    foreach (int face in new[] { -1, 1 })
                        Block(style == 7 ? Gold : accent, -w * size / 2f + i * w * size / count, start, middle + face * (body * size / 2f + 0.16f), style == 7 ? 0.2f : 0.1f, stop - start, 0.22f);
                start = stop;
                size *= style == 7 ? 0.8f : 0.87f;
            }
        }

        /// <summary>Le sommet d'une grande tour : cinq façons de finir, plus hautes à chaque niveau.</summary>
        void Crown(float w, float body, float middle, float y)
        {
            int look = style == 1 ? 3 : style == 5 ? 4 : style == 2 ? 2 : roof % 4;
            Edge(w, body, middle, y);
            Part("cime" + look, 0f, y + 0.1f, middle, look == 3 || style == 6 || style == 3 ? Shell : wall, w / 8.4f, 0.8f + (level - 7) * 0.14f, body / 7.4f);
        }

        // ---------------------------------------------------------------- Devant la porte

        /// <param name="size">Une plante d'environ cette largeur ; elle fait deux fois plus en hauteur.</param>
        void Shrub(float x, float y, float z, float size) => Part("plante" + plants, x, y, z, wall, size, size, size);

        /// <summary>Ce qui dit le métier de loin. front : le nu de la façade.</summary>
        void Props(float w, float front)
        {
            int side = door == 0 ? (plants % 2 == 0 ? 1 : -1) : -door;
            float x = side * (w / 2f - 0.8f), z = front - 0.78f;
            // Un business d'informatique pose son matériel d'un côté, et de l'autre sa borne lumineuse dès qu'il a des murs.
            void Tech(string name, float size)
            {
                Part(name, x - side * 0.1f, 0.1f, z, White, size, size, size);
                if (level > 1 && !(kind == "donnees" && level > 3)) Part("totem_ecran", -side * (w / 2f - 0.5f), 0.1f, z - 0.05f, White, 0.85f, 0.9f, 0.85f);
            }
            switch (kind)
            {
                case "garba":
                case "maquis":
                case "kiosque":
                    int seat = new[] { accent, 0xD97A28, 0x2E6FB0, White }[roof % 4];
                    Terrace(x, z, seat);
                    if (level > 2) Terrace(-x, z, seat);
                    if (level > 4) Terrace(x * 0.35f, z, seat);
                    if (kind == "garba") Part("fourneau", x - side * 1.25f, 0.1f, z + 0.1f, White);
                    break;
                case "glacier": Part("cornet", x, 0.1f, z, new[] { 0xF0C7C9, White, 0xB8406E, 0xA9D6C1, 0x7A4B28 }[roof], 0.95f, 0.95f, 0.95f); break;
                case "salon": Part("barbier", level == 1 ? side * (w / 2f - 0.2f) : x + side * 0.45f, 0.75f, level == 1 ? front - 0.6f : front, White); break;
                case "boulangerie": Part("pains", x, 0.1f, z, White); break;
                case "boutique": Part("portant", x, 0.1f, z, White); break;
                case "superette": Part("cageots", x - side * 0.15f, 0.1f, z, White); break;
                case "sport": Part("velo", x - side * 0.15f, 0.1f, z, White); break;
                case "cyber": Tech("poste", 0.9f); break;
                case "depannage": Tech("etabli", 0.95f); break;
                case "informatique": Tech("presentoir", 0.95f); break;
                case "web": Tech("balise", 0.85f); break;
                case "jeux":
                    Tech("arcade", 0.95f);
                    if (level > 2) Part("arcade", x - side * 1f, 0.1f, z, White, 0.95f, 0.95f, 0.95f);
                    break;
                case "donnees":
                    Tech("baie", 0.85f);
                    if (level > 3) Part("groupe", -x + side * 0.7f, 0.1f, z, White, 0.75f, 0.75f, 0.75f);
                    break;
            }
        }

        /// <summary>Une table, ses sièges et parfois son parasol.</summary>
        void Terrace(float x, float z, int seat)
        {
            Part("table" + awning % 2, x, 0.1f, z, seat, 0.95f, 0.95f, 0.95f);
            if (balconies % 2 == 0 && style != 5 && level > 1) Part("parasol", x, 0.1f, z + 0.1f, seat);
        }
    }
}
