using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Photographie un personnage en pleine lumière, quelle que soit l'heure du jeu, puis remet l'éclairage de la ville.</summary>
    public static class StudioLight
    {
        public static void Render(Camera lens)
        {
            Light sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindFirstObjectByType<Light>();
            Quaternion angle = sun.transform.rotation;
            (float strength, Color tint, bool fog) = (sun.intensity, sun.color, RenderSettings.fog);
            (Color sky, Color side, Color ground) = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);

            // Devant, un peu au-dessus et de côté : le visage n'est jamais à contre-jour.
            sun.transform.rotation = Quaternion.Euler(28f, 200f, 0f);
            sun.intensity = 1.25f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            RenderSettings.fog = false;
            RenderSettings.ambientSkyColor = new Color(0.8f, 0.82f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.66f, 0.64f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.42f, 0.38f);
            lens.Render();

            sun.transform.rotation = angle;
            (sun.intensity, sun.color, RenderSettings.fog) = (strength, tint, fog);
            (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (sky, side, ground);
        }
    }
}
