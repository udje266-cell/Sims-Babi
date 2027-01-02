using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Appel en cours, de vive voix ou par écrit.</summary>
    public sealed class Call
    {
        public Player Caller, Callee;

        /// <summary>Fin de la sonnerie, puis début de la prochaine minute à facturer.</summary>
        public long Deadline;

        /// <summary>Heure du décroché ; 0 tant que ça sonne.</summary>
        public long AnsweredAt;

        /// <summary>Nom du salon vocal : impossible à deviner.</summary>
        public readonly string VoiceId = Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
        public Player Other(Player player) => player == Caller ? Callee : Caller;
    }

    /// <summary>
    /// Téléphones des joueurs : agences, messages, appels et La Vague.
    /// Les prix et les refus sont dans Phone et Wave ; ici, on relie deux joueurs.
    /// </summary>
    public sealed partial class GameServer
    {
        const int RingMilliseconds = 25000, MinuteMilliseconds = 60000;
        const int RepeatedSends = 3, MaxUnread = 99;

        // ---------------------------------------------------------------- Au comptoir

        /// <summary>Le joueur est-il devant une agence, ou devant l'agent La Vague ?</summary>
        Kiosk CounterOf(Player player)
        {
            if (player.Instance == null) return null;
            player.Walk.At(Now, out MapPoint position, out _);
            return Kiosk.Near(StreetMap.Of(player.District.Commune.Id), position, Protocol.CounterMeters);
        }

        bool IsAtAgency(Player player, Operator seller = null)
        {
            Kiosk kiosk = CounterOf(player);
            if (kiosk != null && kiosk.Operator != null && (seller == null || kiosk.Operator == seller)) return true;
            player.Notify(seller != null ? $"Va dans une agence {seller.Name}." : "Va dans une agence.");
            return false;
        }

        /// <param name="needsDesk">Une machine n'a pas de guichet à acheter ni à tenir.</param>
        bool IsAtAgent(Player player, bool needsDesk = false)
        {
            Kiosk kiosk = CounterOf(player);
            if (kiosk != null && kiosk.IsWaveAgent && !IsBroken(kiosk) && (!needsDesk || !kiosk.IsAtm)) return true;
            player.Notify(kiosk != null && kiosk.IsAtm && !needsDesk ? "Ce distributeur est hors service." : "Va dans une agence La Vague.");
            return false;
        }

        // ---------------------------------------------------------------- Actions

        /// <summary>Vrai si l'action concerne le téléphone ; elle est alors appliquée.</summary>
        bool ApplyPhone(Player player, ClientAction action)
        {
            World world = player.Account.World;
            switch (action.Kind)
            {
                case ActionKind.BuyHandset:
                    Handset handset = Handset.Find(action.Text);
                    if (handset != null && IsAtAgency(player)) world.Phone.BuyHandset(handset);
                    return true;
                case ActionKind.BuySim:
                    Operator seller = Operator.Find(action.Text);
                    if (seller == null || !IsAtAgency(player, seller) || !world.Phone.BuySim(seller)) return true;
                    TellFriends(player);
                    return true;
                case ActionKind.SelectSim:
                    world.Phone.Select(action.Value);
                    TellFriends(player);
                    return true;
                case ActionKind.BuyPlan:
                    Plan plan = Plan.Find(action.Text);
                    if (plan != null && (action.Value == 1 || IsAtAgency(player, plan.Operator))) world.Phone.BuyPlan(plan, action.Value == 1);
                    return true;
                case ActionKind.BuyCredit:
                    bool withWave = action.Text == "vague";
                    if (world.Phone.HasSim && (withWave || IsAtAgency(player, world.Phone.Sim.Operator))) world.Phone.BuyCredit(action.Value, withWave);
                    return true;
                case ActionKind.Deposit:
                    if (!IsAtAgent(player) || !world.Wave.Deposit(action.Value, CounterOf(player).IsAtm)) return true;
                    PayAgent(player, action.Value);
                    return true;
                case ActionKind.AnswerAgent:
                    if (action.Value < 0 || action.Value > (int)CashOrigin.Illegal || !world.Wave.IsAsked || !IsAtAgent(player)) return true;
                    if (CounterOf(player).IsAtm)
                    {
                        player.Notify("Réponds à un agent, pas à une machine.");
                        return true;
                    }
                    int accepted = world.Wave.Answer((CashOrigin)action.Value);
                    if (accepted > 0) PayAgent(player, accepted);
                    return true;
                case ActionKind.Withdraw:
                    if (IsAtAgent(player) && world.Wave.Withdraw(action.Value, CounterOf(player).IsAtm)) PayAgent(player, action.Value);
                    return true;
                case ActionKind.SendMoney: SendMoney(player, action.Text, action.Value); return true;
                case ActionKind.CancelSend: CancelSend(player, action.Value); return true;
                case ActionKind.AskMoney: AskMoney(player, action.Text, action.Value); return true;
                case ActionKind.ChooseSalary: world.Wave.SetSalary(action.Value == 1); return true;
                case ActionKind.OpenTalk: OpenTalk(player, action.Text); return true;
                case ActionKind.SendText:
                    int space = action.Text.IndexOf(' ');
                    if (space > 0) SendText(player, action.Text.Substring(0, space), action.Text.Substring(space + 1));
                    return true;
                case ActionKind.Call: StartCall(player, action.Text); return true;
                case ActionKind.AnswerCall: AnswerCall(player); return true;
                case ActionKind.HangUp: EndCall(player, "Appel terminé."); return true;
                case ActionKind.SayInCall: SayInCall(player, action.Text); return true;
                case ActionKind.BuyFront: world.Wave.BuyFront(); return true;
                case ActionKind.UseFront: world.Wave.UseFront(action.Value); return true;
                case ActionKind.UseMiddleman: world.Wave.UseMiddleman(action.Value); return true;
                case ActionKind.PayBail:
                    if (world.Law.PayBail()) SyncPrison(player);
                    return true;
                default: return false;
            }
        }

        /// <summary>Son réseau a changé : le prix affiché chez ses amis aussi.</summary>
        void TellFriends(Player player)
        {
            foreach (string friend in player.Account.Friends) SendFriends(players.GetValueOrDefault(friend));
        }

        /// <summary>Un ami joignable, ou null après avoir dit pourquoi.</summary>
        Account FriendWithPhone(Player player, string id)
        {
            if (!player.Account.World.Phone.HasSim)
            {
                player.Notify("Il te faut un téléphone et une puce.");
                return null;
            }
            Account friend = store.Find(id);
            if (friend == null || !player.Account.Friends.Contains(id))
            {
                player.Notify("Seulement entre amis.");
                return null;
            }
            if (SimOf(friend) != null) return friend;
            player.Notify($"{friend.Name} n'a pas encore de puce.");
            return null;
        }

        /// <summary>Puce d'un compte, connecté ou non.</summary>
        static SimCard SimOf(Account account)
        {
            if (account.World != null) return account.World.Phone.Sim;
            SaveData life = account.Life;
            return life != null && life.sims.Count > 0 ? life.sims[life.activeSim] : null;
        }

        /// <summary>Agit sur la partie d'un ami, même hors ligne, puis l'enregistre.</summary>
        T With<T>(Account friend, Func<World, T> act)
        {
            bool isAway = friend.World == null;
            if (isAway) LoadWorld(friend).AdvanceTo(SharedTime.At(utcNow()), false);
            T result = act(friend.World);
            Save(friend);
            if (isAway) friend.World = null;
            return result;
        }

        // ---------------------------------------------------------------- Messages

        void OpenTalk(Player player, string id)
        {
            if (!player.Account.Friends.Contains(id)) return;
            List<PrivateMessage> talk = player.Account.Talks.GetValueOrDefault(id) ?? new List<PrivateMessage>();
            var packet = new PacketWriter(ServerMessage.Talk).Add(id).Add((byte)talk.Count);
            foreach (PrivateMessage message in talk) packet.Add(message);
            player.Send(packet);
            if (player.Account.Unread.Remove(id)) SendFriends(player);
        }

        void SendText(Player player, string id, string text)
        {
            Account friend = FriendWithPhone(player, id);
            if (friend == null || !MaySay(player, text) || !IsCalm(player)) return;
            string clean = Prepare(text);
            if (clean.Length == 0) return;
            if (!player.Account.World.Phone.Use(Usage.Message, SimOf(friend).operatorId))
            {
                player.Notify("Forfait et crédit épuisés. Le message n'est pas parti.");
                return;
            }
            Deliver(player, friend, clean, 0);
        }

        void AskMoney(Player player, string id, int amount)
        {
            Account friend = FriendWithPhone(player, id);
            if (friend == null || amount <= 0 || !player.Account.World.Phone.IsSmart || !IsCalm(player) || !player.Account.World.Phone.UseApp()) return;
            Deliver(player, friend, $"Tu peux m'envoyer {Francs.Of(amount)} sur La Vague ?", amount);
        }

        /// <summary>Range le message chez les deux amis. Il attend celui qui est hors ligne.</summary>
        void Deliver(Player player, Account friend, string text, int amount)
        {
            var sent = new PrivateMessage { IsMine = true, Text = text, At = Now, Amount = amount };
            Keep(player.Account, friend.Id, sent);
            var received = new PrivateMessage { Text = text, At = Now, Amount = amount };
            Keep(friend, player.Account.Id, received);
            friend.Unread[player.Account.Id] = Math.Min(MaxUnread, friend.Unread.GetValueOrDefault(player.Account.Id) + 1);
            Save(friend);

            player.Send(new PacketWriter(ServerMessage.Text).Add(friend.Id).Add(sent));
            Player online = players.GetValueOrDefault(friend.Id);
            // Gardé pour plus tard s'il n'a pas encore le droit de lire.
            if (online == null || StaysHome(friend)) return;
            online.Send(new PacketWriter(ServerMessage.Text).Add(player.Account.Id).Add(received));
            online.HeardMessages.Enqueue($"{player.Account.Id} {player.Account.Name} (privé) : {text}");
            if (online.HeardMessages.Count > HeardMessagesKept) online.HeardMessages.Dequeue();
        }

        static void Keep(Account account, string other, PrivateMessage message)
        {
            if (!account.Talks.TryGetValue(other, out List<PrivateMessage> talk)) account.Talks.Add(other, talk = new List<PrivateMessage>());
            talk.Add(message);
            if (talk.Count > Protocol.TalkLength) talk.RemoveAt(0);
        }

        /// <summary>Coupe et filtre un texte avant de l'envoyer.</summary>
        string Prepare(string text) => filter.Clean(text.Length > Protocol.MaxChatLength ? text[..Protocol.MaxChatLength] : text);

        // ---------------------------------------------------------------- Appels

        void StartCall(Player player, string id)
        {
            Account friend = FriendWithPhone(player, id);
            if (friend == null) return;
            if (player.Call != null)
            {
                player.Notify("Tu es déjà en appel.");
                return;
            }
            Phone phone = player.Account.World.Phone;
            if (phone.CostOf(Usage.Call, SimOf(friend).operatorId).Source == UsageSource.None)
            {
                player.Notify("Forfait et crédit épuisés.");
                return;
            }
            if (!phone.CallGoesThrough())
            {
                player.Notify("Réseau trop faible, l'appel n'est pas parti. Rien n'est débité.");
                return;
            }
            Player callee = players.GetValueOrDefault(id);
            if (callee == null || !callee.IsConnected || callee.Account.World.Law.IsJailed || StaysHome(friend))
            {
                player.Notify($"{friend.Name} est injoignable. Rien n'est débité.");
                Miss(player.Account, friend);
                return;
            }
            if (callee.Call != null)
            {
                player.Notify($"{friend.Name} est déjà en ligne. Rien n'est débité.");
                return;
            }
            var call = new Call { Caller = player, Callee = callee, Deadline = Now + RingMilliseconds };
            player.Call = callee.Call = call;
            calls.Add(call);
            SendCall(call);
        }

        void AnswerCall(Player player)
        {
            Call call = player.Call;
            if (call == null || call.AnsweredAt > 0 || call.Callee != player) return;
            call.AnsweredAt = call.Deadline = Now;
            if (BillMinute(call)) SendCall(call);
        }

        /// <summary>Débite la minute qui commence à celui qui appelle. Faux si l'appel s'arrête, faute de crédit.</summary>
        bool BillMinute(Call call)
        {
            string network = SimOf(call.Callee.Account)?.operatorId;
            if (call.Caller.Account.World.Phone.Use(Usage.Call, network))
            {
                call.Deadline += MinuteMilliseconds;
                return true;
            }
            EndCall(call.Caller, "Appel coupé : plus de crédit.");
            return false;
        }

        void SayInCall(Player player, string text)
        {
            Call call = player.Call;
            if (call == null || call.AnsweredAt == 0 || !MaySay(player, text) || !IsCalm(player)) return;
            string clean = Prepare(text);
            if (clean.Length == 0) return;
            player.Send(new PacketWriter(ServerMessage.CallText).Add((byte)1).Add(clean));
            Player other = call.Other(player);
            other.Send(new PacketWriter(ServerMessage.CallText).Add((byte)0).Add(clean));
            other.HeardMessages.Enqueue($"{player.Account.Id} {player.Account.Name} (appel) : {text}");
            if (other.HeardMessages.Count > HeardMessagesKept) other.HeardMessages.Dequeue();
        }

        void EndCall(Player player, string reason)
        {
            Call call = player.Call;
            if (call == null) return;
            if (call.AnsweredAt == 0) Miss(call.Caller.Account, call.Callee.Account);
            calls.Remove(call);
            call.Caller.Call = call.Callee.Call = null;
            foreach (Player side in new[] { call.Caller, call.Callee })
            {
                side.Send(new PacketWriter(ServerMessage.Call).Add((byte)CallState.None).Add("").Add("").Add(0L));
                side.Notify(reason);
                SyncVoice(side);
            }
        }

        /// <summary>L'appel manqué reste dans la conversation.</summary>
        void Miss(Account caller, Account callee)
        {
            Keep(callee, caller.Id, new PrivateMessage { Text = "Appel manqué", At = Now });
            callee.Unread[caller.Id] = Math.Min(MaxUnread, callee.Unread.GetValueOrDefault(caller.Id) + 1);
            Save(callee);
            SendFriends(players.GetValueOrDefault(callee.Id));
        }

        void SendCall(Call call)
        {
            bool isAnswered = call.AnsweredAt > 0;
            foreach (Player side in new[] { call.Caller, call.Callee })
            {
                CallState state = isAnswered ? CallState.Talking : side == call.Caller ? CallState.Calling : CallState.Ringing;
                Account other = call.Other(side).Account;
                side.Send(new PacketWriter(ServerMessage.Call).Add((byte)state).Add(other.Id).Add(other.Name).Add(call.AnsweredAt));
                SyncVoice(side);
            }
        }

        void TickCalls(long now)
        {
            foreach (Call call in calls.ToArray())
            {
                if (now < call.Deadline) continue;
                if (call.AnsweredAt == 0) EndCall(call.Caller, "Pas de réponse. Rien n'est débité.");
                else BillMinute(call);
            }
        }

        // ---------------------------------------------------------------- La Vague entre amis

        /// <summary>Un téléphone à touches n'a que les appels et les messages. Dépôt et retrait se font en agence.</summary>
        const string NeedsSmart = "Il faut un téléphone à applications";

        void SendMoney(Player player, string id, int amount)
        {
            Account friend = FriendWithPhone(player, id), me = player.Account;
            if (friend == null) return;
            Wave wave = me.World.Wave;
            string problem = me.World.Phone.IsSmart ? wave.WhyCannotSend(amount) : NeedsSmart;
            if (problem == null && wave.IsRepeat(id, amount)) problem = "Cet envoi vient de partir";
            if (problem != null)
            {
                player.Notify($"{problem}.");
                return;
            }
            if (!me.World.Phone.UseApp()) return;
            wave.Send(amount, id, friend.Name);
            With(friend, world =>
            {
                world.Wave.Receive(amount, me.Id, me.Name);
                return true;
            });
            // Les deux côtés sont écrits dans la foulée : une panne ne doit pas faire disparaître l'argent.
            Save(me);
            player.Notify($"{Francs.Of(amount)} envoyés à {friend.Name}. Tu peux annuler pendant cinq minutes.");
            Refresh(id, $"{me.Name} t'envoie {Francs.Of(amount)} sur La Vague.");
            WarnRepeats(me, friend);
        }

        /// <summary>Au troisième paiement du jour vers le même joueur : un mot à celui qui paie, et un signalement au modérateur.</summary>
        void WarnRepeats(Account me, Account friend)
        {
            if (With(me, world => world.Wave.SentTo(friend.Id)) + CashPaidToday(me.Id, friend.Id) != RepeatedSends) return;
            players.GetValueOrDefault(me.Id)?.Notify($"C'est ton {RepeatedSends}e envoi du jour à {friend.Name}. Personne ne doit te forcer à payer.");
            store.Add(new Report { At = utcNow(), Reporter = "systeme", Reported = me.Id, Messages = new List<string> { $"Transferts répétés vers {friend.Id} ({friend.Name})" } });
        }

        void CancelSend(Player player, int entryId)
        {
            Account me = player.Account;
            WaveEntry entry = me.World.Wave.Cancelable(entryId);
            Account friend = entry != null ? store.Find(entry.friendId) : null;
            if (friend == null)
            {
                player.Notify("Trop tard pour annuler.");
                return;
            }
            int amount = -entry.amount - entry.fee;
            if (!With(friend, world => world.Wave.GiveBack(amount, me.Name)))
            {
                player.Notify($"{friend.Name} a déjà dépensé cet argent.");
                return;
            }
            me.World.Wave.Cancel(entry);
            Save(me);
            player.Notify($"Envoi annulé : {Francs.Of(-entry.amount)} de retour.");
            Refresh(friend.Id, $"{me.Name} a annulé son envoi de {Francs.Of(amount)}.");
        }

        /// <summary>Montre tout de suite le nouveau solde à un ami connecté.</summary>
        void Refresh(string id, string notice)
        {
            Player online = players.GetValueOrDefault(id);
            if (online == null) return;
            online.Notify(notice);
            SendLife(online);
        }

        /// <summary>Pas plus de quelques messages à la suite, dans la rue comme au téléphone.</summary>
        bool IsCalm(Player player)
        {
            long now = Now;
            while (player.RecentMessages.Count > 0 && now - player.RecentMessages.Peek() > ChatWindowMilliseconds) player.RecentMessages.Dequeue();
            if (player.RecentMessages.Count >= ChatPerWindow)
            {
                player.Notify("Doucement, tu écris trop vite.");
                return false;
            }
            player.RecentMessages.Enqueue(now);
            return true;
        }
    }
}
