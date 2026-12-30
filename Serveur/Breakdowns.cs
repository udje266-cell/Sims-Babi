using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Le mécanicien en service : la voiture d'un joueur en panne dans la rue, la dépanneuse, puis la peinture.
    /// Rien n'est pris avant la fin, et le déroulement commun à tous les métiers est dans Rescues.cs.
    /// </summary>
    public sealed partial class GameServer
    {
        const float NearCarMeters = 8f, SameSpotMeters = 1f;

        /// <summary>Ce que donne un client du jeu, en plus de la prime, pour les premières interventions du jour.</summary>
        public const int GuestRepairPay = 2000;

        // ---------------------------------------------------------------- Appeler

        void CallMechanic(Player player)
        {
            Garage garage = player.Account.World.Garage;
            Car car = player.OwnCar;
            string problem = !IsInStreet(player) ? "Sors d'abord dans la rue" : player.IsChased ? "Pas maintenant : la police te suit"
                : player.Help != null ? "Tu as déjà appelé" : player.Rescue != null || player.Held != null ? "Termine d'abord ton intervention"
                : car == null || car.Instance != player.Instance ? "Ta voiture n'est pas dans cette rue" : player.Car != null && player.Car != car ? "Descends d'abord de voiture"
                : Math.Abs(car.State.Speed) > 0.5f ? "Arrête d'abord ta voiture" : StreetMap.Distance(PlaceOf(player.Walk), car.State.Place) > NearCarMeters ? "Approche-toi de ta voiture"
                : garage.Wear < Duty.WornEnough && !garage.IsDry ? "Elle roule encore bien : pas besoin d'un mécanicien"
                : player.Account.World.Funds < garage.RoadsidePrice ? $"Ce dépannage coûte {Francs.Of(garage.RoadsidePrice)}"
                : Now < player.NextCall ? "Attends une minute entre deux appels" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            StartCall(new Rescue
            {
                Kind = HelpKind.Breakdown, Client = player, District = player.District, Broken = car, BrokenAt = car.State.Place, Case = FaultOf(garage), Price = garage.RoadsidePrice,
                // À côté de la portière : on ne marche pas jusqu'au milieu d'une voiture.
                Place = Roads.Of(player.District.Commune.Id).StepOut(car.State, 0)
            });
            player.Notify("Appel envoyé. Laisse ta voiture ici, un mécanicien arrive.");
        }

        /// <summary>« seche » seulement réservoir vide, « moteur » seulement si elle ne roule plus du tout.</summary>
        Case FaultOf(Garage garage)
        {
            if (garage.IsDry) return Case.Find("seche");
            if (garage.IsBroken) return Case.Find("moteur");
            string[] small = { "batterie", "pneu", "radiateur", "freins" };
            return Case.Find(small[dice.Next(small.Length)]);
        }

        static bool IsStillBroken(Rescue rescue)
        {
            Garage garage = rescue.Client.Account.World.Garage;
            return garage.Car == rescue.Broken.Model && (rescue.Case.Id == "seche" ? garage.IsDry : rescue.Case.NeedsHospital ? garage.IsBroken : garage.Wear >= 1f);
        }

        /// <summary>Le client est libre de ses mouvements dans la rue ; c'est sa voiture qui doit rester là. Null si tout va bien.</summary>
        static string WhyNoRepair(Rescue rescue)
        {
            Car car = rescue.Broken;
            if (!IsStillBroken(rescue)) return "Ta voiture n'a plus besoin d'être dépannée. Rien n'est payé.";
            if (rescue.IsTowed) return null;
            return rescue.Client.OwnCar != car || car.Instance != rescue.Client.Instance || StreetMap.Distance(car.State.Place, rescue.BrokenAt) > SameSpotMeters ? "Ta voiture est partie : appel annulé." : null;
        }

        // ---------------------------------------------------------------- Dépanneuse

        /// <summary>Avant de charger : la dépanneuse du joueur doit être garée tout près. Sans elle, celle du jeu viendra.</summary>
        bool PrepareTow(Player player, Rescue rescue)
        {
            Car truck = player.ServiceCar;
            bool isHere = truck != null && truck.Instance == player.Instance;
            string problem = !isHere ? null : StreetMap.Distance(truck.State.Place, rescue.Place) > AmbulanceMeters || Math.Abs(truck.State.Speed) > 0.5f ? "Gare ta dépanneuse tout près, ou rends-la : une dépanneuse du jeu viendra."
                : rescue.Guest != null && FreeSeat(truck) < 0 ? "Il n'y a plus de place dans la dépanneuse." : null;
            if (problem != null)
            {
                player.Notify(problem);
                return false;
            }
            rescue.Ambulance = isHere ? truck : null;
            return true;
        }

        /// <summary>La voiture quitte la rue sur la dépanneuse. Son propriétaire peut partir : elle reviendra réparée.</summary>
        void Hook(Rescue rescue)
        {
            rescue.IsTowed = true;
            if (rescue.Client.OwnCar == rescue.Broken) PutAway(rescue.Broken, "La dépanneuse emmène la voiture.");
            rescue.Client.Notify("Ta voiture est sur la dépanneuse. Elle reviendra réparée.");
        }

        // ---------------------------------------------------------------- Payer et réparer

        /// <summary>Le client paie, la voiture est réparée et le mécanicien reçoit sa part : tout ensemble, ou rien.</summary>
        /// <returns>Faux si l'appel s'est fermé sans rien payer.</returns>
        bool FinishRepair(Rescue rescue)
        {
            Player client = rescue.Client;
            World world = client.Account.World;
            Garage garage = world.Garage;
            if (!IsStillBroken(rescue))
            {
                Close(rescue, WhyNoRepair(rescue), $"La voiture de {client.Account.Name} n'a plus besoin de toi.");
                return false;
            }
            // Jamais plus que le prix accepté.
            int price = Math.Min(rescue.Price, garage.RoadsidePrice);
            if (!world.TryPay(price, "Dépannage"))
            {
                Close(rescue, $"Il te faut {Francs.Of(price)}. Rien n'est pris, et la voiture n'est pas réparée.", $"{client.Account.Name} n'a pas pris le dépannage. Ta note ne baisse pas.");
                return false;
            }
            garage.FixOnRoad();
            if (rescue.Case.NeedsHospital && client.OwnCar == rescue.Broken) PutAway(rescue.Broken, "La dépanneuse emmène la voiture.");
            client.Notify($"Dépannage payé : {Francs.Of(price)}. {(rescue.Case.NeedsHospital ? "Ta voiture est rentrée, réparée." : "Elle peut repartir.")}");
            Save(client.Account);
            SendLife(client);
            if (rescue.Worker != null) PayShare(rescue.Worker, client, price * Duty.MechanicShare / 100, "Dépannage");
            return true;
        }

        /// <summary>La part d'un joueur sur ce qu'un autre vient de payer ; deux fois moins à chaque fois dans la journée pour la même paire.</summary>
        void PayShare(Player worker, Player client, int amount, string label, bool withWave = false)
        {
            amount >>= Math.Min(PairsDone(worker, client), 8);
            World world = worker.Account.World;
            world.EarnRide(amount, withWave || world.Wave.GetsSalary, label);
            Save(worker.Account);
            SendLife(worker);
            worker.Notify($"{client.Account.Name} a payé. Ta part : {Francs.Of(amount)}.");
        }

        /// <summary>Un client du jeu donne une petite somme, tant que la journée n'est pas trop pleine.</summary>
        void PayGuestRepair(Rescue rescue)
        {
            World world = rescue.Worker.Account.World;
            if (RecordOf(rescue.Worker).Done > Duty.MaxPaidPerDay) return;
            world.EarnRide(GuestRepairPay, world.Wave.GetsSalary, "Dépannage");
            rescue.Worker.Notify($"{rescue.ClientName} te donne {Francs.Of(GuestRepairPay)}.");
        }

        // ---------------------------------------------------------------- Peinture

        /// <summary>Ce qui empêche de repeindre maintenant, ou null. Ne dit jamais ce que le client a sur lui.</summary>
        string WhyNoPaint(Player worker, Player client, int color)
        {
            if (worker.OnDuty != DutyKind.Repair) return "Il faut être mécanicien et en service";
            if (worker.Car != null) return "Descends d'abord de voiture";
            if (client == null || client == worker || client.Instance == null || client.Instance != worker.Instance || !CanSee(worker, client)) return "Cette personne n'est plus ici";
            Car car = client.OwnCar;
            if (car == null || car.Instance != worker.Instance) return "Sa voiture n'est pas dans cette rue";
            if (Math.Abs(car.State.Speed) > 0.5f) return "Attends que la voiture s'arrête";
            MapPoint here = PlaceOf(worker.Walk);
            if (StreetMap.Distance(here, PlaceOf(client.Walk)) > CarReachMeters || StreetMap.Distance(here, car.State.Place) > CarReachMeters) return "Approche-toi du propriétaire et de sa voiture";
            return client.Account.World.Garage.WhyCannotPaint(color);
        }

        void OfferPaint(Player player, string id, int color)
        {
            Player client = players.GetValueOrDefault(id);
            string problem = WhyNoPaint(player, client, color) ?? (client.Question != null ? "On lui demande déjà quelque chose. Attends sa réponse" : null);
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (!MayAim(player, client)) return;
            Ask(client, new Question { Asked = new Asked { Kind = AskKind.Paint, FromId = player.Account.Id, FromName = player.Account.Name, Value = color, Until = Now + AnswerPaperMilliseconds } });
            player.Notify($"Tu proposes une peinture à {client.Account.Name}.");
        }

        void AnswerPaint(Player client, Question question, bool isYes)
        {
            Player worker = players.GetValueOrDefault(question.Asked.FromId);
            // Bloqué ou parti entre-temps : personne n'apprend rien de plus.
            if (worker == null || !CanSee(worker, client)) return;
            if (!isYes)
            {
                worker.Notify($"{client.Account.Name} ne veut pas de peinture.");
                return;
            }
            World world = client.Account.World;
            string problem = WhyNoPaint(worker, client, question.Asked.Value) != null ? "La peinture ne peut plus se faire : restez tous les deux près de la voiture. Rien n'est payé."
                : !world.TryPay(Duty.PaintPrice, "Peinture") ? $"La peinture coûte {Francs.Of(Duty.PaintPrice)}. Rien n'est pris." : null;
            if (problem != null)
            {
                client.Notify(problem);
                worker.Notify("La peinture ne se fait pas cette fois.");
                return;
            }
            world.Garage.PaintOnRoad(question.Asked.Value);
            ShowCar(client.OwnCar);
            client.Notify($"Ta voiture est repeinte : {Francs.Of(Duty.PaintPrice)}.");
            Save(client.Account);
            SendLife(client);
            PayShare(worker, client, Duty.PainterShare, "Peinture");
            AddPair(worker, client);
        }
    }
}
