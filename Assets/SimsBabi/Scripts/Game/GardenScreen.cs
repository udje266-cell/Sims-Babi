using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le bac potager : semer, arroser une fois par jour, récolter. Pour arroser, on tient le bouton et on lâche dans le vert.</summary>
    public sealed class GardenScreen
    {
        const float Width = 900f, Height = 600f, Pad = 24f, Inside = Width - 2f * Pad, RowHeight = 108f;
        const float Pour = 0.55f, PourPerSprout = 0.12f, Zone = 0.09f, ZonePerLevel = 0.008f;

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform panel;
        Hold can;
        RectTransform water;
        float poured, center;
        bool isPouring;
        string drawn = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        public GardenScreen(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Width, Height), Ui.Window, "Potager");
            panel.gameObject.SetActive(false);
        }

        public void Open()
        {
            panel.gameObject.SetActive(true);
            Draw();
        }

        void Close() => panel.gameObject.SetActive(false);

        string State => $"{world.Garden.Crop?.Id} {world.Garden.Grown} {world.Garden.IsThirsty} {world.Skills.Level(Skill.Gardening)} {world.Funds}";

        float Half => Zone + ZonePerLevel * world.Skills.Level(Skill.Gardening);

        public void Tick()
        {
            if (!IsOpen) return;
            if (drawn != State) Draw();
            if (water == null) return;
            if (can.IsHeld)
            {
                isPouring = true;
                poured = Mathf.Min(1f, poured + Time.deltaTime * (Pour + PourPerSprout * world.Garden.Grown));
                water.sizeDelta = new Vector2(Inside * poured, water.sizeDelta.y);
            }
            else if (isPouring) Stop();
        }

        void Stop()
        {
            isPouring = false;
            water = null;
            float gap = Mathf.Abs(poured - center) / Half;
            client.Do(ActionKind.WaterGarden, "", gap <= 1f ? Mathf.RoundToInt(100f - 40f * gap) : Mathf.RoundToInt(Mathf.Max(0f, 60f - 30f * gap)));
        }

        void Draw()
        {
            drawn = State;
            water = null;
            Garden garden = world.Garden;
            int level = world.Skills.Level(Skill.Gardening);
            Ui.Clear(panel);
            Ui.Pane(panel, new Rect(0f, 0f, Width, 92f), Ui.Accent, 40f, Color.clear);
            Ui.Icon(panel, new Rect(26f, 20f, 50f, 50f), "plante");
            Ui.Label(panel, new Rect(92f, 6f, 560f, 48f), garden.Crop != null ? garden.Crop.Name : "Bac potager", Ui.Heading);
            Ui.Label(panel, new Rect(92f, 48f, 560f, 38f), $"Jardinage, niveau {level}", Ui.Small);
            Ui.Button(panel, new Rect(Width - 220f, 0f, 200f, 92f), "Fermer", Color.clear, Close, Ui.Body, "fermer");
            if (garden.Crop == null) DrawSeeds(level);
            else if (garden.IsRipe) DrawHarvest(garden);
            else DrawGrowth(garden);
        }

        void DrawSeeds(int level)
        {
            for (int i = 0; i < Crop.All.Count; i++)
            {
                Crop crop = Crop.All[i];
                bool isLocked = crop.Level > level;
                Image row = Ui.Box(panel, new Rect(Pad, 110f + i * (RowHeight + 12f), Inside, RowHeight), Ui.Card);
                Ui.Picture(row.transform, new Rect(14f, 6f, 96f, 96f), $"culture_{crop.Id}", isLocked);
                Ui.Label(row.transform, new Rect(128f, 10f, 420f, 48f), crop.Name, Ui.Body);
                Ui.Label(row.transform, new Rect(128f, 56f, 470f, 40f), $"{crop.Days} jours, se vend {Ui.Money(crop.Price)}", Ui.Small, Ui.Muted);
                if (isLocked) Ui.Label(row.transform, new Rect(Inside - 246f, 0f, 230f, RowHeight), $"Niveau {crop.Level} demandé", Ui.Small, Ui.Warning, TextAnchor.MiddleCenter);
                else Ui.Button(row.transform, new Rect(Inside - 246f, 8f, 230f, Ui.Touch), $"Semer {Ui.Money(crop.Seeds)}", Ui.Accent, () => client.Do(ActionKind.PlantCrop, crop.Id));
            }
        }

        void DrawGrowth(Garden garden)
        {
            Ui.Picture(panel, new Rect(Pad, 104f, 180f, 180f), $"culture_{garden.Crop.Id}");
            Ui.Label(panel, new Rect(230f, 112f, Width - 254f, 52f), $"Pousse : jour {garden.Grown} sur {garden.Crop.Days}", Ui.Body);
            Ui.Bar(panel, new Rect(230f, 176f, Width - 254f, 24f), (float)garden.Grown / garden.Crop.Days, Ui.Accent);
            Ui.Label(panel, new Rect(230f, 212f, Width - 254f, 56f), garden.Grown > 0 ? $"Soin {garden.Care * 100f:0} %" : "Un arrosage par jour, sans noyer les plants.", Ui.Small, Ui.Muted);
            if (!garden.IsThirsty)
            {
                Ui.Label(panel, new Rect(Pad, 340f, Inside, 120f), "La terre est humide. Reviens arroser demain.", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
                return;
            }
            float half = Half;
            poured = 0f;
            isPouring = false;
            center = Random.Range(0.5f, 0.92f - half);
            Ui.Label(panel, new Rect(Pad, 300f, Inside, 44f), "Tiens pour verser, lâche dans le vert", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Box(panel, new Rect(Pad, 358f, Inside, 56f), Ui.Card);
            Ui.Box(panel, new Rect(Pad + Inside * (center - half), 358f, 2f * half * Inside, 56f), Ui.Accent);
            water = Ui.Box(panel, new Rect(Pad, 374f, 0f, 24f), new Color(0.35f, 0.72f, 0.98f)).rectTransform;
            can = Hold.Add(Ui.Button(panel, new Rect(Pad, 440f, Inside, 130f), "Arroser", Ui.Accent, () => { }, Ui.Heading, "eau"));
        }

        void DrawHarvest(Garden garden)
        {
            Ui.Picture(panel, new Rect(Width / 2f - 120f, 100f, 240f, 240f), $"culture_{garden.Crop.Id}");
            Ui.Label(panel, new Rect(Pad, 346f, Inside, 56f), "C'est prêt !", 38, null, TextAnchor.MiddleCenter);
            Ui.Label(panel, new Rect(Pad, 404f, Inside, 44f), $"Soin {garden.Care * 100f:0} %", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Button(panel, new Rect(Pad, 468f, Inside / 2f - 10f, 104f), $"Vendre {Ui.Money(garden.SalePrice)}", Ui.Accent, () => client.Do(ActionKind.Harvest, "", 1), Ui.Body, "argent");
            Ui.Button(panel, new Rect(Pad + Inside / 2f + 10f, 468f, Inside / 2f - 10f, 104f), $"Garder, {garden.Meals} repas", Ui.Card, () => client.Do(ActionKind.Harvest, "", 0), Ui.Body, "frigo");
        }
    }
}
