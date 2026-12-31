using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Inviter un ami, lui donner rendez-vous, le rejoindre, et les refus.</summary>
    public partial class ServerTests
    {
        static (List<Invite> Invites, List<Meetup> Meetups) Outings(Phone phone)
        {
            PacketReader packet = phone.All(ServerMessage.Outings).Last();
            var invites = new List<Invite>();
            for (int count = packet.Byte(); count > 0; count--) invites.Add(Invite.Read(packet));
            var meetups = new List<Meetup>();
            for (int count = packet.Byte(); count > 0; count--) meetups.Add(Meetup.Read(packet));
            return (invites, meetups);
        }

        /// <summary>Aya à Yopougon, Koffi à Abobo, amis.</summary>
        (Phone Aya, Phone Koffi) Apart()
        {
            Phone aya = JoinStreet("Aya"), koffi = Join("Koffi");
            Do(koffi, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Do(koffi, ActionKind.GoOut);
            Befriend(aya, koffi);
            return (aya, koffi);
        }

        void Plan(Phone host, int minutes, params Phone[] guests) => Do(host, ActionKind.PlanMeetup, "cocody|Allokodrome|" + string.Join(",", guests.Select(guest => guest.Id)), minutes);

        [Test]
        public void Invite_BringsAFriend_EvenWithAHiddenPlace()
        {
            (Phone aya, Phone koffi) = Apart();
            Choose(aya, PrivacySetting.Place, Audience.Nobody);
            Choose(aya, PrivacySetting.State, Audience.Nobody);
            Do(koffi, ActionKind.JoinFriend, aya.Id);
            Assert.That(koffi.Player.Instance, Is.Not.SameAs(aya.Player.Instance), "sans invitation, son lieu reste caché");

            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Invite invite = Outings(koffi).Invites.Single();
            Assert.That((invite.Id, invite.Name, invite.Place), Is.EqualTo((aya.Id, "Aya", "Yopougon")));
            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Assert.That(Outings(koffi).Invites, Has.Count.EqualTo(1), "une seule à la fois");

            Instance before = koffi.Player.Instance;
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Yes);
            Assert.That(koffi.Player.Instance, Is.SameAs(before), "dire oui ne déplace personne : il y va comme il veut");
            invite = Outings(koffi).Invites.Single();
            aya.Player.Walk.At(new DateTimeOffset(now).ToUnixTimeMilliseconds(), out MapPoint there, out _);
            Assert.That((invite.IsAccepted, invite.IsHome, invite.CommuneId, invite.Spot), Is.EqualTo((true, false, "yopougon", there)), "le chemin mène à elle");
            Assert.That(LastNotice(aya), Does.Contain("se met en route"));

            koffi.World.TrySpend(koffi.World.Money);
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Taxi);
            Assert.That((koffi.Player.Instance, LastNotice(koffi).Contains($"{invite.TaxiPrice} F")), Is.EqualTo((before, true)), "sans argent, pas de taxi");
            koffi.World.Earn(10000);
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Taxi);
            Assert.That(koffi.Player.Instance, Is.SameAs(aya.Player.Instance));
            Assert.That(koffi.World.Money, Is.EqualTo(10000 - invite.TaxiPrice));
            Assert.That(Outings(koffi).Invites, Is.Empty);
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Taxi);
            Assert.That(koffi.World.Money, Is.EqualTo(10000 - invite.TaxiPrice), "un second appui ne paie rien");
            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Assert.That(Outings(koffi).Invites, Is.Empty, "déjà ensemble");
        }

        [Test]
        public void Invite_ToMyHome_NeedsAnOpenDoor()
        {
            (Phone aya, Phone koffi) = Apart();
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.SetAccess, "", 0);
            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Assert.That(LastNotice(aya), Does.Contain("Ma porte"));
            Do(aya, ActionKind.SetAccess, "", 1);
            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Yes);
            Invite invite = Outings(koffi).Invites.Single();
            Assert.That((invite.IsHome, invite.CommuneId), Is.EqualTo((true, aya.World.StreetId)));
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Enter);
            Assert.That((koffi.Player.Host, LastNotice(koffi).Contains("Rapproche-toi")), Is.EqualTo(((Player)null, true)), "trop loin pour entrer");
            Do(aya, ActionKind.SetAccess, "", 0);
            int money = koffi.World.Money;
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Taxi);
            Assert.That((koffi.Player.Host, koffi.World.Money), Is.EqualTo(((Player)null, money)), "porte refermée : rien n'est payé");
            Do(aya, ActionKind.SetAccess, "", 1);
            Do(koffi, ActionKind.AnswerInvite, aya.Id, (int)InviteAnswer.Taxi);
            Assert.That((koffi.Player.Host, koffi.World.Money), Is.EqualTo((aya.Player, money - invite.TaxiPrice)));
        }

        [Test]
        public void Invite_Refusals()
        {
            (Phone aya, Phone koffi) = Apart();
            Phone awa = JoinStreet("Awa");
            Do(awa, ActionKind.InviteFriend, koffi.Id);
            Assert.That(Outings(koffi).Invites, Is.Empty, "pas amis");
            Do(koffi, ActionKind.AnswerInvite, awa.Id, 1);
            Assert.That(koffi.Player.Instance, Is.Not.SameAs(awa.Player.Instance), "invitation inventée");

            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Do(koffi, ActionKind.AnswerInvite, aya.Id, 0);
            Assert.That(LastNotice(aya), Does.Contain("ne peut pas venir"));
            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Assert.That(Outings(koffi).Invites, Is.Empty, "pas de relance dans la minute");
            Wait(61);
            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Assert.That(Outings(koffi).Invites, Has.Count.EqualTo(1));

            Wait(5);
            now = now.AddMinutes(Invite.Minutes);
            server.Tick();
            Assert.That(Outings(koffi).Invites, Is.Empty, "périmée");

            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(Outings(koffi).Invites, Is.Empty, "bloqué");
            Do(koffi, ActionKind.AnswerInvite, aya.Id, 1);
            Assert.That(koffi.Player.Instance, Is.Not.SameAs(aya.Player.Instance));
        }

        [Test]
        public void Invite_ToAFriendWhoHides_LooksOffline()
        {
            (Phone aya, Phone koffi) = Apart();
            Choose(koffi, PrivacySetting.State, Audience.Nobody);
            Do(aya, ActionKind.InviteFriend, koffi.Id);
            Assert.That(LastNotice(aya), Does.Contain("n'est pas en ligne"));
            Assert.That(Outings(koffi).Invites, Is.Empty);
        }

        [Test]
        public void Meetup_GathersFriends_AtTheRightTime()
        {
            (Phone aya, Phone koffi) = Apart();
            Phone awa = JoinStreet("Awa");
            Befriend(aya, awa);
            int before = aya.World.Money;
            Plan(aya, 15, koffi, awa);
            Meetup meetup = Outings(koffi).Meetups.Single();
            Assert.That((meetup.HostName, meetup.Place, meetup.Mine, meetup.Guests.Count), Is.EqualTo(("Aya", "Allokodrome", MeetupAnswer.Waiting, 2)));

            Do(koffi, ActionKind.AnswerMeetup, meetup.Id, 1);
            Do(awa, ActionKind.AnswerMeetup, meetup.Id, 0);
            Assert.That(Outings(awa).Meetups, Is.Empty, "refusé : il disparaît");
            Assert.That(Outings(aya).Meetups.Single().Guests.Single(guest => guest.Id == koffi.Id).Answer, Is.EqualTo(MeetupAnswer.Yes));

            Do(koffi, ActionKind.GoToMeetup, meetup.Id);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("abobo"), "trop tôt");

            now = now.AddMinutes(11);
            server.Tick();
            Assert.That(LastNotice(koffi), Does.Contain("Allokodrome"), "rappel");
            Do(awa, ActionKind.GoToMeetup, meetup.Id);
            Assert.That(awa.Player.District.Commune.Id, Is.EqualTo("yopougon"), "il a dit non");
            Do(koffi, ActionKind.GoToMeetup, meetup.Id);
            Do(aya, ActionKind.GoToMeetup, meetup.Id);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("cocody"));
            Assert.That(aya.Player.Instance, Is.SameAs(koffi.Player.Instance));
            Assert.That(StreetMap.Distance(aya.Player.Walk.End, koffi.Player.Walk.End), Is.InRange(0.7f, 5f), "côte à côte, pas l'un dans l'autre");
            Assert.That(aya.World.Money, Is.EqualTo(before), "gratuit");

            now = now.AddMinutes(40);
            server.Tick();
            Assert.That(Outings(aya).Meetups, Is.Empty, "passé");
        }

        [Test]
        public void Meetup_IsNotAFreeTaxi()
        {
            (Phone aya, Phone koffi) = Apart();
            Plan(aya, 15, koffi);
            string id = Outings(aya).Meetups.Single().Id;
            now = now.AddMinutes(12);
            server.Tick();
            Do(aya, ActionKind.GoToMeetup, id);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"));
            Assert.That(LastNotice(aya), Does.Contain("Personne d'autre"));
        }

        [Test]
        public void Meetup_WaitsForAnAbsentFriend_AndSurvivesARestart()
        {
            (Phone aya, Phone koffi) = Apart();
            string token = koffi.Token;
            server.Disconnect(koffi.Player, koffi);
            Wait(60);
            Plan(aya, 120, koffi);
            koffi = Join("", token);
            Assert.That(koffi.All(ServerMessage.Notice).Select(packet => packet.Text()), Has.Some.Contain("Aya te donne rendez-vous"));
            Assert.That(Outings(koffi).Meetups, Has.Count.EqualTo(1));

            GameServer again = NewServer();
            Phone back = Join("", token, again);
            Assert.That(Outings(back).Meetups.Single().Place, Is.EqualTo("Allokodrome"));
            Assert.That(back.All(ServerMessage.Notice).Select(packet => packet.Text()), Has.None.Contain("rendez-vous"), "dit une seule fois");
        }

        [Test]
        public void Meetup_Refusals()
        {
            (Phone aya, Phone koffi) = Apart();
            Phone awa = JoinStreet("Awa");
            Plan(aya, 30, awa);
            Do(aya, ActionKind.PlanMeetup, "cocody|Commissariat de Cocody|" + koffi.Id, 30);
            Do(aya, ActionKind.PlanMeetup, "cocody|Allokodrome|" + koffi.Id, 7);
            Do(aya, ActionKind.PlanMeetup, "paris|Allokodrome|" + koffi.Id, 30);
            Do(aya, ActionKind.PlanMeetup, "n'importe quoi", 30);
            Assert.That(Outings(aya).Meetups, Is.Empty);

            for (int i = 0; i < 5; i++) Plan(aya, 30, koffi);
            Assert.That(Outings(koffi).Meetups, Has.Count.EqualTo(Meetup.MaxHosted));
            string id = Outings(koffi).Meetups[0].Id;
            Do(koffi, ActionKind.CancelMeetup, id);
            Assert.That(Outings(koffi).Meetups, Has.Count.EqualTo(Meetup.MaxHosted), "seul celui qui propose annule");
            Do(awa, ActionKind.AnswerMeetup, id, 1);
            Assert.That(Outings(aya).Meetups[0].Guests, Has.Count.EqualTo(1), "pas invité");
            Do(aya, ActionKind.CancelMeetup, id);
            Assert.That(Outings(koffi).Meetups, Has.Count.EqualTo(Meetup.MaxHosted - 1));
            Do(koffi, ActionKind.RemoveFriend, aya.Id);
            Assert.That(Outings(koffi).Meetups, Is.Empty, "plus amis");
            Assert.That(Outings(aya).Meetups, Is.Empty);
        }

        [Test]
        public void Meetup_PlannedPerDay_IsLimited()
        {
            (Phone aya, Phone koffi) = Apart();
            for (int i = 0; i < 12; i++)
            {
                Plan(aya, 30, koffi);
                if (Outings(aya).Meetups.Count > 0) Do(aya, ActionKind.CancelMeetup, Outings(aya).Meetups[0].Id);
            }
            Assert.That(LastNotice(aya), Does.Contain("Réessaie demain"));
            Assert.That(aya.Player.Account.PlannedCount, Is.EqualTo(10));
        }

        [Test]
        public void Meetup_HidesABlockedGuest()
        {
            (Phone aya, Phone koffi) = Apart();
            Phone awa = JoinStreet("Awa");
            Befriend(aya, awa);
            Do(awa, ActionKind.Block, koffi.Id);
            Plan(aya, 30, koffi, awa);
            Assert.That(Outings(koffi).Meetups.Single().Guests.Select(guest => guest.Name), Is.EqualTo(new[] { "Koffi" }));
        }

        [Test]
        public void Saving_IsSpread_ButEveryoneIsSavedEachMinute()
        {
            Phone[] phones = Enumerable.Range(0, 6).Select(i => JoinStreet("Aya" + i)).ToArray();
            foreach (Phone phone in phones) phone.Player.Account.PlannedCount = 7;
            DateTime Written(Phone phone) => File.GetLastWriteTimeUtc(Path.Combine(folder, "comptes", phone.Id + ".json"));
            foreach (Phone phone in phones) File.SetLastWriteTimeUtc(Path.Combine(folder, "comptes", phone.Id + ".json"), DateTime.UnixEpoch);
            server.SaveSome();
            Assert.That(phones.Count(phone => Written(phone) > DateTime.UnixEpoch), Is.Zero, "pas encore l'heure");
            now = now.AddSeconds(61);
            server.SaveSome();
            Assert.That(phones.Count(phone => Written(phone) > DateTime.UnixEpoch), Is.EqualTo(1), "un par tour");
            for (int i = 0; i < 10; i++) server.SaveSome();
            Assert.That(phones.Count(phone => Written(phone) > DateTime.UnixEpoch), Is.EqualTo(6));
            Assert.That(new FileStore(folder).Find(phones[5].Id).PlannedCount, Is.EqualTo(7));
        }

        [Test]
        public void SleepingFriends_StillAnswer()
        {
            // Ami absent, sorti de la mémoire : la liste, la recherche et les messages marchent comme avant.
            long clock = 0;
            var store = new FileStore(folder, () => clock);
            var other = new GameServer(store, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now) { HasTraffic = false };
            Phone aya = Join("Aya", on: other), koffi = Join("Koffi", on: other);
            Do(koffi, ActionKind.SetFindable, "", 1, on: other);
            Do(aya, ActionKind.AskFriend, koffi.Id, on: other);
            Do(koffi, ActionKind.AcceptFriend, aya.Id, on: other);
            other.Disconnect(koffi.Player, koffi);
            now = now.AddSeconds(60);
            other.Tick();
            clock += 600000;
            for (int i = 0; i < 5; i++) other.SaveSome();
            Assert.That(store.AwakeCount, Is.EqualTo(1), "seule Aya joue");
            Do(aya, ActionKind.SearchPlayers, "koffi", on: other);
            PacketReader found = aya.All(ServerMessage.Found).Last();
            found.Byte();
            Assert.That(found.Byte(), Is.EqualTo(1));
            Do(aya, ActionKind.PlanMeetup, "cocody|Allokodrome|" + koffi.Id, 30, on: other);
            Do(aya, ActionKind.RemoveFriend, koffi.Id, on: other);
            Phone back = Join("", koffi.Token, other);
            Assert.That(back.Player.Account.Friends, Is.Empty);
            Assert.That(Outings(back).Meetups, Is.Empty);
        }
    }
}
