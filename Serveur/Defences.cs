using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// L'avocat en service : un joueur en prison l'appelle, il plaide à l'accueil de n'importe quel commissariat.
    /// Les bornes de la baisse sont dans Duty, et la peine reste à Law. Sans avocat joueur, celui du jeu plaide gratuitement.
    /// </summary>
    public sealed partial class GameServer
    {
        static bool IsInStation(Player player) => player.Instance != null && StreetMap.IsStation(player.District.Commune.Id);
        bool IsAtDesk(Player player) => IsInStation(player) && IsAt(player, PlaceUse.Complain);

        void CallLawyer(Player player)
        {
            Law law = player.Account.World.Law;
            string problem = !law.IsOpen ? "Pas dans cette ville" : !law.IsJailed ? "Un avocat ne se déplace que pour quelqu'un en prison"
                : law.WasDefended ? "Un avocat a déjà plaidé pour cette peine" : player.Help != null ? "Tu as déjà appelé"
                : Now < player.NextCall ? "Attends une minute entre deux appels" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            bool canPay = CanPayLawyer(player);
            var rescue = new Rescue { Kind = HelpKind.Lawyer, Client = player, District = player.District, Place = PlaceOf(player.Walk), Case = FileOf(law), Price = Duty.LawyerFee };
            if (canPay)
            {
                StartCall(rescue);
                player.Notify($"Appel envoyé aux avocats. Honoraires : {Francs.Of(Duty.LawyerFee)} avec La Vague, seulement s'il obtient quelque chose.");
                return;
            }
            // Personne ne se déplace pour des honoraires qu'il ne touchera pas.
            StartCall(rescue, false);
            SendGame(rescue);
            player.Notify($"Sans {Francs.Of(Duty.LawyerFee)} sur La Vague, un avocat commis d'office plaide pour toi. C'est gratuit.");
        }

        static bool CanPayLawyer(Player client) => client.Account.World.Wave.CanPay(Duty.LawyerFee);

        /// <summary>Un dossier ne dit que ce que le serveur sait vrai.</summary>
        Case FileOf(Law law)
        {
            if (law.Arrests > 1) return Case.Find("recidive");
            var files = new List<string> { "premiere_fois", "rapport" };
            if (law.HasSurrendered) files.Add("reddition");
            if (law.HadJob) files.Add("travail");
            return Case.Find(files[dice.Next(files.Count)]);
        }

        /// <summary>Un personnage du jeu attend à l'accueil du commissariat. Aucun chez les jeunes : tous les dossiers y parlent d'une arrestation.</summary>
        void CallGameClient(Player worker)
        {
            if (!worker.Account.World.Law.IsOpen) return;
            District station = IsInStation(worker) ? worker.District : DistrictOf(StreetMap.StationOf(CourtOf(worker)));
            var rescue = new Rescue { Kind = HelpKind.Lawyer, District = station, Place = DeskOf(station.Commune.Id), Case = Case.Files[dice.Next(Case.Files.Count)] };
            rescue.Guest = NewNpc(BesideOf(rescue));
            rescue.Id = $"appel-{++lastRescue}";
            rescue.Until = Now + Duty.OfferSeconds * 1000;
            rescues.Add(rescue);
            Propose(rescue, worker);
        }

        static MapPoint DeskOf(string stationId) => StreetMap.Of(stationId).Places.First(place => place.Use == PlaceUse.Complain).Entrance;

        /// <summary>La commune dont il voit le commissariat, d'où qu'il soit.</summary>
        static string CourtOf(Player player)
        {
            string id = IsInStation(player) ? StreetMap.CommuneOfStation(player.District.Commune.Id) : PlaceIdOf(player);
            return Abidjan.City.Find(id) != null ? id : player.Account.World.Commune?.Id ?? Abidjan.City.Communes[0].Id;
        }

        /// <summary>Où aller plaider : la porte du commissariat le plus proche, puis l'accueil une fois dedans.</summary>
        static void PointToStation(HelpCall call, Player worker)
        {
            bool isInside = IsInStation(worker);
            string commune = CourtOf(worker);
            call.CommuneId = isInside ? worker.District.Commune.Id : commune;
            call.Place = isInside ? DeskOf(call.CommuneId) : StreetMap.Of(commune).Places.First(place => place.Use == PlaceUse.EnterStation).Entrance;
        }

        /// <summary>L'accord du client ne prend rien : les honoraires partent à la fin. Sans accord, l'avocat du jeu continue.</summary>
        void AnswerDefence(Rescue rescue, bool isYes, string refusal)
        {
            string name = rescue.Client.Account.Name;
            if (isYes && CanPayLawyer(rescue.Client))
            {
                rescue.IsAgreed = true;
                rescue.Client.Notify("Ton avocat plaide.");
                Await(rescue, HelpStep.Caring);
                return;
            }
            Relay(rescue, (isYes ? "Ton solde La Vague ne suffit pas." : refusal) + " Un avocat commis d'office prend la suite, gratuitement.", $"{name} n'a pas pris d'avocat. Ta note ne baisse pas.");
        }

        /// <summary>La plaidoirie est finie. Honoraires et baisse de peine vont ensemble.</summary>
        /// <returns>Faux si l'appel s'est fermé ou a changé de mains.</returns>
        bool FinishDefence(Rescue rescue)
        {
            Player client = rescue.Client, worker = rescue.Worker;
            World world = client.Account.World;
            if (!world.Law.IsJailed || world.Law.WasDefended)
            {
                Close(rescue, "", $"{client.Account.Name} n'a plus besoin d'avocat.");
                return false;
            }
            if (!world.Wave.TryPay(rescue.Price, "Honoraires d'avocat"))
            {
                Relay(rescue, "Ton solde La Vague ne suffit plus : rien n'est pris. Un avocat commis d'office prend la suite.", $"{client.Account.Name} n'a pas pris d'avocat. Ta note ne baisse pas.");
                return false;
            }
            Defend(client, rescue.Errors == 0 ? Duty.MaxCut : rescue.Errors == 1 ? (Duty.MaxCut + Duty.MinCut) / 2 : Duty.MinCut, worker.Account.Name);
            PayShare(worker, client, rescue.Price, "Honoraires", true);
            return true;
        }

        void Defend(Player client, int percent, string by)
        {
            Law law = client.Account.World.Law;
            if (!law.Defend(percent)) return;
            client.Notify($"{by} a obtenu {percent} % de moins. Il reste {(law.JailSeconds + 59) / 60} minutes, et la caution baisse d'autant.");
            Save(client.Account);
            SendLife(client);
        }
    }
}
