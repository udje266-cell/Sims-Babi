using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Un papier du jeu, en grand : carte d'identité, permis ou carte grise. S'ouvre quand quelqu'un le montre, se ferme au toucher.
    /// Rien d'officiel dessus : ni drapeau, ni armoiries, ni âge.
    /// </summary>
    public sealed class PaperCard
    {
        const float Width = 980f, Height = 620f, Edge = 14f, Band = 104f, Pad = 32f;

        /// <summary>Un papier arrivé pendant que l'on conduit ou que l'on écrit attend un peu, puis se perd.</summary>
        const long HoldMilliseconds = 20000;

        static readonly Color[] Bands = { new Color(0.13f, 0.27f, 0.6f), new Color(0.05f, 0.4f, 0.37f), new Color(0.3f, 0.34f, 0.4f) };
        static readonly string[] Titles = { "CARTE D'IDENTITÉ", "PERMIS DE CONDUIRE", "CARTE GRISE" };

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly FaceShelf faces;
        readonly CarPicture cars;
        Paper held;
        long heldAt;

        public bool IsOpen => root.gameObject.activeSelf;

        public PaperCard(Transform parent, OnlineClient client, Shapes shapes)
        {
            this.client = client;
            faces = new FaceShelf(shapes);
            cars = new CarPicture(shapes);
            root = Ui.Fill(parent, "Papier montré");
            root.gameObject.AddComponent<Daylight>();
            var veil = root.gameObject.AddComponent<Image>();
            veil.color = Ui.Veil;
            Ui.MakeClickable(veil, Close);
            veil.GetComponent<Button>().transition = Selectable.Transition.None;
            root.gameObject.SetActive(false);
            client.PaperShown += paper =>
            {
                // La rue et la maison ont chacune la leur : seule celle qui est à l'écran répond.
                if (!parent.gameObject.activeInHierarchy) return;
                held = paper;
                heldAt = client.Now;
            };
        }

        public void Tick()
        {
            if (held != null)
            {
                if (client.Now > heldAt + HoldMilliseconds) held = null;
                else if (!client.IsDriving && !client.IsDeskOpen && !IsTyping) Show(held);
            }
            if (IsOpen) faces.Tick();
        }

        static bool IsTyping
        {
            get
            {
                EventSystem events = EventSystem.current;
                GameObject chosen = events != null ? events.currentSelectedGameObject : null;
                return chosen != null && chosen.TryGetComponent(out InputField field) && field.isFocused;
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.gameObject.SetActive(false);
            Ui.Clear(root);
            faces.Clear();
            cars.Release();
        }

        /// <param name="color">Couleur de la voiture, connue seulement pour la sienne.</param>
        public void Show(Paper paper, int color = 0)
        {
            if (color == 0) color = paper.CarColor;
            held = null;
            // Une version plus récente du jeu peut montrer un papier inconnu ici.
            if ((int)paper.Kind >= Titles.Length) return;
            Close();
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            Color tint = Bands[(int)paper.Kind];
            RectTransform card = Ui.Anchored(root, Vector2.one * 0.5f, new Vector2(0f, 24f), new Vector2(Width, Height), tint, "Carte");
            // Toucher la carte la ferme aussi.
            card.GetComponent<Glass>().raycastTarget = false;
            Shrink(Ui.Label(card, new Rect(Pad + Edge, 0f, 600f, Band), Titles[(int)paper.Kind], Ui.Title));
            Ui.Label(card, new Rect(Width - Pad - Edge - 280f, 0f, 280f, Band), "Ville de Babi", Ui.Heading, null, TextAnchor.MiddleRight);

            float inside = Width - 2f * Edge, tall = Height - Band - Edge;
            Transform sheet = Ui.Pane(card, new Rect(Edge, Band, inside, tall), Color.white, Daylight.Corner, Color.clear).transform;
            AddRings(sheet, inside, tall, tint);
            if (paper.Kind == PaperKind.CarPapers) DrawCar(sheet, inside, paper, color);
            else DrawPerson(sheet, inside, paper);

            Transform strip = Ui.Box(sheet, new Rect(Pad, tall - 98f, inside - 2f * Pad, 76f), Color.Lerp(tint, Color.white, 0.86f)).transform;
            if (paper.Number.Length > 0) Shrink(Ui.Label(strip, new Rect(24f, 0f, 540f, 76f), "N°\u00A0" + paper.Number, 38));
            Ui.Label(strip, new Rect(inside - 2f * Pad - 304f, 0f, 280f, 76f), "Document du jeu", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            RectTransform hint = Ui.Anchored(root, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(460f, 56f), Ui.Panel, "Aide");
            hint.GetComponent<Glass>().raycastTarget = false;
            Ui.Label(hint, new Rect(0f, 0f, 460f, 56f), "Touche l'écran pour fermer", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
        }

        /// <summary>Grands anneaux pâles, comme le fond d'un vrai papier.</summary>
        static void AddRings(Transform sheet, float width, float height, Color tint)
        {
            RectTransform zone = Ui.Place(Ui.Rect(sheet, "Fond"), new Rect(Daylight.Corner, 6f, width - 2f * Daylight.Corner, height - 12f));
            zone.gameObject.AddComponent<RectMask2D>();
            tint.a = 0.06f;
            for (int i = 0; i < 3; i++)
            {
                float side = 760f - i * 220f;
                Ui.Box(zone, new Rect(zone.sizeDelta.x - 180f - side / 2f, 200f - side / 2f, side, side), tint, "_anneau");
            }
        }

        void DrawPerson(Transform sheet, float inside, Paper paper)
        {
            const float face = 322f, x = Pad + face + 36f;
            float wide = inside - x - Pad;
            if (paper.Look != null) faces.Show(sheet, new Rect(Pad, 36f, face, face), paper.OwnerId, paper.Look, 512);
            Field(sheet, x, 32f, wide, "Nom", Protocol.FamilyName(paper.OwnerName));
            Field(sheet, x, 116f, wide, "Prénom", Protocol.FirstName(paper.OwnerName));
            Field(sheet, x, 200f, wide, "Commune", PlaceName(paper.HomeId));
            if (paper.Kind == PaperKind.Licence) Field(sheet, x, 284f, wide, "Valable pour", "Voiture et moto");
            // Vide aussi quand le métier est illégal : les deux se lisent pareil.
            else Field(sheet, x, 284f, wide, "Métier", Job.Find(paper.JobId)?.Name ?? "Sans profession");
        }

        void DrawCar(Transform sheet, float inside, Paper paper, int color)
        {
            const float picture = 460f, x = Pad + picture + 32f;
            float wide = inside - x - Pad;
            CarModel model = CarModel.Find(paper.CarId);
            Transform frame = Ui.Box(sheet, new Rect(Pad, 48f, picture, 290f), Ui.Card).transform;
            if (model != null)
            {
                bool hasColor = Fleet.Vehicles.TryGetValue(model.File, out Fleet.Vehicle look) && color >= 0 && color < look.Colors.Length;
                var photo = Ui.Place(Ui.Rect(frame, "Voiture"), new Rect(10f, 35f, picture - 20f, 220f)).gameObject.AddComponent<RawImage>();
                photo.texture = cars.Large(model.File, hasColor ? color : 0);
                photo.raycastTarget = false;
            }
            Field(sheet, x, 32f, wide, "Modèle", model != null ? model.Name : "Inconnu");
            Field(sheet, x, 116f, wide, "Genre", model == null ? "Véhicule" : model.IsMoto ? "Moto" : model.IsWork ? "Transport de passagers" : "Voiture");
            Field(sheet, x, 200f, wide, "Propriétaire", paper.OwnerName);
            Field(sheet, x, 284f, wide, "Commune", PlaceName(paper.HomeId));
        }

        static void Field(Transform sheet, float x, float y, float width, string label, string value)
        {
            Ui.Label(sheet, new Rect(x, y, width, 32f), label, Ui.Small, Ui.Muted);
            Shrink(Ui.Label(sheet, new Rect(x, y + 30f, width, 46f), string.IsNullOrEmpty(value) ? "–" : value, Ui.Heading));
        }

        /// <summary>« Niangon, Yopougon » ; la commune seule quand il n'y a pas d'adresse.</summary>
        static string PlaceName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "Sans adresse";
            string commune = Abidjan.City.Find(Area.ParentId(id))?.Name;
            string place = Abidjan.City.FindPlace(id)?.Name ?? commune ?? "–";
            return commune == null || commune == place ? place : $"{place}, {commune}";
        }

        /// <summary>Rétrécit un texte trop long, sans passer sous la taille lisible.</summary>
        internal static Text Shrink(Text text)
        {
            Ui.Fit(text);
            text.resizeTextMinSize = Mathf.Min(Ui.Small, text.fontSize);
            return text;
        }
    }
}
