using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La cuisinière : le carnet de recettes, puis les gestes. À chaque geste, un repère va et vient ;
    /// on le touche au bon moment, quand il passe dans le vert.
    /// </summary>
    public sealed class CookScreen
    {
        const float Width = 1120f, Height = 690f, Pad = 20f, CardWidth = (Width - 4f * Pad) / 3f, CardHeight = 196f, Track = 740f;
        /// <summary>Pendant les gestes, une bande basse : on voit son personnage cuisiner au-dessus.</summary>
        const float StepHeight = 252f;
        /// <summary>Demi-largeur du vert, en part de la barre : elle grandit avec le niveau et rétrécit avec la recette.</summary>
        const float Zone = 0.1f, ZonePerLevel = 0.009f, ZonePerRecipe = 0.007f, Smallest = 0.05f;
        const float Speed = 0.6f, SpeedPerRecipe = 0.05f, SpeedPerStep = 0.07f, Pause = 0.8f;

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform panel;
        RectTransform needle;
        Text verdict;
        Recipe recipe;
        int stove, step, total, version;
        float time, center, wait;
        string drawn = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        /// <summary>Le geste à montrer sur le personnage ; None quand on ne joue pas de recette.</summary>
        public Habit Gesture => IsOpen && recipe != null && step < recipe.Steps.Length ? CookTools.Of(recipe.Steps[step]) : Habit.None;

        /// <summary>Une recette commence : la vue rejoint le personnage.</summary>
        public System.Action OnBegin;

        public CookScreen(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            version = client.PastimeVersion;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Width, Height), Ui.Window, "Cuisine");
            panel.gameObject.SetActive(false);
        }

        /// <param name="place">La cuisinière touchée, pour la cuisine sans jouer.</param>
        public void Open(int place)
        {
            stove = place;
            recipe = null;
            panel.gameObject.SetActive(true);
            DrawRecipes();
        }

        void Close()
        {
            // Partir au milieu : le plat brûle.
            if (recipe != null) client.Do(ActionKind.FinishCooking, "", 0);
            recipe = null;
            panel.gameObject.SetActive(false);
        }

        string State => $"{world.Provisions} {world.Skills.Level(Skill.Cooking)}";

        public void Tick()
        {
            if (!IsOpen) return;
            if (version != client.PastimeVersion)
            {
                version = client.PastimeVersion;
                if (client.Pastime == PastimeKind.Cooking) Begin(Recipe.Find(client.PastimeId));
            }
            if (recipe == null)
            {
                if (drawn != State) DrawRecipes();
                return;
            }
            if (wait > 0f)
            {
                wait -= Time.deltaTime;
                if (wait <= 0f) Next();
                return;
            }
            time += Time.deltaTime * (Speed + SpeedPerRecipe * recipe.Level + SpeedPerStep * step);
            needle.anchoredPosition = new Vector2(TrackLeft + Track * Needle - 7f, needle.anchoredPosition.y);
        }

        /// <summary>Le repère, de 0 à 1 et retour.</summary>
        float Needle => Mathf.PingPong(time, 1f);

        float Half => Mathf.Max(Smallest, Zone + ZonePerLevel * world.Skills.Level(Skill.Cooking) - ZonePerRecipe * recipe.Level);

        void DrawHeader(string title, string note)
        {
            Ui.Clear(panel);
            Ui.Pane(panel, new Rect(0f, 0f, Width, 92f), Ui.Accent, 40f, Color.clear);
            Ui.Icon(panel, new Rect(26f, 20f, 50f, 50f), "cuisine");
            Ui.Label(panel, new Rect(92f, 6f, 640f, 48f), title, Ui.Heading);
            Ui.Label(panel, new Rect(92f, 48f, 640f, 38f), note, Ui.Small);
            Ui.Button(panel, new Rect(Width - 220f, 0f, 200f, 92f), "Fermer", Color.clear, Close, Ui.Body, "fermer");
        }

        const float TrackLeft = 30f, TrackTop = 100f;

        void DrawRecipes()
        {
            panel.sizeDelta = new Vector2(Width, Height);
            drawn = State;
            int level = world.Skills.Level(Skill.Cooking);
            DrawHeader("Je cuisine", $"Niveau {level}, {world.Provisions} provision{(world.Provisions > 1 ? "s" : "")}");
            Ui.Bar(panel, new Rect(Width - 520f, 38f, 260f, 18f), world.Skills.Progress(Skill.Cooking), Color.white);
            for (int i = 0; i < Recipe.All.Count; i++)
            {
                Recipe dish = Recipe.All[i];
                bool isLocked = dish.Level > level;
                Image card = Ui.Box(panel, new Rect(Pad + i % 3 * (CardWidth + Pad), 112f + i / 3 * (CardHeight + Pad), CardWidth, CardHeight), Ui.Card);
                Ui.Picture(card.transform, new Rect(14f, 12f, 116f, 116f), $"plat_{(dish.Id == "poisson" ? "garba" : dish.Id)}", isLocked);
                Ui.Label(card.transform, new Rect(142f, 12f, CardWidth - 152f, 76f), dish.Name, Ui.Body);
                Ui.Label(card.transform, new Rect(142f, 90f, CardWidth - 152f, 36f), $"Faim +{dish.Hunger:0}", Ui.Small, Ui.Gain);
                string need = isLocked ? $"Niveau {dish.Level} demandé" : $"{dish.Provisions} provision{(dish.Provisions > 1 ? "s" : "")}";
                Ui.Label(card.transform, new Rect(20f, 142f, CardWidth - 40f, 40f), need, Ui.Small, isLocked || dish.Provisions > world.Provisions ? Ui.Warning : Ui.Muted);
                if (!isLocked) Ui.MakeClickable(card, () => client.Do(ActionKind.StartCooking, dish.Id, stove));
            }
            Ui.Label(panel, new Rect(Pad + 6f, 566f, 620f, 92f), "Plus tes gestes sont justes, plus le plat est bon. Tes invités mangent aussi.", Ui.Small, Ui.Muted);
            Ui.Button(panel, new Rect(Width - Pad - 400f, 566f, 400f, Ui.Touch), "Cuisiner sans jouer", Ui.Card, () =>
            {
                client.Do(ActionKind.UseFurniture, "", stove);
                Close();
            }, Ui.Body, "rapide");
        }

        void Begin(Recipe dish)
        {
            recipe = dish;
            step = total = 0;
            wait = 0f;
            OnBegin?.Invoke();
            DrawStep();
        }

        void DrawStep()
        {
            time = 0f;
            float half = Half;
            center = Random.Range(0.3f, 1f - half);
            Ui.Clear(panel);
            panel.sizeDelta = new Vector2(Width, StepHeight);
            Ui.Picture(panel, new Rect(18f, 10f, 78f, 78f), $"plat_{(recipe.Id == "poisson" ? "garba" : recipe.Id)}");
            Ui.Label(panel, new Rect(110f, 8f, 660f, 46f), recipe.Steps[step], Ui.Heading);
            Ui.Label(panel, new Rect(110f, 52f, 660f, 36f), $"{recipe.Name}, geste {step + 1} sur {recipe.Steps.Length}", Ui.Small, Ui.Muted);
            Ui.Box(panel, new Rect(TrackLeft, TrackTop, Track, 56f), Ui.Card);
            Ui.Box(panel, new Rect(TrackLeft + Track * (center - half), TrackTop, 2f * half * Track, 56f), Ui.Accent);
            Ui.Box(panel, new Rect(TrackLeft + Track * center - 14f, TrackTop, 28f, 56f), Color.Lerp(Ui.Accent, Color.white, 0.55f));
            needle = Ui.Box(panel, new Rect(TrackLeft - 7f, TrackTop - 10f, 14f, 76f), Color.white).rectTransform;
            verdict = Ui.Label(panel, new Rect(TrackLeft, 184f, Track, 48f), "Touche quand le trait passe dans le vert", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Button(panel, new Rect(Width - 310f, 96f, 290f, 136f), "Maintenant !", Ui.Accent, Stop, Ui.Heading);
            Ui.Button(panel, new Rect(Width - 210f, 8f, 190f, 76f), "Fermer", Color.clear, Close, Ui.Body, "fermer");
        }

        void Stop()
        {
            if (recipe == null || wait > 0f) return;
            // Au milieu du vert, 100 ; au bord, 60 ; dehors, la note tombe vite.
            float gap = Mathf.Abs(Needle - center) / Half;
            int score = gap <= 1f ? Mathf.RoundToInt(100f - 40f * gap) : Mathf.RoundToInt(Mathf.Max(0f, 60f - 40f * gap));
            total += score;
            verdict.text = score >= 88 ? "Parfait !" : score >= 60 ? "Bien" : "Raté";
            Daylight.Write(verdict, score >= 60 ? Ui.Gain : Ui.Warning);
            wait = Pause;
        }

        void Next()
        {
            step++;
            if (step < recipe.Steps.Length)
            {
                DrawStep();
                return;
            }
            client.Do(ActionKind.FinishCooking, "", total / recipe.Steps.Length);
            recipe = null;
            panel.gameObject.SetActive(false);
        }
    }
}
