using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Travailler en personne : entrer, prendre son poste, faire les tâches, porter la tenue, et tous les refus.</summary>
    public partial class ServerTests
    {
        static ShiftState ShiftOf(Phone phone) => ShiftState.Read(phone.All(ServerMessage.Shift).Last());

        /// <summary>Devant cet endroit du lieu où il se trouve.</summary>
        void StandAt(Phone phone, Func<StreetPlace, bool> match)
        {
            StreetPlace place = StreetMap.Of(phone.Player.District.Commune.Id).Places.First(match);
            phone.Player.Walk = Walk.Standing(place.Entrance, Clock);
        }

        /// <summary>Dans la mairie de Yopougon, avec ce métier ; déjà parti au travail ou non.</summary>
        Phone InTownHall(string name, string job, bool isAtWork = true)
        {
            Phone phone = JoinStreet(name);
            Alter(phone, life => { life.jobId = job; life.jobLevel = 1; });
            StandAt(phone, place => place.Use == PlaceUse.EnterWork);
            Do(phone, ActionKind.EnterWork);
            Assert.That(phone.Player.District.Commune.Id, Is.EqualTo("mairie-yopougon"));
            if (isAtWork) phone.World.Player.LeaveForWork(400f);
            return phone;
        }

        void DoOneTask(Phone phone)
        {
            WorkTask task = phone.Player.Task;
            StandAt(phone, place => place.Task == task);
            Do(phone, ActionKind.DoTask);
            Assert.That(phone.Player.Doing, Is.EqualTo(task.Number));
            Pass(7);
            if (phone.Player.IsAsked) Do(phone, ActionKind.AnswerTask, "", ShiftOf(phone).Mission.Right);
        }

        /// <summary>Au travail, dans ce métier, sur son propre lieu.</summary>
        Phone AtWork(string name, string job)
        {
            Phone phone = JoinStreet(name);
            Alter(phone, life => { life.jobId = job; life.jobLevel = 1; });
            phone.World.Player.LeaveForWork(400f);
            Do(phone, ActionKind.GoToWork);
            return phone;
        }

        [Test]
        public void Work_ColleaguesAreThere_AndLeaveRoomForThePlayer()
        {
            foreach (Workplace place in Workplace.All.Where(place => !place.IsHotel && !place.IsVenue))
            {
                Job job = Job.All.First(one => Workplace.Of(one) == place);
                StreetMap plan = StreetMap.Of(Workplace.PlanOf(job));
                foreach (StreetPlace spot in plan.Places.Where(one => one.Use == PlaceUse.WorkTask)) Assert.That(plan.FindPath(plan.Spawn, spot.Entrance), Is.Not.Null, $"{place.Id} {spot.Name}");
            }
            Phone awa = AtWork("Awa", "comptable");
            List<RemotePlayer> staff = awa.Player.Instance.Clerks;
            Assert.That(staff.Count, Is.InRange(3, 7));
            Assert.That(staff.All(one => one.IsNpc && one.Doing != 0 && one.Name.Length > 0), Is.True);
            Assert.That(staff.Select(one => one.Id).Distinct().Count(), Is.EqualTo(staff.Count));
            for (int i = 0; i < 5; i++)
            {
                Pass(20);
                MapPoint goal = StreetMap.Of(awa.Player.District.Commune.Id).Places.First(place => place.Task == awa.Player.Task).Entrance;
                Assert.That(staff.Any(one => StreetMap.Distance(one.Walk.End, goal) < 1f), Is.False, "la place du joueur reste libre");
                DoOneTask(awa);
            }
            Phone eve = AtWork("Ève", "infirmier");
            Assert.That(eve.Player.Instance.Clerks.Any(one => one.Uniform != Uniform.None), Is.True, "à l'hôpital, en tenue");
        }

        [Test]
        public void Work_EveryHonestJobHasItsPlaceAndTwoMissions()
        {
            foreach (Job job in Job.All)
            {
                List<WorkMission> mine = WorkMission.ForJob(job);
                if (job.IsIllegal)
                {
                    Assert.That(mine, Is.Empty, job.Id);
                    continue;
                }
                Assert.That(Workplace.Of(job), Is.Not.Null, job.Id);
                Assert.That(mine.Count, Is.GreaterThanOrEqualTo(Workplace.TasksPerDay / WorkMission.StepsPerMission), job.Id);
                StreetMap plan = StreetMap.Of(Workplace.PlanOf(job));
                foreach (WorkMission mission in mine)
                    for (int i = 0; i < mission.Steps.Length; i++)
                    {
                        WorkTask task = mission.Steps[i].Task;
                        Assert.That(task, Is.Not.Null, mission.Title);
                        Assert.That(plan.Places.Count(spot => spot.Task == task), Is.EqualTo(1), $"{mission.Title}, {task.Id}");
                        if (i > 0) Assert.That(task, Is.Not.SameAs(mission.Steps[i - 1].Task), mission.Title);
                    }
            }
            foreach (WorkMission mission in WorkMission.All) Assert.That(WorkMission.At(WorkMission.RankOf(mission)), Is.SameAs(mission));
            foreach (Commune commune in Abidjan.City.Communes) Assert.That(Workplace.Inside(commune.Id), Is.Null, commune.Id);
        }

        [TestCase("medecin", "hopital-cocody")]
        [TestCase("instituteur", "ecole-abobo")]
        [TestCase("garba", "restaurant-yopougon")]
        [TestCase("police", "commissariat-plateau")]
        public void Work_GoToWork_LandsInThePlaceWithAMission(string job, string plan)
        {
            Phone awa = AtWork("Awa", job);
            Assert.That(awa.Player.District.Commune.Id, Is.EqualTo(plan));
            Assert.That(awa.Player.HasPost, LastNotice(awa));
            Assert.That(ShiftOf(awa).Mission.Steps[0].Task, Is.SameAs(ShiftOf(awa).Task));
            Assert.That(ShiftOf(awa).Mission.IsFor(Job.Find(job)));
        }

        [Test]
        public void Work_GoToWork_FromHome_AndBackToAStreetWithoutDoor()
        {
            Phone awa = JoinStreet("Awa");
            Alter(awa, life => { life.jobId = "docker"; life.jobLevel = 1; });
            Do(awa, ActionKind.GoHome);
            Assert.That(awa.Player.Instance, Is.Null);
            awa.World.Player.LeaveForWork(400f);
            Do(awa, ActionKind.GoToWork);
            Assert.That(awa.Player.District.Commune.Id, Is.EqualTo("quai-treichville"));
            StandAt(awa, place => place.Use == PlaceUse.LeaveWork);
            Do(awa, ActionKind.LeaveWork);
            Assert.That(awa.Player.District.Commune.Id, Is.EqualTo("treichville"));
            Assert.That(awa.Player.HasPost, Is.False);
        }

        [Test]
        public void Work_GoToWork_OnlyDuringHisHours()
        {
            Phone awa = JoinStreet("Awa");
            Alter(awa, life => { life.jobId = "medecin"; life.jobLevel = 1; life.lastWorkDay = awa.World.Clock.Day; });
            string street = awa.Player.District.Commune.Id;
            Do(awa, ActionKind.GoToWork);
            Assert.That(awa.Player.District.Commune.Id, Is.EqualTo(street));
            Assert.That(awa.Player.HasPost, Is.False);
        }

        [Test]
        public void Work_MissionStepsFollowInOrder_ThenAskAQuestion()
        {
            Phone awa = AtWork("Awa", "instituteur");
            WorkMission mission = ShiftOf(awa).Mission;
            for (int i = 0; i < WorkMission.StepsPerMission; i++)
            {
                Assert.That(awa.Player.Task, Is.SameAs(mission.Steps[i].Task));
                StandAt(awa, place => place.Task == awa.Player.Task);
                Do(awa, ActionKind.DoTask);
                Pass(7);
            }
            Assert.That(ShiftOf(awa).IsAsked);
            Assert.That(awa.World.TasksDone, Is.EqualTo(WorkMission.StepsPerMission - 1));
            Do(awa, ActionKind.AnswerTask, "", (mission.Right + 1) % WorkMission.Choices);
            Assert.That(ShiftOf(awa).IsAsked, "une mauvaise réponse laisse réessayer");
            Do(awa, ActionKind.AnswerTask, "", mission.Right);
            Assert.That(ShiftOf(awa).IsAsked, Is.False);
            Assert.That(awa.World.TasksDone, Is.EqualTo(WorkMission.StepsPerMission));
            Assert.That(ShiftOf(awa).Mission, Is.Not.SameAs(mission));
            Do(awa, ActionKind.AnswerTask, "", mission.Right);
            Assert.That(awa.World.TasksDone, Is.EqualTo(WorkMission.StepsPerMission), "répondre deux fois ne compte pas deux fois");
        }

        /// <summary>Une mission entière, question comprise ou laissée au collègue.</summary>
        void DoMission(Phone phone, bool answers = true)
        {
            for (int i = 0; i < WorkMission.StepsPerMission; i++)
            {
                StandAt(phone, place => place.Task == phone.Player.Task);
                Do(phone, ActionKind.DoTask);
                Pass(7);
            }
            Assert.That(ShiftOf(phone).IsAsked);
            if (answers) Do(phone, ActionKind.AnswerTask, "", ShiftOf(phone).Mission.Right);
            else Pass(46);
        }

        [Test]
        public void Work_MissionsLeadToAPromotion_WithNewWorkAndBetterPay()
        {
            Phone awa = AtWork("Awa", "caisse");
            Do(awa, ActionKind.AskTownTalk);
            int pay = awa.World.Salary;
            DoMission(awa, false);
            Assert.That(awa.World.Merits, Is.Zero, "un collègue a répondu à sa place");
            DoMission(awa);
            Pass(1);
            Assert.That(awa.World.Merits, Is.EqualTo(1));
            Assert.That(awa.All(ServerMessage.Life).Last().Life().merits, Is.EqualTo(1), "son téléphone le sait");

            // À une mission de sa promotion.
            Phone koffi = AtWork("Koffi", "caisse");
            Alter(koffi, life => life.merits = Promotion.MissionsFor(1) - 1);
            DoMission(koffi);
            Assert.That((koffi.World.JobLevel, koffi.World.Merits), Is.EqualTo((2, 0)));
            Assert.That(koffi.World.Salary, Is.GreaterThan(pay));
            Assert.That(Heard(koffi, Promotion.TitleOf(koffi.World.Job, 2)), Is.GreaterThan(0), "on le lui annonce");

            Phone eve = JoinStreet("Ève");
            Do(eve, ActionKind.AskTownTalk);
            Alter(eve, life => { life.jobId = "caisse"; life.jobLevel = 4; });
            eve.World.Player.LeaveForWork(400f);
            Do(eve, ActionKind.GoToWork);
            Assert.That(ShiftOf(eve).Mission.Grade, Is.EqualTo(4), "son travail n'est plus celui d'une débutante");
            DoMission(eve);
            Assert.That(ShiftOf(eve).Mission.Grade, Is.InRange(2, 3));
        }

        [Test]
        public void Work_AnOlderGameKeepsTheMissionsItKnows()
        {
            Phone awa = JoinStreet("Awa");
            Alter(awa, life => { life.jobId = "comptable"; life.jobLevel = 4; });
            awa.World.Player.LeaveForWork(400f);
            Do(awa, ActionKind.GoToWork);
            Assert.That(ShiftOf(awa).Mission.Grade, Is.EqualTo(1));
            Do(awa, ActionKind.AskTownTalk);
            Pass(1);
            Assert.That(awa.Player.KnowsGrades);
        }

        [Test]
        public void Work_EveryoneInTheDecorBelongsThere()
        {
            foreach (Workplace place in Workplace.All.Where(place => !place.IsHotel))
                foreach (Commune commune in Abidjan.City.Communes)
                {
                    string plan = place.PlanIn(commune.Id);
                    foreach (StreetProp prop in StreetMap.Of(plan).Props.Where(prop => StreetModels.IsPerson(prop.Model)))
                    {
                        string[] role = WorkPeople.RoleOf(plan, prop);
                        Assert.That(role, Is.Not.Null, $"{plan} {prop.Model} {prop.X} {prop.Y}");
                        Neighbour person = SimsBabi.Core.Online.Citizens.Of(plan, prop);
                        Assert.That((person.Trade, person.News[0]), Is.EqualTo((person.IsWoman ? role[1] : role[0], role[2])), plan);
                        Assert.That(SimsBabi.Core.Online.Citizens.Find(plan, person.Id).Person, Is.SameAs(SimsBabi.Core.Online.Citizens.Person(person.Id)), "le même partout");
                    }
                }
            StreetProp boss = StreetMap.Of("bureaux-plateau").Props.Single(prop => StreetModels.IsPerson(prop.Model) && prop.X > 25f);
            Assert.That(SimsBabi.Core.Online.Citizens.Of("bureaux-plateau", boss).Trade, Is.EqualTo("directrice"));
        }

        [Test]
        public void Work_AnUnansweredQuestionDoesNotBlock()
        {
            Phone awa = AtWork("Awa", "instituteur");
            for (int i = 0; i < WorkMission.StepsPerMission; i++)
            {
                StandAt(awa, place => place.Task == awa.Player.Task);
                Do(awa, ActionKind.DoTask);
                Pass(7);
            }
            Assert.That(ShiftOf(awa).IsAsked);
            Pass(46);
            Assert.That(ShiftOf(awa).IsAsked, Is.False);
            Assert.That(awa.World.TasksDone, Is.EqualTo(WorkMission.StepsPerMission));
        }

        [Test]
        public void Work_EveryBuildingHasItsPostAndEveryJobItsTasks()
        {
            foreach (Workplace place in Workplace.All)
            {
                StreetMap plan = StreetMap.Of(place.PlanIn("cocody"));
                Assert.That(plan.Places.Count(spot => spot.Use == PlaceUse.Post), Is.EqualTo(place.IsHotel || place.IsVenue ? 0 : 1), place.Id);
                Assert.That(plan.Places.Where(spot => plan.FindPath(plan.Spawn, spot.Entrance) == null).Select(spot => spot.Name), Is.Empty, place.Id);
                foreach (Job job in Job.All.Where(job => Workplace.Of(job) == place))
                    Assert.That(plan.Places.Count(spot => spot.Task != null && spot.Task.IsFor(job)), Is.GreaterThanOrEqualTo(2), job.Id);
            }
            foreach (WorkTask task in WorkTask.All) Assert.That(WorkTask.At(task.Number), Is.SameAs(task));
            foreach (string job in WorkTask.All.SelectMany(task => task.Jobs)) Assert.That(Workplace.Of(Job.Find(job)), Is.Not.Null, job);
        }

        [Test]
        public void Work_EveryCommuneHasItsTownHall_AndDoorsAreReachable()
        {
            foreach (Commune commune in Abidjan.City.Communes)
            {
                StreetMap plan = StreetMap.Of(commune.Id);
                Assert.That(plan.Places.Count(place => place.Work?.Id == "mairie"), Is.EqualTo(1), commune.Id);
                foreach (StreetPlace door in plan.Places.Where(place => place.Use == PlaceUse.EnterWork)) Assert.That(plan.FindPath(plan.Spawn, door.Entrance), Is.Not.Null, $"{commune.Id}, {door.Name}");
            }
        }

        [Test]
        public void Work_TasksAddABonus_ThatIsPaidWithTheDay()
        {
            Phone awa = InTownHall("Awa", "etat_civil");
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            Assert.That(ShiftOf(awa).IsOn, LastNotice(awa));
            Assert.That(ShiftOf(awa).Task, Is.Not.Null);

            for (int i = 0; i < Workplace.TasksPerDay; i++)
            {
                WorkTask before = awa.Player.Task;
                DoOneTask(awa);
                Assert.That(awa.World.TasksDone, Is.EqualTo(i + 1));
                if (i + 1 < Workplace.TasksPerDay) Assert.That(awa.Player.Task, Is.Not.SameAs(before));
            }
            Assert.That(ShiftOf(awa).Task, Is.Null, "sa part est faite");
            Assert.That(awa.World.OnTaskDone(), Is.False);
            Assert.That(awa.World.Save().workBonus, Is.EqualTo(Workplace.TasksPerDay * Workplace.BonusPerTask));
        }

        [TestCase(0)]
        [TestCase(Workplace.TasksPerDay)]
        public void Work_LeavingThePost_PaysTheWholeDayAtOnce_WithTheBonus(int tasks)
        {
            Phone awa = InTownHall("Awa", "etat_civil");
            World world = awa.World;
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            for (int i = 0; i < tasks; i++) DoOneTask(awa);
            SaveData life = world.Save();
            int day = (int)((long)world.PayFor(world.Job, world.JobLevel) * GameClock.DaysPerWeek / (GameClock.DaysPerMonth * Job.WorkDaysPerWeek)), before = world.Funds;
            Assert.That(day, Is.Positive);
            Assert.That(life.workBonus, Is.GreaterThanOrEqualTo(tasks * Workplace.BonusPerTask));

            Do(awa, ActionKind.TakePost, "", 0);
            Assert.That(world.Funds - before, Is.EqualTo(day + day * life.workBonus / 100), "la journée entière et ses primes, tout de suite");
            Assert.That(world.Save().unpaidPay, Is.EqualTo(life.unpaidPay), "rien n'attend la fin du mois");
            Assert.That(world.IsAtWork, Is.False);
            Assert.That(awa.Player.HasPost, Is.False);

            int paid = world.Funds;
            Do(awa, ActionKind.TakePost, "", 0);
            Do(awa, ActionKind.TakePost, "", 1);
            Assert.That(awa.Player.HasPost, Is.False, "une seule journée par jour");
            Assert.That(world.Funds, Is.EqualTo(paid));
        }

        [Test]
        public void Work_TheDayEndingAtThePost_IsPaidAtOnce()
        {
            Phone awa = InTownHall("Awa", "etat_civil", false);
            World world = awa.World;
            world.Player.LeaveForWork(3f);
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            Assert.That(awa.Player.HasPost, LastNotice(awa));
            int before = world.Funds, due = world.Save().unpaidPay;
            for (int i = 0; i < 60 && world.IsAtWork; i++) Wait(1);
            Assert.That(world.IsAtWork, Is.False);
            Assert.That(world.Funds, Is.GreaterThan(before));
            Assert.That(world.Save().unpaidPay, Is.EqualTo(due));
        }

        [Test]
        public void Work_TheBonusDoesNotFollowToANewJob()
        {
            Phone awa = InTownHall("Awa", "etat_civil");
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            DoOneTask(awa);
            awa.World.QuitJob();
            Assert.That(awa.World.Save().workBonus, Is.Zero);
            Assert.That(awa.World.TasksDone, Is.EqualTo(1), "sa part du jour ne se refait pas");
        }

        [Test]
        public void Work_TheBonusSurvivesAReconnection()
        {
            Phone awa = InTownHall("Awa", "etat_civil");
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            DoOneTask(awa);
            SaveData life = awa.World.Save();
            awa.World.ShowLife(life);
            Assert.That(awa.World.TasksDone, Is.EqualTo(1));
        }

        [TestCase("etat_civil", false)]
        [TestCase("medecin", true)]
        [TestCase("", true)]
        public void Work_NoPostOutOfHoursOrInSomeoneElsesPlace(string job, bool isAtWork)
        {
            Phone awa = InTownHall("Awa", job, isAtWork && job.Length > 0);
            if (!isAtWork) Alter(awa, life => life.lastWorkDay = awa.World.Clock.Day);
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            Assert.That(awa.Player.HasPost, Is.False);
        }

        [Test]
        public void Work_NoPostFromAfar_AndNoTaskFromElsewhere()
        {
            Phone awa = InTownHall("Awa", "etat_civil");
            StandAt(awa, place => place.Use == PlaceUse.LeaveWork);
            Do(awa, ActionKind.TakePost, "", 1);
            Assert.That(awa.Player.HasPost, Is.False);
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            WorkTask task = awa.Player.Task;
            StandAt(awa, place => place.Task != null && place.Task != task);
            Do(awa, ActionKind.DoTask);
            Pass(7);
            Assert.That(awa.World.TasksDone, Is.Zero);
        }

        [Test]
        public void Work_WalkingAwayCancelsTheTask_AndTappingTwiceCountsOnce()
        {
            Phone awa = InTownHall("Awa", "etat_civil");
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            WorkTask task = awa.Player.Task;
            StandAt(awa, place => place.Task == task);
            Do(awa, ActionKind.DoTask);
            StreetMap plan = StreetMap.Of("mairie-yopougon");
            Go(awa, plan.Spawn.X, plan.Spawn.Y);
            Pass(8);
            Assert.That(awa.World.TasksDone, Is.Zero);
            Assert.That(awa.Player.Task, Is.SameAs(task));

            StandAt(awa, place => place.Task == task);
            Do(awa, ActionKind.DoTask);
            Do(awa, ActionKind.DoTask);
            Pass(8);
            Assert.That(awa.World.TasksDone, Is.EqualTo(1));
        }

        [Test]
        public void Work_LeavingTheBuildingEndsThePost_AndTheStreetIsTheRightOne()
        {
            Phone awa = InTownHall("Awa", "etat_civil");
            StandAt(awa, place => place.Use == PlaceUse.Post);
            Do(awa, ActionKind.TakePost, "", 1);
            StandAt(awa, place => place.Use == PlaceUse.LeaveWork);
            Do(awa, ActionKind.LeaveWork);
            Assert.That(awa.Player.District.Commune.Id, Is.EqualTo("yopougon"));
            Assert.That(awa.Player.HasPost, Is.False);
            Assert.That(ShiftOf(awa).IsOn, Is.False);
        }

        [Test]
        public void Work_NobodyChasedGoesIn()
        {
            Phone awa = JoinStreet("Awa");
            SetWanted(awa, 2);
            awa.Player.ChasedUntil = long.MaxValue;
            StandAt(awa, place => place.Use == PlaceUse.EnterWork);
            Do(awa, ActionKind.EnterWork);
            Assert.That(awa.Player.District.Commune.Id, Is.EqualTo("yopougon"));
        }

        [Test]
        public void Uniform_IsSeenByOthers_AndGoesWithTheJob()
        {
            Phone awa = JoinStreet("Awa"), koffi = JoinStreet("Koffi");
            Alter(awa, life => life.jobId = "cuisinier");
            Do(awa, ActionKind.WearUniform, "", 1);
            Pass(2);
            Assert.That(Shown(koffi, awa.Id).Uniform, Is.EqualTo(Uniform.Cook));
            Alter(awa, life => life.jobId = "");
            Pass(2);
            Assert.That(Shown(koffi, awa.Id).Uniform, Is.EqualTo(Uniform.None));
            Do(awa, ActionKind.WearUniform, "", 1);
            Assert.That(awa.Player.WearsUniform, Is.False, "sans métier, pas de tenue");
        }
    }
}
