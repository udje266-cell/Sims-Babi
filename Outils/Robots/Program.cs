// Faux joueurs pour mesurer le serveur. Usage : dotnet run -c Release -- ws://127.0.0.1:8080/jeu 1000 30
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using SimsBabi.Core;
using SimsBabi.Core.Online;

string address = args[0];
int count = int.Parse(args[1]), seconds = int.Parse(args[2]);
var random = new Random(1);
var bots = new OnlineClient[count];
for (int i = 0; i < count; i++)
{
    bots[i] = new OnlineClient(address, "", "Robot " + i, "diplome", new PlayerLook());
    if (i % 20 == 19) Thread.Sleep(20);
}

var watch = Stopwatch.StartNew();
var next = bots.Select(_ => random.Next(4000)).ToArray();
while (watch.Elapsed.TotalSeconds < seconds)
{
    for (int i = 0; i < count; i++)
    {
        bots[i].Poll();
        if (watch.ElapsedMilliseconds < next[i]) continue;
        // Un nouveau trajet toutes les 4 à 12 s, un message de temps en temps.
        next[i] = (int)watch.ElapsedMilliseconds + random.Next(4000, 12000);
        bots[i].MoveTo(new MapPoint((float)random.NextDouble() * 60f, (float)random.NextDouble() * 16f));
        if (random.Next(5) == 0) bots[i].Do(ActionKind.Say, "On dit quoi ?");
    }
    Thread.Sleep(20);
}
Console.WriteLine($"{bots.Count(b => b.IsConnected)}/{count} connectés, {bots.Average(b => b.Players.Count):0.0} joueurs visibles en moyenne");
Environment.Exit(0);
