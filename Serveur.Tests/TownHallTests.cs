using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>UriMairie : trois annonces dites une seule fois, la mairie en lecture seule, et rien qui se décide du téléphone.</summary>
    public partial class ServerTests
    {
        const string EntriesOpen = "Mairie de Yopougon. Les candidatures sont ouvertes, jusqu'au 26 avril.", VoteToday = "On vote aujourd'hui", NewMayor = "Voici votre nouveau maire : Aya.";

        static List<TownNote> NotesOf(Phone phone)
        {
            List<PacketReader> packets = phone.All(ServerMessage.TownNotes);
            if (packets.Count == 0) return new List<TownNote>();
            PacketReader packet = packets.Last();
            return Enumerable.Range(0, packet.Byte()).Select(_ => TownNote.Read(packet)).ToList();
        }

        /// <summary>Ouvre UriMairie ; null si le serveur n'a rien envoyé.</summary>
        TownView AskTown(Phone phone)
        {
            phone.Packets.RemoveAll(packet => packet[0] == (byte)ServerMessage.TownHall);
            Do(phone, ActionKind.AskTownHall);
            List<PacketReader> packets = phone.All(ServerMessage.TownHall);
            return packets.Count == 0 ? null : TownView.Read(packets.Last());
        }

        /// <summary>Habite Yopougon depuis un mois, dans la rue, loin de la mairie.</summary>
        Phone Resident(string name, bool hasPhone = true)
        {
            Phone phone = JoinStreet(name);
            if (hasPhone) Equip(phone);
            LiveHereSince(phone, 30);
            server.SaveAll();
            return phone;
        }

        /// <summary>Laisse passer les mairies deux fois.</summary>
        void Beat()
        {
            Wait(1.5);
            Wait(1.5);
        }

        string RaceNow => JsonSerializer.Serialize(((CivicState)HiddenOf(server, "CivicNow")).Halls["yopougon"], new JsonSerializerOptions { IncludeFields = true });

        // ---------------------------------------------------------------- Annonces

        [Test]
        public void TownNotes_ArriveOnce_EvenWhenTheServerRestarts()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Equip(Citizen("Koffi"));
            Beat();
            Assert.That(NotesOf(koffi), Is.Empty, "rien à dire hors élection");
            SkipTo(EntryDay, aya, koffi);
            Beat();
            Assert.That(Notices(koffi, EntriesOpen), Is.EqualTo(1));
            Run(aya);
            // Coupé sans prévenir : l'annonce était déjà écrite.
            Restart(aya, koffi);
            Beat();
            Assert.That(Notices(koffi, "candidatures"), Is.Zero);

            SkipTo(CampaignDay, aya, koffi);
            Beat();
            Assert.That(NotesOf(koffi).Select(note => note.Kind), Is.EqualTo(new[] { TownNoteKind.Entries }));
            SkipTo(VoteDay, aya, koffi);
            Beat();
            Assert.That(Notices(koffi, VoteToday), Is.EqualTo(1));
            Vote(aya, aya);
            Restart(aya, koffi);
            Beat();
            Assert.That(Notices(koffi, VoteToday), Is.Zero);

            SkipTo(FirstOfMay, aya, koffi);
            Beat();
            Assert.That(Notices(koffi, NewMayor), Is.EqualTo(1));
            Restart(aya, koffi);
            Beat();
            Assert.That(Notices(koffi, "maire"), Is.Zero);
            Assert.That(NotesOf(koffi).Select(note => note.Kind), Is.EqualTo(new[] { TownNoteKind.Entries, TownNoteKind.Vote, TownNoteKind.Mayor }));
            Assert.That(NotesOf(koffi).Select(note => note.IsRead), Is.All.False);
            Do(koffi, ActionKind.ReadTownNotes);
            Restart(aya, koffi);
            Assert.That(NotesOf(koffi).Select(note => note.IsRead), Is.All.True, "lu reste lu");
        }

        [Test]
        public void TownNotes_WaitForThePlayerWhoWasAway_WhileTheyAreUseful()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Equip(Citizen("Koffi")), awa = Equip(Citizen("Awa"));
            Quit(koffi);
            Quit(awa);
            SkipTo(EntryDay, aya, koffi, awa);
            Run(aya);
            SkipTo(EntryDay.AddDays(2), aya, koffi, awa);
            ComeBack(koffi);
            Beat();
            Assert.That(Notices(koffi, EntriesOpen), Is.EqualTo(1), "il revient deux jours après l'ouverture");
            Quit(koffi);

            SkipTo(CampaignDay, aya, koffi, awa);
            ComeBack(awa);
            Beat();
            Assert.That(NotesOf(awa), Is.Empty, "les candidatures sont closes, l'annonce ne sert plus");
            Quit(awa);

            SkipTo(VoteDay, aya, koffi, awa);
            Vote(aya, aya);
            SkipTo(FirstOfMay.AddHours(12), aya, koffi, awa);
            foreach (Phone phone in new[] { koffi, awa })
            {
                ComeBack(phone);
                Beat();
                Assert.That((Notices(phone, VoteToday), Notices(phone, NewMayor)), Is.EqualTo((0, 1)), "on ne vote plus, mais le maire est nouveau");
            }
        }

        [Test]
        public void TownNotes_FollowThePlayerWhoMoves()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Resident("Koffi");
            SkipTo(EntryDay, aya, koffi);
            Run(aya);
            Beat();
            Assert.That(Notices(koffi, EntriesOpen), Is.EqualTo(1));
            Do(koffi, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Assert.That(koffi.World.Commune.Id, Is.EqualTo("abobo"), LastNotice(koffi));
            Beat();
            Assert.That(Notices(koffi, "Mairie d'Abobo. Les candidatures sont ouvertes"), Is.EqualTo(1), "sa nouvelle mairie");
            TownView view = AskTown(koffi);
            Assert.That((view.CommuneId, view.Candidates.Count, view.MayRun, view.MayVote), Is.EqualTo(("abobo", 0, false, true)));
            Assert.That(view.RunAnswer, Is.EqualTo("Encore 7 jours à habiter ici, trop tard pour ce mois-ci"));

            SkipTo(VoteDay, aya, koffi);
            Beat();
            Assert.That(Notices(koffi, VoteToday), Is.Zero, "personne ne se présente à Abobo, et Yopougon n'est plus chez lui");
            Vote(aya, aya);
            SkipTo(FirstOfMay, aya, koffi);
            Beat();
            Assert.That((Notices(koffi, NewMayor), Notices(koffi, "Mairie d'Abobo. Personne n'a été élu.")), Is.EqualTo((0, 1)));
            // Revenu à Yopougon après l'élection, il n'a pas manqué de nouvelle.
            Do(koffi, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Beat();
            Assert.That(Notices(koffi, NewMayor), Is.Zero);
        }

        [Test]
        public void TownNotes_NeedASim_AndTheBasicHandsetGetsThemToo()
        {
            Phone koffi = Resident("Koffi", false);
            SkipTo(EntryDay, koffi);
            Beat();
            Assert.That((NotesOf(koffi).Count, AskTown(koffi)), Is.EqualTo((0, (TownView)null)), "pas de téléphone");
            Assert.That(LastNotice(koffi), Is.EqualTo("Il faut un téléphone à applications et une puce."));
            Assert.That(koffi.World.Phone.BuyHandset(Handset.Find("brique")));
            Beat();
            Assert.That(NotesOf(koffi), Is.Empty, "pas de puce");
            Assert.That(koffi.World.Phone.BuySim(Operator.Find("mandarine")));
            Beat();
            Assert.That((Notices(koffi, EntriesOpen), NotesOf(koffi).Count), Is.EqualTo((1, 1)), "par SMS, dès qu'il a sa puce");
            Assert.That(AskTown(koffi), Is.Null, "La Brique n'a pas d'applications");
            Do(koffi, ActionKind.ReadTownNotes);
            Assert.That(NotesOf(koffi).Single().IsRead);

            Assert.That(koffi.World.Phone.BuyHandset(Handset.Find("occasion")));
            Beat();
            Assert.That(Notices(koffi, EntriesOpen), Is.EqualTo(1), "changer de téléphone ne la redit pas");
            Assert.That(AskTown(koffi).CommuneId, Is.EqualTo("yopougon"));
        }

        [Test]
        public void TownNotes_ReelectedMayor_IsNotANewOne()
        {
            Phone aya = Citizen("Aya", 9000000);
            Elect(aya);
            SkipTo(Day(5, 24), aya);
            Run(aya);
            SkipTo(Day(5, 31), aya);
            Vote(aya, aya);
            SkipTo(Day(6, 1), aya);
            Beat();
            Assert.That(NotesOf(aya).Last().Text, Is.EqualTo("Mairie de Yopougon. Aya reste votre maire."));
        }

        // ---------------------------------------------------------------- Lecture seule

        [TestCase(ActionKind.RunForMayor)]
        [TestCase(ActionKind.QuitRace)]
        [TestCase(ActionKind.VoteMayor)]
        [TestCase(ActionKind.SetTax)]
        [TestCase(ActionKind.OrderWork)]
        [TestCase(ActionKind.VoteRecall)]
        public void TownHall_RefusesEveryDecision_FromThePhone(ActionKind kind)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Resident("Koffi");
            koffi.World.Wave.ReceivePot(5000000, "Test");
            SkipTo(EntryDay, aya, koffi);
            Run(aya);
            if (kind != ActionKind.RunForMayor) SkipTo(VoteDay, aya, koffi);
            TownView view = AskTown(koffi);
            Assert.That(view.Candidates.Select(one => one.Name), Is.EqualTo(new[] { "Aya" }));
            Assert.That(view.Candidates[0].Promises, Is.EqualTo(Programme.Split('|')));
            string before = RaceNow;
            long money = koffi.World.Wave.Total;
            Do(koffi, kind, kind == ActionKind.RunForMayor ? Programme : kind == ActionKind.OrderWork ? "lampes" : aya.Id, 3);
            Assert.That(LastNotice(koffi), Is.EqualTo("Va à l'accueil de la mairie."));
            Assert.That(koffi.All(ServerMessage.Civic), Is.Empty);
            Assert.That((RaceNow, koffi.World.Wave.Total, koffi.Player.Account.Stake), Is.EqualTo((before, money, (Stake)null)));
        }

        [Test]
        public void TownHall_SendsNoVoteCount_WhilePeopleVote()
        {
            Phone aya = Citizen("Aya", 9000000), awa = Citizen("Awa"), koffi = Resident("Koffi");
            Phone[] all = { aya, awa, koffi };
            Elect(aya, awa, koffi);
            Assert.That(AskTown(koffi).Results.Select(one => (one.Name, one.Votes)), Is.EqualTo(new[] { ("Aya", 1) }), "l'élection d'avant");
            SkipTo(Day(5, 24), all);
            Run(aya);
            Assert.That((AskTown(koffi).Results.Count, AskTown(koffi).Candidates.Single().Votes), Is.EqualTo((1, -1)));
            SkipTo(Day(5, 31), all);
            TownView view = AskTown(koffi);
            Assert.That((view.Phase, view.Results.Count, view.Candidates.Single().Votes), Is.EqualTo((RacePhase.Voting, 0, -1)));
            byte[] before = koffi.Packets.Last(packet => packet[0] == (byte)ServerMessage.TownHall);
            Vote(aya, aya);
            Vote(awa, aya);
            Assert.That(LastView(awa).HasVoted);
            AskTown(koffi);
            Assert.That(koffi.Packets.Last(packet => packet[0] == (byte)ServerMessage.TownHall), Is.EqualTo(before), "deux votes ne changent pas un octet");
            SkipTo(Day(6, 1), all);
            Assert.That(AskTown(koffi).Results.Single().Votes, Is.EqualTo(2));
        }

        // ---------------------------------------------------------------- Puis-je ?

        [TestCase(11, 30, "Oui, dès le 22 avril", "Oui, le 30 avril")]
        [TestCase(11, 1, "Oui, dès le 22 avril", "Oui, le 30 avril")]
        [TestCase(21, 2, "Encore 5 jours à habiter ici", "Oui, le 30 avril")]
        [TestCase(23, 4, "Encore 3 jours à habiter ici", "Oui, le 30 avril")]
        [TestCase(23, 30, "Oui, à l'accueil de la mairie", "Oui, le 30 avril")]
        [TestCase(26, 1, "Encore 6 jours à habiter ici, trop tard pour ce mois-ci", "Encore 6 jours à habiter ici, trop tard pour le 30 avril")]
        [TestCase(28, 30, "Trop tard ce mois-ci. Prochain dépôt le 23 mai", "Oui, le 30 avril")]
        [TestCase(30, 30, "Trop tard ce mois-ci. Prochain dépôt le 23 mai", "Oui, aujourd'hui, à l'accueil de la mairie")]
        [TestCase(30, 6, "Trop tard ce mois-ci. Prochain dépôt le 23 mai", "Encore 1 jour à habiter ici")]
        public void TownHall_SaysWhoMayRun_AndVote(int day, int livedHere, string run, string vote)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Resident("Koffi");
            koffi.World.Wave.ReceivePot(5000000, "Test");
            if (day >= 23)
            {
                SkipTo(EntryDay, aya, koffi);
                Run(aya);
            }
            SkipTo(Day(4, day), aya, koffi);
            LiveHereSince(koffi, livedHere);
            TownView view = AskTown(koffi);
            Assert.That((view.RunAnswer, view.VoteAnswer), Is.EqualTo((run, vote)));
            Assert.That((view.MayRun, view.MayVote), Is.EqualTo((run.StartsWith("Oui"), vote.StartsWith("Oui"))));
        }

        [Test]
        public void TownHall_SaysWhatIsMissing_AndKnowsItsCandidates()
        {
            Phone koffi = Resident("Koffi"), aya = Citizen("Aya", 5000000);
            TownView view = AskTown(koffi);
            Assert.That((view.MayRun, view.RunAnswer.EndsWith("de caution sur La Vague")), Is.EqualTo((false, true)), view.RunAnswer);
            Assert.That((view.Tax, view.MayorName), Is.EqualTo(((byte)Civic.UsualTax, LastView(aya).MayorName)));
            SkipTo(EntryDay, koffi, aya);
            Run(aya);
            Assert.That((AskTown(aya).MayRun, AskTown(aya).RunAnswer), Is.EqualTo((true, "Tu es candidat")));
            SkipTo(VoteDay, koffi, aya);
            Vote(aya, aya);
            Assert.That(AskTown(aya).VoteAnswer, Is.EqualTo("Tu as déjà voté"));
        }

        [Test]
        public void TownHall_ShowsTheFestivalsOfTheCommune()
        {
            Phone aya = Organizer(), koffi = Resident("Koffi");
            Assert.That(AskTown(koffi).Festivals.Select(one => one.Title), Is.EqualTo(new[] { Soiree }));
            Do(koffi, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Assert.That(AskTown(koffi).Festivals, Is.Empty);
        }

        [Test]
        public void TownHall_HasADoorInEveryCommune()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetPlace door = TownView.DoorOf(commune.Id);
                Assert.That(door, Is.Not.Null, commune.Id);
                StreetMap street = StreetMap.Of(commune.Id);
                Assert.That(street.FindPath(street.Spawn, door.Entrance), Is.Not.Null, commune.Id);
            }
        }
    }
}
