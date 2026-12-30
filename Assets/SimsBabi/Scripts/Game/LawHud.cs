using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Niveau de recherche, en étoiles. Caché tant que la police ne cherche pas le joueur.</summary>
    public sealed class WantedStars
    {
        const float Width = 214f;

        readonly GameObject root;
        readonly Image[] stars = new Image[Law.MaxWanted];
        readonly bool isLight;

        public WantedStars(Transform parent, Vector2 anchor, Vector2 offset)
        {
            RectTransform pill = Ui.Capsule(parent, anchor, offset, new Vector2(Width, Purse.Height), "Recherché");
            root = pill.gameObject;
            isLight = Daylight.Covers(parent);
            Ui.Icon(pill, new Rect(20f, 13f, 38f, 38f), "police", Ui.Warning);
            for (int i = 0; i < stars.Length; i++) stars[i] = Ui.Icon(pill, new Rect(68f + i * 44f, 12f, 40f, 40f), "etoile", Ui.GoldEdge);
            root.SetActive(false);
        }

        public void Tick(Law law)
        {
            if (root.activeSelf != law.Wanted > 0) root.SetActive(law.Wanted > 0);
            for (int i = 0; i < stars.Length; i++) stars[i].color = isLight ? i < law.Wanted ? Daylight.Red : Daylight.Track : i < law.Wanted ? Ui.GoldEdge : Ui.Disabled;
        }
    }

    /// <summary>Dans la rue : alerte pendant une poursuite, et temps restant en prison.</summary>
    public sealed class LawHud
    {
        readonly OnlineClient client;
        readonly WantedStars stars;
        readonly GameObject chase, prison;
        readonly Text timeLeft, bail, advice;

        public LawHud(RectTransform root, OnlineClient client)
        {
            this.client = client;
            stars = new WantedStars(root, Vector2.one, new Vector2(-Ui.Margin, -100f));

            RectTransform alert = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(640f, 116f), Ui.Red, "Poursuite");
            chase = alert.gameObject;
            Ui.Icon(alert, new Rect(24f, 30f, 56f, 56f), "police", Color.white);
            Ui.Label(alert, new Rect(98f, 12f, 300f, 48f), "La police te suit !", Ui.Body);
            advice = Ui.Label(alert, new Rect(98f, 58f, 300f, 42f), "", Ui.Small);
            Ui.Button(alert, new Rect(418f, 14f, 206f, Ui.Touch), "Me rendre", Ui.Selected, () => client.Do(ActionKind.Surrender), Ui.Body);

            RectTransform cell = Ui.Anchored(root, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 16f), new Vector2(620f, 228f), Ui.Panel, "Peine");
            prison = cell.gameObject;
            Ui.Icon(cell, new Rect(24f, 36f, 50f, 50f), "cadenas", Ui.GoldEdge);
            Ui.Label(cell, new Rect(92f, 14f, 210f, 42f), "Sortie dans", Ui.Small, Ui.Muted);
            timeLeft = Ui.Label(cell, new Rect(92f, 54f, 210f, 52f), "", Ui.Heading);
            Ui.Label(cell, new Rect(280f, 14f, 264f, 94f), "Travailler enlève\n1 minute de peine", Ui.Small, Ui.Muted);
            Image pay = Ui.Button(cell, new Rect(18f, 119f, 584f, Ui.Touch), null, Ui.Card, () => client.Do(ActionKind.PayBail));
            Ui.Icon(pay.transform, new Rect(24f, 24f, 44f, 44f), "crabe");
            bail = Ui.Label(pay.transform, new Rect(86f, 0f, 480f, Ui.Touch), "", Ui.Body);
            chase.SetActive(false);
            prison.SetActive(false);
        }

        public void Tick(World life)
        {
            if (life == null) return;
            stars.Tick(life.Law);
            bool isJailed = life.Law.IsJailed;
            Show(chase, client.IsChased && !isJailed);
            if (chase.activeSelf) advice.text = client.MyCar == null ? "Cours ou cache-toi" : client.IsDriving ? "Sème-la, sans t'arrêter" : "Au chauffeur de la semer";
            Show(prison, isJailed);
            int seconds = life.Law.JailSeconds;
            timeLeft.text = $"{seconds / 60}:{seconds % 60:00}";
            bail.text = $"Payer la caution, {Ui.Money(life.Law.Bail)}";
            bail.color = Daylight.Writing(bail.transform.parent, life.Wave.CanPay(life.Law.Bail) ? Color.white : Ui.Warning);
        }

        static void Show(GameObject target, bool isVisible)
        {
            if (target.activeSelf != isVisible) target.SetActive(isVisible);
        }
    }
}
