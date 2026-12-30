using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les comptes sur le disque : rangés quand ils ne servent plus, relus à la demande, sans rien perdre.</summary>
    public sealed class StoreTests
    {
        string folder;
        long now;
        FileStore store;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            now = 0;
            store = NewStore();
        }

        [TearDown]
        public void TearDown() => Directory.Delete(folder, true);

        FileStore NewStore() => new FileStore(folder, () => now);

        [MethodImpl(MethodImplOptions.NoInlining)]
        void Add(string id, int friends = 0)
        {
            var account = new Account { Id = id, Name = "Aya", TokenHash = "secret" + id, Look = new PlayerLook() };
            for (int i = 0; i < friends; i++) account.Friends.Add("ami" + i);
            store.Save(account);
        }

        void RestAll()
        {
            now += 600000;
            for (int i = 0; i < 20; i++) store.Rest();
        }

        [Test]
        public void Unused_LeavesMemory_AndComesBackWhole()
        {
            for (int i = 0; i < 30; i++) Add("a" + i, i);
            store.Rest();
            Assert.That(store.AwakeCount, Is.EqualTo(30), "ils viennent de servir");
            RestAll();
            Assert.That(store.AwakeCount, Is.Zero);
            Assert.That(store.Find("a7").Friends, Has.Count.EqualTo(7));
            Assert.That(store.FindByToken("secreta9").Id, Is.EqualTo("a9"));
            Assert.That(store.Find("inconnu"), Is.Null);
            Assert.That(store.FindByToken("inconnu"), Is.Null);
            Assert.That(store.AwakeCount, Is.EqualTo(2));
        }

        [Test]
        public void ForgottenChange_IsWrittenBeforeLeaving()
        {
            Add("a");
            Change();
            RestAll();
            Assert.That(NewStore().Find("a").Unread["b"], Is.EqualTo(3));

            [MethodImpl(MethodImplOptions.NoInlining)]
            void Change() => store.Find("a").Unread["b"] = 3;
        }

        [Test]
        public void HeldAccount_IsNeverDuplicated()
        {
            Add("a");
            Account held = store.Find("a");
            RestAll();
            Assert.That(store.AwakeCount, Is.Zero);
            held.Name = "Changé";
            GC.Collect();
            Assert.That(store.Find("a"), Is.SameAs(held));
            RestAll();
            held.Name = "Encore";
            store.Save(held);
            Assert.That(store.Find("a"), Is.SameAs(held));
            Assert.That(NewStore().Find("a").Name, Is.EqualTo("Encore"));
            GC.KeepAlive(held);
        }

        [Test]
        public void OldSecret_StopsWorking_EvenAfterARestart()
        {
            Add("a");
            Account account = store.Find("a");
            account.TokenHash = "nouveau";
            account.GoogleId = "g";
            store.Save(account);
            foreach (FileStore one in new[] { store, NewStore() })
            {
                Assert.That(one.FindByToken("secreta"), Is.Null);
                Assert.That(one.FindByToken("nouveau").Id, Is.EqualTo("a"));
                Assert.That(one.FindByGoogle("g").Id, Is.EqualTo("a"));
            }
        }
    }
}
