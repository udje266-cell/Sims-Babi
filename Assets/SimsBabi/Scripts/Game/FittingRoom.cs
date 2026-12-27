using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>L'essayage : le personnage du joueur dans la tenue regardée, à côté du menu.</summary>
    public sealed class FittingRoom
    {
        const int PixelWidth = 400, PixelHeight = 640;
        public const float Width = 400f;
        const float Height = 640f;

        /// <summary>Loin sous la ville, où rien d'autre n'entre dans le cadre.</summary>
        static readonly Vector3 Studio = new Vector3(40f, -500f, 0f);

        readonly RectTransform root;
        readonly Shapes shapes;
        RectTransform panel;
        GameObject stage;
        ClipPlayer model;
        Camera lens;
        RenderTexture picture;
        PlayerLook shown;
        float turn = -14f;

        public FittingRoom(RectTransform parent, Shapes shapes)
        {
            root = parent;
            this.shapes = shapes;
        }

        /// <param name="menuWidth">Largeur du menu ouvert à droite. Sans place à côté, comme sur une tablette, pas d'essayage.</param>
        public void Show(PlayerLook look, float menuWidth, string title)
        {
            if (Ui.Width < menuWidth + Width + 3f * Ui.Margin) return;
            if (panel == null) Open(look, menuWidth, title);
            else if (shown != null && Outfit.IsSame(shown, look)) return;
            else model.Body.GetComponent<Person>().Show(look);
            shown = Outfit.Copy(look);
            StudioLight.Render(lens);
        }

        void Open(PlayerLook look, float menuWidth, string title)
        {
            stage = new GameObject("Essayage");
            stage.transform.position = Studio;
            model = Look.Create(look, stage.transform, shapes, true);
            model.Play("Idle");
            model.Body.localRotation = Quaternion.Euler(0f, turn, 0f);

            picture = new RenderTexture(PixelWidth, PixelHeight, 24) { name = "Essayage" };
            var holder = new GameObject("Objectif");
            holder.transform.SetParent(stage.transform, false);
            float middle = look.Height * 0.0051f;
            holder.transform.localPosition = new Vector3(0f, middle + 0.25f, 4.6f);
            holder.transform.LookAt(Studio + Vector3.up * middle);
            lens = holder.AddComponent<Camera>();
            lens.enabled = false;
            lens.fieldOfView = 27f;
            lens.nearClipPlane = 0.1f;
            lens.farClipPlane = 9f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.clear;
            lens.targetTexture = picture;

            panel = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-2f * Ui.Margin - menuWidth, 144f), new Vector2(Width, Height), Ui.Window, "Essayage");
            // Sinon le mannequin reste dans le studio et se mélange au suivant.
            panel.gameObject.AddComponent<PanelLife>().Gone = Hide;
            Ui.Label(panel, new Rect(28f, 8f, 250f, 76f), title, Ui.Body);
            var image = Ui.Place(Ui.Rect(panel, "Personnage"), new Rect(0f, 0f, Width, Height)).gameObject.AddComponent<RawImage>();
            image.texture = picture;
            image.raycastTarget = false;
            Ui.Button(panel, new Rect(Width - Ui.Touch - 14f, 14f, Ui.Touch, Ui.Touch), null, Ui.Card, () =>
            {
                turn += 90f;
                model.Body.localRotation = Quaternion.Euler(0f, turn, 0f);
            }, Ui.Body, "tourner");
        }

        public void Tick()
        {
            if (panel == null) return;
            model.Tick(Time.deltaTime);
            StudioLight.Render(lens);
        }

        public void Hide()
        {
            if (panel == null) return;
            RectTransform closing = panel;
            panel = null;
            shown = null;
            lens.targetTexture = null;
            model.Dispose();
            Object.Destroy(stage);
            Object.Destroy(picture);
            Object.Destroy(closing.gameObject);
        }
    }
}
