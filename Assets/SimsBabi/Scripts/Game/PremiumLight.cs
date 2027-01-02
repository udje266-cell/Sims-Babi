using System;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SimsBabi.Game
{
    /// <summary>
    /// La lumière du style « Stylized Premium » : ciel en dégradé, soleil qui monte et se couche, ombres douces et bleutées.
    /// Dans toutes les rues de la ville ; dans les magasins et les maisons, GameManager garde son éclairage. Le reste du style (ombres, couleurs)
    /// est dans le niveau de qualité « Plateau » (Assets/Settings/Plateau_*), mis en entrant et retiré en sortant.
    /// </summary>
    public static class PremiumLight
    {
        /// <summary>Du plus beau au plus léger ; après le dernier, le réglage du reste de la ville.</summary>
        static readonly string[] PhoneLevels = { "Plateau", "Plateau léger" }, DeskLevels = { "Plateau ordinateur", "Plateau", "Plateau léger" };
        static string[] Levels => Desk.IsOn ? DeskLevels : PhoneLevels;
        /// <summary>En dessous, le téléphone garde les ombres simples : ciel et soleil changent quand même.</summary>
        const int MinMemoryMegabytes = 3500;
        const float Sunrise = 5.5f, Sunset = 18.9f, HighestSun = 64f, LowestSun = 9f;

        static readonly int Zenith = Shader.PropertyToID("_SkyZenith"), Horizon = Shader.PropertyToID("_SkyHorizon"), Glow = Shader.PropertyToID("_SkyGlow"),
            CloudLight = Shader.PropertyToID("_SkyCloudLight"), CloudShade = Shader.PropertyToID("_SkyCloudShade"), SunWay = Shader.PropertyToID("_SkySunWay"), Stars = Shader.PropertyToID("_SkyStars"),
            NightLamps = Shader.PropertyToID("_NightLamps"), NightWindows = Shader.PropertyToID("_NightWindows");

        /// <summary>La part des fenêtres allumées, heure par heure : les bureaux d'abord, puis quelques couche-tard.</summary>
        static readonly (float Hour, float Share)[] Windows =
        {
            (0f, 0.16f), (4f, 0.07f), (5.5f, 0.12f), (6.4f, 0f), (17.6f, 0f), (19f, 0.55f), (21f, 0.42f), (24f, 0.16f)
        };

        /// <summary>Les couleurs d'un moment de la journée ; entre deux moments, on passe de l'un à l'autre.</summary>
        sealed class Moment
        {
            public float Strength, Stars;
            public Color Zenith, Horizon, Glow, Sun, Sky, Side, Ground, CloudLight, CloudShade;
        }

        static readonly Moment Night = new Moment
        {
            Strength = 0.5f, Stars = 1f,
            Zenith = Rgb(0x0B1433), Horizon = Rgb(0x2B3A66), Glow = Rgb(0x000000), Sun = Rgb(0x8FA6E8),
            Sky = Rgb(0x6474B0), Side = Rgb(0x565C88), Ground = Rgb(0x3C3A54), CloudLight = Rgb(0x34406E), CloudShade = Rgb(0x1C2649)
        };
        static readonly Moment Dawn = new Moment
        {
            Strength = 0.75f,
            Zenith = Rgb(0x4A6CA8), Horizon = Rgb(0xF6C9A4), Glow = Rgb(0xFFB070), Sun = Rgb(0xFFC48C),
            Sky = Rgb(0x8E9CC6), Side = Rgb(0xB49C98), Ground = Rgb(0x6E5C58), CloudLight = Rgb(0xFFDCC0), CloudShade = Rgb(0xA896B0)
        };
        static readonly Moment Day = new Moment
        {
            Strength = 1.85f,
            Zenith = Rgb(0x1F6CBC), Horizon = Rgb(0xA9D2EA), Glow = Rgb(0xFFF0D0), Sun = Rgb(0xFFE5BC),
            Sky = Rgb(0x8FB2E4), Side = Rgb(0x98A4B8), Ground = Rgb(0x8A7864), CloudLight = Rgb(0xFFFFFF), CloudShade = Rgb(0xB9CBDC)
        };
        static readonly Moment Golden = new Moment
        {
            Strength = 2.1f,
            Zenith = Rgb(0x3A6CB0), Horizon = Rgb(0xF6C08A), Glow = Rgb(0xFFA84C), Sun = Rgb(0xFFB868),
            Sky = Rgb(0x8496CC), Side = Rgb(0x9C8C98), Ground = Rgb(0x84685A), CloudLight = Rgb(0xFFE2BC), CloudShade = Rgb(0xB294A4)
        };
        static readonly Moment Dusk = new Moment
        {
            Strength = 0.45f, Stars = 0.3f,
            Zenith = Rgb(0x2C427C), Horizon = Rgb(0xE6A884), Glow = Rgb(0xE08050), Sun = Rgb(0xF08A60),
            Sky = Rgb(0x7480B4), Side = Rgb(0x807690), Ground = Rgb(0x544C5C), CloudLight = Rgb(0xE6A088), CloudShade = Rgb(0x5E527C)
        };

        static readonly (float Hour, Moment Look)[] Hours =
        {
            (0f, Night), (5f, Night), (6.2f, Dawn), (8.5f, Day), (15.5f, Day), (17.5f, Golden), (18.8f, Dusk), (19.8f, Night), (24f, Night)
        };

        static readonly string[] Communes = { "abobo", "adjame", "attecoube", "bingerville", "cocody", "koumassi", "marcory", "plateau", "port-bouet", "treichville", "yopougon" };

        static Material sky;
        static int before = -1;

        /// <summary>Rang dans Levels.</summary>
        static int step;
        /// <summary>L'arrivée dans la rue ne compte pas ; ensuite, on juge sur quelques secondes.</summary>
        const float Settling = 6f, Window = 4f, LongestFrame = 0.25f, LowestRate = 27f;
        static float settling, watched;
        static int frames;

        public static bool IsOn { get; private set; }

        /// <summary>De combien le plan de la commune est tourné par rapport à la première : le soleil reste à sa place dans le ciel quand on passe de l'une à l'autre.</summary>
        public static float Turn { get; set; }

        /// <summary>0 le jour, 1 la nuit : lampadaires, halos et enseignes.</summary>
        public static float Lamps { get; private set; }

        /// <summary>Vrai dans toutes les rues : communes, quartiers et cités. Faux dans un magasin, au commissariat et en prison.</summary>
        public static bool Covers(string placeId) => Array.Exists(Communes, id => id == Area.ParentId(placeId));

        /// <summary>Les communes aux beaux boulevards : bancs, lampadaires et tables de pierre et de bronze.</summary>
        public static bool IsChic(string placeId) => Area.ParentId(placeId) is string parent && (parent == "plateau" || parent == "cocody" || parent == "marcory");

        /// <summary>Met ou retire le style. Sans effet s'il est déjà dans l'état voulu.</summary>
        public static void Use(bool isOn)
        {
            if (isOn == IsOn) return;
            IsOn = isOn;
            if (!isOn)
            {
                Lamps = 0f;
                LeaveLevel();
                RenderSettings.skybox = null;
                return;
            }
            // Un navigateur ne connaissait que sa propre mémoire : la page restait au réglage le plus simple. Sans réponse (iPhone), on commence un cran plus bas que l'application.
            // Une page a bien moins de mémoire que l'application sur le même téléphone : le plus beau réglage l'arrêtait.
            int memory = Desk.Megabytes;
            if (Desk.IsSpare || memory > 0 && memory < MinMemoryMegabytes) step = Levels.Length;
#if UNITY_WEBGL && !UNITY_EDITOR
            else if (!Desk.IsOn) step = Mathf.Max(step, 1);
#endif
            EnterLevel();
        }

        static void EnterLevel()
        {
            settling = Settling;
            watched = 0f;
            frames = 0;
            int level = step < Levels.Length ? Array.IndexOf(QualitySettings.names, Levels[step]) : -1;
            if (level < 0) return;
            before = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(level, false);
        }

        static void LeaveLevel()
        {
            if (before >= 0) QualitySettings.SetQualityLevel(before, false);
            before = -1;
        }

        /// <summary>Un téléphone qui peine passe au réglage plus léger, un cran à la fois. Il n'en remonte pas avant le prochain lancement : l'image ne doit pas clignoter.</summary>
        public static void Watch(float seconds)
        {
            // Un chargement ou un retour dans le jeu n'est pas une lenteur.
            if (step == Levels.Length || seconds > LongestFrame) return;
            if (settling > 0f)
            {
                settling -= seconds;
                return;
            }
            watched += seconds;
            frames++;
            if (watched < Window) return;
            bool isSlow = frames / watched < LowestRate;
            watched = 0f;
            frames = 0;
            if (!isSlow) return;
            LeaveLevel();
            step++;
            EnterLevel();
        }

        public static void Set(Light sun, Camera camera, float hour)
        {
            if (sky == null) sky = Resources.Load<Material>("Materiaux/Ciel");
            int next = 1;
            while (next < Hours.Length - 1 && Hours[next].Hour <= hour) next++;
            Moment a = Hours[next - 1].Look, b = Hours[next].Look;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Hours[next - 1].Hour, Hours[next].Hour, hour));

            // Le jour, l'astre est le soleil, haut à midi comme à Abidjan, et côté lagune : il éclaire les façades du carrefour ; la nuit, une lune fixe. Il s'éteint en changeant de rôle.
            bool isDay = hour > Sunrise && hour < Sunset;
            float progress = Mathf.InverseLerp(Sunrise, Sunset, hour);
            sun.transform.rotation = isDay
                ? Quaternion.Euler(Mathf.Lerp(LowestSun, HighestSun, Mathf.Sin(progress * Mathf.PI)), Mathf.Lerp(-95f, -265f, progress) + Turn, 0f)
                : Quaternion.Euler(48f, -145f + Turn, 0f);
            float change = Mathf.Min(Mathf.Abs(hour - Sunrise), Mathf.Abs(hour - Sunset));
            sun.intensity = Mathf.Lerp(a.Strength, b.Strength, t) * Mathf.Clamp01(change / 0.4f);
            sun.color = Color.Lerp(a.Sun, b.Sun, t);
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(a.Sky, b.Sky, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.Side, b.Side, t);
            RenderSettings.ambientGroundColor = Color.Lerp(a.Ground, b.Ground, t);

            // La brume prend la couleur de l'horizon : le bout de la ville s'y fond.
            Color horizon = Color.Lerp(a.Horizon, b.Horizon, t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 300f;
            RenderSettings.fogColor = horizon;

            // Pour toutes les matières : les vitres reflètent ce même ciel (Shaders/Ciel.hlsl).
            Give(Zenith, Color.Lerp(a.Zenith, b.Zenith, t));
            Give(Horizon, horizon);
            Give(Glow, isDay ? Color.Lerp(a.Glow, b.Glow, t) : Color.black);
            Give(CloudLight, Color.Lerp(a.CloudLight, b.CloudLight, t));
            Give(CloudShade, Color.Lerp(a.CloudShade, b.CloudShade, t));
            Shader.SetGlobalFloat(Stars, Mathf.Lerp(a.Stars, b.Stars, t));
            Shader.SetGlobalVector(SunWay, -sun.transform.forward);
            Lamps = hour > 12f ? Mathf.InverseLerp(18.1f, 18.6f, hour) : Mathf.InverseLerp(6.3f, 5.9f, hour);
            Shader.SetGlobalFloat(NightLamps, Lamps);
            Shader.SetGlobalFloat(NightWindows, WindowsAt(hour));
            RenderSettings.skybox = sky;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = horizon;
        }

        static float WindowsAt(float hour)
        {
            int next = 1;
            while (next < Windows.Length - 1 && Windows[next].Hour <= hour) next++;
            return Mathf.Lerp(Windows[next - 1].Share, Windows[next].Share, Mathf.InverseLerp(Windows[next - 1].Hour, Windows[next].Hour, hour));
        }

        /// <summary>Une couleur commune à toutes les matières n'est pas convertie par Unity : on la donne déjà linéaire.</summary>
        static void Give(int name, Color color) => Shader.SetGlobalVector(name, color.linear);

        static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
    }
}
