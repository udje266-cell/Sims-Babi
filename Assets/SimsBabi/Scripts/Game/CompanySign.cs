using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Le logo d'une entreprise jouée : une icône blanche sur une couleur. Le même sur le téléphone, à la mairie et dans la rue.</summary>
    public static class CompanyLogo
    {
        public static readonly string[] Icons = { "repas", "cuisine", "fete", "etoile", "soleil", "coeur", "plante", "trophee" };

        /// <summary>Assez foncées pour porter du blanc, même en plein soleil.</summary>
        public static readonly Color[] Colors =
        {
            new Color(0.12f, 0.31f, 0.72f), new Color(0.08f, 0.43f, 0.26f), new Color(0.72f, 0.16f, 0.16f), new Color(0.73f, 0.31f, 0.04f),
            new Color(0.42f, 0.22f, 0.62f), new Color(0.04f, 0.4f, 0.43f), new Color(0.7f, 0.15f, 0.41f), new Color(0.36f, 0.23f, 0.14f),
        };

        public static byte Encode(int icon, int color) => (byte)(icon * Company.LogoColors + color);
        public static string IconOf(byte logo) => Icons[logo / Company.LogoColors % Icons.Length];
        public static Color ColorOf(byte logo) => Colors[logo % Company.LogoColors % Colors.Length];

        public static void Draw(Transform parent, Rect area, byte logo)
        {
            float side = area.width * 0.58f, edge = (area.width - side) / 2f;
            Ui.Icon(Ui.Box(parent, area, ColorOf(logo)).transform, new Rect(edge, edge, side, side), IconOf(logo), Color.white);
        }
    }

    /// <summary>
    /// L'enseigne d'une entreprise jouée, dans la rue. Son nom est choisi par le joueur : il ne peut pas venir des planches d'images,
    /// donc il est écrit sur un petit canevas posé contre un panneau de la couleur du logo.
    /// </summary>
    public static class CompanySign
    {
        const float PixelsPerMeter = 200f, Thickness = 0.08f, Lift = 0.03f;

        /// <summary>Bas, avancée et taille de l'enseigne : là où les autres étals du même modèle portent la leur (Landmarks).</summary>
        static (float Bottom, float Z, float Width, float Height) PlaceOf(string kindId)
        {
            switch (kindId)
            {
                case "garba": return (2.5f, -1.86f, 4.4f, 1.05f);
                case "kiosque": return (2.5f, -1.28f, 2.6f, 0.66f);
                default: return (3.25f, -3.6f, 5f, 1.2f);
            }
        }

        /// <summary>Jusqu'où monte l'étal, enseigne comprise.</summary>
        public static float TopOf(CompanyKind kind)
        {
            (float bottom, _, _, float height) = PlaceOf(kind.Id);
            return Mathf.Max(StreetHouses.SizeOf(kind.Model).Height, bottom + height);
        }

        public static void Build(Shapes shapes, Transform parent, CompanyKind kind, string name, byte logo)
        {
            (float bottom, float z, float width, float height) = PlaceOf(kind.Id);
            float middle = bottom + height / 2f;
            var board = new MeshBuilder();
            board.Box(shapes.GetMaterial(CompanyLogo.ColorOf(logo)), new Vector3(0f, middle, z + Thickness / 2f), new Vector3(width + 0.1f, height, Thickness));
            board.Build(parent);

            RectTransform sheet = Ui.Rect(parent, "Enseigne");
            sheet.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            float wide = width * PixelsPerMeter, tall = height * PixelsPerMeter, side = tall * 0.7f, pad = tall * 0.15f;
            sheet.sizeDelta = new Vector2(wide, tall);
            sheet.localScale = Vector3.one / PixelsPerMeter;
            sheet.localPosition = new Vector3(0f, middle, z - Lift);
            sheet.localRotation = Quaternion.identity;
            Ui.Icon(sheet, new Rect(pad, pad, side, side), CompanyLogo.IconOf(logo), Color.white);
            float left = side + 2f * pad;
            Ui.Fit(Ui.Label(sheet, new Rect(left, 4f, wide - left - pad, tall - 8f), name, Mathf.RoundToInt(tall * 0.42f), Color.white));
        }
    }
}
