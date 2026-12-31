using System;
using System.Globalization;
using System.Linq;

namespace SimsBabi.Server
{
    /// <summary>
    /// Un cadeau du créateur à un seul compte, réglé chez l'hébergeur et jamais dans le jeu : variable « cadeau », sous la forme CODE:montant ou « prénom nom:montant ».
    /// Avec un nom, c'est un compte déjà enregistré au démarrage, lié à Google d'abord, puis le plus ancien : prendre ce nom ensuite ne donne rien.
    /// Il attend que le joueur ait un compte La Vague, et n'est versé qu'une fois.
    /// </summary>
    public sealed partial class GameServer
    {
        string giftCode = "";
        long giftAmount;

        public string Gift
        {
            get => giftCode.Length > 0 ? $"{giftCode}:{giftAmount}" : "";
            set
            {
                string[] parts = value.Split(':');
                bool isReadable = parts.Length == 2 && long.TryParse(parts[1], out giftAmount) && giftAmount > 0;
                giftCode = isReadable ? parts[0].Trim().ToUpperInvariant().Replace("BABI-", "").Trim() : "";
                if (giftCode.Contains(' ')) giftCode = OldestNamed(parts[0].Trim());
            }
        }

        string OldestNamed(string name)
        {
            Account oldest = null;
            store.Load(account =>
            {
                if (string.Compare(account.Name, name, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0
                    && (oldest == null || IsLinked(account) && !IsLinked(oldest) || IsLinked(account) == IsLinked(oldest) && account.CreatedAt < oldest.CreatedAt)) oldest = account;
            });
            // De quoi savoir, chez l'hébergeur, pourquoi un cadeau n'arrive pas ; sans nom ni code.
            Console.WriteLine("Cadeau : " + (oldest == null ? "aucun compte à ce nom" : $"compte trouvé, lié à Google : {IsLinked(oldest)}, La Vague ouverte : {oldest.Life?.wave.isOpen}, déjà reçu : {oldest.Gift.Length > 0}"));
            return oldest?.Code ?? "";
        }

        static bool IsLinked(Account account) => !string.IsNullOrEmpty(account.GoogleId);

        void TickGift()
        {
            if (giftCode.Length == 0) return;
            Player player = players.Values.FirstOrDefault(one => one.Account.Code == giftCode);
            if (player == null || player.Account.Gift == Gift || !player.Account.World.Wave.Grant(giftAmount)) return;
            player.Account.Gift = Gift;
            player.Notify("Un cadeau du créateur vient d'arriver sur ton compte La Vague.");
            Save(player.Account);
        }
    }
}
