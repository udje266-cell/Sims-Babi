using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Le service d'un joueur dans son entreprise, et le client devant lui.</summary>
    public sealed class FirmShift
    {
        public Firm Firm;
        public CompanyOrder Order = new CompanyOrder { IsOnShift = true };

        /// <summary>Heure du prochain client, puis celle jusqu'où le service est compté.</summary>
        public long NextAt, CountedAt;

        /// <summary>Pourquoi plus aucun client ne vient, pour ne le dire qu'une fois.</summary>
        public string Told = "";
    }

    /// <summary>Tenir son entreprise : service, clients du jeu, clients joueurs, et sa place dans la rue.</summary>
    public sealed partial class GameServer
    {
        const int ShiftMilliseconds = 250, OrderPauseSpread = 2000;
        long nextShifts;
        int lastFirmOrder;

        /// <summary>Entreprises montrées quelque part en ce moment.</summary>
        readonly HashSet<Firm> shownFirms = new HashSet<Firm>();

        // ---------------------------------------------------------------- Le service

        /// <summary>Devant sa porte. Rue pleine, l'entreprise n'a pas trouvé de place : on travaille là où l'on est.</summary>
        bool IsAtFirm(Player player, Firm firm) => player.Instance != null && player.District.Commune.Id == firm.Company.CommuneId
            && (!firm.Streets.TryGetValue(player.Instance, out int plot) || StreetMap.Distance(PlaceOf(player.Walk), Plots.Of(StreetMap.Of(firm.Company.CommuneId))[plot].Door) <= Protocol.CounterMeters);

        /// <summary>Vérifié en prenant son service, puis pendant tout le service. Null si tout va bien.</summary>
        string WhyCannotServe(Player player, Firm firm) =>
            !player.IsConnected ? "Connexion perdue"
            : player.Car != null ? "Descends d'abord de voiture"
            : player.IsChased || player.Escort != null || player.Account.World.Law.IsJailed ? "La police s'occupe de toi"
            : player.Body != BodyState.Standing ? "Relève-toi d'abord"
            : player.HasPost ? "Quitte d'abord ton poste"
            : player.OnDuty != DutyKind.None || player.Rescue != null || player.Held != null ? "Finis d'abord ton intervention et ton service en ville"
            : player.IsWorking || trips.Exists(trip => trip.Driver == player) ? "Finis d'abord tes courses"
            : player.Desk != null ? "Ferme d'abord ton guichet La Vague"
            : !IsAtFirm(player, firm) ? $"Va devant {firm.Company.Name}, à {CommuneName(firm.Company.CommuneId)}" : null;

        void StartShift(Player player)
        {
            if (player.Shift != null) return;
            Firm firm = FirmOf(player.Account.Id);
            string problem = firm == null ? NoFirmText : WhyCannotServe(player, firm)
                ?? (firm.OnShift.Count >= firm.Company.Stage.MaxOnShift ? $"Déjà {firm.OnShift.Count} personnes en service : il n'y a plus de place" : null);
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            player.Shift = new FirmShift { Firm = firm, CountedAt = Now, NextAt = Now + FirstCustomerMilliseconds };
            firm.OnShift.Add(player);
            ShowFirm(firm);
            ShowFacade(firm);
            SendShiftOrder(player);
            player.Notify($"Tu es en service chez {firm.Company.Name}. Sers les clients comme ils le demandent.");
        }

        void StopShift(Player player, string reason)
        {
            FirmShift shift = player.Shift;
            if (shift == null) return;
            CountShift(player, Now);
            player.Shift = null;
            shift.Firm.OnShift.Remove(player);
            ShowFirm(shift.Firm);
            ShowFacade(shift.Firm);
            // Son bilan reste à l'écran.
            shift.Order.IsOnShift = false;
            shift.Order.Number = 0;
            SendShiftOrder(player, shift.Order);
            if (reason.Length > 0) player.Notify(reason);
        }

        /// <summary>Le temps servi compte pour la paie, en minutes entières ; le reste attend le prochain service.</summary>
        void CountShift(Player player, long now)
        {
            FirmShift shift = player.Shift;
            StaffNote note = shift.Firm.NoteOf(player.Account.Id);
            note.LeftoverMs += Math.Max(0, now - shift.CountedAt);
            shift.CountedAt = now;
            int minutes = (int)(note.LeftoverMs / 60000);
            if (minutes == 0 || !(shift.Firm.Company.Find(player.Account.Id) is { } member)) return;
            note.LeftoverMs -= minutes * 60000L;
            member.Worked += minutes;
            ShowFirm(shift.Firm);
            isFirmDirty = true;
        }

        void TickShifts(long now)
        {
            if (now < nextShifts) return;
            nextShifts = now + ShiftMilliseconds;
            foreach (Player player in players.Values)
                if (player.Shift != null) KeepShift(player, now);
        }

        void KeepShift(Player player, long now)
        {
            FirmShift shift = player.Shift;
            if (WhyCannotServe(player, shift.Firm) is { } problem)
            {
                StopShift(player, $"Service terminé. {problem}.");
                return;
            }
            CountShift(player, now);
            CompanyOrder order = shift.Order;
            if (order.Number != 0)
            {
                if (now < order.Until) return;
                order.Missed++;
                CountClient(player, false);
                player.Notify("Le client en a eu assez d'attendre.");
                NextClient(player);
            }
            else if (now >= shift.NextAt) CallClient(player, now);
        }

        void CountClient(Player player, bool isServed)
        {
            Firm firm = player.Shift.Firm;
            if (!(firm.Company.Find(player.Account.Id) is { } member)) return;
            if (isServed)
            {
                member.Served++;
                WinDay(firm, member);
            }
            else member.Missed++;
            ShowFirm(firm);
            isFirmDirty = true;
        }

        void NextClient(Player player)
        {
            FirmShift shift = player.Shift;
            shift.Order.Number = 0;
            shift.NextAt = Now + CompanyOrder.PauseSeconds * 1000 + dice.Next(-OrderPauseSpread, OrderPauseSpread + 1);
            SendShiftOrder(player);
        }

        /// <summary>Un client du jeu demande quelque chose que l'on peut encore lui vendre.</summary>
        void CallClient(Player player, long now)
        {
            FirmShift shift = player.Shift;
            Company one = shift.Firm.Company;
            CompanyItem[] items = one.Kind.Items;
            int room = one.Stage.DayLimit - one.SoldToday;
            List<int> choices = Enumerable.Range(0, items.Length).Where(i => one.PriceOf(i) <= room && one.PriceOf(i) <= one.Stock).ToList();
            if (choices.Count == 0 || !shift.Firm.HasRoom(one.Stage.DayLimit))
            {
                string reason = Enumerable.Range(0, items.Length).All(i => one.PriceOf(i) > room) ? "La recette du jour est faite : plus de clients du jeu avant minuit, heure du jeu. Les joueurs peuvent toujours acheter."
                    : choices.Count == 0 ? "Plus de marchandises : personne ne peut être servi." : "La caisse est pleine.";
                if (shift.Told != reason) player.Notify(reason);
                shift.Told = reason;
                shift.NextAt = now + FirstCustomerMilliseconds;
                return;
            }
            shift.Told = "";
            CompanyOrder order = shift.Order;
            order.Number = ++lastFirmOrder;
            order.Item = (byte)choices[dice.Next(choices.Count)];
            order.Extra = (byte)dice.Next(one.Kind.Extras.Length);
            order.Until = now + CompanyOrder.PatienceSeconds * 1000;
            SendShiftOrder(player);
        }

        /// <summary>L'article et la façon justes : prix entier. Un seul des deux : moitié prix. Sinon, le client s'en va.</summary>
        void ServeOrder(Player player, string number, int answer)
        {
            FirmShift shift = player.Shift;
            // Une réponse en retard ne tombe pas sur le client suivant.
            if (shift == null || shift.Order.Number == 0 || number != shift.Order.Number.ToString() || Now >= shift.Order.Until)
            {
                SendShiftOrder(player);
                return;
            }
            Firm firm = shift.Firm;
            if (WhyCannotServe(player, firm) is { } problem)
            {
                StopShift(player, $"Service terminé. {problem}.");
                ShowFirms();
                return;
            }
            Company one = firm.Company;
            CompanyOrder order = shift.Order;
            int price = one.PriceOf(order.Item), right = answer < 0 ? 0 : (answer / 8 == order.Item ? 1 : 0) + (answer % 8 == order.Extra ? 1 : 0);
            // Un collègue a pu vendre le reste entre-temps.
            int earned = one.Stock < price ? 0 : Math.Min(right == 2 ? price : right == 1 ? price / 2 : 0, one.Stage.DayLimit - one.SoldToday);
            if (earned <= 0)
            {
                order.Missed++;
                // Caisse ou marchandises : ce n'est pas la faute de celui qui sert.
                if (right == 0) CountClient(player, false);
                player.Notify(one.Stock < price ? "Plus assez de marchandises : le client s'en va." : right == 0 ? "Ce n'est pas ce qu'il voulait : le client s'en va." : "La recette du jour est faite.");
            }
            else
            {
                firm.Sell(Today, earned, price);
                one.SoldToday += earned;
                order.Served++;
                one.ServedHere++;
                CountClient(player, true);
                order.Earned += earned;
                PayOwed(firm);
            }
            NextClient(player);
        }

        void SendShiftOrder(Player player, CompanyOrder order = null)
        {
            var packet = new PacketWriter(ServerMessage.CompanyOrder);
            (order ?? player.Shift?.Order ?? new CompanyOrder()).Write(packet);
            player.Send(packet);
        }

        // ---------------------------------------------------------------- Les vrais clients

        /// <summary>Vrai si ce joueur voit cette entreprise : ses membres toujours, les autres sauf si un blocage les sépare du patron.</summary>
        bool SeesFirm(Account viewer, Firm firm) => firm.Company.Find(viewer.Id) != null || Reachable(viewer, firm.Boss.Id) != null;

        /// <param name="text">« entreprise|rang de l'article ».</param>
        string BuyFromFirm(Player player, string text, bool withWave)
        {
            Account me = player.Account;
            World world = me.World;
            if (!ReadPair(text, out string id, out int rank)) return "Choisis un article";
            Firm firm = FindFirm(id);
            Player seller = firm == null || player.Instance == null || !SeesFirm(me, firm) ? null
                : firm.OnShift.Find(one => one != player && one.Instance == player.Instance && CanSee(player, one) && StreetMap.Distance(PlaceOf(player.Walk), PlaceOf(one.Walk)) <= Protocol.HandMeters);
            // Ses PNJ tiennent la maison quand aucun joueur ne sert : il suffit d'être devant la porte.
            bool isHelped = seller == null && firm != null && firm.Company.HelperCount > 0 && SeesFirm(me, firm) && IsAtDoor(player, firm);
            if (seller == null && !isHelped) return "Personne ne sert ici pour le moment";
            Company shop = firm.Company;
            if (rank < 0 || rank >= shop.Kind.Items.Length) return "Cet article n'existe pas";
            if (player.Car != null) return "Descends d'abord de voiture";
            if (Now < player.EatsUntil) return "Finis d'abord ce que tu as commandé";
            CompanyItem item = shop.Kind.Items[rank];
            int price = shop.PriceOf(rank);
            if (shop.Stock < price) return "Plus assez de marchandises";
            if (!firm.HasRoom(price)) return "La caisse est pleine";
            if (withWave)
            {
                if (WhyCannotPayFirm(world, price, false) is { } problem) return problem;
                world.Wave.TryPay(price, $"{item.Name}, {shop.Name}");
            }
            else
            {
                if (world.Money < price) return "Pas assez de liquide";
                if (world.CleanMoney < price) return "On refuse l'argent sans origine connue";
                world.TakeCash(price, 0);
                world.ClaimWaiting();
            }
            PayToFirm(me, new FirmPayment { Kind = FirmPaymentKind.Meal, FirmId = firm.Id, Amount = price });
            world.EatAt(item);
            player.EatsUntil = Now + MealMilliseconds;
            if (!isHelped) firm.Company.ServedHere++;
            // Un vrai client compte aussi dans le quota de celui qui le sert.
            if (seller?.Shift?.Firm == firm) CountClient(seller, true);
            player.Notify($"{item.Name} : {Francs.Of(price)}. {(item.Hunger > 0 ? "Bon appétit !" : item.Effect + ".")}");
            seller?.Notify($"{me.Name} achète : {item.Name}, {Francs.Of(price)}.");
            return "";
        }

        // ---------------------------------------------------------------- Dans la rue

        /// <summary>Montre cette entreprise dans chaque rue de sa commune où se trouve un membre, une seule fois par rue, et la retire des autres.</summary>
        void SyncStreets(Firm firm)
        {
            bool isOpen = firms.ContainsKey(firm.Id);
            var streets = new HashSet<Instance>();
            if (isOpen)
                foreach (CompanyMember member in firm.Company.Team)
                    if (players.TryGetValue(member.Id, out Player player) && player.Instance != null && player.District.Commune.Id == firm.Company.CommuneId) streets.Add(player.Instance);
            foreach (KeyValuePair<Instance, int> shown in firm.Streets.Where(shown => !streets.Contains(shown.Key)).ToList())
            {
                firm.Streets.Remove(shown.Key);
                shown.Key.Shops.Remove(shown.Value);
                SendAll(shown.Key, EmptyPlot(shown.Value));
            }
            foreach (Instance street in streets)
                if (!firm.Streets.ContainsKey(street)) PlaceFirm(firm, street);
            if (firm.Streets.Count > 0) shownFirms.Add(firm);
            else shownFirms.Remove(firm);
        }

        /// <summary>Aussi à chaque seconde : on change de commune en voiture, ou une place se libère.</summary>
        void SyncAllStreets()
        {
            var here = new HashSet<Firm>(shownFirms);
            foreach (Player player in players.Values)
                if (player.Instance != null && FirmOf(player.Account.Id) is { } firm) here.Add(firm);
            foreach (Firm firm in here) SyncStreets(firm);
        }

        void PlaceFirm(Firm firm, Instance street)
        {
            int plot = TakeShopPlot(street, StreetMap.Of(firm.Company.CommuneId), firm.Id, firm.Company.Plot);
            if (plot < 0) return;
            firm.Streets[street] = plot;
            street.Shops[plot] = new StreetShop { Firm = firm, KindId = firm.Company.KindId };
            ShowFacade(firm, street, plot);
        }

        /// <summary>Un service commence ou s'arrête : la façade dit combien de personnes servent.</summary>
        void ShowFacade(Firm firm)
        {
            foreach (KeyValuePair<Instance, int> shown in firm.Streets) ShowFacade(firm, shown.Key, shown.Value);
        }

        void ShowFacade(Firm firm, Instance street, int plot)
        {
            byte[] packet = street.Shops[plot].Packet = firm.FacadePacket(plot);
            foreach (Player neighbour in street.Players)
                if (SeesFirm(neighbour.Account, firm)) neighbour.Connection?.Send(packet);
        }

        /// <summary>Après un blocage ou un pardon.</summary>
        void ShowFirmsTo(Player viewer)
        {
            if (viewer?.Instance == null) return;
            foreach (KeyValuePair<int, StreetShop> shop in viewer.Instance.Shops)
            {
                if (shop.Value.Firm == null) continue;
                if (SeesFirm(viewer.Account, shop.Value.Firm)) viewer.Connection?.Send(shop.Value.Packet);
                else viewer.Send(EmptyPlot(shop.Key));
            }
        }
    }
}
