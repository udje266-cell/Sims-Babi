using System;
using System.IO;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Le fichier des supermarchés et des centres commerciaux, tel que le serveur le reçoit.</summary>
    public class StoreLooksTests
    {
        [Test]
        public void Stores_EachHasAModelOfTheSizeItAnnounces()
        {
            StoreLooks.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "grandes_surfaces.txt")));
            int count = 0;
            foreach (StoreLook look in StoreLooks.All)
            {
                PropSize size = StreetModels.SizeOf(look.Model);
                Assert.AreEqual(size.X, look.Width, 0.05f, look.Model);
                Assert.AreEqual(size.Y, look.Depth, 0.05f, look.Model);
                Assert.AreEqual(size.Height, look.Height, 0.05f, look.Model);
                Assert.IsNotEmpty(look.Name);
                if (look.Parking.Length > 0) Assert.AreEqual(0f, StreetModels.SizeOf(look.Parking).BlockX, look.Name);
                count++;
            }
            Assert.Greater(count, 35);
            // Le nom exact passe avant l'enseigne, et un magasin inconnu ne plante rien.
            Assert.AreEqual("hyper_hate_plateau", StoreLooks.Of("Hayat", "Centre commercial Nour-Al Hayat").Model);
            Assert.AreEqual("hyper_hate", StoreLooks.Of("Hayat", "HyperHayat").Model);
            Assert.IsNull(StoreLooks.Of("Inconnu", null));
        }
    }
}
