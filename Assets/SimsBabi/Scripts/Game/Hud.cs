using System;
using System.Collections.Generic;
using System.Globalization;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface construite par code : horloge, argent, besoins et catalogue.</summary>
    public sealed class Hud : MonoBehaviour
    {
        const float MessageSeconds = 3f;

        static readonly Color PanelColor = new Color(0.09f, 0.11f, 0.16f, 0.88f);
        static readonly Color ButtonColor = new Color(0.2f, 0.25f, 0.35f);
        static readonly Color ActiveColor = new Color(0.9f, 0.5f, 0.12f);
        static readonly Color Good = new Color(0.35f, 0.8f, 0.4f);
        static readonly Color Bad = new Color(0.9f, 0.25f, 0.2f);
        static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

        readonly List<Image> speedButtons = new List<Image>();
        readonly List<Image> simButtons = new List<Image>();
        readonly Image[] needBars = new Image[Needs.Count];

        GameManager game;
        Font font;
        Text clock, money, simName, simActivity, message, buildHint;
        Image buildButton;
        GameObject buildPanel, messagePanel;
        float messageUntil;

        public void Initialize(GameManager manager)
        {
            game = manager;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            BuildTopBar();
            BuildSimPanel();
            BuildCatalog();
            BuildMessage();

            game.World.Message += ShowMessage;
        }

        void OnDestroy()
        {
            if (game != null && game.World != null) game.World.Message -= ShowMessage;
        }

        void BuildTopBar()
        {
            RectTransform bar = Panel(transform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(900f, 64f));
            clock = Label(bar, new Rect(20f, 12f, 230f, 40f), 26, TextAnchor.MiddleLeft);
            money = Label(bar, new Rect(250f, 12f, 200f, 40f), 26, TextAnchor.MiddleLeft);

            string[] labels = { "Pause", "x1", "x5", "x20" };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                speedButtons.Add(Button(bar, new Rect(460f + i * 72f, 12f, 66f, 40f), labels[i], () => game.SetSpeed(index)));
            }
            buildButton = Button(bar, new Rect(756f, 12f, 128f, 40f), "Construire", game.ToggleBuild);
        }

        void BuildSimPanel()
        {
            RectTransform panel = Panel(transform, new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(380f, 370f));

            for (int i = 0; i < game.World.Sims.Count; i++)
            {
                SimAgent sim = game.World.Sims[i];
                simButtons.Add(Button(panel, new Rect(16f + i * 118f, 14f, 110f, 34f), sim.Name, () => game.Select(sim)));
            }

            simName = Label(panel, new Rect(16f, 56f, 348f, 32f), 24, TextAnchor.MiddleLeft);
            simActivity = Label(panel, new Rect(16f, 88f, 240f, 32f), 18, TextAnchor.MiddleLeft);
            Button(panel, new Rect(264f, 88f, 100f, 32f), "Annuler", () => game.Selected.CancelAll());

            for (int i = 0; i < Needs.Count; i++)
            {
                float y = 134f + i * 37f;
                Label(panel, new Rect(16f, y, 100f, 28f), 18, TextAnchor.MiddleLeft).text = Needs.Label((NeedType)i);
                Image background = Box(panel, new Rect(120f, y + 5f, 244f, 18f), new Color(1f, 1f, 1f, 0.12f));
                Image bar = Box(background.rectTransform, new Rect(), Good);
                bar.rectTransform.anchorMin = Vector2.zero;
                bar.rectTransform.anchorMax = Vector2.one;
                bar.rectTransform.offsetMin = bar.rectTransform.offsetMax = Vector2.zero;
                needBars[i] = bar;
            }
        }

        void BuildCatalog()
        {
            const float buttonWidth = 138f;
            int count = FurnitureCatalog.All.Count + 2;
            RectTransform panel = Panel(transform, new Vector2(1f, 0f), new Vector2(-16f, 16f),
                new Vector2(32f + count * buttonWidth, 130f));
            buildPanel = panel.gameObject;
            buildHint = Label(panel, new Rect(20f, 8f, count * buttonWidth, 34f), 20, TextAnchor.MiddleLeft);

            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(20f + i * buttonWidth, 48f, buttonWidth - 8f, 66f);
                if (i < FurnitureCatalog.All.Count)
                {
                    FurnitureDefinition definition = FurnitureCatalog.All[i];
                    Button(panel, rect, $"{definition.Name}\n{FormatMoney(definition.Price)}",
                        () => game.Build.SelectFurniture(definition));
                }
                else if (i == FurnitureCatalog.All.Count)
                {
                    Button(panel, rect, "Murs", () => game.Build.SelectTool(BuildTool.Wall));
                }
                else
                {
                    Button(panel, rect, "Vendre", () => game.Build.SelectTool(BuildTool.Sell));
                }
            }
        }

        void BuildMessage()
        {
            RectTransform panel = Panel(transform, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(620f, 48f));
            messagePanel = panel.gameObject;
            message = Label(panel, new Rect(10f, 4f, 600f, 40f), 22, TextAnchor.MiddleCenter);
            messagePanel.SetActive(false);
        }

        void ShowMessage(string text)
        {
            message.text = text;
            messageUntil = Time.unscaledTime + MessageSeconds;
            messagePanel.SetActive(true);
        }

        void LateUpdate()
        {
            if (game == null) return;

            clock.text = game.World.Clock.ToString();
            money.text = FormatMoney(game.World.Money);
            for (int i = 0; i < speedButtons.Count; i++)
                speedButtons[i].color = i == game.SpeedIndex ? ActiveColor : ButtonColor;
            for (int i = 0; i < simButtons.Count; i++)
                simButtons[i].color = game.World.Sims[i] == game.Selected ? ActiveColor : ButtonColor;

            SimAgent sim = game.Selected;
            simName.text = $"{sim.Name} : {MoodLabel(sim.Needs.Mood)}";
            simActivity.text = sim.QueuedCount > 0 ? $"{sim.ActivityLabel} (+{sim.QueuedCount})" : sim.ActivityLabel;
            for (int i = 0; i < needBars.Length; i++)
            {
                float ratio = sim.Needs[(NeedType)i] / Needs.Max;
                needBars[i].rectTransform.anchorMax = new Vector2(ratio, 1f);
                needBars[i].color = Color.Lerp(Bad, Good, ratio);
            }

            buildButton.color = game.Build.Active ? ActiveColor : ButtonColor;
            if (buildPanel.activeSelf != game.Build.Active) buildPanel.SetActive(game.Build.Active);
            if (game.Build.Active) buildHint.text = game.Build.Hint;
            if (messagePanel.activeSelf && Time.unscaledTime > messageUntil) messagePanel.SetActive(false);
        }

        static string FormatMoney(int amount) => amount.ToString("N0", French) + " F";

        static string MoodLabel(float mood)
        {
            if (mood >= 75f) return "en pleine forme";
            if (mood >= 55f) return "ça va";
            if (mood >= 35f) return "bof";
            return "à bout";
        }

        RectTransform Panel(Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Image image = CreateChild<Image>(parent, "Panneau");
            image.color = PanelColor;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        Image Box(RectTransform parent, Rect area, Color color)
        {
            Image image = CreateChild<Image>(parent, "Boîte");
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, area);
            return image;
        }

        Text Label(RectTransform parent, Rect area, int size, TextAnchor alignment)
        {
            Text text = CreateChild<Text>(parent, "Texte");
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            Place(text.rectTransform, area);
            return text;
        }

        Image Button(RectTransform parent, Rect area, string label, Action onClick)
        {
            Image image = Box(parent, area, ButtonColor);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            // Sans navigation clavier, sinon la barre d'espace réactive le dernier bouton cliqué.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                onClick();
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            });
            Label(image.rectTransform, new Rect(0f, 0f, area.width, area.height), 18, TextAnchor.MiddleCenter).text = label;
            return image;
        }

        /// <summary>Place un élément depuis le coin haut gauche de son parent.</summary>
        static void Place(RectTransform rect, Rect area)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = area.size;
        }

        static T CreateChild<T>(Transform parent, string childName) where T : Component
        {
            var child = new GameObject(childName, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }
    }
}
