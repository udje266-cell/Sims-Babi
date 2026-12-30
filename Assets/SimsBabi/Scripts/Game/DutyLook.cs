using SimsBabi.Core.Online;

namespace SimsBabi.Game
{
    /// <summary>La tenue de service, à l'écran seulement : l'apparence du compte ne change pas, et revient à la fin du service.</summary>
    public static class DutyLook
    {
        // Rangs dans Wardrobe : les mêmes habits que la garde-robe des joueurs. Le policier est vêtu comme ceux du jeu (Serveur/Police.cs).
        const byte White = 0, Dark = 1, Night = 9, Trousers = 1, Closed = 2;
        const byte ManTee = 0, WomanTee = 1, ManJacket = 7, WomanJacket = 8;

        public static PlayerLook Of(RemotePlayer player)
        {
            if (player.OnDuty == DutyKind.None) return player.Look;
            PlayerLook look = Outfit.Copy(player.Look);
            bool isMan = look.Sex % 2 == 1, isPolice = player.OnDuty == DutyKind.Police;
            look.Top = isPolice ? isMan ? ManTee : WomanTee : isMan ? ManJacket : WomanJacket;
            look.TopColor = isPolice ? Night : White;
            look.Bottom = Trousers;
            look.BottomColor = Dark;
            look.Shoes = Closed;
            look.ShoesColor = isPolice ? Dark : White;
            return look;
        }
    }
}
