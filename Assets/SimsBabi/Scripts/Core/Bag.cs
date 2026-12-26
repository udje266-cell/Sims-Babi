using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    [Serializable]
    public sealed class BagItem
    {
        public string id;
        public int uses;

        /// <summary>Le reçu dont il vient, pour le rendre.</summary>
        public int ticket;
        /// <summary>Une méthode, pas une propriété : la sauvegarde n'enregistre que le nom.</summary>
        public Good Find() => Shop.FindGood(id);
    }

    [Serializable]
    public sealed class ReceiptLine
    {
        public string id;

        /// <summary>« returned » compte ceux déjà rendus.</summary>
        public int count, price, returned;
    }

    [Serializable]
    public sealed class Receipt
    {
        public int ticket, total;
        public string shopId;
        public bool withWave;

        /// <summary>Part payée avec de l'argent illégal : un remboursement la rend telle quelle, il ne blanchit rien.</summary>
        public int dirty;
        public double at;
        public List<ReceiptLine> lines = new List<ReceiptLine>();
    }

    /// <summary>Le sac du joueur : ce qu'il a acheté et pas encore rangé, avec ses derniers reçus.</summary>
    public sealed class Bag
    {
        public const int Capacity = 12;
        const int ReceiptsKept = 5;

        readonly World world;
        readonly List<BagItem> items = new List<BagItem>();
        readonly List<Receipt> receipts = new List<Receipt>();

        /// <summary>Augmente à chaque changement, pour ne l'envoyer qu'alors.</summary>
        public int Version { get; private set; }
        public IReadOnlyList<BagItem> Items => items;

        /// <summary>Du plus récent au plus ancien.</summary>
        public IReadOnlyList<Receipt> Receipts => receipts;

        internal Bag(World world) => this.world = world;

        public int Used
        {
            get
            {
                int used = 0;
                foreach (BagItem item in items) used += item.Find().Size;
                return used;
            }
        }

        public int Free => Capacity - Used;
        public Receipt FindReceipt(int ticket) => receipts.Find(receipt => receipt.ticket == ticket);
        public int Count(Good good) => items.FindAll(item => item.id == good.Id).Count;

        // ---------------------------------------------------------------- Acheter et rendre

        /// <summary>Paie le panier et remplit le sac, ou ne change rien et dit pourquoi. Le stock est l'affaire du serveur.</summary>
        public string Buy(Shop shop, Basket basket, Func<Good, int> price, bool withWave)
        {
            if (basket.Lines.Count == 0) return "Ton panier est vide";
            int total = basket.Cost(price);
            if (total != basket.Total) return "Un prix a changé. Regarde ton panier avant de payer";
            if (basket.Size > Free) return $"Ton sac est plein : il reste {Free} place{(Free > 1 ? "s" : "")}, il en faut {basket.Size}";
            int dirty = world.DirtyMoney;
            if (withWave && world.Wave.IsBlocked) return "Compte La Vague bloqué pour vérification";
            if (withWave ? !world.Wave.TryPay(total, shop.Name) : !world.TrySpend(total)) return withWave ? "Solde La Vague insuffisant" : "Pas assez de liquide";

            var receipt = new Receipt { ticket = basket.Ticket, total = total, shopId = shop.Id, withWave = withWave, dirty = dirty - world.DirtyMoney, at = world.Clock.TotalMinutes };
            foreach (KeyValuePair<Good, int> line in basket.Lines)
            {
                receipt.lines.Add(new ReceiptLine { id = line.Key.Id, count = line.Value, price = price(line.Key) });
                for (int i = 0; i < line.Value; i++) items.Add(new BagItem { id = line.Key.Id, uses = line.Key.Uses, ticket = basket.Ticket });
            }
            receipts.Insert(0, receipt);
            if (receipts.Count > ReceiptsKept) receipts.RemoveAt(ReceiptsKept);
            Version++;
            return null;
        }

        public string WhyCannotReturn(int ticket, string id)
        {
            Receipt receipt = FindReceipt(ticket);
            ReceiptLine line = receipt?.lines.Find(l => l.id == id);
            if (line == null) return "Sans reçu, pas de retour";
            if (world.Clock.TotalMinutes - receipt.at > Shop.ReturnMinutes) return "Trop tard : les retours se font dans la journée";
            BagItem item = items.Find(i => i.ticket == ticket && i.id == id);
            if (item == null) return "Cet article n'est plus dans ton sac";
            if (IntactOf(ticket, id) == null) return "Article entamé : on ne le reprend pas";
            return null;
        }

        BagItem IntactOf(int ticket, string id) => items.Find(i => i.ticket == ticket && i.id == id && i.uses == i.Find().Uses);

        /// <summary>Rend un exemplaire et rembourse comme on avait payé. Renvoie la raison d'un refus, ou null.</summary>
        public string Return(int ticket, string id)
        {
            string problem = WhyCannotReturn(ticket, id);
            if (problem != null) return problem;
            Receipt receipt = FindReceipt(ticket);
            ReceiptLine line = receipt.lines.Find(l => l.id == id);
            items.Remove(IntactOf(ticket, id));
            line.returned++;
            if (receipt.withWave) world.Wave.Refund(line.price, $"Retour, {Shop.FindGood(id).Name}");
            else
            {
                int dirty = Math.Min(receipt.dirty, line.price);
                receipt.dirty -= dirty;
                world.TakeBack(line.price, dirty);
            }
            Version++;
            return null;
        }

        // ---------------------------------------------------------------- Se servir

        public string WhyCannotUse(Good good)
        {
            if (good == null || Count(good) == 0) return "Tu n'en as plus";
            if (good.IsForHome && (!world.HasHome || world.IsOutside)) return "À utiliser chez toi";
            return null;
        }

        /// <summary>Un ingrédient rejoint les provisions ; le reste sert une fois. L'exemplaire déjà entamé passe d'abord.</summary>
        public string Use(Good good)
        {
            string problem = WhyCannotUse(good);
            if (problem != null) return problem;
            BagItem item = null;
            foreach (BagItem other in items)
                if (other.id == good.Id && (item == null || other.uses < item.uses)) item = other;
            if (good.Meals > 0) world.Store(good.Meals);
            else good.ApplyTo(world.Player.Needs);
            if (good.Meals > 0 || --item.uses <= 0) items.Remove(item);
            Version++;
            return null;
        }

        /// <summary>Range tous les ingrédients d'un coup. Renvoie le nombre de repas gagnés.</summary>
        public int Unpack()
        {
            if (!world.HasHome || world.IsOutside) return 0;
            int meals = 0;
            foreach (BagItem item in items) meals += item.Find().Meals;
            if (meals == 0) return 0;
            items.RemoveAll(item => item.Find().Meals > 0);
            world.Store(meals);
            Version++;
            return meals;
        }

        // ---------------------------------------------------------------- Sauvegarde

        internal void SaveTo(SaveData data)
        {
            data.bag = new List<BagItem>(items);
            data.receipts = new List<Receipt>(receipts);
        }

        internal void LoadFrom(SaveData data)
        {
            items.Clear();
            receipts.Clear();
            // Un article retiré du fichier disparaît du sac sans gêner la partie.
            if (data.bag != null) items.AddRange(data.bag.FindAll(item => item.Find() != null));
            if (data.receipts != null) receipts.AddRange(data.receipts);
            Version++;
        }
    }
}
