using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Photo du visage du joueur pour son portrait, prise une fois avec le vrai personnage.</summary>
    public static class FacePicture
    {
        const int Usual = 320;

        /// <summary>La photo se fait loin sous la ville, où rien d'autre n'entre dans le cadre.</summary>
        static readonly Vector3 Studio = new Vector3(0f, -500f, 0f);

        /// <param name="child">Un enfant ou un adolescent du jeu ; null pour un adulte.</param>
        /// <param name="size">Côté de la photo, en pixels.</param>
        public static Texture Take(PlayerLook look, Shapes shapes, Child child = null, int size = Usual)
        {
            var stage = new GameObject("Photo");
            stage.transform.position = Studio;
            if (child != null && child.Stage == ChildStage.Baby)
            {
                GameObject baby = shapes.AddModel(stage.transform, "bebe", Vector3.zero);
                shapes.Tint(baby, "peau", ChildBody.PlainSkin(look));
                shapes.Tint(baby, "pastel", ChildBody.OnesieOf(child));
                // Redressé, face à l'objectif.
                baby.transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
                return Shoot(stage, BabyFace, size);
            }
            ClipPlayer model = Look.Create(look, stage.transform, shapes, true, 0f, child);
            model.Body.localRotation = Quaternion.Euler(0f, -14f, 0f);

            // Le milieu du visage est à 91 % de la taille.
            Texture picture = Shoot(stage, look.Height * (child == null ? 0.0091f : ChildBody.Of(child).Eyes * 0.01f - 0.0002f), size);
            model.Dispose();
            return picture;
        }

        const float BabyFace = 0.17f;

        /// <summary>Prend la photo, puis range tout.</summary>
        /// <param name="face">Hauteur du milieu du visage.</param>
        static Texture Shoot(GameObject stage, float face, int size)
        {
            var picture = new RenderTexture(size, size, 24) { name = "Portrait" };
            var lens = new GameObject("Objectif");
            lens.transform.SetParent(stage.transform, false);
            lens.transform.localPosition = new Vector3(0f, face + 0.03f, 1.25f);
            lens.transform.LookAt(Studio + Vector3.up * (face - 0.02f));
            var camera = lens.AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 17f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = picture;
            StudioLight.Render(camera);
            camera.targetTexture = null;

            Object.Destroy(stage);
            return picture;
        }
    }
}
