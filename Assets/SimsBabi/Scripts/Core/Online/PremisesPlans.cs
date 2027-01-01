using System;

namespace SimsBabi.Core.Online
{
    /// <summary>Les bâtiments eux-mêmes : l'étal du premier niveau, la boutique des suivants, puis l'hôtel, de l'auberge à la tour de cinquante étages.</summary>
    public sealed partial class Premises
    {
        // ---------------------------------------------------------------- Le premier niveau : un étal à soi

        void Stall()
        {
            float w = stage.Width, d = stage.Depth, front = -d / 2f, high = 2.45f;
            Block(Slab, 0f, 0f, 0f, w, 0.1f, d);
            int post = style == 3 || style == 0 ? Steel : style == 6 ? Dark : style == 2 ? Mix(wall, 0, 0.12f) : Wood;
            float thick = style == 2 ? 0.34f : 0.12f;
            bool isBox = style == 4;
            if (isBox)
            {
                // Un conteneur ouvert sur la rue, son volet relevé.
                Block(wall, 0f, 0.1f, d / 2f - 0.1f, w, high, 0.14f);
                for (int side = -1; side <= 1; side += 2) Block(wall, side * (w / 2f - 0.07f), 0.1f, 0.35f, 0.14f, high, d - 0.8f);
                for (int i = 0; i < 9; i++) Block(Mix(wall, 0, 0.18f), -w / 2f + 0.25f + i * (w - 0.5f) / 8f, 0.2f, d / 2f, 0.1f, high - 0.2f, 0.08f);
                Block(Mix(wall, 0, 0.12f), 0f, high + 0.1f, 0.2f, w + 0.06f, 0.14f, d - 0.5f);
                Face(accent, new P3(-w / 2f + 0.1f, high + 0.35f, front - 0.1f), new P3(w / 2f - 0.1f, high + 0.35f, front - 0.1f), new P3(w / 2f - 0.1f, high + 0.1f, front + 0.6f), new P3(-w / 2f + 0.1f, high + 0.1f, front + 0.6f));
            }
            else
            {
                foreach (float x in new[] { -w / 2f + 0.2f, w / 2f - 0.2f })
                    foreach (float z in new[] { front + 0.25f, d / 2f - 0.25f })
                        if (style == 1 || style == 7) Pole(style == 1 ? White : accent, x, z, 0.1f, high, 0.12f, 0.09f);
                        else Block(post, x, 0.1f, z, thick, high, thick);
                Block(style == 5 ? LightWood : style == 6 ? Brick : wall, 0f, 0.1f, d / 2f - 0.25f, w - 0.3f, style == 3 ? 1.1f : high - 0.1f, 0.12f);
                if (style == 3) Block(Shine, 0f, 1.2f, d / 2f - 0.25f, w - 0.3f, high - 1.2f, 0.05f);
                for (int side = -1; side <= 1; side += 2) Block(style == 5 ? LightWood : style == 6 ? Brick : wall, side * (w / 2f - 0.2f), 0.1f, 0.55f, 0.1f, 0.9f + 0.1f * balconies, d - 1.9f);
                switch (style)
                {
                    case 1: Gable(Tile, 0f, high + 0.1f, 0f, w + 0.2f, d, 0.75f); break;
                    case 5: Hip(Thatch, 0f, high, 0f, w + 0.3f, d + 0.1f, 1.15f, 0.12f); break;
                    case 2:
                        Block(wall, 0f, high + 0.1f, 0f, w, 0.35f, d);
                        for (int i = 0; i < 7; i++) Tube(Wood, -w / 2f + 0.4f + i * (w - 0.8f) / 6f, high + 0.2f, front + 0.1f, -w / 2f + 0.4f + i * (w - 0.8f) / 6f, high + 0.2f, front - 0.25f, 0.05f, sides: 6);
                        break;
                    case 7:
                        Block(White, 0f, high + 0.1f, 0f, w, 0.16f, d);
                        for (int i = 0; i < 3; i++) Block(i % 2 == 0 ? accent : trim, 0f, high + 0.26f + i * 0.14f, 0.1f, w - 0.5f - i * 0.8f, 0.14f, d - 0.6f);
                        break;
                    default: Block(style == 6 ? Dark : accent, 0f, high + 0.1f, 0f, w, 0.13f, d); break;
                }
                if (style != 5 && style != 2) Awning(0f, high, front + 0.12f, w - 0.1f, 0.5f);
            }
            int counter = style == 5 || style == 1 ? LightWood : style == 6 ? Brick : accent;
            Block(counter, 0f, 0.1f, front + 1f, w - 1f, 0.9f, 0.5f);
            Block(style == 2 ? Mix(wall, 0xFFFFFF, 0.3f) : LightWood, 0f, 1f, front + 0.97f, w - 0.8f, 0.07f, 0.68f);
            for (int i = 0; i < 2 + balconies; i++) Block(i % 2 == 0 ? trim : White, -w / 2f + 0.7f + i * 0.28f, 0.25f, front + 0.74f, 0.1f, 0.6f, 0.03f);
            int[] goods = { 0xD97A28, 0x2E8C84, 0xD9A93A, 0xB8406E, 0x5C8C3A };
            Block(LightWood, 0f, 1.35f, d / 2f - 0.45f, w - 1f, 0.05f, 0.3f);
            for (int i = 0; i < 5; i++) Block(goods[(i + roof) % goods.Length], -w / 2f + 0.8f + i * (w - 1.6f) / 4f, 1.4f, d / 2f - 0.45f, 0.3f, 0.3f + 0.06f * ((i + awning) % 3), 0.2f);
            if (plants < 3) Shrub((door == 0 ? -1f : door) * (w / 2f - 0.35f), 0.1f, front + 0.3f, 0.5f);
            Sign = (high + (style == 5 ? 0.02f : style == 4 ? 0.3f : 0.18f), front - (style == 4 ? 0.14f : 0.06f) - (style == 2 ? 0.2f : 0f), w - 0.7f, 0.62f);
            Props(w, front + 0.75f);
        }

        // ---------------------------------------------------------------- La boutique, d'un à trois niveaux

        void Shop()
        {
            const float deep = 1.35f, ground = CompanyStages.GroundHeight - 0.3f, storey = CompanyStages.FloorHeight;
            float w = stage.Width - 0.3f - Roll(3) * 0.25f, d = stage.Depth, front = -d / 2f + deep, body = d - deep - 0.25f, middle = front + body / 2f;
            int floors = stage.Floors, shell = style == 6 ? Mix(Brick, wall, 0.5f) : style == 3 ? Mix(Dark, wall, 0.45f) : wall;
            float top = ground + (floors - 1) * storey;
            Block(style == 5 ? LightWood : Slab, 0f, 0f, 0f, stage.Width, 0.12f, d);
            if (style == 4) Containers(w, body, middle, floors, ground, storey);
            else Block(shell, 0f, 0.12f, middle, w, top - 0.12f, body);
            if (style == 2)
                // Les contreforts et les bois qui dépassent des murs de terre.
                for (int i = 0; i < 4; i++)
                {
                    float x = -w / 2f + 0.2f + i * (w - 0.4f) / 3f;
                    Pole(shell, x, front - 0.02f, 0.12f, top + 0.5f, 0.32f, 0.16f, 8);
                    for (float y = ground - 0.2f; y < top + 0.1f; y += storey) Tube(Wood, x + 0.55f, y, front + 0.1f, x + 0.55f, y, front - 0.4f, 0.05f, sides: 6);
                }
            Front(w, front, ground, w > 7f ? 2.1f : 1.4f);
            for (int side = -1; side <= 1; side += 2) SideWindow(side * w / 2f, 1.1f, middle, body * 0.45f, 1.4f, trim, side);
            for (int floor = 1; floor < floors; floor++) Storey(w, body, middle, ground + (floor - 1) * storey, storey, floor);
            if (style == 1 || style == 7)
                for (int i = 0; i <= 4; i++)
                    if (style == 1) Pole(White, -w / 2f + 0.25f + i * (w - 0.5f) / 4f, front - deep + 0.35f, 0.12f, ground - 0.9f, 0.13f, 0.1f);
                    else Block(trim, -w / 2f + 0.1f + i * (w - 0.2f) / 4f, 0.12f, front - 0.06f, 0.26f, top - 0.1f, 0.2f);
            Cover(w, body, middle, top, 1f);
            Props(w, front);
        }

        /// <summary>Le rez-de-chaussée : vitrines, porte au milieu ou sur un côté, auvent et bandeau de l'enseigne.</summary>
        void Front(float w, float front, float ground, float opening)
        {
            float at = door * (w / 2f - opening / 2f - 0.5f), frame = opening + 0.24f;
            float left = at - opening / 2f + w / 2f - 0.35f, right = w / 2f - at - opening / 2f - 0.35f;
            float sill = style == 3 ? 0.14f : style == 2 || style == 6 ? 0.9f : 0.5f, tall = 2.65f - sill;
            void Pane(float from, float length)
            {
                if (length < 0.9f) return;
                int parts = Math.Max(1, (int)(length / (style == 2 ? 1.7f : 2.6f) + 0.5f));
                for (int i = 0; i < parts; i++)
                {
                    float each = length / parts;
                    Window(from + each * (i + 0.5f), sill, front, each - (style == 2 ? 0.8f : 0.28f), tall, style == 3 ? Steel : trim);
                }
            }
            Pane(-w / 2f + 0.2f, left);
            Pane(at + opening / 2f + 0.15f, right);
            Block(accent, at, 0.12f, front, frame, 2.72f, 0.12f);
            int leaves = opening > 1.6f ? 2 : 1;
            for (int i = 0; i < leaves; i++)
            {
                float x = at + (i - (leaves - 1) / 2f) * opening / leaves;
                Block(style == 1 || style == 5 ? Wood : Shine, x, 0.18f, front - 0.04f, opening / leaves - 0.08f, 2.5f, 0.12f);
                Block(Gold, x + (i == 0 ? 1f : -1f) * (opening / leaves / 2f - 0.16f), 1.05f, front - 0.12f, 0.05f, 0.45f, 0.06f);
            }
            float reach = style == 1 ? 1.15f : 0.95f;
            Awning(0f, 2.98f, front, w - 0.1f, reach);
            Block(accent, 0f, 2.98f, front - 0.02f, w, ground - 2.98f + 0.16f, 0.1f);
            Sign = (3f, front - 0.14f, Math.Min(w - 0.5f, 7.5f), ground - 2.98f + 0.1f);
            if (level > 2)
                for (int side = -1; side <= 1; side += 2) Shrub(Math.Max(-w / 2f + 0.5f, Math.Min(w / 2f - 0.5f, at + side * (opening / 2f + 0.5f))), 0.12f, front - 0.55f, 0.62f);
        }

        /// <summary>Un étage et ses ouvertures, à la façon de cette architecture.</summary>
        void Storey(float w, float body, float middle, float y, float storey, int floor)
        {
            float front = middle - body / 2f;
            int bays = Math.Max(2, (int)(w / (style == 2 ? 2.2f : 2.7f) + 0.5f));
            float each = w / bays, open = each * glazing;
            if (style == 3)
            {
                Block(Glass, 0f, y + 0.25f, middle, w + 0.06f, storey - 0.3f, body + 0.06f);
                Block(trim, 0f, y, middle, w + 0.2f, 0.25f, body + 0.2f);
                for (int i = 0; i <= bays * 2; i++) Block(accent, -w / 2f + w * i / (bays * 2), y + 0.2f, front - 0.06f, 0.07f, storey - 0.2f, 0.2f);
                return;
            }
            Block(style == 7 ? accent : trim, 0f, y - 0.1f, middle, w + 0.16f, 0.2f, body + 0.16f);
            for (int i = 0; i < bays; i++)
            {
                float x = -w / 2f + each * (i + 0.5f);
                bool hasBalcony = style != 2 && style != 6 && (balconies == 0 || balconies == 1 && (i + floor) % 2 == 0 || balconies == 2 && i == bays / 2);
                Window(x, y + (hasBalcony ? 0.2f : 0.85f), front, open, hasBalcony ? 2.3f : 1.55f, style == 1 ? White : trim, Roll(5) == 0);
                if (hasBalcony) Balcony(x, y + 0.1f, front, Math.Min(each - 0.25f, open + 0.7f), style == 5 ? 3 : style == 1 ? 1 : (awning + roof) % 3);
                // Les volets des maisons coloniales, les jardinières ailleurs.
                if (style == 1)
                    for (int side = -1; side <= 1; side += 2) Block(accent, x + side * (open / 2f + 0.28f), y + (hasBalcony ? 0.2f : 0.85f), front - 0.05f, 0.4f, hasBalcony ? 2.3f : 1.55f, 0.07f);
                else if (!hasBalcony && style == 5) Shrub(x, y + 0.35f, front - 0.2f, 0.5f);
            }
            for (int side = -1; side <= 1; side += 2) SideWindow(side * w / 2f, y + 0.85f, middle, body * 0.35f, 1.5f, trim, side);
        }

        /// <summary>Des conteneurs empilés, chacun un peu décalé, avec leurs nervures.</summary>
        void Containers(float w, float body, float middle, int floors, float ground, float storey)
        {
            int[] paints = { wall, accent, Mix(wall, 0, 0.2f), trim };
            for (int floor = 0; floor < floors; floor++)
            {
                float y = floor == 0 ? 0.12f : ground + (floor - 1) * storey, tall = floor == 0 ? ground - 0.12f : storey, shift = floor == 0 ? 0f : (Roll(3) - 1) * 0.35f;
                int paint = paints[(floor + roof) % paints.Length];
                Block(paint, shift, y, middle, w, tall - 0.04f, body);
                int ribs = (int)(body / 0.5f);
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < ribs; i++) Block(Mix(paint, 0, 0.15f), shift + side * w / 2f, y + 0.15f, middle - body / 2f + 0.3f + i * (body - 0.6f) / (ribs - 1), 0.07f, tall - 0.35f, 0.14f);
                foreach (float x in new[] { -w / 2f + 0.06f, w / 2f - 0.06f }) Block(Dark, shift + x, y, middle - body / 2f - 0.01f, 0.14f, tall - 0.04f, 0.14f);
            }
        }

        /// <summary>Le toit. size : l'échelle du dernier étage d'une tour.</summary>
        void Cover(float w, float body, float middle, float top, float size)
        {
            switch (style)
            {
                case 1:
                    Block(White, 0f, top, middle, w + 0.35f, 0.2f, body + 0.35f);
                    if (roof % 2 == 0) Gable(Tile, 0f, top + 0.2f, middle, w + 0.5f, body + 0.5f, 1.7f);
                    else Hip(Tile, 0f, top + 0.2f, middle, w + 0.5f, body + 0.5f, 1.5f, 0.35f);
                    break;
                case 5:
                    for (int i = -1; i <= 1; i += 2)
                        foreach (float z in new[] { -body * 0.36f, body * 0.36f }) Block(Wood, i * w * 0.38f, top, middle + z, 0.16f, 1.2f, 0.16f);
                    Block(Slab, 0f, top, middle, w + 0.1f, 0.1f, body + 0.1f);
                    for (int i = 0; i < 5; i++) Shrub(-w * 0.4f + i * w * 0.2f, top + 0.1f, middle - body / 2f + 0.3f, 0.6f);
                    Hip(Thatch, 0f, top + 1.1f, middle, w + 0.7f, body + 0.5f, 2f, 0.1f);
                    break;
                case 2:
                    Parapet(0f, top, middle, w, body, 0.7f, wall);
                    for (int i = 0; i < 6; i++) Pole(wall, -w / 2f + 0.3f + i * (w - 0.6f) / 5f, middle - body / 2f + 0.1f, top + 0.6f, 0.55f, 0.2f, 0.05f, 7);
                    break;
                case 6:
                    if (roof < 2 && size == 1f && stage.Floors < 4)
                        for (int i = 0; i < 3; i++)
                        {
                            // Le toit en dents de scie des ateliers.
                            float each = w / 3f, x = -w / 2f + i * each, f = middle - body / 2f, b = middle + body / 2f;
                            Face(Dark, new P3(x, top + 1.3f, f), new P3(x + each, top, f), new P3(x + each, top, b), new P3(x, top + 1.3f, b));
                            Face(Shine, new P3(x, top, f), new P3(x, top + 1.3f, f), new P3(x, top + 1.3f, b), new P3(x, top, b));
                            Face(Brick, new P3(x, top, f), new P3(x + each, top, f), new P3(x, top + 1.3f, f), new P3(x, top + 1.3f, f));
                            Face(Brick, new P3(x, top, b), new P3(x + each, top, b), new P3(x, top + 1.3f, b), new P3(x, top + 1.3f, b));
                        }
                    else
                    {
                        Parapet(0f, top, middle, w + 0.1f, body + 0.1f, 0.6f, Mix(Brick, 0, 0.15f));
                        for (int i = 0; i < 4; i++) Block(Wood, w * 0.2f + (i % 2 - 0.5f) * 1.1f, top, middle + (i / 2 - 0.5f) * 1.1f, 0.12f, 1.3f, 0.12f);
                        Pole(Wood, w * 0.2f, middle, top + 1.3f, 1.5f, 0.85f, 0.85f, 14);
                        Pole(Dark, w * 0.2f, middle, top + 2.8f, 0.6f, 0.95f, 0.05f, 14);
                    }
                    break;
                case 7:
                    Parapet(0f, top, middle, w + 0.05f, body + 0.05f, 0.5f, wall);
                    for (int i = 0; i < 3; i++) Block(i % 2 == 0 ? trim : accent, 0f, top + 0.45f + i * 0.4f, middle - body / 2f + 0.15f, w * (0.62f - i * 0.17f), 0.42f, 0.34f);
                    Pole(Gold, 0f, middle - body / 2f + 0.15f, top + 1.65f, 1.3f, 0.09f, 0.02f, 8);
                    break;
                default:
                    Parapet(0f, top, middle, w + 0.1f, body + 0.1f, 0.55f, style == 3 ? trim : style == 4 ? Dark : Mix(wall, 0, 0.06f));
                    RoofTop(0f, top + 0.1f, middle, w, body);
                    break;
            }
            if (style == 2 || style == 7) RoofTop(0f, top + 0.1f, middle + body * 0.1f, w * 0.8f, body * 0.7f);
        }

        // ---------------------------------------------------------------- L'hôtel

        void Hotel()
        {
            const float deep = 1.9f, ground = CompanyStages.GroundHeight, storey = CompanyStages.FloorHeight;
            float w = stage.Width - 0.3f, d = stage.Depth, front = -d / 2f + deep, body = d - deep - 0.3f, middle = front + body / 2f;
            int floors = stage.Floors, shell = style == 6 ? Mix(Brick, wall, 0.5f) : style == 3 ? Mix(Dark, wall, 0.45f) : wall;
            bool isRich = level > 5;
            Block(isRich ? White : Slab, 0f, 0f, 0f, stage.Width, 0.12f, d);
            Block(shell, 0f, 0.12f, middle, w, ground - 0.12f, body);
            Lobby(w, front, deep, ground, isRich);

            float y = ground, size = 1f, shift = 0f;
            // Où la tour se resserre : chaque hôtel à sa hauteur à lui.
            int first = (int)(floors * (0.4f + Roll(4) * 0.07f)), second = (int)(floors * (0.74f + Roll(4) * 0.05f));
            bool isStepped = floors >= 8 && (style == 3 || style == 7 || style == 1 || style == 0 && roof > 2);
            for (int floor = 1; floor < floors; floor++)
            {
                if (isStepped && (floor == first || floor == second))
                {
                    size *= style == 7 ? 0.8f : 0.87f;
                    Block(Slab, 0f, y, middle, w * size + 1f, 0.12f, body * size + 0.9f);
                    for (int side = -1; side <= 1; side += 2) Shrub(side * (w * size / 2f + 0.3f), y + 0.12f, middle - body * size / 2f, 0.6f);
                }
                if (style == 2) size = Math.Max(0.7f, 1f - floor * 0.012f);
                if (style == 4 && floor % 3 == 1) shift = (Roll(3) - 1) * 0.5f;
                HotelStorey(w * (style == 4 ? 0.92f : 1f) * size, body * size, middle, y, storey, floor, floors, shift, shell);
                y += storey;
            }
            float last = w * (style == 4 ? 0.92f : 1f) * size;
            if (style == 7 || style == 3) Ribs(w, body, middle, ground, storey, floors, first, second, isStepped);
            if (floors >= 18) Crown(last, body * size, middle, y);
            else Cover(last, body * size, middle, y, size);
            if (floors >= 5 && floors < 18 && (style == 0 || style == 4)) PoolDeck(last, body * size, middle, y + 0.1f);
        }

        /// <summary>Le hall et sa marquise : les colonnes, le tapis, l'enseigne au-dessus.</summary>
        void Lobby(float w, float front, float deep, float ground, bool isRich)
        {
            float opening = level < 3 ? 1.4f : 2.4f, at = level > 3 ? 0f : door * (w / 2f - opening / 2f - 0.6f);
            float sill = level > 2 && style != 2 ? 0.35f : 0.9f, tall = 2.85f - sill;
            for (int side = -1; side <= 1; side += 2)
            {
                float from = side < 0 ? -w / 2f + 0.2f : at + opening / 2f + 0.2f, length = side < 0 ? at - opening / 2f + w / 2f - 0.4f : w / 2f - at - opening / 2f - 0.4f;
                int parts = Math.Max(1, (int)(length / 1.9f));
                if (length < 0.8f) continue;
                for (int i = 0; i < parts; i++) Window(from + length * (i + 0.5f) / parts, sill, front, length / parts - 0.3f, tall, isRich ? Gold : trim, isRich && i % 2 == 0);
                SideWindow(side * w / 2f, 0.9f, front + 2.4f, 2f, 1.9f, trim, side);
            }
            Block(isRich ? Gold : accent, at, 0.12f, front, opening + 0.24f, 2.85f, 0.12f);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(Shine, at + side * opening / 4f, 0.16f, front - 0.04f, opening / 2f - 0.07f, 2.6f, 0.12f);
                Block(Gold, at + side * 0.1f, 0.95f, front - 0.12f, 0.05f, 0.8f, 0.06f);
                Shrub(at + side * (opening / 2f + 0.55f), 0.12f, front - 0.5f, 0.8f);
            }
            float span = level < 4 ? Math.Min(w - 0.6f, 5f) : w - 0.5f, centre = level < 4 ? Math.Max(-w / 2f + span / 2f + 0.2f, Math.Min(w / 2f - span / 2f - 0.2f, at)) : 0f;
            int columns = level < 4 ? 2 : style == 1 || style == 7 ? 6 : 4;
            for (int i = 0; i < columns; i++)
            {
                float x = centre - span / 2f + 0.3f + i * (span - 0.6f) / (columns - 1);
                if (style == 2 || style == 6) Block(style == 6 ? Brick : wall, x, 0.12f, front - deep + 0.35f, 0.4f, 3.1f, 0.4f);
                else if (style == 5) Pole(Wood, x, front - deep + 0.35f, 0.12f, 3.1f, 0.14f, 0.11f);
                else Pole(isRich ? Gold : White, x, front - deep + 0.35f, 0.12f, 3.1f, style == 1 ? 0.2f : 0.12f, style == 1 ? 0.15f : 0.12f, 12);
            }
            int cover = style == 5 ? Thatch : style == 1 ? White : isRich ? Gold : accent;
            Block(cover, centre, 3.2f, front - deep / 2f + 0.1f, span, 0.24f, deep - 0.05f);
            if (level > 3) Block(0xA3262B, at, 0.12f, front - deep / 2f, opening, 0.03f, deep);
            if (level > 4)
                for (int i = 0; i < 5; i++) Block(Lit, centre - span * 0.42f + i * span * 0.21f, 3.16f, front - deep / 2f, 0.24f, 0.05f, 0.24f);
            Block(Mix(accent, 0, 0.1f), centre, 3.44f, front - deep + 0.22f, Math.Min(span, 7f) + 0.1f, 0.86f, 0.1f);
            Sign = (3.45f, front - deep + 0.1f, Math.Min(span, 7f), 0.82f);
        }

        void HotelStorey(float w, float body, float middle, float y, float storey, int floor, int floors, float shift, int shell)
        {
            float front = middle - body / 2f;
            bool isTall = floors > 8;
            if (style == 3)
            {
                Block(floor % (7 + roof) == 0 ? accent : Glass, shift, y + 0.3f, middle, w, storey - 0.3f, body);
                Block(trim, shift, y, middle, w + 0.14f, 0.3f, body + 0.14f);
                Lights(w, body, middle, y + 0.45f, storey - 0.75f, 6);
                return;
            }
            int paint = style == 4 ? new[] { wall, accent, Mix(wall, 0, 0.18f), trim }[(floor - 1) / 3 % 4] : shell;
            Block(paint, shift, y, middle, w, storey, body);
            if (style != 2) Block(style == 7 ? Gold : trim, shift, y - 0.08f, middle, w + 0.16f, 0.17f, body + 0.16f);
            int bays = Math.Max(3, Math.Min(5, (int)(w / 2.3f)));
            float each = w / bays, open = each * glazing;
            if (isTall && style != 6)
            {
                // Une tour se voit de tous les côtés : une bande de verre tout autour, coupée par les murs.
                Block(Glass, shift, y + 0.7f, middle, w - 0.5f, 1.75f, body + 0.07f);
                Block(Glass, shift, y + 0.7f, middle, w + 0.07f, 1.75f, body - 0.5f);
                for (int i = 1; i < bays; i++) Block(paint, shift - w / 2f + each * i, y + 0.65f, front - 0.02f, each * (1f - glazing) * 0.7f, 1.85f, 0.1f);
                Lights(w, body, middle, y + 0.75f, 1.65f, bays, shift);
                if (style == 5) Greens(w, front, y, shift);
                else if (style == 2) Beams(w, front, y, shift, bays);
                else if (balconies == 0 || balconies == 1 && floor % 2 == 0) Balcony(shift, y + 0.1f, front, w - 0.4f, awning == 0 ? 0 : 2);
                else if (balconies == 2)
                    for (int side = -1; side <= 1; side += 2) Balcony(shift + side * (w / 2f - each / 2f), y + 0.1f, front, each - 0.2f, awning % 2 == 0 ? 0 : 2);
                return;
            }
            for (int i = 0; i < bays; i++)
            {
                float x = shift - w / 2f + each * (i + 0.5f);
                bool hasBalcony = style != 2 && style != 6 && (balconies == 0 || balconies == 1 && (i + floor) % 2 == 0 || balconies == 2 && (i == 0 || i == bays - 1));
                Window(x, y + (hasBalcony ? 0.2f : 0.8f), front, open, hasBalcony ? 2.3f : 1.6f, style == 1 ? White : trim, Roll(4) == 0);
                if (hasBalcony) Balcony(x, y + 0.1f, front, Math.Min(each - 0.2f, open + 0.7f), style == 5 ? 3 : style == 1 ? 1 : awning % 3);
                if (style == 1 && !isTall)
                    for (int side = -1; side <= 1; side += 2) Block(accent, x + side * (open / 2f + 0.24f), y + (hasBalcony ? 0.2f : 0.8f), front - 0.05f, 0.34f, hasBalcony ? 2.3f : 1.6f, 0.07f);
            }
            if (style == 2) Beams(w, front, y, shift, bays);
            for (int side = -1; side <= 1; side += 2)
                foreach (float z in new[] { -0.26f, 0.26f }) SideWindow(shift + side * w / 2f, y + 0.8f, middle + z * body, 1.2f, 1.6f, trim, side, Roll(4) == 0);
        }

        /// <summary>Quelques chambres allumées, sur les quatre faces.</summary>
        void Lights(float w, float body, float middle, float y, float tall, int bays, float shift = 0f)
        {
            float each = w / bays;
            for (int i = 0; i < bays; i++)
                if (Roll(4) == 0) Block(Lit, shift - w / 2f + each * (i + 0.5f), y, middle, each * 0.55f, tall, body + 0.1f);
            if (Roll(2) == 0) Block(Roll(2) == 0 ? Lit : Shine, shift, y, middle + (Roll(3) - 1) * body * 0.28f, w + 0.1f, tall, body * 0.18f);
        }

        void Greens(float w, float front, float y, float shift)
        {
            Block(Wood, shift, y + 0.1f, front - 0.3f, w - 0.3f, 0.35f, 0.6f);
            for (int i = 0; i < 5; i++) Pole(Mix(Leaf, 0xFFFFFF, Roll(4) * 0.06f), shift - w * 0.42f + i * w * 0.21f, front - 0.35f, y + 0.42f, 0.45f + Roll(3) * 0.2f, 0.34f, 0.1f, 6);
        }

        void Beams(float w, float front, float y, float shift, int bays)
        {
            for (int i = 0; i <= bays; i++) Tube(Wood, shift - w / 2f + 0.2f + i * (w - 0.4f) / bays, y + 2.75f, front + 0.05f, shift - w / 2f + 0.2f + i * (w - 0.4f) / bays, y + 2.75f, front - 0.4f, 0.06f, sides: 5);
        }

        /// <summary>Les lames verticales des tours de verre et art déco, d'un retrait à l'autre.</summary>
        void Ribs(float w, float body, float middle, float ground, float storey, int floors, int first, int second, bool isStepped)
        {
            int count = style == 7 ? 5 : 3 + awning;
            float start = ground, size = 1f;
            foreach (int end in isStepped ? new[] { first, second, floors } : new[] { floors })
            {
                float stop = ground + (end - 1) * storey;
                for (int i = 0; i <= count; i++)
                    foreach (int face in new[] { -1, 1 })
                        Block(style == 7 ? Gold : accent, -w * size / 2f + i * w * size / count, start, middle + face * (body * size / 2f + 0.1f), style == 7 ? 0.22f : 0.11f, stop - start, 0.24f);
                start = stop;
                size *= style == 7 ? 0.8f : 0.87f;
            }
        }

        void PoolDeck(float w, float body, float middle, float y)
        {
            Block(White, -w * 0.1f, y, middle - body * 0.08f, w * 0.6f, 0.34f, body * 0.5f);
            Block(Pool, -w * 0.1f, y + 0.3f, middle - body * 0.08f, w * 0.52f, 0.07f, body * 0.4f);
            for (int i = 0; i < 3; i++) Block(White, w * 0.34f, y, middle - body * 0.25f + i * 0.9f, 1.2f, 0.28f, 0.5f);
        }

        /// <summary>Le sommet d'une grande tour : quatre façons de finir.</summary>
        void Crown(float w, float body, float middle, float y)
        {
            int metal = style == 7 || level > 8 ? Gold : accent;
            float spire = 4f + (level - 7) * 3f;
            Parapet(0f, y, middle, w + 0.1f, body + 0.1f, 0.8f, style == 3 ? trim : Mix(wall, 0, 0.06f));
            switch (style == 1 ? 3 : style == 5 ? 4 : style == 2 ? 2 : roof % 4)
            {
                case 0:
                    Block(Glass, 0f, y, middle, w * 0.62f, 2.6f, body * 0.62f);
                    Block(metal, 0f, y + 2.6f, middle, w * 0.72f, 0.3f, body * 0.72f);
                    Pole(Steel, 0f, middle, y + 2.9f, spire, 0.18f, 0.03f, 8);
                    break;
                case 1:
                    for (int i = 0; i < 4; i++) Block(i % 2 == 0 ? metal : Glass, 0f, y + i * 1.5f, middle, w * (0.78f - i * 0.17f), 1.5f, body * (0.78f - i * 0.17f));
                    Pole(metal, 0f, middle, y + 6f, spire, 0.16f, 0.02f, 8);
                    break;
                case 2:
                    for (int side = -1; side <= 1; side += 2)
                        foreach (int end in new[] { -1, 1 }) Pole(wall, side * w * 0.38f, middle + end * body * 0.38f, y, 2.6f, 0.5f, 0.1f, 8);
                    Pole(wall, 0f, middle, y, 3.4f + spire * 0.5f, w * 0.26f, 0.12f, 10);
                    break;
                case 3:
                    Hip(style == 1 ? Tile : metal, 0f, y + 0.5f, middle, w * 1.02f, body * 1.02f, 3.4f, 0.3f);
                    Pole(Gold, 0f, middle, y + 3.9f, spire * 0.7f, 0.12f, 0.02f, 8);
                    break;
                default:
                    for (int i = 0; i < 6; i++) Shrub(-w * 0.4f + i * w * 0.16f, y + 0.1f, middle - body * 0.3f, 1.3f);
                    Block(Shine, 0f, y, middle + body * 0.1f, w * 0.6f, 2.5f, body * 0.5f);
                    Gable(Dark, 0f, y + 2.5f, middle + body * 0.1f, w * 0.66f, body * 0.56f, 1f);
                    break;
            }
        }

        // ---------------------------------------------------------------- Devant la porte

        /// <summary>Ce qui dit le métier de loin. front : le nu de la façade.</summary>
        void Props(float w, float front)
        {
            int side = door == 0 ? (plants % 2 == 0 ? 1 : -1) : -door;
            float x = side * (w / 2f - 0.75f), z = front - 0.72f;
            switch (kind)
            {
                case "garba":
                case "maquis":
                case "kiosque":
                    int seat = new[] { accent, 0xD97A28, 0x2E6FB0, White }[roof % 4];
                    Terrace(x, z, seat);
                    if (level > 2) Terrace(-x, z, seat);
                    if (level > 4) Terrace(x * 0.35f, z, seat);
                    if (kind == "garba") { Pole(Dark, x - side * 0.9f, z + 0.1f, 0.1f, 0.5f, 0.3f, 0.34f, 12); Pole(0xC98A2E, x - side * 0.9f, z + 0.1f, 0.58f, 0.05f, 0.3f, 0.28f, 12); }
                    break;
                case "glacier":
                    int[] scoops = { 0xF0C7C9, White, 0xB8406E, 0xA9D6C1, 0x7A4B28 };
                    Pole(LightWood, x, z, 0.15f, 1f, 0.06f, 0.34f, 12);
                    for (int i = 0; i < 2 + roof % 2; i++)
                    {
                        Pole(scoops[(i + balconies) % scoops.Length], x, z, 1.15f + i * 0.34f, 0.2f, 0.37f - i * 0.06f, 0.37f - i * 0.06f, 12);
                        Pole(scoops[(i + balconies) % scoops.Length], x, z, 1.35f + i * 0.34f, 0.18f, 0.37f - i * 0.06f, 0.16f, 12);
                    }
                    break;
                case "salon":
                    int[] stripes = { 0xB82929, White, 0x1F4FB8 };
                    for (int i = 0; i < 7; i++) Pole(stripes[i % 3], x + side * 0.35f, front - 0.2f, 0.7f + i * 0.16f, 0.16f, 0.11f, 0.11f);
                    Pole(Steel, x + side * 0.35f, front - 0.2f, 0.6f, 0.1f, 0.14f, 0.14f);
                    Pole(Steel, x + side * 0.35f, front - 0.2f, 1.82f, 0.1f, 0.14f, 0.1f);
                    break;
                case "boulangerie":
                    Block(LightWood, x, 0.1f, z, 0.85f, 0.45f, 0.5f);
                    for (int i = 0; i < 5; i++) Tube(0xD39A45, x - 0.28f + i * 0.14f, 0.45f, z - 0.05f, x - 0.26f + i * 0.14f, 1.1f, z + 0.12f, 0.05f, 0.04f, 7);
                    break;
                case "boutique":
                    int[] cloths = { 0xD97A28, 0x2E8C84, 0xB8406E, 0xD9B45A, 0x6B389E, 0x1F4FB8 };
                    Tube(Steel, x - 0.55f, 1.3f, z, x + 0.55f, 1.3f, z, 0.03f, sides: 6);
                    foreach (float end in new[] { -0.55f, 0.55f }) Pole(Steel, x + end, z, 0.1f, 1.2f, 0.03f, sides: 6);
                    for (int i = 0; i < 5; i++) Block(cloths[(i + roof) % cloths.Length], x - 0.4f + i * 0.2f, 0.52f, z, 0.08f, 0.76f, 0.42f);
                    break;
                case "superette":
                    int[] fruit = { 0xE0862B, 0x5C9C3A, 0xC23A2E, 0xE2C13B };
                    for (int i = 0; i < 3; i++)
                    {
                        float at = x - side * i * 0.56f;
                        Block(LightWood, at, 0.1f, z, 0.52f, 0.5f, 0.5f);
                        for (int k = 0; k < 4; k++) Pole(fruit[(i + awning) % fruit.Length], at + (k % 2 - 0.5f) * 0.24f, z + (k / 2 - 0.5f) * 0.24f, 0.6f, 0.13f, 0.11f, 0.05f, 7);
                    }
                    break;
                case "sport":
                    Tube(Steel, x - 0.55f, 0.42f, z, x + 0.55f, 0.42f, z, 0.04f, sides: 8);
                    foreach (float end in new[] { -0.5f, 0.5f }) Tube(Dark, x + end - 0.05f, 0.42f, z, x + end + 0.05f, 0.42f, z, 0.32f, sides: 16);
                    foreach (float end in new[] { -0.36f, 0.36f }) Tube(accent, x + end - 0.05f, 0.42f, z, x + end + 0.05f, 0.42f, z, 0.24f, sides: 14);
                    break;
            }
        }

        /// <summary>Une table, ses sièges et parfois son parasol.</summary>
        void Terrace(float x, float z, int seat)
        {
            Pole(Wood, x, z, 0.1f, 0.62f, 0.05f, sides: 7);
            if (awning % 2 == 0) Pole(LightWood, x, z, 0.72f, 0.05f, 0.42f, 0.42f, 14);
            else Block(LightWood, x, 0.72f, z, 0.75f, 0.05f, 0.62f);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(seat, x + side * 0.58f, 0.1f, z, 0.32f, 0.44f, 0.34f);
                if (glazing > 0.6f) Block(seat, x + side * 0.72f, 0.54f, z, 0.06f, 0.4f, 0.34f);
            }
            if (balconies % 2 != 0 || style == 5 || level == 1) return;
            Pole(Steel, x, z, 0.77f, 1.4f, 0.03f, sides: 6);
            Pole(accent, x, z, 2f, 0.38f, 0.85f, 0.03f, 10);
        }
    }
}
