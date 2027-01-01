using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public sealed partial class ServerTests
    {
        (Phone, World) Student(StudyField field)
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            aya.World.Earn(900000);
            foreach (NeedType need in Enum.GetValues(typeof(NeedType))) aya.World.Player.Needs[need] = 90f;
            // Les comptes d'essai ont déjà un master.
            ((Education[])typeof(World).GetField("levels", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(aya.World))[field.Index] = Education.Bac;
            Do(aya, ActionKind.Enroll, "", field.Index);
            Assert.That(aya.World.Study, Is.Not.Null, LastNotice(aya));
            return (aya, aya.World);
        }

        [Test]
        public void Study_CanBeLeft_WithoutARefund_AndStartedAgain()
        {
            (Phone aya, World world) = Student(StudyField.Law);
            StartClass(aya, world);
            while (world.Quiz.IsOpen) AnswerLesson(aya, world, true);
            Assert.That(world.LessonsDone, Is.EqualTo(1));
            StartClass(aya, world);
            long wealth = world.Money + world.Wave.Total;
            Do(aya, ActionKind.QuitStudy);
            Assert.That((world.Study == null, world.LessonsDone, world.Quiz.IsOpen), Is.EqualTo((true, 0, false)));
            Assert.That(world.Money + world.Wave.Total, Is.EqualTo(wealth), "pas de remboursement");
            Assert.That(world.LevelIn(StudyField.Law), Is.EqualTo(Education.Bac));
            Assert.That(Told(aya), Does.Contain("pas remboursée"));
            Do(aya, ActionKind.QuitStudy);
            Assert.That(world.WhyCannotDo(Activity.Find(Activity.Course)), Is.Not.Null, "plus de cours à suivre");
            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.That(copy.Study, Is.Null);

            world.Earn(900000);
            int before = world.Money;
            Do(aya, ActionKind.Enroll, "", StudyField.Law.Index);
            Assert.That((world.Study?.Level, world.LessonsDone), Is.EqualTo(((Education?)Education.Bts, 0)), LastNotice(aya));
            Assert.That(world.Money, Is.LessThan(before), "se réinscrire se paie");
        }

        /// <summary>Le cours commence : ses questions arrivent, et le personnage ne part nulle part.</summary>
        void StartClass(Phone who, World world)
        {
            Do(who, ActionKind.DoActivity, Activity.Course);
            Assert.That(world.Quiz.Step, Is.EqualTo(1), LastNotice(who));
            Wait(1);
            Assert.That(world.Player.State, Is.Not.EqualTo(SimState.Away), "il reste chez lui");
        }

        void AnswerLesson(Phone who, World world, bool isRight)
        {
            int right = LessonQuestion.RightChoice(world.Quiz.Shuffle);
            Do(who, ActionKind.AnswerLesson, "", world.Quiz.Step * 4 + (isRight ? right : (right + 1) % LessonQuestion.Choices));
        }

        [Test]
        public void Lesson_IsItsQuestions_PaidOnce_AndCountsAtTheLastAnswer()
        {
            (Phone aya, World world) = Student(StudyField.Law);
            Assert.That(world.Quiz.IsOpen, Is.False);
            Do(aya, ActionKind.AnswerLesson, "", 4);
            Assert.That(world.LessonsDone, Is.Zero, "pas de question, pas de réponse");

            int money = world.Money;
            StartClass(aya, world);
            Do(aya, ActionKind.DoActivity, Activity.Course);
            Assert.That(world.Money, Is.EqualTo(money - Activity.Find(Activity.Course).Cost), "un double appui ne paie qu'une fois");
            AnswerLesson(aya, world, false);
            Assert.That(world.Quiz.Step, Is.EqualTo(2), "une erreur permise");
            // La même question ne se répond pas deux fois.
            Do(aya, ActionKind.AnswerLesson, "", 4 + LessonQuestion.RightChoice(world.Quiz.Shuffle));
            Assert.That(world.Quiz.Step, Is.EqualTo(2));
            while (world.Quiz.IsOpen) AnswerLesson(aya, world, true);
            Assert.That(world.LessonsDone, Is.EqualTo(1), "tout de suite, sans attendre la fin d'un cours");
            Assert.That(world.Quiz.IsPassed, Is.False);
            StartClass(aya, world);
        }

        [Test]
        public void Lesson_WithTooManyMistakes_MustBeTakenAgain()
        {
            (Phone aya, World world) = Student(StudyField.Health);
            StartClass(aya, world);
            AnswerLesson(aya, world, false);
            AnswerLesson(aya, world, false);
            Assert.That(world.Quiz.IsOpen, Is.False);
            Do(aya, ActionKind.AnswerLesson, "", 2 * 4 + 1);
            Assert.That(world.Quiz.IsOpen, Is.False, "trop tard pour changer d'avis");
            Assert.That(world.LessonsDone, Is.Zero);
            Assert.That(world.WhyCannotDo(Activity.Find(Activity.Course)), Is.Null, "on peut le refaire tout de suite");
        }

        [Test]
        public void Lesson_LeftUnanswered_WaitsForItsAnswers_EvenAfterARestart()
        {
            (Phone aya, World world) = Student(StudyField.Networks);
            StartClass(aya, world);
            AnswerLesson(aya, world, true);
            Assert.That(world.LessonsDone, Is.Zero);
            Assert.That(world.WhyCannotDo(Activity.Find(Activity.Course)), Does.StartWith("Réponds d'abord"));

            World copy = World.Load(Abidjan.City, world.Save(), 1);
            Assert.That(copy.Quiz.Step, Is.EqualTo(2));
            Assert.That(copy.Quiz.Question.Text, Is.EqualTo(world.Quiz.Question.Text));
            Assert.That(copy.Quiz.IsAttended);

            while (world.Quiz.IsOpen) AnswerLesson(aya, world, true);
            Assert.That(world.LessonsDone, Is.EqualTo(1));
        }

        /// <summary>Une partie d'avant, où l'on partait trois heures en cours : il rentre, et ses réponses comptent.</summary>
        [TestCase(2, 0)]
        [TestCase(100, 1)]
        [TestCase(0, 0)]
        public void Lesson_LeftInClassByAnOldSave_ComesHomeAtOnce(int state, int done)
        {
            (Phone aya, World world) = Student(StudyField.Law);
            SaveData data = world.Save();
            (data.away, data.awayMinutes, data.lessonState, data.lessonSeed, data.lessonAttended) = (Activity.Course, 170f, state, 21, false);
            World old = World.Load(Abidjan.City, data, 1);
            Assert.That(old.Player.State, Is.EqualTo(SimState.Away));
            old.AdvanceTo(old.Clock.TotalMinutes + 1, true);
            Assert.That(old.Player.State, Is.Not.EqualTo(SimState.Away), "plus bloqué");
            Assert.That(old.LessonsDone, Is.EqualTo(done));
            Assert.That(old.Quiz.IsOpen, Is.EqualTo(done == 0));
        }

        [Test]
        public void Lesson_ReachesThePhone_WithTheSameQuestion()
        {
            (Phone aya, World world) = Student(StudyField.Digital);
            StartClass(aya, world);
            for (int i = 0; i < 12; i++) Wait(0.25);
            SaveData sent = aya.All(ServerMessage.Life).Last().Life();
            Assert.That((sent.lessonState, sent.lessonMistakes, sent.lessonAttended), Is.EqualTo((1, 0, true)));
            Assert.That(sent.lessonSeed, Is.EqualTo(world.Save().lessonSeed));
        }

        [Test]
        public void EveryQuestion_IsWellMade_AndTheyGetHarder()
        {
            var seen = new HashSet<string>();
            foreach (StudyField field in StudyField.All)
                foreach (Degree degree in Degree.All.Where(one => one.Price > 0))
                {
                    IReadOnlyList<LessonQuestion> all = LessonQuestion.For(field, degree.Level);
                    Assert.That(all.Count, Is.EqualTo(10), $"{field.Name}, {degree.Name}");
                    foreach (LessonQuestion question in all)
                    {
                        string[] answers = Enumerable.Range(0, LessonQuestion.Choices).Select(i => question.Answer(i, 0)).ToArray();
                        Assert.That(answers.Distinct().Count(), Is.EqualTo(3), question.Text);
                        Assert.That(answers.All(one => one.Length > 0 && one.Length <= 60), question.Text);
                        Assert.That(question.Text.Length, Is.LessThanOrEqualTo(110), question.Text);
                        Assert.That(seen.Add(field.Name + question.Text), question.Text);
                    }
                }
            for (int shuffle = 0; shuffle < 9; shuffle++) Assert.That(LessonQuestion.IsRight(LessonQuestion.RightChoice(shuffle), shuffle));
            Assert.That(LessonQuiz.CountFor(Education.Bts), Is.LessThan(LessonQuiz.CountFor(Education.Master)));
        }

        [Test]
        public void Lesson_NeverAsksTheSameQuestionTwice()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                World world = World.Load(Abidjan.City, new World(Abidjan.City, "Aya", seed).Save(), seed);
                SaveData data = world.Save();
                data.diplomas[StudyField.Law.Index] = (int)Education.Master;
                data.studyField = StudyField.Law.Index;
                data.lessonsDone = seed % 10;
                data.lessonSeed = seed * 37;
                data.lessonState = 1;
                world = World.Load(Abidjan.City, data, seed);
                var asked = new HashSet<string>();
                while (world.Quiz.IsOpen)
                {
                    Assert.That(asked.Add(world.Quiz.Question.Text));
                    world.Quiz.Answer(world.Quiz.Step, LessonQuestion.RightChoice(world.Quiz.Shuffle));
                }
                Assert.That(asked.Count, Is.EqualTo(5));
            }
        }

        [Test]
        public void EveryJob_TellsWhatToDo()
        {
            foreach (Job job in Job.All)
            {
                Assert.That(JobGuide.Of(job), Is.Not.Empty, job.Id);
                List<string> mine = JobGuide.Steps(job, true, Duty.Of(job)), other = JobGuide.Steps(job, false, Duty.Of(job));
                Assert.That(mine.Count, Is.InRange(2, 5), job.Id);
                Assert.That(other.Count, Is.GreaterThanOrEqualTo(mine.Count));
                Assert.That(string.Join(" ", other), Does.Not.Contain("..").And.Not.Contain(": ."), job.Id);
            }
            Assert.That(JobGuide.Steps(Job.Find("infirmier"), true, DutyKind.Health).Any(step => step.Contains("Me voir")));
            Assert.That(JobGuide.Steps(Job.Find("avocat"), true, DutyKind.None).Any(step => step.Contains("Prendre mon service")), Is.False, "ville des jeunes");
        }
    }
}
