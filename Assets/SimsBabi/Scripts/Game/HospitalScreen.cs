using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le réveil à l'hôpital : la facture, par-dessus tout le reste. Il revient après une coupure tant qu'il n'a pas été fermé.</summary>
    public sealed class HospitalScreen
    {
        const float Width = 860f, Pad = 44f, Line = 62f;

        readonly RectTransform root;
        readonly OnlineClient client;
        GameObject shown;
        string drawn = "";

        public HospitalScreen(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Fill(parent, "Hôpital");
            // Sous les messages et l'état de la connexion.
            root.SetAsFirstSibling();
        }

        public void Tick()
        {
            Hospital hospital = client.World.Hospital;
            string state = hospital.IsWakingUp ? $"{hospital.Paid} {hospital.Debt} {client.IsWaitingFor(ActionKind.LeaveHospital)}" : "";
            if (state == drawn) return;
            drawn = state;
            if (shown != null) Object.Destroy(shown);
            shown = null;
            if (hospital.IsWakingUp) Draw(hospital);
        }

        void Draw(Hospital hospital)
        {
            RectTransform veil = Ui.Fill(root, "Voile");
            shown = veil.gameObject;
            // Rien de ce qui est derrière ne se touche.
            veil.gameObject.AddComponent<Image>().color = Ui.Veil;
            int left = Hospital.Bill - hospital.Paid;
            bool owedBefore = hospital.Debt > left;
            float height = 566f + (owedBefore ? Line : 0f);
            RectTransform panel = Ui.Anchored(veil, Vector2.one * 0.5f, Vector2.zero, new Vector2(Width, height), Ui.Window, "Facture");
            Ui.Box(panel, new Rect(Pad, 34f, 100f, 100f), Ui.Red, "_rond");
            Ui.Icon(panel, new Rect(Pad + 24f, 58f, 52f, 52f), "coeur", Color.white);
            Ui.Label(panel, new Rect(Pad + 124f, 28f, Width - 2f * Pad - 124f, 60f), "Tu t'es réveillé à l'hôpital", Ui.Heading);
            Ui.Label(panel, new Rect(Pad + 124f, 86f, Width - 2f * Pad - 124f, 50f), "Tu es tombé de faim. Tu gardes tout le reste.", Ui.Small, Ui.Muted);

            float y = 164f;
            void Row(string label, int amount, Color color)
            {
                Ui.Label(panel, new Rect(Pad, y, 460f, Line), label, Ui.Body);
                Ui.Label(panel, new Rect(Width - Pad - 300f, y, 300f, Line), Ui.Money(amount), Ui.Body, color, TextAnchor.MiddleRight);
                y += Line;
            }
            Row("Facture", Hospital.Bill, Color.white);
            Row("Déjà payé", hospital.Paid, Ui.Gain);
            Row("Reste à payer", left, left > 0 ? Ui.Warning : Color.white);
            if (owedBefore) Row("Avec l'ancienne dette", hospital.Debt, Ui.Warning);
            Ui.Label(panel, new Rect(Pad, y + 6f, Width - 2f * Pad, 84f), hospital.Debt > 0
                ? $"À chaque fin de mois, {Ui.Money(Hospital.MonthlyPayment)} au plus, si tu les as.\nTu peux tout payer quand tu veux, dans ton budget." : "Tout est réglé.", Ui.Small, Ui.Muted);
            bool isWaiting = client.IsWaitingFor(ActionKind.LeaveHospital);
            Ui.Button(panel, new Rect(Pad, height - Ui.Touch - 30f, Width - 2f * Pad, Ui.Touch), "Rentrer", isWaiting ? Ui.Disabled : Ui.Accent,
                isWaiting ? null : () => client.Do(ActionKind.LeaveHospital), Ui.Body, "maison");
        }
    }
}
