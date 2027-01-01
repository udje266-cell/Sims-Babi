using System;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>L'appli MyBusiness : ouvrir une entreprise depuis le téléphone, la faire grandir, embaucher des PNJ, s'y rendre et visiter un terrain.</summary>
    public sealed partial class GameServer
    {
        // ---------------------------------------------------------------- Ouvrir, depuis le téléphone

        string CreateByPhone(Player player, string text, bool isSociety)
        {
            World world = player.Account.World;
            if (!world.Phone.IsSmart || !world.Phone.HasSim) return "Il te faut un téléphone et une puce";
            string[] parts = text.Split('|', 6);
            if (parts.Length != 6 || !int.TryParse(parts[2], out int paint) || !Premises.IsPaint(paint) || !int.TryParse(parts[4], out int plot)) return NoKindText;
            if (world.City.Find(parts[3]) == null) return "Choisis une commune";
            if (plot != -1 && !IsShopPlot(parts[3], plot)) return "Ce terrain n'existe pas";
            return CreateCompany(player, parts[0], parts[1], parts[3], plot, parts[5], isSociety, paint);
        }

        /// <summary>Une parcelle ordinaire de cette commune : les grandes sont aux maisons de luxe, celles d'un quartier s'achètent.</summary>
        static bool IsShopPlot(string communeId, int plot) => plot >= 0 && plot < Plots.CommonCount(StreetMap.Of(communeId));

        // ---------------------------------------------------------------- Grandir

        string UpgradeCompany(Player player, Firm firm, CompanyMember mine, int level)
        {
            Company one = firm.Company;
            if (mine.Role != CompanyRole.Boss) return "Seul le patron lance des travaux";
            CompanyStage next = one.Next;
            if (next == null) return $"{one.Name} est déjà au plus haut niveau";
            // Deux appuis de suite ne paient pas deux niveaux.
            if (level != one.Level + 1) return FirmPaidAgain;
            if (firm.Owed > 0) return $"{Francs.Of(firm.Owed)} de salaires sont dus : la caisse les paie d'abord";
            if (one.GoalsLeft > 0) return $"Encore {one.GoalsLeft} objectif{(one.GoalsLeft > 1 ? "s" : "")} à remplir avant les travaux";
            if (one.Till < next.Works) return $"Les travaux coûtent {Francs.Of(next.Works)} : il manque {Francs.Of(next.Works - one.Till)} dans la caisse";
            one.Till -= next.Works;
            one.Level++;
            one.ServedHere = one.SoldHere = 0;
            firm.Log(Today, EntryKind.Works, player.Account.Name, -next.Works);
            ShowFirm(firm);
            ShowFacade(firm);
            player.Notify($"Travaux finis ! {one.Name} passe au niveau {one.Level} : {next.Name}.");
            TellOwners(firm, player.Account, $"{one.Name} passe au niveau {one.Level} : {next.Name}.", $"{one.Name} passe au niveau {one.Level} : {next.Name}.");
            return "";
        }

        string RepaintCompany(Player player, Firm firm, CompanyMember mine, int paint)
        {
            Company one = firm.Company;
            if (mine.Role != CompanyRole.Boss) return "Seul le patron refait la façade";
            if (!Premises.IsPaint(paint)) return "Cette architecture n'existe pas";
            if (paint == one.Paint) return "Rien n'a changé";
            if (WhyCannotTake(firm, one.RepaintCost) is { } problem) return problem;
            one.Till -= one.RepaintCost;
            firm.Log(Today, EntryKind.Works, player.Account.Name, -one.RepaintCost);
            one.Paint = (byte)paint;
            ShowFirm(firm);
            ShowFacade(firm);
            player.Notify($"{one.Name} a une nouvelle façade.");
            return "";
        }

        // ---------------------------------------------------------------- Les PNJ

        string SetHelpers(Player player, Firm firm, CompanyMember mine, int change)
        {
            Company one = firm.Company;
            if (mine.Role < CompanyRole.Manager) return "Seuls le patron, les associés et le gérant embauchent";
            if (change == -1)
            {
                if (one.HelperCount == 0) return "Aucun PNJ ne travaille ici";
                string gone = Helpers.NameOf(one.Id, --one.HelperCount);
                ShowFirm(firm);
                ShowFacade(firm);
                player.Notify($"{gone} ne travaille plus chez {one.Name}.");
                return "";
            }
            if (change != 1) return "Choisis un PNJ";
            CompanyStage stage = one.Stage;
            if (one.HelperCount >= stage.MaxHelpers) return $"{stage.MaxHelpers} PNJ au plus à ce niveau. Agrandis {one.Name} pour en prendre d'autres";
            int cost = Helpers.HireCost(one.Kind, stage);
            if (WhyCannotTake(firm, cost) is { } problem) return problem;
            one.Till -= cost;
            string name = Helpers.NameOf(one.Id, one.HelperCount++);
            firm.Log(Today, EntryKind.Training, name, -cost);
            ShowFirm(firm);
            ShowFacade(firm);
            player.Notify($"{name} commence chez {one.Name}. Garde des marchandises en réserve : sans elles, {name} ne vend rien.");
            return "";
        }

        /// <summary>Le travail des PNJ, à chaque jour de jeu : ce qu'ils ont vendu, moins leur paie, entre dans la caisse.</summary>
        void RunHelpers(Firm firm, int days)
        {
            Company one = firm.Company;
            if (one.HelperCount == 0 || days <= 0) return;
            long wanted = (long)Helpers.SalesOfOne(one.Kind, one.Stage) * Math.Min(one.HelperCount, one.Stage.MaxHelpers) * days;
            int sales = (int)Math.Min(wanted, one.Stock);
            if (sales <= 0 || !firm.HasRoom(sales)) return;
            int net = sales - Helpers.PayOf(sales);
            one.Stock -= sales;
            one.Till += net;
            one.SoldHere = Francs.Sum(one.SoldHere, sales);
            firm.Log(Today, EntryKind.Helpers, "", net);
            PayOwed(firm);
        }

        // ---------------------------------------------------------------- S'y rendre, visiter un terrain

        void GoToCompany(Player player, bool withWave)
        {
            Firm firm = FirmOf(player.Account.Id);
            if (firm == null)
            {
                player.Notify(NoFirmText + ".");
                return;
            }
            string commune = firm.Company.CommuneId;
            DropAt(player, commune, street => firm.Streets.TryGetValue(street, out int plot) ? plot : -1, withWave, $"devant {firm.Company.Name}", firm);
        }

        /// <param name="text">« commune|parcelle », parcelle -1 pour la première libre.</param>
        void VisitPlot(Player player, string text, int withWave)
        {
            if (!ReadPair(text, out string commune, out int wanted) || player.Account.World.City.Find(commune) == null || wanted != -1 && !IsShopPlot(commune, wanted))
            {
                player.Notify("Ce terrain n'existe pas.");
                return;
            }
            DropAt(player, commune, street => wanted >= 0 ? wanted : FreePlotIn(street, commune), withWave == 1, "devant le terrain", null);
        }

        // ---------------------------------------------------------------- Entrer dans un hôtel

        /// <summary>Devant le bâtiment lui-même, s'il est dans cette rue.</summary>
        static bool IsAtDoor(Player player, Firm firm) => player.Instance != null && firm.Streets.TryGetValue(player.Instance, out int plot)
            && StreetMap.Distance(PlaceOf(player.Walk), Plots.Of(StreetMap.Of(firm.Company.CommuneId))[plot].Door) <= Protocol.CounterMeters;

        /// <summary>L'intérieur suit le niveau : un petit hôtel, puis un palace. On ressort devant la même porte.</summary>
        void EnterHotel(Player player, string id)
        {
            Firm firm = FindFirm(id);
            string problem = firm == null || firm.Company.KindId != CompanyKind.HotelId || !SeesFirm(player.Account, firm) || !IsAtDoor(player, firm) ? "Va devant la porte de l'hôtel" : player.IsChased ? "La police te suit : rends-toi, ou sème-la"
                : player.Car != null ? "Descends d'abord de voiture" : player.Shift != null ? "Finis d'abord ton service" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            MapPoint door = Plots.Of(StreetMap.Of(firm.Company.CommuneId))[firm.Streets[player.Instance]].Door;
            GoTo(player, $"{Workplace.HotelAt(firm.Company.Level)}-{firm.Company.CommuneId}", null);
            player.HotelDoor = door;
            player.Notify($"Bienvenue chez {firm.Company.Name}. La sortie te ramène devant la porte.");
        }

        /// <summary>La première parcelle que personne n'occupe dans cette rue, ou -1.</summary>
        static int FreePlotIn(Instance street, string commune)
        {
            StreetMap map = StreetMap.Of(commune);
            return Enumerable.Range(0, Plots.CommonCount(map)).Where(plot => !street.Shops.ContainsKey(plot) && !street.Houses.ContainsKey(plot) && !IsCovered(street, map, plot)).DefaultIfEmpty(-1).First();
        }

        /// <summary>Le voyage rapide de la carte, jusqu'à la porte : deux fois un VTC entre deux communes, rien dans la sienne.</summary>
        void DropAt(Player player, string commune, Func<Instance, int> plotIn, bool withWave, string where, Firm firm)
        {
            World world = player.Account.World;
            if (world.Law.IsJailed || world.Hospital.IsWakingUp || player.Instance == null && player.Host == null && !world.HasHome) return;
            string from = player.Instance != null ? player.District.Commune.Id : player.Host != null ? player.HostCommune.Id : world.Commune.Id;
            int price = Fares.ToBusiness(from, commune, world.Clock.HourOfDay);
            string problem = player.Instance != null && !IsOutside(player) ? "Sors d'abord dans la rue" : WhyNotCalm(player) ?? (player.Car != null ? "Descends d'abord de voiture"
                : TripOf(player) != null ? "Termine d'abord ta course ou ta commande en cours" : player.Shift != null ? "Finis d'abord ton service" : !world.CanPay(price, withWave) ? withWave ? "Solde La Vague insuffisant" : "Pas assez de liquide" : null);
            if (problem != null)
            {
                player.Notify(problem.TrimEnd('.') + ".");
                return;
            }
            if (price > 0) world.PayRide(price, withWave, "Voyage rapide");
            District district = DistrictOf(commune);
            Instance street = player.Instance != null && player.District == district ? player.Instance : district.Choose(player.Account);
            if (street != player.Instance)
            {
                Leave(player);
                Enter(player, district, street);
            }
            // Sa façade se pose dès qu'un membre est dans la rue.
            if (firm != null) SyncStreets(firm);
            int plot = plotIn(street);
            if (plot >= 0) player.Walk = Walk.Standing(Plots.Of(StreetMap.Of(commune))[plot].Door, Now);
            player.Seat = RemotePlayer.NoSeat;
            player.Doing = player.Dish = 0;
            ShowToAll(player);
            SendPlace(player);
            SendTrip(player);
            SendLife(player);
            player.Notify($"Te voilà {(plot >= 0 ? where : "dans la rue, mais elle est pleine")}." + (price > 0 ? $" {Francs.Of(price)} payés {(withWave ? "avec La Vague" : "en liquide")}." : ""));
        }
    }
}
