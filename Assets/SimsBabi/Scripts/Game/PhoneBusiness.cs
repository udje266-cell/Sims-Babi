using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Business : acheter un commerce, puis le suivre. Ce qui se fait sur place attend que le patron soit devant.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color BusinessColor = new Color(0.56f, 0.4f, 0.12f);
        static readonly string[] Tastes = { "La clientèle adore", "Ça se vend bien", "Pas vraiment le quartier" };
        BusinessKind trade;
        int tradeCommune;

        Businesses Trades => world.Businesses;
        Business Owned => Trades.Find(trade.Id);

        /// <summary>Ce qui fait refaire les pages : les commerces, et si l'on est devant l'un d'eux.</summary>
        string BusinessState
        {
            get
            {
                string state = $"{Trades.IsOpen} {world.Job?.Id}";
                foreach (Business one in Trades.Owned)
                    state += $" {one.kindId} {one.level} {one.option} {one.till} {one.stock} {one.trouble} {one.hasManager} {one.DaysLeft(world.Clock.Day)} {IsAt(one)}";
                return state;
            }
        }

        /// <summary>Commerces fermés ou avec un ennui.</summary>
        int Troubled()
        {
            int count = 0;
            foreach (Business one in Trades.Owned)
                if (one.Trouble != null || one.WhyClosed(world.Clock.Day) != null) count++;
            return count;
        }

        /// <summary>Même règle que le serveur : devant sa porte, ou n'importe où dans la rue s'il n'y a pas trouvé de place.</summary>
        bool IsAt(Business business)
        {
            if (!client.IsInStreet || client.Me == null || client.StreetCommuneId != business.communeId) return false;
            foreach (Facade shop in client.Facades.Values)
            {
                // Une entreprise jouée peut porter le même genre : ce n'est pas ce commerce.
                if (shop.IsCompany || shop.BusinessId != business.kindId || shop.Id != client.PlayerId) continue;
                client.Me.Walk.At(client.Now, out MapPoint position, out _);
                return StreetMap.Distance(position, Plots.Of(StreetMap.Of(business.communeId))[shop.Plot].Door) <= Protocol.CounterMeters;
            }
            return true;
        }

        /// <summary>Depuis la rue, devant son commerce.</summary>
        public void OpenBusiness(string kindId)
        {
            if (!Phone.HasSim || !Phone.IsSmart || Trades.Find(kindId) == null) return;
            trade = BusinessKind.Find(kindId);
            Open(ShowHome);
            Go(ShowBusinesses);
            Go(ShowMine);
        }

        // ---------------------------------------------------------------- Liste

        void ShowBusinesses()
        {
            Head("Business");
            bool canQuit = world.Job != null && Trades.Owned.Count > 0;
            RectTransform list = List(4f, (client.CompanyOffers.Count + (HasCompany ? 1 : 0) + (Trades.IsOpen ? BusinessKind.All.Count + (canQuit ? 1 : 0) : 0)) * Row);
            int row = 0;
            AddCompanyRows(list, ref row);
            // Les commerces à acheter restent cachés tant que le serveur ne les a pas ouverts.
            if (!Trades.IsOpen) return;
            foreach (Business one in Trades.Owned)
            {
                BusinessKind kind = one.Kind;
                string problem = one.WhyClosed(world.Clock.Day);
                AddRow(list, row++ * Row, kind.Icon, problem != null ? Ui.Red : one.Trouble != null ? Ui.Warning : Ui.Accent, kind.Name,
                    problem != null ? "Fermé" : one.Trouble != null ? "Un ennui à régler" : $"En caisse : {Ui.Money(one.till)}", () => Show(kind, ShowMine));
            }
            if (canQuit) AddRow(list, row++ * Row, "travail", Ui.Disabled, "Quitter mon travail", world.Job.Name, () => Go(ShowQuit));
            foreach (BusinessKind kind in BusinessKind.All)
                if (Trades.Find(kind.Id) == null) AddRow(list, row++ * Row, kind.Icon, BusinessColor, kind.Name, $"{kind.Trade}, {Millions(kind.Price)}", () => Show(kind, ShowTrade));
        }

        void Show(BusinessKind kind, Action next)
        {
            trade = kind;
            tradeCommune = Math.Max(0, IndexOf(world.Commune?.Id ?? ""));
            Go(next);
        }

        int IndexOf(string communeId)
        {
            for (int i = 0; i < world.City.Communes.Count; i++)
                if (world.City.Communes[i].Id == communeId) return i;
            return -1;
        }

        static string Millions(int amount) => $"{amount / 1000000f:0.#} M F".Replace('.', ',');

        void ShowQuit()
        {
            if (world.Job == null)
            {
                Back();
                return;
            }
            Confirm("Quitter ton travail ?", world.Job.Name, world.Salary, "C'est ton salaire du mois. Les journées déjà faites te seront payées.", "Quitter",
                () => client.Do(ActionKind.QuitJob), ShowBusinesses);
        }

        // ---------------------------------------------------------------- Achat

        void ShowTrade()
        {
            Head(trade.Trade);
            Commune commune = world.City.Communes[tradeCommune];
            float y = TitleHeight + 6f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 50f), trade.Name, Ui.Heading);
            y += 58f;
            PriceLine(ref y, "Prix", Ui.Money(trade.Price), Ui.GoldEdge, Ui.Body);
            PriceLine(ref y, "Par mois", "environ " + Millions(trade.Monthly), Ui.Gain);
            PriceLine(ref y, "Équipe", $"{trade.Staff} personnes");
            PriceLine(ref y, "+10 %", trade.AssetName, trade.HasAsset(world) ? Ui.Gain : (Color?)null);
            if (trade.Swing > 1f) PriceLine(ref y, "Attention", "Certains jours perdent", Ui.Warning);

            y += 10f;
            Turn(y, commune.Name, () => tradeCommune = (tradeCommune + world.City.Communes.Count - 1) % world.City.Communes.Count, () => tradeCommune = (tradeCommune + 1) % world.City.Communes.Count);
            y += Ui.Touch;
            bool isBest = Array.IndexOf(trade.BestCommunes, commune.Id) >= 0;
            Ui.Label(page, new Rect(Pad, y, Column, 40f), isBest ? "Il marche mieux ici" : "Choisis sa commune", Ui.Small, isBest ? Ui.Gain : Ui.Muted, TextAnchor.MiddleCenter);

            string problem = Trades.WhyCannotBuy(trade);
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 14f;
            if (problem != null) Ui.Label(page, new Rect(Pad + 6f, y + 44f, Column - 12f, bottom - y - 48f), problem, Ui.Small, Ui.Warning, TextAnchor.UpperCenter);
            Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), "Acheter", problem == null ? Ui.Accent : Ui.Disabled, problem == null ? () => Go(ShowTradeConfirm) : (Action)null, Ui.Body);
        }

        void ShowTradeConfirm()
        {
            Commune commune = world.City.Communes[tradeCommune];
            Confirm("Acheter ce commerce ?", $"{trade.Name}, {commune.Name}", trade.Price, "Payé avec La Vague. Il ne changera plus de commune. Passe le voir au moins une fois par jour réel.", "Acheter",
                () => client.Do(ActionKind.BuyBusiness, $"{trade.Id} {commune.Id}"), ShowBusinesses);
        }

        /// <summary>Un choix entre deux flèches.</summary>
        void Turn(float y, string label, Action before, Action after)
        {
            void Arrow(float x, string icon, Action onClick) => Ui.Button(page, new Rect(x, y, Ui.Touch, Ui.Touch), null, Ui.Card, () =>
            {
                onClick();
                Draw();
            }, Ui.Body, icon);
            Arrow(Pad, "precedent", before);
            Ui.Label(page, new Rect(Pad + Ui.Touch, y, Column - 2f * Ui.Touch, Ui.Touch), label, Ui.Body, null, TextAnchor.MiddleCenter);
            Arrow(Pad + Column - Ui.Touch, "suivant", after);
        }

        // ---------------------------------------------------------------- Le sien

        void ShowMine()
        {
            Business one = Owned;
            if (one == null)
            {
                Back();
                return;
            }
            Head(trade.Name);
            int today = world.Clock.Day;
            bool isHere = IsAt(one);
            string place = world.City.Find(one.communeId).Name, closed = one.WhyClosed(today), away = $"Va le voir à {place}";
            BusinessTrouble trouble = one.Trouble;
            const float card = 128f;
            int rows = trouble != null ? 9 : 8;
            RectTransform list = List(4f, card + rows * Row);

            int days = one.DaysLeft(today);
            string line = closed != null ? $"Fermé. {closed}." : trouble != null ? trouble.Text : $"Ouvert à {place}. Il tourne encore {GameClock.RealTime(days)} sans toi.";
            Image notice = Ui.Box(list, new Rect(0f, 0f, Inside, card - 8f), closed != null || trouble != null ? Ui.Gold : Ui.Card);
            Ui.Label(notice.transform, new Rect(20f, 6f, Inside - 40f, card - 20f), line, Ui.Small);

            float y = card;
            void Line(string icon, string title, string detail, Action onClick, string value = "", Color? color = null)
            {
                AddRow(list, y, icon, onClick != null ? Ui.Accent : Ui.Disabled, title, detail, onClick, value, color);
                y += Row;
            }
            void OnSpot(string icon, string title, string detail, ActionKind kind, int number, string value, Color? color = null) =>
                Line(icon, title, isHere ? detail : away, isHere ? () => client.Do(kind, one.kindId, number) : (Action)null, value, color);

            if (trouble != null) OnSpot("alerte", trouble.Fix, "La recette baisse de 30 %", ActionKind.FixBusiness, 0, Ui.Money(one.FixPrice(world)), Ui.Warning);
            if (one.till == 0) OnSpot("argent", "Saluer l'équipe", "La caisse est vide", ActionKind.CollectBusiness, 0, "");
            else OnSpot("argent", one.till > 0 ? "Vider la caisse" : "Couvrir les pertes", "Sur La Vague", ActionKind.CollectBusiness, 0, Ui.Money(one.till), one.till > 0 ? Ui.Gain : Ui.Warning);

            // Autant de jours que le solde le permet.
            int missing = Math.Max(0, Business.StockLimit - one.stock), bought = Math.Min(missing, world.Wave.Balance / Math.Max(1, one.StockPrice));
            string reserve = $"{GameClock.RealTime(one.stock)} sur {GameClock.RealTime(Business.StockLimit)}";
            if (missing == 0) Line("colis", "Réserve pleine", reserve, null);
            else if (bought == 0) Line("colis", "Remplir la réserve", reserve, null, Ui.Money(one.StockPrice), Ui.Warning);
            else OnSpot("colis", "Remplir", reserve, ActionKind.StockBusiness, one.stock + bought, Ui.Money(bought * one.StockPrice));

            Line(trade.Icon, one.Option.Name, Tastes[Math.Abs(one.option - Business.StandingOf(world.City.Find(one.communeId)))], () => Go(ShowOptions));
            Line("groupe", one.hasManager ? "Renvoyer le gérant" : "Prendre un gérant", one.hasManager ? "Il tient 4 jours réels sans toi" : "20 % du bénéfice",
                () => client.Do(ActionKind.SetManager, one.kindId, one.hasManager ? 0 : 1));
            if (one.level == Business.MaxLevel) Line("monter", "Niveau 3 sur 3", "On ne peut pas faire plus grand", null);
            else if (!world.Wave.CanPay(one.UpgradePrice)) Line("monter", "Agrandir", "Solde insuffisant", null, Millions(one.UpgradePrice), Ui.Warning);
            else Line("monter", "Agrandir", isHere ? $"Vers le niveau {one.level + 1}" : away, isHere ? () => Go(ShowUpgrade) : (Action)null, Millions(one.UpgradePrice));
            Line("lecture", "Les comptes", $"Hier : {Ui.Money(one.lastProfit)}", () => Go(ShowBooks));
            Line("argent", "Vendre", "Repris à 70 %", () => Go(ShowSale), Millions(one.ResaleValue));
        }

        void ShowOptions()
        {
            Business one = Owned;
            if (one == null)
            {
                Back();
                return;
            }
            Head("Formule");
            string problem = Trades.WhyCannotChoose(one);
            for (int i = 0; i < trade.Options.Length; i++)
            {
                int pick = i;
                bool isCurrent = i == one.option;
                float y = TitleHeight + 8f + i * 132f;
                Image row = Ui.Box(page, new Rect(Pad, y, Column, 122f), isCurrent ? Ui.Accent : Ui.Card);
                Ui.Label(row.transform, new Rect(22f, 12f, Column - 40f, 44f), trade.Options[i].Name, Ui.Body);
                Ui.Label(row.transform, new Rect(22f, 60f, Column - 40f, 44f), trade.Options[i].Detail, Ui.Small, isCurrent ? Color.white : Ui.Muted);
                if (!isCurrent && problem == null) Ui.MakeClickable(row, () =>
                {
                    client.Do(ActionKind.SetBusiness, one.kindId, pick);
                    BackTo(ShowMine);
                });
            }
            Ui.Label(page, new Rect(Pad + 6f, TitleHeight + 420f, Column - 12f, 120f), problem != null ? problem + "." : "Chaque quartier a ses goûts. Tu peux en changer une fois par jour de jeu.", Ui.Small, Ui.Muted, TextAnchor.UpperCenter);
        }

        void ShowUpgrade() => Confirm("Agrandir ?", $"{trade.Name}, niveau {Owned?.level + 1}", Owned?.UpgradePrice ?? 0, "Plus de clients, une équipe plus grande, et des marchandises qui partent plus vite.", "Agrandir",
            () => client.Do(ActionKind.UpgradeBusiness, trade.Id), ShowMine);

        void ShowSale() => Confirm("Vendre ce commerce ?", trade.Name, Math.Max(0, (Owned?.ResaleValue ?? 0) + (Owned?.till ?? 0)), "Caisse comprise. Les marchandises restent à l'acheteur.", "Vendre",
            () => client.Do(ActionKind.SellBusiness, trade.Id), ShowBusinesses);

        /// <summary>Un mois sans ennui, au niveau d'aujourd'hui.</summary>
        void ShowBooks()
        {
            Business one = Owned;
            if (one == null)
            {
                Back();
                return;
            }
            Head("Les comptes");
            float y = TitleHeight + 14f;
            double profit = one.MonthlyProfit(world), ordinary = trade.Monthly * (double)one.Size;
            int Sized(int amount) => (int)Math.Round(amount * (double)one.Size);
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 44f), "Un mois ordinaire", Ui.Body);
            y += 52f;
            PriceLine(ref y, "Recette", Ui.Money(Sized(trade.Takings)));
            PriceLine(ref y, "Marchandises", "−" + Ui.Money(Sized(trade.Stock)));
            PriceLine(ref y, $"Équipe de {Sized(trade.Staff)}", "−" + Ui.Money(Sized(trade.Wages)));
            PriceLine(ref y, "Impôts", "−" + Ui.Money(Sized(trade.Taxes)));
            double gap = profit - ordinary;
            if (Math.Abs(gap) >= 1) PriceLine(ref y, "Formule, lieu, atout", (gap > 0 ? "+" : "−") + Ui.Money((int)Math.Abs(gap)), gap > 0 ? Ui.Gain : Ui.Warning);
            double manager = one.hasManager ? profit * Business.ManagerShare / 100 : 0;
            if (manager > 0) PriceLine(ref y, "Gérant", "−" + Ui.Money((int)manager));
            PriceLine(ref y, "Bénéfice", Ui.Money((int)(profit - manager)), Ui.Gain, Ui.Body);
            y += 24f;
            PriceLine(ref y, "Hier", Ui.Money(one.lastProfit), one.lastProfit < 0 ? Ui.Warning : (Color?)null);
            PriceLine(ref y, "Depuis l'achat", Ui.Money(one.totalProfit));
            PriceLine(ref y, $"Atout : {trade.AssetName}", trade.HasAsset(world) ? "oui" : "non", trade.HasAsset(world) ? Ui.Gain : Ui.Muted);
        }
    }
}
