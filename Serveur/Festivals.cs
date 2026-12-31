using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Les événements de la ville. Règles dans Core/Online/Festivals.cs.</summary>
    public sealed partial class GameServer
    {
        bool ApplyFestival(Player player, ClientAction action) => false;
        void TickFestivals(long now) { }
    }
}
