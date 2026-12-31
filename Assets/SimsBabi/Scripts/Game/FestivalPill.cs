using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>« Tu es à la fête » : une petite pastille en bas, entre le joystick et les menus, quand le serveur compte le joueur parmi les invités.</summary>
    public sealed class FestivalPill
    {
        const float Width = 300f, Height = 60f;
        const long RefreshMilliseconds = 60000;

        readonly OnlineClient client;
        readonly GameObject root;
        long askAt;
        string street = "";

        public FestivalPill(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            RectTransform pill = Ui.Capsule(parent, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(Width, Height), "Fête");
            pill.GetComponent<Graphic>().raycastTarget = false;
            pill.gameObject.AddComponent<UnderPhone>();
            Ui.Icon(pill, new Rect(22f, 11f, 38f, 38f), "fete", Ui.Accent);
            Ui.Label(pill, new Rect(72f, 0f, Width - 88f, Height), "Tu es à la fête", Ui.Small);
            root = pill.gameObject;
            root.SetActive(false);
        }

        /// <param name="hasRoom">Menu fermé, rien qui couvre le bas de l'écran.</param>
        public void Tick(bool hasRoom)
        {
            // Le décor de la rue vient de cette liste : on la redemande en changeant de rue, puis de temps en temps.
            if (client.IsInStreet && (street != client.StreetCommuneId || client.Now >= askAt) && !client.IsWaitingFor(ActionKind.AskFestivals))
            {
                street = client.StreetCommuneId;
                askAt = client.Now + RefreshMilliseconds;
                client.Do(ActionKind.AskFestivals);
            }
            bool isThere = false;
            if (hasRoom)
                foreach (Festival one in client.Festivals) isThere |= one.IsThere && one.IsOn(client.Now);
            if (root.activeSelf != isThere) root.SetActive(isThere);
        }
    }
}
