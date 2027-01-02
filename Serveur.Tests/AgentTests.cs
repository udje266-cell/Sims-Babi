using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Déposer de l'argent illégal, et la question de l'agent La Vague.</summary>
    public partial class ServerTests
    {
        static MapPoint AgentIn(string commune) => Kiosk.Of(StreetMap.Of(commune)).First(kiosk => kiosk.IsWaveAgent && !kiosk.IsAtm).Counter;

        static void SetCash(Phone phone, int money, int dirty, params int[] origins)
        {
            SaveData life = phone.World.Save();
            life.money = money;
            life.dirtyMoney = dirty;
            life.cashOrigins = origins.Length > 0 ? origins : new int[4];
            life.wave.cleanDeposits = life.wave.smallDeposits = 0;
            life.wave.blockedUntil = 0;
            phone.World.ShowLife(life);
            phone.World.ShowPhone(life);
        }

        /// <summary>Dépose jusqu'à ce que l'agent pose sa question.</summary>
        void GetAsked(Phone phone, int amount, int dirty, params int[] origins)
        {
            for (int i = 0; i < 60 && !phone.World.Wave.IsAsked; i++)
            {
                SetCash(phone, World.CashLimit, dirty, origins);
                Do(phone, ActionKind.Deposit, "", amount);
            }
            Assert.That(phone.World.Wave.IsAsked, "jamais de question");
        }

        [Test]
        public void IllegalDeposit_StopsAtHalfAMillion_AtTheAgentAndTheMachine([Values] bool isAtm)
        {
            Phone aya = JoinCocody("Aya");
            StandAt(aya, isAtm ? AtmOf("cocody").Counter : AgentIn("cocody"));
            SetCash(aya, World.CashLimit, World.CashLimit);
            long before = aya.World.Wave.Total;
            Do(aya, ActionKind.Deposit, "", 300000);
            Do(aya, ActionKind.Deposit, "", 200000);
            Assert.That((aya.World.Wave.Total - before, aya.World.Money, aya.World.Wave.IsBlocked), Is.EqualTo((500000L, 500000, false)), LastNotice(aya));
            Do(aya, ActionKind.Deposit, "", 1);
            Assert.That((aya.World.Wave.Total - before, aya.World.Money), Is.EqualTo((500000L, 500000)), "un franc de plus le même jour");
            Assert.That(aya.World.Wave.IsAsked, Is.EqualTo(aya.World.Wave.IsBlocked && !isAtm));
        }

        [Test]
        public void Agent_AsksAndTheServerChecks()
        {
            Phone aya = JoinCocody("Aya");
            StandAt(aya, AgentIn("cocody"));
            long before = aya.World.Wave.Total;
            Do(aya, ActionKind.AnswerAgent, "", (int)CashOrigin.Work);
            Assert.That(aya.World.Wave.IsBlocked, Is.False, "personne n'a rien demandé");

            GetAsked(aya, 700000, 0, 800000, 0, 0, 0);
            before = aya.World.Wave.Total;
            Do(aya, ActionKind.AnswerAgent, "", -1);
            Do(aya, ActionKind.AnswerAgent, "", 9);
            Assert.That(aya.World.Wave.IsAsked, "une réponse qui n'existe pas ne compte pas");
            StandAt(aya, AtmOf("cocody").Counter);
            Do(aya, ActionKind.AnswerAgent, "", (int)CashOrigin.Work);
            StandAt(aya, new MapPoint(AgentIn("cocody").X + 40f, AgentIn("cocody").Y));
            Do(aya, ActionKind.AnswerAgent, "", (int)CashOrigin.Work);
            Assert.That(aya.World.Wave.IsAsked, "on répond à l'agent, à son comptoir");
            StandAt(aya, AgentIn("cocody"));
            Do(aya, ActionKind.AnswerAgent, "", (int)CashOrigin.Work);
            Assert.That((aya.World.Wave.IsBlocked, aya.World.Wave.Total - before, aya.World.Money), Is.EqualTo((false, 700000L, 300000)), LastNotice(aya));

            GetAsked(aya, 700000, 0, 800000, 0, 0, 0);
            before = aya.World.Wave.Total;
            Do(aya, ActionKind.AnswerAgent, "", (int)CashOrigin.Person);
            Do(aya, ActionKind.AnswerAgent, "", (int)CashOrigin.Work);
            Assert.That((aya.World.Wave.IsBlocked, aya.World.Wave.IsAsked, aya.World.Wave.Total - before, aya.World.Money), Is.EqualTo((true, false, 0L, World.CashLimit)), "un mensonge, et pas de seconde chance");
            Do(aya, ActionKind.Withdraw, "", 1000);
            Assert.That(aya.World.Money, Is.EqualTo(World.CashLimit), "compte bloqué");
        }

        [Test]
        public void Agent_QuestionReachesThePhone_WithoutWhatTheServerKnows()
        {
            Phone aya = JoinCocody("Aya");
            StandAt(aya, AgentIn("cocody"));
            GetAsked(aya, World.CashLimit, 900000, 25000, 25000, 25000, 25000);
            SaveData life = aya.World.Save();
            byte[] packet = new PacketWriter(ServerMessage.Phone).AddPhone(life).ToArray();
            var reader = new PacketReader(packet, packet.Length);
            reader.Byte();
            SaveData seen = reader.Phone();
            Assert.That((seen.wave.askedAmount, seen.wave.blockedUntil, seen.wave.isAskedOfIllegal), Is.EqualTo((World.CashLimit, life.wave.blockedUntil, false)));
            Do(aya, ActionKind.AnswerAgent, "", (int)CashOrigin.Illegal);
            Assert.That((aya.World.Wave.IsBlocked, aya.World.DirtyMoney), Is.EqualTo((true, 900000)), "franc, mais illégal");
        }
    }
}
