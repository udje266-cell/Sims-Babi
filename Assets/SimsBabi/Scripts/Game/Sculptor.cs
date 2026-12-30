using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Dessine un objet dans son propre repère (façade vers -Z), puis le pose à sa place dans la rue.
    /// Tout passe par quatre matériaux : la palette de couleurs et les trois planches d'enseignes, celles des communes, des quartiers et des magasins.
    /// </summary>
    public sealed class Sculptor
    {
        const int PaletteColumns = 8;

        static readonly string[] Boards = { "enseignes", "enseignes_quartiers", "enseignes_magasins" };
        static Dictionary<string, BoardSign> signs;

        struct BoardSign
        {
            public int Board;
            public Rect Place;
        }

        readonly MeshBuilder builder;
        readonly Material palette;
        readonly Material[] signBoards = new Material[Boards.Length];
        /// <summary>Le style « Stylized Premium » : mobilier et végétation redessinés.</summary>
        public readonly bool IsPremium, IsChic;
        Vector3 origin;
        Quaternion rotation = Quaternion.identity;

        public Sculptor(MeshBuilder builder, Shapes shapes)
        {
            this.builder = builder;
            IsPremium = shapes.IsPremium;
            IsChic = shapes.IsPremium && shapes.IsChic;
            palette = shapes.GetPalette(PaletteColumns);
            for (int i = 0; i < Boards.Length; i++) signBoards[i] = shapes.GetSign(Boards[i]);
        }

        public void PlaceAt(Vector3 position, float yaw)
        {
            origin = position;
            rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Face à quatre coins, dans le sens des aiguilles d'une montre vue de l'extérieur.</summary>
        public void Face(Paint paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int index = (int)paint;
            var uv = new Vector2((index % PaletteColumns + 0.5f) / PaletteColumns, 1f - (index / PaletteColumns + 0.5f) / PaletteColumns);
            builder.Face(palette, ToWorld(a), ToWorld(b), ToWorld(c), ToWorld(d), uv, uv, uv, uv);
        }

        public Quaternion Turn => rotation;

        public Vector3 PointOf(Vector3 local) => ToWorld(local);

        Vector3 ToWorld(Vector3 p) => origin + rotation * p;

        void Panel(Paint paint, Vector3 center, Vector3 right, Vector3 up) =>
            Face(paint, center - right - up, center - right + up, center + right + up, center + right - up);

        /// <summary>Boîte posée sur le sol (y = bas), centrée en x et z. Pas de face dessous.</summary>
        public void Block(Paint paint, float x, float y, float z, float width, float height, float depth) =>
            Box(paint, new Vector3(x, y + height / 2f, z), new Vector3(width, height, depth), false);

        public void Box(Paint paint, Vector3 center, Vector3 size, bool hasBottom = true)
        {
            Vector3 x = Vector3.right * size.x / 2f, y = Vector3.up * size.y / 2f, z = Vector3.forward * size.z / 2f;
            Panel(paint, center - z, x, y);
            Panel(paint, center + z, -x, y);
            Panel(paint, center + x, z, y);
            Panel(paint, center - x, -z, y);
            Panel(paint, center + y, x, z);
            if (hasBottom) Panel(paint, center - y, x, -z);
        }

        /// <summary>Barre entre deux points, de section rectangulaire.</summary>
        public void Beam(Paint paint, Vector3 from, Vector3 to, float width, float thickness)
        {
            Vector3 along = (to - from) / 2f, center = (from + to) / 2f;
            Vector3 helper = Mathf.Abs(along.normalized.y) > 0.98f ? Vector3.forward : Vector3.up;
            Vector3 side = Vector3.Cross(helper, along).normalized;
            Vector3 front = Vector3.Cross(along, side).normalized;
            side = side * width / 2f;
            front = front * thickness / 2f;
            Panel(paint, center + front, Vector3.Cross(front, along).normalized * width / 2f, along);
            Panel(paint, center - front, Vector3.Cross(-front, along).normalized * width / 2f, along);
            Panel(paint, center + side, Vector3.Cross(side, along).normalized * thickness / 2f, along);
            Panel(paint, center - side, Vector3.Cross(-side, along).normalized * thickness / 2f, along);
        }

        /// <summary>Colonne, cône ou tronc de cône, avec son dessus.</summary>
        public void Column(Paint paint, float x, float y, float z, float bottom, float top, float height, int sides = 10)
        {
            var axis = new Vector3(x, y, z);
            Vector3 up = Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = OnCircle(i, sides), b = OnCircle(i + 1, sides);
                Face(paint, axis + a * bottom, axis + a * top + up, axis + b * top + up, axis + b * bottom);
                if (top > 0f) Face(paint, axis + up, axis + b * top + up, axis + a * top + up, axis + up);
            }
        }

        public void Dome(Paint paint, float x, float y, float z, float radius, float height, int sides = 14)
        {
            const int rings = 5;
            var axis = new Vector3(x, y, z);
            for (int ring = 0; ring < rings; ring++)
            {
                float low = Mathf.PI / 2f * ring / rings, high = Mathf.PI / 2f * (ring + 1) / rings;
                float r0 = radius * Mathf.Cos(low), r1 = ring == rings - 1 ? 0f : radius * Mathf.Cos(high);
                Vector3 y0 = Vector3.up * height * Mathf.Sin(low), y1 = Vector3.up * height * Mathf.Sin(high);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = OnCircle(i, sides), b = OnCircle(i + 1, sides);
                    Face(paint, axis + a * r0 + y0, axis + a * r1 + y1, axis + b * r1 + y1, axis + b * r0 + y0);
                }
            }
        }

        static Vector3 OnCircle(int i, int sides)
        {
            float angle = 2f * Mathf.PI * i / sides;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        /// <summary>Toit à deux pans, faîtage le long de x, avec ses pignons.</summary>
        public void Gable(Paint paint, Paint wall, float x, float y, float z, float width, float depth, float height)
        {
            float left = x - width / 2f, right = x + width / 2f, front = z - depth / 2f, back = z + depth / 2f;
            Vector3 topLeft = new Vector3(left, y + height, z), topRight = new Vector3(right, y + height, z);
            Vector3 frontLeft = new Vector3(left, y, front), frontRight = new Vector3(right, y, front);
            Vector3 backLeft = new Vector3(left, y, back), backRight = new Vector3(right, y, back);
            Face(paint, frontLeft, topLeft, topRight, frontRight);
            Face(paint, backRight, topRight, topLeft, backLeft);
            Face(wall, backLeft, topLeft, topLeft, frontLeft);
            Face(wall, frontRight, topRight, topRight, backRight);
        }

        /// <summary>Enseigne tournée vers -Z, à la largeur donnée ; la hauteur suit les proportions de l'image.</summary>
        public void Sign(string id, float x, float y, float z, float width, float yaw = 0f)
        {
            BoardSign sign = FindSign(id);
            Rect uv = sign.Place;
            float height = width * uv.height / uv.width;
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            var center = new Vector3(x, y, z);
            Vector3 right = turn * Vector3.right * width / 2f, up = Vector3.up * height / 2f;
            builder.Face(signBoards[sign.Board], ToWorld(center - right - up), ToWorld(center - right + up), ToWorld(center + right + up), ToWorld(center + right - up),
                new Vector2(uv.x, uv.y), new Vector2(uv.x, uv.y + uv.height), new Vector2(uv.x + uv.width, uv.y + uv.height), new Vector2(uv.x + uv.width, uv.y));
        }

        /// <summary>Hauteur d'une enseigne dessinée à cette largeur.</summary>
        public static float SignHeight(string id, float width)
        {
            Rect uv = FindSign(id).Place;
            return width * uv.height / uv.width;
        }

        /// <summary>La planche d'une enseigne et sa place dessus. Les planches sont carrées.</summary>
        static BoardSign FindSign(string id)
        {
            if (signs == null)
            {
                signs = new Dictionary<string, BoardSign>();
                for (int board = 0; board < Boards.Length; board++)
                    foreach (string line in Resources.Load<TextAsset>($"Textures/{Boards[board]}_plan").text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] parts = line.Trim().Split(' ');
                        float Number(int i) => float.Parse(parts[i], CultureInfo.InvariantCulture);
                        signs.Add(parts[0], new BoardSign { Board = board, Place = new Rect(Number(1), Number(2), Number(3), Number(4)) });
                    }
            }
            return signs[id];
        }
    }
}
