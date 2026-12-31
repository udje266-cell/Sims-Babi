using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Travailler en personne : entrer dans l'hôpital, la mairie, le tribunal, l'université ou le commissariat, prendre son poste et faire de petites tâches.
    /// Le salaire n'en dépend pas : il tombe toujours seul. Chaque tâche ajoute une petite prime, huit fois par jour de jeu au plus (voir World.OnTaskDone).
    /// </summary>
    public sealed partial class GameServer
    {
        const int TaskMilliseconds = 6000;

        static Commune WorkplaceOf(string id) => new Commune { Id = id, Name = Workplace.Inside(id).Name, Rents = new int[Housing.Count] };

        /// <summary>Le lieu de travail où il se trouve, ou null.</summary>
        static Workplace InsideOf(Player player) => player.Instance == null ? null : Workplace.Inside(player.District.Commune.Id);

        void EnterWork(Player player)
        {
            StreetPlace door = PlaceOf(player, place => place.Use == PlaceUse.EnterWork);
            if (door == null) return;
            if (player.IsChased) player.Notify("La police te suit : rends-toi, ou sème-la.");
            else if (player.Car != null) player.Notify("Descends d'abord de voiture.");
            else GoTo(player, door.Work.PlanIn(player.District.Commune.Id), null);
        }

        void LeaveWork(Player player)
        {
            if (!IsAt(player, PlaceUse.LeaveWork)) return;
            if (player.IsChased)
            {
                player.Notify("La porte est gardée : la police t'a reconnu.");
                return;
            }
            Workplace inside = InsideOf(player);
            string commune = inside.CommuneOf(player.District.Commune.Id);
            GoTo(player, commune, StreetMap.Of(commune).Places.First(place => place.Work == inside).Entrance);
        }

        void TakePost(Player player, bool wantsIt)
        {
            if (!wantsIt)
            {
                if (player.HasPost) player.StoppedWorkDay = player.Account.World.Clock.Day;
                LeavePost(player, "Tu quittes ton poste. Si tu rentres chez toi maintenant, ta journée est payée pour les heures faites.");
                return;
            }
            if (player.HasPost || !IsAt(player, PlaceUse.Post)) return;
            World world = player.Account.World;
            string problem = world.WhyCannotWorkAt(InsideOf(player));
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (player.IsWorking) SetWorking(player, false);
            player.HasPost = true;
            player.StoppedWorkDay = -1;
            player.Task = NextTask(player);
            ShowToAll(player);
            SendShift(player);
            player.Notify(player.Task == null ? "Tu as déjà fait ta part aujourd'hui." : "Tu as pris ton poste. Suis la pastille.");
        }

        void LeavePost(Player player, string reason)
        {
            if (!player.HasPost) return;
            player.HasPost = false;
            player.Task = null;
            player.TaskEnds = 0;
            if (player.Instance != null) ShowToAll(player);
            SendShift(player);
            if (reason.Length > 0) player.Notify(reason);
        }

        /// <summary>Une autre tâche de son métier, jamais deux fois la même de suite ; null quand la part du jour est faite.</summary>
        WorkTask NextTask(Player player)
        {
            World world = player.Account.World;
            if (world.TasksDone >= Workplace.TasksPerDay) return null;
            List<WorkTask> tasks = StreetMap.Of(player.District.Commune.Id).Places.Where(place => place.Task != null && place.Task.IsFor(world.Job)).Select(place => place.Task).ToList();
            if (tasks.Count > 1) tasks.Remove(player.Task);
            return tasks.Count == 0 ? null : tasks[dice.Next(tasks.Count)];
        }

        void DoTask(Player player)
        {
            if (!player.HasPost || player.Task == null || player.Doing != 0 || PlaceOf(player, place => place.Task == player.Task) == null) return;
            player.Doing = player.Task.Number;
            player.DoingUntil = player.TaskEnds = Now + TaskMilliseconds;
            player.Walk.At(Now, out MapPoint position, out _);
            player.Walk = Walk.Standing(position, Now);
            ShowToAll(player);
        }

        void WearUniform(Player player, bool wantsIt)
        {
            if (wantsIt && Workplace.UniformOf(player.Account.World.Job) == Uniform.None) player.Notify("Ton métier n'a pas de tenue.");
            else player.WearsUniform = wantsIt && Duty.In(player.Account.World) == DutyKind.None;
            SendShift(player);
        }

        static Uniform UniformOf(Player player) => player.HasPost || player.WearsUniform || player.OnDuty != DutyKind.None ? Workplace.UniformOf(player.Account.World.Job) : Uniform.None;

        void TickWork(long now)
        {
            foreach (Player player in players.Values)
            {
                World world = player.Account.World;
                if (player.WearsUniform && (Workplace.UniformOf(world.Job) == Uniform.None || Duty.In(world) != DutyKind.None)) player.WearsUniform = false;
                if (player.Instance != null && player.ShownUniform != UniformOf(player))
                {
                    player.ShownUniform = UniformOf(player);
                    ShowToAll(player);
                }
                if (player.SentShift == null || player.SentShift[1] != FlagsOf(player)) SendShift(player);
                if (!player.HasPost) continue;
                // Il n'est plus au travail : journée finie, renvoi, prison, ou sorti du bâtiment.
                if (player.Instance == null || world.WhyCannotWorkAt(InsideOf(player)) != null)
                {
                    LeavePost(player, world.IsAtWork ? "Tu quittes ton poste. Ton salaire tombera quand même." : "Ta journée est finie : tu quittes ton poste.");
                    continue;
                }
                if (player.TaskEnds == 0 || now < player.TaskEnds) continue;
                WorkTask done = player.Task;
                player.TaskEnds = 0;
                player.Doing = 0;
                ShowToAll(player);
                if (world.OnTaskDone()) player.Notify($"{done.Result} +{Workplace.BonusPerTask} % sur ta journée." + (world.TasksDone == Workplace.TasksPerDay ? " Tu as fait ta part pour aujourd'hui." : ""));
                player.Task = NextTask(player);
                Save(player.Account);
                SendShift(player);
            }
        }

        static byte FlagsOf(Player player) => (byte)((player.HasPost ? 1 : 0) | (player.WearsUniform ? 2 : 0));

        void SendShift(Player player)
        {
            var packet = new PacketWriter(ServerMessage.Shift);
            new ShiftState { IsOn = player.HasPost, WearsUniform = player.WearsUniform, Task = player.Task, Done = (byte)player.Account.World.TasksDone }.Write(packet);
            player.SentShift = SendIfNew(player, player.SentShift, packet);
        }
    }
}
