using System;
using System.IO;
using System.Text;
using NUnit.Framework;

namespace SimsBabi.Server.Tests
{
    /// <summary>La copie des parties dans PostgreSQL. Demande une base d'essai dans la variable BASE_ESSAI ; sinon, passé.</summary>
    public class VaultTests
    {
        static string Address => Environment.GetEnvironmentVariable("BASE_ESSAI") ?? throw new IgnoreException("Pas de base d'essai.");
        string root;

        [SetUp]
        public void Open() => Directory.CreateDirectory(root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

        [TearDown]
        public void Close() => Directory.Delete(root, true);

        [Test]
        public void Files_ComeBack_AfterTheDiskIsLost()
        {
            string id = "ville/comptes/" + Guid.NewGuid().ToString("N") + ".json";
            using (var vault = new Vault(Address, (text, error) => Assert.Fail(text + error)))
            {
                vault.Restore(root);
                vault.Keep(id, Encoding.UTF8.GetBytes("avant"));
                vault.Keep(id, Encoding.UTF8.GetBytes("après"));
            }
            using (var vault = new Vault(Address, (text, error) => Assert.Fail(text + error))) vault.Restore(root);
            Assert.That(File.ReadAllText(Path.Combine(root, id)), Is.EqualTo("après"));
        }

        [Test]
        public void OldServer_WritesNothing_OnceReplaced()
        {
            string id = "ville/comptes/" + Guid.NewGuid().ToString("N") + ".json";
            using var old = new Vault(Address, (text, error) => { });
            old.Restore(root);
            using var next = new Vault(Address, (text, error) => { });
            next.Restore(root);
            next.Keep(id, Encoding.UTF8.GetBytes("neuf"));
            Assert.That(next.Flush());
            old.Keep(id, Encoding.UTF8.GetBytes("vieux"));
            old.Flush();
            Assert.That(old.IsReplaced);
            using var last = new Vault(Address, (text, error) => { });
            last.Restore(root);
            Assert.That(File.ReadAllText(Path.Combine(root, id)), Is.EqualTo("neuf"));
        }

        [Test]
        public void DeadBase_NeverStopsTheGame()
        {
            string problem = null;
            var vault = new Vault("Host=127.0.0.1;Port=1;Timeout=1", (text, error) => problem = text);
            vault.Keep("ville/a.json", new byte[3]);
            Assert.That(vault.Flush(), Is.False);
            Assert.That(problem, Is.Not.Null);
        }
    }
}
