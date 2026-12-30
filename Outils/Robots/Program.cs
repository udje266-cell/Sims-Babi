// Faux joueurs pour mesurer le serveur : la moitié dans la rue, l'autre à la maison. Usage : dotnet run -c Release -- ws://127.0.0.1:8080/jeu 1000 30
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using SimsBabi.Core;
using SimsBabi.Core.Online;

string Data(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name));
AreaFile.Load(Data("quartiers.txt"));
StoreLooks.Load(Data("grandes_surfaces.txt"));
Shop.Load(Data("commerces.txt"));

string address = args[0];
int count = int.Parse(args[1]), seconds = int.Parse(args[2]);
var random = new Random(1);
StreetMap street = StreetMap.Of("yopougon");
var bots = new OnlineClient[count];
for (int i = 0; i < count; i++)
{
    bots[i] = new OnlineClient(address, "", "Robot " + i, new PlayerLook());
    bots[i].Do(ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
    if (i % 2 == 0) bots[i].Do(ActionKind.GoOut);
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
        if (!bots[i].IsInStreet)
        {
            bots[i].Do(ActionKind.WalkHome, "", Protocol.Encode(new Cell(random.Next(3, 7), random.Next(3, 6))));
            continue;
        }
        bots[i].MoveTo(new MapPoint((float)random.NextDouble() * street.Width, (float)random.NextDouble() * street.Depth));
        if (random.Next(5) == 0) bots[i].Do(ActionKind.Say, "On dit quoi ?");
    }
    Thread.Sleep(20);
}
Console.WriteLine($"{bots.Count(b => b.IsConnected)}/{count} connectés, {bots.Count(b => b.World?.HasHome == true)} logés, {bots.Where(b => b.IsInStreet).Average(b => b.Players.Count):0.0} joueurs visibles en moyenne dans la rue");
Environment.Exit(0);
