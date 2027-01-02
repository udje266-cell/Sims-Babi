using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Travailler en personne : entrer sur son lieu de travail, prendre son poste et suivre deux petites missions par jour (WorkMission).
    /// Le salaire n'en dépend pas : il tombe toujours seul. Quitter son poste finit la journée et la paie aussitôt. Chaque tâche ajoute une petite prime, huit fois par jour de jeu au plus (voir World.OnTaskDone).
    /// </summary>
    public sealed partial class GameServer
    {
        const int TaskMilliseconds = 6000, QuestionMilliseconds = 45000;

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
            // Tous les lieux n'ont pas leur porte dans la rue : on ressort alors à l'arrivée de la commune.
            GoTo(player, commune, inside.IsHotel ? player.HotelDoor : StreetMap.Of(commune).Places.FirstOrDefault(place => place.Work == inside)?.Entrance);
        }

        /// <summary>« Me voir » pendant ses heures : le joueur rejoint son personnage au travail, d'où qu'il soit, et prend son poste.</summary>
        void GoToWork(Player player)
        {
            World world = player.Account.World;
            Workplace place = Workplace.Of(world.Job);
            string problem = place == null ? "Ce métier se fait sans toi" : world.Law.IsJailed || world.Hospital.IsWakingUp ? "Pas maintenant" : world.WhyCannotWorkAt(place);
            problem ??= player.IsChased ? "Pas maintenant : la police te suit" : player.Car != null ? "Descends d'abord de voiture" : TripOf(player) != null ? "Termine d'abord ta course ou ta commande en cours"
                : player.Shift != null ? "Finis d'abord ton service" : null;
            if (problem != null)
            {
                player.Notify(problem + ".");
                return;
            }
            if (player.HasPost) return;
            string plan = Workplace.PlanOf(world.Job);
            if (InsideOf(player) != place) GoTo(player, plan, null);
            StartPost(player);
        }

        void TakePost(Player player, bool wantsIt)
        {
            if (!wantsIt)
            {
                if (!player.HasPost) return;
                // Sa journée finit là, et sa paie tombe aussitôt : la journée entière, plus la prime de ses missions.
                LeavePost(player, "Tu quittes ton poste.");
                player.Account.World.StopWorkEarly(true);
                Save(player.Account);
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
            StartPost(player);
        }

        void StartPost(Player player)
        {
            World world = player.Account.World;
            if (player.IsWorking) SetWorking(player, false);
            player.HasPost = true;
            world.IsAtPost = true;
            player.Task = NextTask(player);
            ShowToAll(player);
            SendShift(player);
            player.Notify(player.Task == null ? "Tu as déjà fait ta part aujourd'hui." : $"Ta mission : {MissionOf(player).Title}. Suis le trait au sol.");
        }

        void LeavePost(Player player, string reason)
        {
            if (!player.HasPost) return;
            player.HasPost = player.IsAsked = player.Account.World.IsAtPost = false;
            player.Task = null;
            player.TaskEnds = 0;
            if (player.Instance != null) ShowToAll(player);
            SendShift(player);
            if (reason.Length > 0) player.Notify(reason);
        }

        static WorkMission MissionOf(Player player)
        {
            World world = player.Account.World;
            return WorkMission.Now(world.Job, world.Clock.Day, world.TasksDone, player.KnowsGrades ? world.JobLevel : 1);
        }

        /// <summary>L'étape suivante de sa mission ; null quand la part du jour est faite.</summary>
        static WorkTask NextTask(Player player) => MissionOf(player)?.Steps[player.Account.World.TasksDone % WorkMission.StepsPerMission].Task;

        void DoTask(Player player)
        {
            if (!player.HasPost || player.Task == null || player.Doing != 0 || player.IsAsked || PlaceOf(player, place => place.Task == player.Task) == null) return;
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
                if (player.SentShift == null || player.SentShift[1] != ShiftOf(player).Flags) SendShift(player);
                if (!player.HasPost) continue;
                // Il n'est plus au travail : journée finie, renvoi, prison, ou sorti du bâtiment.
                if (player.Instance == null || world.WhyCannotWorkAt(InsideOf(player)) != null)
                {
                    LeavePost(player, world.IsAtWork ? "Tu quittes ton poste. Ton salaire tombera quand même." : "Ta journée est finie : tu quittes ton poste.");
                    continue;
                }
                if (player.TaskEnds == 0 || now < player.TaskEnds) continue;
                player.TaskEnds = 0;
                if (player.IsAsked)
                {
                    WorkMission mission = MissionOf(player);
                    if (mission != null) player.Notify($"Un collègue répond à ta place : {mission.Answers[mission.Right]}. Cette mission ne compte pas pour ta promotion.");
                    FinishTask(player, false);
                    continue;
                }
                player.Doing = 0;
                ShowToAll(player);
                // La dernière étape finit par une question sur le métier.
                if (world.TasksDone % WorkMission.StepsPerMission == WorkMission.StepsPerMission - 1 && MissionOf(player) != null)
                {
                    player.IsAsked = true;
                    player.TaskEnds = now + QuestionMilliseconds;
                    SendShift(player);
                }
                else FinishTask(player);
            }
        }

        void AnswerTask(Player player, int answer)
        {
            WorkMission mission = player.HasPost && player.IsAsked ? MissionOf(player) : null;
            if (mission == null) return;
            if (answer == mission.Right) FinishTask(player, true);
            else player.Notify("Pas tout à fait. Réfléchis encore.");
        }

        /// <summary>L'étape est faite : la prime monte, et la suivante s'affiche.</summary>
        /// <param name="isAnswered">Il a répondu lui-même à la question de fin : la mission compte pour sa promotion.</param>
        void FinishTask(Player player, bool isAnswered = false)
        {
            World world = player.Account.World;
            WorkMission mission = MissionOf(player);
            string result = player.Task?.Result ?? "";
            player.IsAsked = false;
            player.TaskEnds = 0;
            if (world.OnTaskDone())
            {
                bool isLast = world.TasksDone % WorkMission.StepsPerMission == 0, isPromoted = isLast && isAnswered && world.OnMissionDone();
                string merit = isLast && isAnswered && !isPromoted && Promotion.MissionsFor(world.JobLevel) is > 0 and var all ? $" Promotion : {world.Merits} sur {all}." : "";
                WorkMission next = MissionOf(player);
                player.Notify(isLast && mission != null ? $"Mission réussie : {mission.Title}. +{Workplace.BonusPerTask} % sur ta journée.{merit}" + (next == null ? " Tu as fait ta part pour aujourd'hui." : $" Mission suivante : {next.Title}.")
                    : $"{result} +{Workplace.BonusPerTask} % sur ta journée.");
            }
            player.Task = NextTask(player);
            Save(player.Account);
            SendShift(player);
        }

        static ShiftState ShiftOf(Player player) => new ShiftState
        {
            IsOn = player.HasPost, WearsUniform = player.WearsUniform, IsAsked = player.IsAsked, Task = player.Task, Done = (byte)player.Account.World.TasksDone, Mission = player.HasPost ? MissionOf(player) : null
        };

        void SendShift(Player player)
        {
            var packet = new PacketWriter(ServerMessage.Shift);
            ShiftOf(player).Write(packet);
            player.SentShift = SendIfNew(player, player.SentShift, packet);
        }
    }
}
