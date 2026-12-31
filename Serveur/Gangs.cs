using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Les groupes illégaux. Règles dans Core/Online/Gangs.cs.</summary>
    public sealed partial class GameServer
    {
        bool ApplyGang(Player player, ClientAction action) => false;
        void TickGangs(long now) { }
    }
}
