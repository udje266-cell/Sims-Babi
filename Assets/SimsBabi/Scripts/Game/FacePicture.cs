using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Photo du visage du joueur pour son portrait, prise une fois avec le vrai personnage.</summary>
    public static class FacePicture
    {
        const int Size = 320;

        /// <summary>La photo se fait loin sous la ville, où rien d'autre n'entre dans le cadre.</summary>
        static readonly Vector3 Studio = new Vector3(0f, -500f, 0f);

        public static Texture Take(PlayerLook look, Shapes shapes)
        {
            var stage = new GameObject("Photo");
            stage.transform.position = Studio;
            ClipPlayer model = Look.Create(look, stage.transform, shapes, true);
            model.Body.localRotation = Quaternion.Euler(0f, -14f, 0f);

            var picture = new RenderTexture(Size, Size, 24) { name = "Portrait" };
            var lens = new GameObject("Objectif");
            lens.transform.SetParent(stage.transform, false);
            // Le milieu du visage est à 91 % de la taille.
            float face = look.Height * 0.0091f;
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

            model.Dispose();
            Object.Destroy(stage);
            return picture;
        }
    }
}
