using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>Un membre dans un coup : son rôle, son poste, et où il en est.</summary>
    public sealed class HeistRunner
    {
        public string Id;
        public int Role, Way;
        public MapPoint Post;

        /// <summary>Fin de son geste, ou 0.</summary>
        public long WorkUntil;
        public bool HasPlayed, IsBack;
    }

    /// <summary>Un coup en cours. Il n'est qu'en mémoire : après un arrêt du serveur, il est perdu, et les essais du jour sont comptés.</summary>
    public sealed class Heist
    {
        public GangRecord Gang;
        public GangJob Job;

        /// <summary>Où il se fait, puis la planque d'où l'on part : elle peut fermer pendant le coup.</summary>
        public string CommuneId, HomeId;
        public MapPoint Door;
        public bool HasLeft;
        public long Until;
        public byte Taken, Played;
        public readonly List<HeistRunner> Crew = new List<HeistRunner>();

        /// <summary>Postes où quelqu'un a fait son geste.</summary>
        public readonly List<MapPoint> Used = new List<MapPoint>();
        public HeistRunner Find(string id) => Crew.Find(runner => runner.Id == id);
    }

    /// <summary>Un coup : l'équipe se réunit à la planque, chacun joue son rôle à son poste, puis rentre. Le tirage est fait à la fin, ici.</summary>
    public sealed partial class GameServer
    {
        const int HeistMilliseconds = 250;
        const float GatherMeters = 20f;
        const string NoHeistText = "Aucun coup n'est en cours";
        readonly Dictionary<string, Heist> heists = new Dictionary<string, Heist>();
        long nextHeists;

        static string WhyCannotHeist(Player player) =>
            player.Account.World.Law.IsJailed ? "Pas depuis la prison"
            : WhyNotCalm(player) is { } problem ? problem
            : player.Body != BodyState.Standing ? "Relève-toi d'abord"
            : player.Robbing != null || player.HasPost || player.OnDuty != DutyKind.None || player.Rescue != null || player.Held != null || player.Shift != null || player.IsWorking || player.Desk != null ? "Finis d'abord ton travail" : null;

        string StartHeist(Player player, GangRecord gang, GangMember mine, string jobId)
        {
            if (mine.Rank != GangRank.Chief) return ChiefOnly;
            GangJob job = GangJob.Find(jobId);
            if (job == null) return "Ce coup n'existe pas";
            if (heists.ContainsKey(gang.Id)) return "Un coup est déjà en cours";
            if (gang.Members.Count < Gang.MinCrew) return $"Il faut au moins {Gang.MinCrew} membres";
            if (gang.Members.Count < job.Roles.Length) return $"Il faut {job.Roles.Length} membres pour ce coup";
            if (!gang.HasHideout) return NoHideoutText;
            if (!IsAtHideout(player, gang)) return "Va devant la planque";
            if (WhyCannotHeist(player) is { } problem) return problem;
            if (job.IsNight && !Fares.IsNight(player.Account.World.Clock.HourOfDay)) return "Seulement la nuit, de 22 h à 5 h";
            if (gang.Members.Count(member => !HasTried(member.Id)) < job.Roles.Length) return "Trop de membres ont déjà fait un coup aujourd'hui";
            heists.Add(gang.Id, new Heist { Gang = gang, Job = job, CommuneId = job.CommuneId ?? gang.CommuneId, HomeId = gang.CommuneId, Door = gang.Door, Until = Now + Gang.GatherSeconds * 1000 });
            TellOnline(gang, $"{job.Name} : rendez-vous à la planque, à {CommuneName(gang.CommuneId)}. {job.Roles.Length} rôles à prendre en {Gang.GatherSeconds / 60} minutes.");
            return "";
        }

        /// <summary>Seulement à ceux qui jouent : demain, cela ne voudra plus rien dire.</summary>
        void TellOnline(GangRecord gang, string text)
        {
            foreach (GangMember member in gang.Members) players.GetValueOrDefault(member.Id)?.Notify(text);
        }

        string TakeRole(Player player, GangRecord gang, int role)
        {
            string id = player.Account.Id;
            if (!heists.TryGetValue(gang.Id, out Heist heist)) return NoHeistText;
            if (heist.HasLeft) return "L'équipe est déjà partie";
            if (role < 0 || role >= heist.Job.Roles.Length) return "Ce rôle n'existe pas";
            if (heist.Find(id) != null) return "Tu as déjà un rôle";
            if (heist.Crew.Exists(runner => runner.Role == role)) return "Ce rôle est déjà pris";
            if (!IsNear(player, heist.HomeId, heist.Door)) return "Va devant la planque";
            if (WhyCannotHeist(player) is { } problem) return problem;
            if (HasTried(id)) return "Un seul coup par jour réel : reviens demain";
            heist.Crew.Add(new HeistRunner { Id = id, Role = role });
            heist.Taken |= (byte)(1 << role);
            if (heist.Crew.Count == heist.Job.Roles.Length) SendOff(heist);
            return "";
        }

        /// <summary>Tous les rôles sont pris : l'essai de chacun est compté tout de suite, même s'il disparaît ensuite.</summary>
        void SendOff(Heist heist)
        {
            foreach (HeistRunner runner in heist.Crew) DayOf(runner.Id).HasTried = true;
            var before = new Dictionary<string, int>();
            foreach (GangMember member in heist.Crew.Select(runner => heist.Gang.Find(runner.Id)))
            {
                before[member.Id] = member.LastJobDay;
                member.LastJobDay = RealDay;
            }
            if (!SaveGangs())
            {
                foreach (HeistRunner runner in heist.Crew)
                {
                    DayOf(runner.Id).HasTried = false;
                    heist.Gang.Find(runner.Id).LastJobDay = before[runner.Id];
                }
                heists.Remove(heist.Gang.Id);
                TellOnline(heist.Gang, "Le coup est annulé.");
                return;
            }
            heist.HasLeft = true;
            heist.Until = Now + Gang.JobSeconds * 1000;
            var away = new List<MapPoint>();
            if (heist.CommuneId == heist.HomeId) away.Add(heist.Door);
            string seed = Guid.NewGuid().ToString("N"), place = CommuneName(heist.CommuneId);
            foreach (HeistRunner runner in heist.Crew)
            {
                runner.Post = CornerOf(heist.CommuneId, seed + runner.Role, away);
                away.Add(runner.Post);
                players[runner.Id].Notify($"{heist.Job.Roles[runner.Role].Name} : va à ton poste, à {place}, puis rentre à la planque. Vous avez {Gang.JobSeconds / 60} minutes.");
            }
            foreach (Player officer in players.Values)
                if (officer.OnDuty == DutyKind.Police && Area.ParentId(officer.District.Commune.Id) == heist.CommuneId) officer.Notify($"On signale un coup en préparation à {place}. Ouvre l'œil.");
        }

        string PlayRole(Player player, GangRecord gang, int way)
        {
            if (!heists.TryGetValue(gang.Id, out Heist heist) || !heist.HasLeft || heist.Find(player.Account.Id) is not { } runner) return NoHeistText;
            if (way < 0 || way >= heist.Job.Roles[runner.Role].Ways.Length) return "Choisis une façon de faire";
            if (runner.HasPlayed) return "C'est déjà fait : rentre à la planque";
            if (runner.WorkUntil > 0) return "Tu y es déjà : ne bouge pas";
            if (!IsNear(player, heist.CommuneId, runner.Post)) return "Va d'abord à ton poste";
            if (WhyCannotHeist(player) is { } problem) return problem;
            runner.Way = way;
            runner.WorkUntil = Now + Gang.WorkSeconds * 1000;
            player.Walk = Walk.Standing(PlaceOf(player.Walk), Now);
            ShowToAll(player);
            return "";
        }

        string QuitHeist(Player player, GangRecord gang, GangMember mine)
        {
            if (!heists.TryGetValue(gang.Id, out Heist heist)) return NoHeistText;
            if (!heist.HasLeft && mine.Rank == GangRank.Chief)
            {
                Cancel(heist, "Le chef annule le coup.");
                return "";
            }
            if (heist.Find(player.Account.Id) is not { } runner) return NoHeistText;
            Drop(heist, runner, heist.HasLeft ? "Tu laisses tomber le coup. On t'a tout de même remarqué." : "Tu laisses ton rôle à quelqu'un d'autre.");
            return "";
        }

        /// <summary>Avant le départ : personne n'a rien fait, rien n'est compté.</summary>
        void Cancel(Heist heist, string reason)
        {
            heists.Remove(heist.Gang.Id);
            TellOnline(heist.Gang, reason);
        }

        /// <summary>Il n'est plus du coup. Après le départ, il laisse ses indices et n'aura pas de part ; les autres continuent.</summary>
        void Drop(Heist heist, HeistRunner runner, string text)
        {
            heist.Crew.Remove(runner);
            if (text.Length > 0) players.GetValueOrDefault(runner.Id)?.Notify(text);
            if (!heist.HasLeft)
            {
                heist.Taken &= (byte)~(1 << runner.Role);
                return;
            }
            Mark(runner, heist.Job, false);
            if (heist.Crew.Count == 0) Finish(heist);
        }

        void Mark(HeistRunner runner, GangJob job, bool hasFailed)
        {
            // Un disque qui refuse : c'est fait en mémoire, et écrit avec la prochaine sauvegarde.
            if (store.Find(runner.Id) is { } account) TryWith(account, world => world.Law.FinishHeist(job.Clues, hasFailed));
            ShowMoney(runner.Id);
        }

        void TickHeists(long now)
        {
            if (now < nextHeists) return;
            nextHeists = now + HeistMilliseconds;
            if (heists.Count == 0) return;
            foreach (Heist heist in heists.Values.ToList())
            {
                foreach (HeistRunner runner in heist.Crew.ToList()) Keep(heist, runner, now);
                // Le dernier est peut-être parti : le coup est déjà fini.
                if (!heists.ContainsValue(heist)) continue;
                if (!heist.HasLeft && now >= heist.Until) Cancel(heist, "Il manque du monde : le coup est annulé.");
                else if (heist.HasLeft && (now >= heist.Until || heist.Crew.TrueForAll(runner => runner.IsBack))) Finish(heist);
            }
            SettleGangPayouts();
            if (isGangDirty && !isGangDiskBroken) SaveGangs();
            foreach (Player player in players.Values)
                if (player.IsConnected && player.SentHeist != null && GangOf(player.Account.Id) is { } gang) ShowHeist(player, gang);
        }

        void Keep(Heist heist, HeistRunner runner, long now)
        {
            Player player = players.GetValueOrDefault(runner.Id);
            if (!heist.HasLeft)
            {
                if (player == null || !player.IsConnected || WhyCannotHeist(player) != null || !IsNear(player, heist.HomeId, heist.Door, GatherMeters)) Drop(heist, runner, "Tu t'éloignes : ton rôle est libre.");
                return;
            }
            if (player == null || player.Account.World.Law.IsJailed || player.OnDuty != DutyKind.None)
            {
                Drop(heist, runner, "Le coup continue sans toi.");
                return;
            }
            bool isFree = player.IsConnected && WhyCannotHeist(player) == null;
            if (runner.WorkUntil > 0)
            {
                if (!isFree || !IsNear(player, heist.CommuneId, runner.Post))
                {
                    runner.WorkUntil = 0;
                    player.Notify("Tu as quitté ton poste : il faut recommencer.");
                }
                else if (now >= runner.WorkUntil)
                {
                    runner.WorkUntil = 0;
                    runner.HasPlayed = true;
                    heist.Played |= (byte)(1 << runner.Role);
                    heist.Used.Add(runner.Post);
                    player.Notify("C'est fait. Rentre à la planque.");
                }
            }
            else if (runner.HasPlayed && !runner.IsBack && isFree && IsNear(player, heist.HomeId, heist.Door))
            {
                runner.IsBack = true;
                if (!heist.Crew.TrueForAll(other => other.IsBack)) player.Notify("Tu es rentré. On attend les autres.");
            }
        }

        /// <summary>Le tirage. Seuls comptent, et touchent leur part, ceux qui sont rentrés ; les indices et l'étoile sont pour toute l'équipe.</summary>
        void Finish(Heist heist)
        {
            GangRecord gang = heist.Gang;
            GangJob job = heist.Job;
            heists.Remove(gang.Id);
            List<HeistRunner> back = heist.Crew.FindAll(runner => runner.IsBack);
            bool hasWon = back.Count > 0 && dice.Next(100) < Gang.ChanceOf(back.Count(runner => job.Roles[runner.Role].Right == runner.Way));
            gang.Clues = Math.Min(Gang.MaxClues, gang.Clues + job.GangClues);
            foreach (MapPoint place in heist.Used) gang.Traces.Add(new GangTrace { CommuneId = heist.CommuneId, JobId = job.Id, X = place.X, Y = place.Y, Until = Now + Gang.TraceHours * 3600000L });
            isGangDirty = true;
            foreach (HeistRunner runner in heist.Crew)
            {
                if (hasWon && runner.IsBack) PayFromGangs(runner.Id, job.Gain, $"{job.Name} : c'est réussi. Ta part : {Francs.Of(job.Gain)} en liquide.");
                else if (hasWon) players.GetValueOrDefault(runner.Id)?.Notify("Le coup a réussi, mais tu n'es pas rentré à temps : pas de part pour toi.");
                else players.GetValueOrDefault(runner.Id)?.Notify($"{job.Name} : c'est raté. Personne ne touche rien.");
            }
            SettleGangPayouts();
            foreach (HeistRunner runner in heist.Crew) Mark(runner, job, !hasWon);
        }

        void ShowHeist(Player player, GangRecord gang)
        {
            var view = new HeistView();
            if (gang != null && heists.TryGetValue(gang.Id, out Heist heist))
            {
                HeistRunner runner = heist.Find(player.Account.Id);
                if (!heist.HasLeft || runner != null)
                {
                    bool isOut = heist.HasLeft && !runner.HasPlayed;
                    view = new HeistView
                    {
                        JobId = heist.Job.Id, CommuneId = isOut ? heist.CommuneId : heist.HomeId, Step = !heist.HasLeft ? HeistStep.Gathering : isOut ? HeistStep.Working : HeistStep.Leaving,
                        Role = runner == null ? (byte)255 : (byte)runner.Role, Taken = heist.Taken, Played = heist.Played, Until = heist.Until, WorkUntil = runner?.WorkUntil ?? 0, Place = isOut ? runner.Post : heist.Door
                    };
                }
            }
            var packet = new PacketWriter(ServerMessage.Heist);
            view.Write(packet);
            player.SentHeist = SendIfNew(player, player.SentHeist, packet);
        }
    }
}
