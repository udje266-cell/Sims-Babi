using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Supprimer son compte : plus rien ne l'ouvre, les autres ne gardent rien de lui, et il peut recommencer.</summary>
    public partial class ServerTests
    {
        static string LastRefusal(Phone phone) => phone.All(ServerMessage.Refused) is { Count: > 0 } all ? all.Last().Text() : null;

        [Test]
        public void Erase_ClosesTheAccountForGood_AndFreesItsPlace()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Befriend(aya, koffi);
            Do(koffi, ActionKind.AskTownTalk);
            Do(aya, ActionKind.SayToTown, "Bonsoir");
            aya.Player.Account.GoogleId = "google-aya";
            Do(aya, ActionKind.GoHome);
            string id = aya.Id, file = Path.Combine(folder, "comptes", id + ".json");
            Assert.That(File.Exists(file));

            Do(aya, ActionKind.EraseAccount, "oui");
            Assert.That(aya.Closed, Is.False, "sans le mot, rien ne se passe");
            Do(aya, ActionKind.EraseAccount, " supprimer ");
            Assert.That((aya.Closed, LastRefusal(aya)), Is.EqualTo((true, GameServer.ErasedWords)));
            Assert.That(File.Exists(file), Is.False);
            Assert.That(koffi.Player.Account.Friends, Is.Empty);
            Assert.That(TownLines(koffi), Is.Empty);

            // Son téléphone envoie encore un peu : rien ne revient.
            Do(aya, ActionKind.GoOut);
            for (int i = 0; i < 200; i++) Wait(5);
            Assert.That(File.Exists(file), Is.False);
            Assert.That(server.OwnerOfGoogle("google-aya"), Is.Null, "Google peut garder le suivant");

            Phone old = Join("", aya.Token);
            Assert.That(old.Player, Is.Null);
            Phone fresh = JoinStreet("Aya");
            Assert.That(fresh.Id, Is.Not.EqualTo(id));
            Assert.That(fresh.Player.Account.Friends, Is.Empty);

            // Et après un redémarrage.
            server = NewServer();
            Assert.That(Join("", aya.Token).Player, Is.Null);
            Assert.That(Join("", koffi.Token).Player, Is.Not.Null);
        }

        [Test]
        public void Erase_AlsoForgetsTheOtherTown()
        {
            OpenTowns();
            Phone young = Answer(Join("Koffi"), BornYearsAgo(14), false);
            string trace = Path.Combine(folder, "comptes", young.Id + ".json");
            Assert.That(File.Exists(trace), "une trace dans la ville principale");
            Do(young, ActionKind.EraseAccount, Protocol.EraseWord, on: youth);
            Assert.That(young.Closed);
            Assert.That(File.Exists(trace), Is.False);
            Assert.That(Directory.GetFiles(Path.Combine(folder, "jeunes", "comptes")), Is.Empty);
            Assert.That(Join("", young.Token).Player, Is.Null);
        }

        [Test]
        public void Erase_IsCopiedToTheVault()
        {
            string lost = null;
            var store = new FileStore(folder, null, (path, data) => { if (data == null) lost = path; });
            store.Save(new Account { Id = "abc", Name = "Aya", TokenHash = "t", GoogleId = "g" });
            store.Erase("abc");
            Assert.That(lost, Is.EqualTo("comptes/abc.json"));
            Assert.That((store.FindByToken("t"), store.FindByGoogle("g"), store.Find("abc")), Is.EqualTo(((Account)null, (Account)null, (Account)null)));
            store.Rest();
        }
    }
}
