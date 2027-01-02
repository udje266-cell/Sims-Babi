using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Devant sa propre maison : sa boîte aux lettres. Les factures du mois y arrivent ; on y poste un livre imprimé, et l'on y lit ce que les éditeurs répondent.</summary>
    public sealed class MailboxMenu
    {
        const float PillWidth = 340f, PillHeight = 72f, BoxHeight = 1.9f, ReachMeters = 4.5f;

        readonly OnlineClient client;
        readonly RectTransform pill;
        readonly Text pillText;
        readonly ArtScreen screen;
        readonly BillsScreen bills;
        Vector3 box;

        public MailboxMenu(Transform parent, OnlineClient client)
        {
            this.client = client;
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "Boîte aux lettres");
            pill.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "message", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            bills = new BillsScreen(parent, client, () => screen.OpenMailbox());
            screen = new ArtScreen(parent, client, bills.Open);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), () =>
            {
                if (HasPrinted) screen.OpenMailbox();
                else bills.Open();
            });
            pill.gameObject.SetActive(false);
            Desk.Pin(pill);
        }

        public void Close()
        {
            screen.Close();
            bills.Close();
        }

        /// <summary>Depuis la pastille rouge, où que l'on soit dans la rue.</summary>
        public void OpenBills() => bills.Open();

        bool HasPrinted
        {
            get
            {
                foreach (Work work in client.World.Arts.Works)
                    if (work.stage == WorkStage.Printed) return true;
                return false;
            }
        }

        public void Tick(Camera view, float labelScale)
        {
            bool isNear = client.Me != null && client.MyCar == null && !client.World.Law.IsJailed && FindBox();
            if (!isNear) screen.Close();
            screen.Tick();
            bills.Tick();
            bool isShown = isNear && !screen.IsOpen && !bills.IsOpen;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);
            if (!isShown) return;
            pillText.text = HasPrinted ? "Poster mon livre" : client.World.OpenBills > 0 || client.World.Debt > 0 ? "Mes factures" : "Boîte aux lettres";
            Ui.Fit(pillText);
            Vector3 at = view.WorldToScreenPoint(box + Vector3.up * BoxHeight);
            pill.anchoredPosition = new Vector2(Mathf.Clamp(at.x * labelScale, PillWidth / 2f + Ui.Margin, Ui.Width - PillWidth / 2f - Ui.Margin), Mathf.Clamp(at.y * labelScale, 250f, Ui.Height - 440f));
        }

        /// <summary>La boîte de sa maison, si elle est à portée.</summary>
        bool FindBox()
        {
            World world = client.World;
            if (!world.HasHome || world.IsStaying || client.StreetCommuneId != world.StreetId) return false;
            IReadOnlyList<Plot> plots = Plots.Of(StreetMap.Of(client.StreetCommuneId));
            client.Me.Walk.At(client.Now, out MapPoint position, out _);
            foreach (KeyValuePair<int, Facade> pair in client.Facades)
            {
                if (pair.Value.Id != client.PlayerId || pair.Value.IsBusiness || pair.Value.IsCompany || pair.Value.IsBuilding || pair.Value.House == null) continue;
                box = StreetHouses.MailboxAt(plots[pair.Key]);
                return StreetMap.Distance(position, plots[pair.Key].Door) < ReachMeters;
            }
            return false;
        }
    }
}
