using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les événements de la ville : demande à la mairie, billets, sécurité, et le moral de ceux qui y vont.
    /// Règles et montants dans Core/Online/Festivals.cs, registre et argent dans FestivalState.cs.
    /// </summary>
    public sealed partial class GameServer
    {
        const int FestivalMilliseconds = 1000, FestivalReminderMilliseconds = 5 * 60000, MostFestivals = 30;
        const string FestivalGone = "Cet événement n'est plus proposé", NoSuchFestival = "Cet événement n'existe pas", FestivalDisk = "Les papiers des événements sont bloqués. Réessaie dans un instant";
        long nextFestivals;

        /// <summary>Ce que chaque téléphone sait déjà, et dans quel état il était en le recevant.</summary>
        sealed class FestivalView
        {
            public IConnection Connection;
            public bool HasAsked;
            public byte[] Sent;
            public int Version = -1;
            public string CommuneId = "", There = "";
        }

        readonly Dictionary<Player, FestivalView> festivalViews = new Dictionary<Player, FestivalView>();

        /// <summary>Traite une demande sur les événements. Faux si l'action n'en est pas une.</summary>
        bool ApplyFestival(Player player, ClientAction action)
        {
            if (action.Kind < ActionKind.AskFestivals || action.Kind > ActionKind.ReturnTicket) return false;
            if (action.Kind == ActionKind.AskFestivals)
            {
                FestivalView view = FestivalViewOf(player);
                view.HasAsked = true;
                view.Sent = null;
                ShowFestivals(player, view, true);
                return true;
            }
            string problem = action.Kind switch
            {
                ActionKind.PlanFestival => PlanFestival(player, action.Text, action.Value),
                ActionKind.CancelFestival => CancelFestival(player, action.Text),
                ActionKind.BuyTicket => BuyTicket(player, action.Text),
                _ => ReturnTicket(player, action.Text)
            };
            if (problem.Length > 0) player.Notify(problem + ".");
            SettleFestivalPayouts();
            SyncFestivalViews();
            SendLife(player);
            return true;
        }

        // ---------------------------------------------------------------- Organiser

        string PlanFestival(Player player, string text, int price)
        {
            if (InsideOf(player)?.Id != "mairie" || !IsAt(player, PlaceUse.CivicDesk)) return "Va à l'accueil de la mairie";
            string communeId = Area.ParentId(InsideOf(player).CommuneOf(player.District.Commune.Id));
            TurnMonth();
            TownHall hall = HallOf(communeId);
            if (hall == null) return NoSuchFestival;
            Account me = player.Account;
            World world = me.World;
            string[] parts = text.Split('|', 5);
            FestivalKind kind = FestivalKind.Find(parts[0]);
            // Sans droit à l'amour, un mariage n'existe pas : le refus ne dit rien d'autre.
            if (parts.Length != 5 || kind == null || kind.IsWedding && !MayLove(me)) return NoSuchFestival;
            if (!int.TryParse(parts[1], out int guards) || guards < 0 || guards > Festival.MaxGuards) return $"Choisis de 0 à {Festival.MaxGuards} agents de sécurité";
            if (!int.TryParse(parts[2], out int notice) || notice < Festival.MinNotice || notice > Festival.MaxNotice) return $"Prévois l'événement entre {Festival.MinNotice} minutes et {Festival.MaxNotice / (24 * 60)} jours à l'avance";
            if (price < 0 || price > kind.MaxTicket) return kind.MaxTicket == 0 ? "L'entrée est gratuite pour cet événement" : $"Le billet va de 0 à {Francs.Of(kind.MaxTicket)}";
            if (world.Law.IsJailed || world.Law.Wanted > 0 || player.IsChased) return "Pas tant que la police te cherche";
            if (kind.IsPublic && hall.MayorId != me.Id) return "Seul le maire offre une fête de quartier";
            if (kind.IsWedding && WhyNoWedding(me, parts[3]) is { } alone) return alone;
            string problem = ReadTitle(me, kind, parts[4], out string title);
            if (problem.Length > 0) return problem;
            List<PlannedFestival> all = FestivalsNow.Festivals;
            if (all.Exists(one => one.Event.HostId == me.Id)) return "Tu as déjà un événement prévu";
            long starts = Now + notice * 60000L, ends = starts + kind.Minutes * 60000L;
            if (all.Exists(one => one.Event.CommuneId == communeId && starts < one.Event.EndsAt && one.Event.StartsAt < ends)) return $"Un autre événement est prévu à cette heure-là à {CommuneName(communeId)}";
            int cost = kind.Cost(guards);
            if (kind.IsPublic)
            {
                if (hall.Budget < cost) return $"Il manque {Francs.Of(cost - hall.Budget)} dans le budget de la commune";
            }
            else if (WhyCannotPayFestival(world, cost, false) is { } poor) return poor;

            var planned = new PlannedFestival
            {
                PartnerId = kind.IsWedding ? parts[3] : "",
                Event = new Festival
                {
                    Id = Guid.NewGuid().ToString("N"), KindId = kind.Id, Title = title, CommuneId = communeId, HostId = me.Id, HostName = me.Name, StartsAt = starts, EndsAt = ends,
                    Price = price, Guards = (byte)guards, Place = Festival.PlaceIn(communeId)
                }
            };
            all.Add(planned);
            // Le registre d'abord : sans la marque du paiement, un redémarrage l'efface.
            if (!SaveFestivals())
            {
                all.Remove(planned);
                return FestivalDisk;
            }
            festivalVersion++;
            if (kind.IsPublic)
            {
                hall.FestivalsPaid.Add(planned.Event.Id);
                Move(hall, title, -cost);
                SaveCivic();
                SendCivic(player, communeId, hall);
            }
            else
            {
                ForgetFestivals(me);
                world.Wave.TryPay(cost, $"{kind.Name} : {title}");
                me.FestivalsPaid.Add(planned.Event.Id);
                OweCity(me, communeId, kind.Permit, "Droits d'événement");
                WritePayer(me);
            }
            player.Notify($"« {title} » est autorisé à {CommuneName(communeId)}, dans {(notice < 120 ? $"{notice} minutes" : $"{notice / 60} heures")}. {(kind.IsPublic ? "Le budget de la commune a payé" : "Tu as payé")} {Francs.Of(cost)}.");
            // Son accord n'a pas été demandé : il est prévenu tout de suite et peut tout annuler.
            if (planned.PartnerId.Length > 0 && store.Find(planned.PartnerId) is { } partner)
                TellSafely(partner, $"{me.Name} a prévu votre mariage, « {title} », à {CommuneName(communeId)}. Tu peux l'annuler dans Sorties en ville.");
            if (guards < Festival.MaxGuards)
                player.Notify($"Sécurité : {(guards == 0 ? "sans agent" : guards == 1 ? "avec un agent" : $"avec {guards} agents")}, l'événement s'arrête à la moitié du temps si plus de {Festival.MostGuests(guards)} personnes viennent.");
            return "";
        }

        /// <summary>Pourquoi ces deux-là ne peuvent pas fêter leur mariage, ou null. L'état du couple ne change pas.</summary>
        string WhyNoWedding(Account me, string partnerId)
        {
            if (partnerId.Length == 0) return me.World.Love.Partner != null ? null : "Un mariage se fête à deux : choisis avec qui";
            return store.Find(partnerId) is { } other && MayCourt(me, other) && RomanceOf(me, other) is { } romance && romance.Stage != LoveStage.None ? null : "Un mariage se fête avec la personne dont tu partages la vie";
        }

        /// <summary>Le titre filtré, ou la raison du refus. Celui qui n'écrit pas librement reçoit le nom de l'événement.</summary>
        string ReadTitle(Account me, FestivalKind kind, string text, out string title)
        {
            title = kind.Name;
            if (Town == Town.Youth || !MayWrite(me)) return "";
            text = text.Trim(' ');
            if (text.Length < Festival.MinTitle || text.Length > Festival.MaxTitle) return $"Le titre compte de {Festival.MinTitle} à {Festival.MaxTitle} signes";
            if (!text.All(IsNameSign) || text.Contains("  ") || !text.Any(char.IsLetter)) return "Le titre ne prend que des lettres, des chiffres et des espaces";
            if (filter.Clean(text) != text || filter.IsForbidden(text) || text.Split(' ', '\'', '’', '-', '&', '.', '!').Any(filter.IsForbidden)) return "Ce titre n'est pas permis";
            title = text;
            return "";
        }

        /// <param name="isToPlayer">L'argent finit chez un autre joueur : mêmes conditions qu'un envoi.</param>
        static string WhyCannotPayFestival(World world, int amount, bool isToPlayer)
        {
            Wave wave = world.Wave;
            if (amount == 0) return null;
            if (!wave.IsOpen) return NeedsWaveText;
            if (wave.IsBlocked) return "Compte La Vague bloqué pour vérification";
            if (isToPlayer && wave.IsNew) return "Compte La Vague trop récent : billets payants après un jour de jeu";
            return wave.CanPay(amount) ? null : $"Il te manque {Francs.Of(amount - wave.Balance)} sur La Vague";
        }

        string CancelFestival(Player player, string id)
        {
            PlannedFestival one = FestivalsNow.Festivals.Find(found => found.Event.Id == id && (found.Event.HostId == player.Account.Id || found.PartnerId == player.Account.Id));
            if (one == null) return FestivalGone;
            if (Now >= one.Event.StartsAt) return "L'événement a déjà commencé";
            if (!ArePayersWritten(one)) return FestivalDisk;
            Annul(one, "est annulé");
            if (one.Event.HostId != player.Account.Id && store.Find(one.Event.HostId) is { } host) TellSafely(host, $"{player.Account.Name} a annulé « {one.Event.Title} ».");
            SaveFestivals();
            player.Notify($"« {one.Event.Title} » est annulé. Les billets sont rendus ; la location, les droits et les agents sont perdus.");
            return "";
        }

        // ---------------------------------------------------------------- Billets

        bool IsApart(Account me, PlannedFestival one) => IsApart(me, one.Event.HostId) || one.PartnerId.Length > 0 && IsApart(me, one.PartnerId);
        bool IsApart(Account me, string otherId) => me.Blocked.Contains(otherId) || store.Find(otherId)?.Blocked.Contains(me.Id) == true;

        /// <summary>Un mariage de joueurs ne se montre qu'à ceux qui ont droit à l'amour.</summary>
        bool MaySeeFestival(Account me, PlannedFestival one) => !one.Event.Kind.IsWedding || MayLove(me);

        string BuyTicket(Player player, string text)
        {
            Account me = player.Account;
            string[] parts = text.Split('|');
            PlannedFestival one = FestivalsNow.Festivals.Find(found => found.Event.Id == parts[0]);
            if (one == null || one.IsInterrupted || Now >= one.Event.EndsAt || !MaySeeFestival(me, one)) return FestivalGone;
            if (one.Event.Kind.IsPublic) return "L'entrée est libre : viens quand tu veux";
            if (one.Event.HostId == me.Id) return "C'est ton événement : tu entres sans billet";
            if (one.TicketOf(me.Id) != null) return "Tu as déjà ton billet";
            if (IsApart(me, one)) return FestivalGone;
            if (one.PartnerId == me.Id) return "C'est ton mariage : tu entres sans billet";
            if (parts.Length != 2 || !int.TryParse(parts[1], out int read) || read != one.Event.Price) return "Le prix n'est pas celui que tu as lu. Regarde encore";
            if (one.Tickets.Count >= Festival.Seats) return "Il n'y a plus de billets";
            if (WhyCannotPayFestival(me.World, one.Event.Price, true) is { } poor) return poor;
            var ticket = new FestivalTicket { Id = Guid.NewGuid().ToString("N"), AccountId = me.Id, Amount = one.Event.Price };
            one.Tickets.Add(ticket);
            if (!SaveFestivals())
            {
                one.Tickets.Remove(ticket);
                return FestivalDisk;
            }
            one.Event.Sold = one.Tickets.Count;
            festivalVersion++;
            if (ticket.Amount > 0)
            {
                ForgetFestivals(me);
                me.World.Wave.TryPay(ticket.Amount, $"Billet : {one.Event.Title}");
                me.FestivalsPaid.Add(ticket.Id);
                WritePayer(me);
            }
            player.Notify($"Tu as ton billet pour « {one.Event.Title} », à {CommuneName(one.Event.CommuneId)}{(ticket.Amount > 0 ? $" : {Francs.Of(ticket.Amount)}" : "")}.");
            return "";
        }

        string ReturnTicket(Player player, string id)
        {
            PlannedFestival one = FestivalsNow.Festivals.Find(found => found.Event.Id == id);
            FestivalTicket ticket = one?.TicketOf(player.Account.Id);
            if (ticket == null) return "Tu n'as pas de billet pour cet événement";
            if (Now >= one.Event.StartsAt) return "L'événement a commencé : le billet ne se rend plus";
            if (!ArePayersWritten(one)) return FestivalDisk;
            TakeBack(one, ticket);
            SaveFestivals();
            if (ticket.Amount == 0) player.Notify("Ton billet est rendu.");
            return "";
        }

        // ---------------------------------------------------------------- Le temps

        void TickFestivals(long now)
        {
            if (now < nextFestivals) return;
            float seconds = Math.Min(now - (nextFestivals - FestivalMilliseconds), 5 * FestivalMilliseconds) / 1000f;
            nextFestivals = now + FestivalMilliseconds;
            foreach (PlannedFestival one in FestivalsNow.Festivals.ToList()) KeepFestival(one, now, seconds);
            SettleFestivalPayouts();
            if (isFestivalDirty && now >= nextFestivalSave) SaveFestivals();
            SyncFestivalViews();
        }

        void KeepFestival(PlannedFestival one, long now, float seconds)
        {
            Festival plan = one.Event;
            if (one.IsInterrupted)
            {
                if (ArePayersWritten(one)) Interrupt(one);
                return;
            }
            if (now < plan.StartsAt)
            {
                if (plan.Kind.IsWedding && one.PartnerId.Length > 0 && store.Find(plan.HostId) is { } host && WhyNoWedding(host, one.PartnerId) != null)
                {
                    if (!ArePayersWritten(one)) return;
                    TellSafely(host, $"« {plan.Title} » est annulé : vous n'êtes plus ensemble.");
                    Annul(one, "est annulé");
                    return;
                }
                if (one.HasReminded || now < plan.StartsAt - FestivalReminderMilliseconds) return;
                one.HasReminded = isFestivalDirty = true;
                TellGuests(one, $"« {plan.Title} » commence dans 5 minutes à {CommuneName(plan.CommuneId)}.");
                return;
            }
            if (!one.HasStarted)
            {
                one.HasStarted = true;
                festivalVersion++;
                TellGuests(one, $"« {plan.Title} » commence à {CommuneName(plan.CommuneId)} !");
            }
            if (now < plan.EndsAt) Enjoy(one, seconds);
            if (now >= one.Middle && !one.IsGuardChecked)
            {
                one.IsGuardChecked = true;
                if (Festival.GuardsNeeded(one.Peak) > plan.Guards && now < plan.EndsAt)
                {
                    plan.EndsAt = now;
                    TellGuests(one, $"Trop de monde et pas assez d'agents : « {plan.Title} » s'arrête plus tôt.");
                }
            }
            if (now >= plan.EndsAt && ArePayersWritten(one)) Finish(one);
        }

        /// <summary>Ceux qui sont devant la scène avec le droit d'y être retrouvent le moral, et un peu de compagnie.</summary>
        void Enjoy(PlannedFestival one, float seconds)
        {
            one.There.Clear();
            int guests = 0;
            foreach (Player player in players.Values)
            {
                if (!player.IsConnected || player.Instance == null || player.Car != null || player.District.Commune.Id != one.Event.CommuneId || !MaySeeFestival(player.Account, one)
                    || StreetMap.Distance(PlaceOf(player.Walk), one.Event.Place) > Festival.Reach) continue;
                one.There.Add(player.Account.Id);
                if (!one.IsInvited(player.Account.Id)) continue;
                guests++;
                Needs needs = player.Account.World.Player.Needs;
                needs[NeedType.Fun] += one.Event.Kind.Fun * seconds / 60f;
                needs[NeedType.Social] += Festival.SocialPerMinute * seconds / 60f;
            }
            one.Peak = Math.Max(one.Peak, guests);
        }

        /// <summary>À l'organisateur, à l'autre marié et à ceux qui ont un billet, s'ils jouent.</summary>
        void TellGuests(PlannedFestival one, string text)
        {
            foreach (string id in one.Tickets.Select(ticket => ticket.AccountId).Append(one.Event.HostId).Append(one.PartnerId).Distinct())
                if (players.TryGetValue(id, out Player player) && player.IsConnected) player.Notify(text);
        }

        // ---------------------------------------------------------------- Vers les téléphones

        FestivalView FestivalViewOf(Player player)
        {
            if (!festivalViews.TryGetValue(player, out FestivalView view) || view.Connection != player.Connection) festivalViews[player] = view = new FestivalView { Connection = player.Connection };
            return view;
        }

        /// <summary>À ceux qui ont demandé la liste, et à ceux de la commune, quand quelque chose change pour eux.</summary>
        void SyncFestivalViews()
        {
            foreach (Player gone in festivalViews.Keys.Where(player => !player.IsConnected || players.GetValueOrDefault(player.Account.Id) != player).ToList()) festivalViews.Remove(gone);
            if (FestivalsNow.Festivals.Count == 0 && festivalViews.Count == 0) return;
            foreach (Player player in players.Values)
                if (player.IsConnected) ShowFestivals(player, FestivalViewOf(player), false);
        }

        void ShowFestivals(Player player, FestivalView view, bool isForced)
        {
            string commune = player.Instance == null ? "" : Area.ParentId(player.District.Commune.Id), id = player.Account.Id;
            List<PlannedFestival> all = FestivalsNow.Festivals;
            string there = string.Join(" ", all.Where(one => one.There.Contains(id)).Select(one => one.Event.Id));
            if (!isForced && view.Version == festivalVersion && view.CommuneId == commune && view.There == there) return;
            (view.Version, view.CommuneId, view.There) = (festivalVersion, commune, there);
            bool isConcerned = view.HasAsked || view.Sent != null || all.Exists(one => one.Event.CommuneId == commune);
            if (!isForced && !isConcerned) return;
            Account me = player.Account;
            List<PlannedFestival> shown = all.Where(one => !one.IsInterrupted && Now < one.Event.EndsAt && MaySeeFestival(me, one)
                    && (!IsApart(me, one) || one.Event.Kind.IsPublic || one.TicketOf(id) != null || one.Event.IsOn(Now) && one.Event.CommuneId == commune))
                .OrderByDescending(one => one.Event.IsOn(Now) && one.Event.CommuneId == commune).ThenByDescending(one => one.Event.HostId == id || one.TicketOf(id) != null).ThenBy(one => one.Event.StartsAt).Take(MostFestivals).ToList();
            var packet = new PacketWriter(ServerMessage.Festivals).Add((byte)shown.Count);
            foreach (PlannedFestival one in shown) SeenBy(me, one).Write(packet);
            view.Sent = SendIfNew(player, view.Sent, packet);
        }

        /// <summary>Entre deux joueurs dont l'un a bloqué l'autre, la scène se voit, jamais le nom.</summary>
        Festival SeenBy(Account me, PlannedFestival one)
        {
            Festival plan = one.Event;
            bool isApart = IsApart(me, one);
            return new Festival
            {
                Id = plan.Id, KindId = plan.KindId, Title = isApart ? plan.Kind.Name : plan.Title, CommuneId = plan.CommuneId, HostId = isApart ? "" : plan.HostId, HostName = isApart ? "" : plan.HostName,
                StartsAt = plan.StartsAt, EndsAt = plan.EndsAt, Price = plan.Price, Sold = plan.Sold, Guards = plan.Guards, Place = plan.Place,
                HasTicket = one.TicketOf(me.Id) != null || one.PartnerId.Length > 0 && one.PartnerId == me.Id, IsMine = plan.HostId == me.Id || one.PartnerId.Length > 0 && one.PartnerId == me.Id, IsThere = one.There.Contains(me.Id)
            };
        }
    }
}
